using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace FarmGame.Terrain
{
    /// <summary>
    /// Version 1 stores a reproducible-world header followed by complete snapshots of
    /// player-modified chunks. The final SHA-256 covers every preceding byte.
    /// </summary>
    public sealed class WorldSaveService : IDisposable
    {
        public const int FormatVersion = 1;
        public const int GeneratorVersion = 1;
        private const string Magic = "FARMWLD1";
        private readonly object gate = new();
        private readonly string savePath;
        private readonly string backupPath;
        private readonly Dictionary<ChunkCoord, TileData[]> persisted = new();
        private Task pendingWrite = Task.CompletedTask;
        private WorldData world;
        private int loadedSeed;
        private ulong loadedFingerprint;
        private bool hasHeader;
        private bool disposed;

        public string SavePath => savePath;
        public string BackupPath => backupPath;
        public string LastDiagnostic { get; private set; }
        public int PersistedChunkCount { get { lock (gate) return persisted.Count; } }

        public WorldSaveService(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A save path is required.", nameof(path));
            savePath = Path.GetFullPath(path);
            backupPath = savePath + ".bak";
            LoadBestAvailable();
        }

        public bool TryGetSavedSeed(out int seed)
        {
            seed = loadedSeed;
            return hasHeader;
        }

        public void Attach(WorldData worldData)
        {
            ThrowIfDisposed();
            world = worldData ?? throw new ArgumentNullException(nameof(worldData));
            ulong fingerprint = ComputeGeneratorFingerprint(world.Generation);
            if (hasHeader && (loadedSeed != world.Seed || loadedFingerprint != fingerprint))
                throw new SaveLoadException("The save belongs to a different seed or terrain-generator configuration.");
            loadedSeed = world.Seed;
            loadedFingerprint = fingerprint;
            hasHeader = true;
        }

        public Task ResetForNewWorld(WorldData worldData)
        {
            ThrowIfDisposed();
            world = worldData ?? throw new ArgumentNullException(nameof(worldData));
            lock (gate) persisted.Clear();
            loadedSeed = world.Seed;
            loadedFingerprint = ComputeGeneratorFingerprint(world.Generation);
            hasHeader = true;
            return QueueSave();
        }

        public void ApplyPersistedChanges(ChunkData chunk)
        {
            if (chunk == null) throw new ArgumentNullException(nameof(chunk));
            TileData[] snapshot;
            lock (gate) persisted.TryGetValue(chunk.Coord, out snapshot);
            if (snapshot != null) chunk.ApplyPersistedSnapshot(snapshot);
        }

        public Task CaptureChunkAndSave(ChunkData chunk)
        {
            if (chunk == null) throw new ArgumentNullException(nameof(chunk));
            ThrowIfDisposed();
            lock (gate) persisted[chunk.Coord] = chunk.CreateSnapshot();
            return QueueSave();
        }

        public Task SaveAllModifiedAsync()
        {
            ThrowIfDisposed();
            if (world == null) throw new InvalidOperationException("Attach the service to a world before saving.");
            foreach (ChunkData chunk in world.LoadedChunks)
                if (chunk.HasPlayerChanges)
                    lock (gate) persisted[chunk.Coord] = chunk.CreateSnapshot();
            return QueueSave();
        }

        public Task FlushAsync()
        {
            lock (gate) return pendingWrite;
        }

        public void Flush()
        {
            SaveAllModifiedAsync().GetAwaiter().GetResult();
            FlushAsync().GetAwaiter().GetResult();
        }

        private Task QueueSave()
        {
            SaveSnapshot snapshot;
            lock (gate)
            {
                snapshot = CreateImmutableSnapshot();
                pendingWrite = pendingWrite.ContinueWith(_ => WriteAtomic(snapshot),
                    System.Threading.CancellationToken.None,
                    TaskContinuationOptions.None,
                    TaskScheduler.Default);
                return pendingWrite;
            }
        }

        private SaveSnapshot CreateImmutableSnapshot()
        {
            Dictionary<ChunkCoord, TileData[]> chunks = new(persisted.Count);
            foreach (KeyValuePair<ChunkCoord, TileData[]> pair in persisted)
            {
                TileData[] copy = new TileData[pair.Value.Length];
                Array.Copy(pair.Value, copy, copy.Length);
                chunks.Add(pair.Key, copy);
            }
            return new SaveSnapshot(loadedSeed, loadedFingerprint, DateTime.UtcNow.Ticks, chunks);
        }

        private void WriteAtomic(SaveSnapshot snapshot)
        {
            string directory = Path.GetDirectoryName(savePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            string temporary = savePath + ".tmp";
            byte[] bytes = Serialize(snapshot);
            using (FileStream stream = new(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(savePath)) File.Replace(temporary, savePath, backupPath, true);
            else File.Move(temporary, savePath);
        }

        private void LoadBestAvailable()
        {
            if (!File.Exists(savePath) && !File.Exists(backupPath)) return;
            Exception primaryError = null;
            if (File.Exists(savePath))
            {
                try { LoadFile(savePath); LastDiagnostic = "Loaded primary save."; return; }
                catch (Exception error) when (IsLoadFailure(error)) { primaryError = error; }
            }
            if (File.Exists(backupPath))
            {
                try
                {
                    LoadFile(backupPath);
                    LastDiagnostic = $"Primary save was invalid; recovered backup. Primary error: {primaryError?.Message}";
                    return;
                }
                catch (Exception backupError) when (IsLoadFailure(backupError))
                {
                    throw new SaveLoadException($"Primary and backup saves are invalid. Primary: {primaryError?.Message}; backup: {backupError.Message}", backupError);
                }
            }
            if (primaryError is UnsupportedSaveVersionException unsupported) throw unsupported;
            throw new SaveLoadException($"Save is invalid and no backup exists: {primaryError?.Message}", primaryError);
        }

        private void LoadFile(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 32) throw new InvalidDataException("Save is truncated.");
            int payloadLength = bytes.Length - 32;
            using SHA256 sha = SHA256.Create();
            byte[] actual = sha.ComputeHash(bytes, 0, payloadLength);
            for (int i = 0; i < actual.Length; i++)
                if (actual[i] != bytes[payloadLength + i]) throw new InvalidDataException("Save checksum does not match.");
            using MemoryStream memory = new(bytes, 0, payloadLength, false);
            using BinaryReader reader = new(memory, Encoding.UTF8, false);
            if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != Magic) throw new InvalidDataException("Unknown save signature.");
            int version = reader.ReadInt32();
            if (version != FormatVersion) throw new UnsupportedSaveVersionException(version);
            int generatorVersion = reader.ReadInt32();
            if (generatorVersion != GeneratorVersion) throw new SaveLoadException($"Unsupported terrain generator version {generatorVersion}.");
            loadedSeed = reader.ReadInt32();
            loadedFingerprint = reader.ReadUInt64();
            reader.ReadInt64(); // UTC creation timestamp
            int count = reader.ReadInt32();
            if (count < 0 || count > 1_000_000) throw new InvalidDataException("Invalid chunk count.");
            Dictionary<ChunkCoord, TileData[]> loaded = new(count);
            for (int c = 0; c < count; c++)
            {
                ChunkCoord coord = new(reader.ReadInt32(), reader.ReadInt32());
                int tileCount = reader.ReadInt32();
                if (tileCount != WorldConstants.ChunkSize * WorldConstants.ChunkSize) throw new InvalidDataException("Invalid tile count.");
                TileData[] tiles = new TileData[tileCount];
                for (int i = 0; i < tileCount; i++) tiles[i] = new TileData(reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadByte());
                if (!loaded.TryAdd(coord, tiles)) throw new InvalidDataException("Duplicate chunk coordinate.");
            }
            if (memory.Position != payloadLength) throw new InvalidDataException("Unexpected trailing save data.");
            lock (gate)
            {
                persisted.Clear();
                foreach (KeyValuePair<ChunkCoord, TileData[]> pair in loaded) persisted.Add(pair.Key, pair.Value);
            }
            hasHeader = true;
        }

        private static byte[] Serialize(SaveSnapshot snapshot)
        {
            using MemoryStream payload = new();
            using (BinaryWriter writer = new(payload, Encoding.UTF8, true))
            {
                writer.Write(Encoding.ASCII.GetBytes(Magic));
                writer.Write(FormatVersion);
                writer.Write(GeneratorVersion);
                writer.Write(snapshot.Seed);
                writer.Write(snapshot.Fingerprint);
                writer.Write(snapshot.UtcTicks);
                writer.Write(snapshot.Chunks.Count);
                List<ChunkCoord> coords = new(snapshot.Chunks.Keys);
                coords.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
                foreach (ChunkCoord coord in coords)
                {
                    TileData[] tiles = snapshot.Chunks[coord];
                    writer.Write(coord.X); writer.Write(coord.Y); writer.Write(tiles.Length);
                    foreach (TileData tile in tiles)
                    { writer.Write(tile.ForegroundId); writer.Write(tile.BackgroundId); writer.Write(tile.Flags); }
                }
            }
            byte[] data = payload.ToArray();
            using SHA256 sha = SHA256.Create();
            byte[] checksum = sha.ComputeHash(data);
            byte[] result = new byte[data.Length + checksum.Length];
            Buffer.BlockCopy(data, 0, result, 0, data.Length);
            Buffer.BlockCopy(checksum, 0, result, data.Length, checksum.Length);
            return result;
        }

        public static ulong ComputeGeneratorFingerprint(TerrainGenerationSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            const ulong offset = 14695981039346656037ul;
            const ulong prime = 1099511628211ul;
            ulong hash = offset;
            void Add(int value) { unchecked { hash = (hash ^ (uint)value) * prime; } }
            void AddFloat(float value) => Add(BitConverter.SingleToInt32Bits(value));
            Add(settings.BaseHeight); Add(settings.HeightAmplitude); AddFloat(settings.BroadFrequency);
            AddFloat(settings.DetailFrequency); AddFloat(settings.DetailWeight); Add(settings.DirtDepth);
            Add(settings.MinimumWorldY); AddFloat(settings.ClimateFrequency); AddFloat(settings.ClimateWarpFrequency);
            AddFloat(settings.ClimateWarpStrength); AddFloat(settings.BiomeBlendWidth); Add(settings.CaveMinimumDepth);
            AddFloat(settings.CaveFrequency); AddFloat(settings.CaveVerticalFrequency); AddFloat(settings.TunnelFrequency); AddFloat(settings.TunnelWidth);
            if (settings.Biomes != null) foreach (BiomeDefinition biome in settings.Biomes)
            {
                if (biome == null) { Add(-1); continue; }
                Add((int)biome.Kind); AddFloat(biome.ClimateCenter); Add(biome.SurfaceTileId); Add(biome.SubsurfaceTileId);
                Add(biome.HeightOffset); AddFloat(biome.ReliefMultiplier); Add(biome.SubsurfaceDepth); AddFloat(biome.CaveThreshold);
                Add(biome.DecorationTileId); AddFloat(biome.DecorationChance); Add(biome.DecorationMinHeight); Add(biome.DecorationMaxHeight);
                if (biome.Ores != null) foreach (OreDefinition ore in biome.Ores)
                { Add(ore.TileId); Add(ore.MinimumDepth); Add(ore.MaximumDepth); AddFloat(ore.Frequency); AddFloat(ore.Threshold); Add(ore.SeedSalt); }
            }
            return hash;
        }

        private static bool IsLoadFailure(Exception error) => error is IOException || error is InvalidDataException || error is SaveLoadException || error is EndOfStreamException;
        private void ThrowIfDisposed() { if (disposed) throw new ObjectDisposedException(nameof(WorldSaveService)); }
        public void Dispose()
        {
            if (disposed) return;
            if (world != null) Flush();
            disposed = true;
        }

        private sealed class SaveSnapshot
        {
            public readonly int Seed; public readonly ulong Fingerprint; public readonly long UtcTicks;
            public readonly Dictionary<ChunkCoord, TileData[]> Chunks;
            public SaveSnapshot(int seed, ulong fingerprint, long utcTicks, Dictionary<ChunkCoord, TileData[]> chunks)
            { Seed = seed; Fingerprint = fingerprint; UtcTicks = utcTicks; Chunks = chunks; }
        }
    }

    public class SaveLoadException : Exception
    {
        public SaveLoadException(string message) : base(message) { }
        public SaveLoadException(string message, Exception inner) : base(message, inner) { }
    }

    public sealed class UnsupportedSaveVersionException : SaveLoadException
    {
        public int Version { get; }
        public UnsupportedSaveVersionException(int version) : base($"Save version {version} is not supported; an explicit migrator is required.") { Version = version; }
    }
}
