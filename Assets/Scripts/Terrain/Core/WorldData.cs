using System;
using System.Collections.Generic;
namespace FarmGame.Terrain
{
    public sealed class WorldData
    {
        private readonly Dictionary<ChunkCoord, ChunkData> chunks = new();
        private readonly BasicTerrainGenerator generator;
        private WorldSaveService saveService;
        public event Action<int, int> TileEdited;
        public int Seed => Generation.Seed;
        public TerrainGenerationSettings Generation { get; }
        public int LoadedChunkCount => chunks.Count;
        public IEnumerable<ChunkCoord> LoadedCoords => chunks.Keys;
        public WorldSaveService SaveService => saveService;
        public int ModifiedChunkCount
        {
            get
            {
                int count = 0;
                foreach (ChunkData chunk in chunks.Values)
                    if (chunk.HasPlayerChanges) count++;
                return count;
            }
        }
        public WorldData(int seed) : this(TerrainGenerationSettings.CreateDefault(seed)) { }
        public WorldData(TerrainGenerationSettings generation)
        {
            if (generation == null) throw new System.ArgumentNullException(nameof(generation));
            Generation = generation.Clone();
            Generation.Validate();
            generator = new BasicTerrainGenerator(Generation);
        }
        public ChunkData GetOrCreateChunk(ChunkCoord coord)
        {
            ChunkData chunk = GetOrCreateChunkData(coord);
            GenerateChunk(chunk);
            return chunk;
        }
        public ChunkData GetOrCreateChunkData(ChunkCoord coord)
        {
            if (chunks.TryGetValue(coord, out ChunkData chunk)) return chunk;
            chunk = new ChunkData(coord);
            chunks.Add(coord, chunk);
            return chunk;
        }
        public bool GenerateChunk(ChunkData chunk)
        {
            if (chunk == null) throw new System.ArgumentNullException(nameof(chunk));
            if (chunk.IsGenerated) return false;
            if (!chunks.TryGetValue(chunk.Coord, out ChunkData stored) || stored != chunk)
                throw new System.InvalidOperationException("Chunk must belong to this world before generation.");
            generator.Generate(chunk);
            chunk.MarkGenerated();
            saveService?.ApplyPersistedChanges(chunk);
            return true;
        }
        public void AttachSaveService(WorldSaveService service)
        {
            saveService = service ?? throw new ArgumentNullException(nameof(service));
            service.Attach(this);
        }
        public bool ReleaseUnmodifiedChunk(ChunkCoord coord)
        {
            if (!chunks.TryGetValue(coord, out ChunkData chunk) || chunk.HasPlayerChanges) return false;
            return chunks.Remove(coord);
        }
        public bool SaveAndReleaseChunk(ChunkCoord coord)
        {
            if (!chunks.TryGetValue(coord, out ChunkData chunk)) return false;
            if (chunk.HasPlayerChanges)
            {
                if (saveService == null) return false;
                saveService.CaptureChunkAndSave(chunk);
            }
            return chunks.Remove(coord);
        }
        internal IEnumerable<ChunkData> LoadedChunks => chunks.Values;
        public bool TryGetChunk(ChunkCoord coord, out ChunkData chunk) => chunks.TryGetValue(coord, out chunk);
        public TileData GetTile(int globalX, int globalY)
        {
            ChunkCoord coord = WorldCoordinates.ToChunkCoord(globalX, globalY);
            if (!chunks.TryGetValue(coord, out ChunkData chunk)) return TileData.Empty;
            WorldCoordinates.ToLocal(globalX, globalY, out int localX, out int localY);
            return chunk.GetTile(localX, localY);
        }
        /// <summary>Mutation seam used exclusively by WorldEditService.</summary>
        internal bool ApplyEdit(int globalX, int globalY, TileData tile)
        {
            if (globalY == Generation.MinimumWorldY) return false;
            ChunkCoord coord = WorldCoordinates.ToChunkCoord(globalX, globalY);
            WorldCoordinates.ToLocal(globalX, globalY, out int localX, out int localY);
            if (!GetOrCreateChunk(coord).SetTile(localX, localY, tile)) return false;
            TileEdited?.Invoke(globalX, globalY);
            return true;
        }
        internal void MarkExistingChunkDirty(ChunkCoord coord)
        {
            if (chunks.TryGetValue(coord, out ChunkData chunk)) chunk.MarkDirty();
        }
        public int GetSurfaceHeight(int globalX) => generator.GetSurfaceHeight(globalX);
        public BiomeKind GetBiome(int globalX) => generator.GetBiome(globalX).Kind;
        public GenerationDebugSample GetGenerationDebugSample(int globalX, int globalY) => generator.GetDebugSample(globalX, globalY);
    }
}
