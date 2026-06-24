using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using FarmGame.Terrain.Rendering;

namespace FarmGame.Terrain.Editor
{
    public static class TerrainCoreSelfTest
    {
        [MenuItem("Tools/Farm Game/Terrain/Run Core Self-Test")]
        public static void Run()
        {
            VerifyCoordinateBoundaries();
            VerifyWorldReadsAndWrites();
            VerifyChunkBoundsAndIdentity();
            VerifyProceduralGeneration();
            VerifyBiomesCavesAndOres();
            VerifyAutotiling();
            VerifyWorldSaving();
            Debug.Log("Terrain core self-test passed: coordinates, generation, autotiling and versioned atomic saves are valid.");
        }

        private static void VerifyCoordinateBoundaries()
        {
            int[] values = { 0, 63, 64, 65, -1, -64, -65 };
            int[] expectedChunks = { 0, 0, 1, 1, -1, -1, -2 };
            int[] expectedLocals = { 0, 63, 0, 1, 63, 0, 63 };

            for (int i = 0; i < values.Length; i++)
            {
                int value = values[i];
                ChunkCoord chunk = WorldCoordinates.ToChunkCoord(value, value);
                WorldCoordinates.ToLocal(value, value, out int localX, out int localY);
                WorldCoordinates.ToGlobal(chunk, localX, localY, out int rebuiltX, out int rebuiltY);
                Require(chunk.X == expectedChunks[i], $"Unexpected chunk for {value}.");
                Require(localX == expectedLocals[i], $"Unexpected local coordinate for {value}.");
                Require(rebuiltX == value && rebuiltY == value, $"Coordinate round-trip failed for {value}.");
            }
        }

        private static void VerifyWorldReadsAndWrites()
        {
            WorldData world = new(12345);
            int[] positions = { 0, 63, 64, -1, -64, -65 };
            ushort[] ids = { 1, 2, 3, 1, 2, 3 };

            for (int i = 0; i < positions.Length; i++)
            {
                TileData tile = new(ids[i], flags: 99);
                Require(SetTileForCoreTest(world, positions[i], positions[i], tile), "First write must change the tile.");
                Require(world.GetTile(positions[i], positions[i]) == tile, "World read did not return the written tile.");
                Require(!SetTileForCoreTest(world, positions[i], positions[i], tile), "Identical write must not change the tile.");
            }
        }

        private static void VerifyChunkBoundsAndIdentity()
        {
            ChunkData chunk = new(new ChunkCoord(0, 0));
            chunk.SetTile(0, 0, new TileData(1));
            chunk.SetTile(WorldConstants.ChunkSize - 1, WorldConstants.ChunkSize - 1, new TileData(2));
            Require(chunk.TileCount == WorldConstants.ChunkSize * WorldConstants.ChunkSize, "Unexpected tile count.");

            Dictionary<ChunkCoord, string> dictionary = new() { [new ChunkCoord(-2, 7)] = "ok" };
            Require(dictionary.TryGetValue(new ChunkCoord(-2, 7), out string value) && value == "ok", "ChunkCoord equality or hash failed.");
        }

        private static void VerifyProceduralGeneration()
        {
            ChunkCoord a = new(-1, 0);
            ChunkCoord b = new(0, 0);
            WorldData first = new(12345);
            ulong firstA = Hash(first.GetOrCreateChunk(a));
            ulong firstB = Hash(first.GetOrCreateChunk(b));

            WorldData reversed = new(12345);
            ulong reversedB = Hash(reversed.GetOrCreateChunk(b));
            ulong reversedA = Hash(reversed.GetOrCreateChunk(a));
            Require(firstA == reversedA && firstB == reversedB, "Chunk generation depends on request order.");

            WorldData repeated = new(12345);
            Require(firstA == Hash(repeated.GetOrCreateChunk(a)), "The same seed did not reproduce the chunk.");
            WorldData different = new(54321);
            Require(firstA != Hash(different.GetOrCreateChunk(a)), "Different seeds generated the same tested chunk.");

            for (int x = -65; x <= 65; x++)
            {
                int surface = first.GetSurfaceHeight(x);
                ChunkData chunk = first.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(x, surface));
                WorldCoordinates.ToLocal(x, surface, out int localX, out int localY);
                BiomeDefinition biome = FindBiome(first.Generation, first.GetBiome(x));
                Require(chunk.GetTile(localX, localY).ForegroundId == biome.SurfaceTileId, $"Wrong biome surface at x={x}.");
            }

            int floor = first.Generation.MinimumWorldY;
            ChunkData floorChunk = first.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(0, floor));
            WorldCoordinates.ToLocal(0, floor, out int floorX, out int floorY);
            TileData bedrock = floorChunk.GetTile(floorX, floorY);
            Require((bedrock.Flags & WorldConstants.BedrockFlag) != 0, "The finite lower boundary has no bedrock.");

            TerrainGenerationSettings extreme = new()
            {
                Seed = int.MinValue,
                BaseHeight = 1000,
                HeightAmplitude = 1000,
                BroadFrequency = 1f,
                DetailFrequency = 1f,
                DetailWeight = 1f,
                DirtDepth = 1024,
                MinimumWorldY = -2048
            };
            WorldData extremeWorld = new(extreme);
            Hash(extremeWorld.GetOrCreateChunk(new ChunkCoord(-1000000, 0)));
        }

        private static void VerifyBiomesCavesAndOres()
        {
            WorldData world = new(20260621);
            HashSet<BiomeKind> foundBiomes = new();
            bool foundCave = false;
            bool foundCoal = false;
            bool foundCopper = false;
            bool foundIron = false;
            int previousSurface = world.GetSurfaceHeight(-3000);

            for (int x = -3000; x <= 3000; x++)
            {
                BiomeKind kind = world.GetBiome(x);
                foundBiomes.Add(kind);
                int surface = world.GetSurfaceHeight(x);
                Require(Math.Abs(surface - previousSurface) <= 4, $"Abrupt biome relief transition at x={x}.");
                previousSurface = surface;
                BiomeDefinition biome = FindBiome(world.Generation, kind);

                GenerationDebugSample above = world.GetGenerationDebugSample(x, surface + 1);
                Require(!above.IsCave && above.OreTileId == WorldConstants.AirTileId, "Underground passes leaked above the surface.");

                for (int depth = 1; depth <= 255; depth++)
                {
                    int y = surface - depth;
                    GenerationDebugSample sample = world.GetGenerationDebugSample(x, y);
                    if (sample.IsCave)
                    {
                        foundCave = true;
                        TileData cave = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(x, y))
                            .GetTile(WorldCoordinates.PositiveModulo(x, WorldConstants.ChunkSize), WorldCoordinates.PositiveModulo(y, WorldConstants.ChunkSize));
                        Require(cave.ForegroundId == WorldConstants.AirTileId && cave.BackgroundId != WorldConstants.AirTileId,
                            "A cave did not preserve its underground background wall.");
                    }
                    if (sample.OreTileId == WorldConstants.AirTileId) continue;
                    OreDefinition ore = FindOre(biome, sample.OreTileId);
                    Require(depth >= ore.MinimumDepth && depth <= ore.MaximumDepth, "Ore generated outside its configured depth range.");
                    foundCoal |= sample.OreTileId == WorldConstants.CoalOreTileId;
                    foundCopper |= sample.OreTileId == WorldConstants.CopperOreTileId;
                    foundIron |= sample.OreTileId == WorldConstants.IronOreTileId;
                }
            }

            Require(foundBiomes.Count == 3, "The known seed did not expose snow, forest and desert.");
            Require(foundCave, "The known seed produced no caves in the inspected area.");
            Require(foundCoal && foundCopper && foundIron, "The known seed did not expose every configured ore.");

            int floor = world.Generation.MinimumWorldY;
            TileData bedrock = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(64, floor))
                .GetTile(0, WorldCoordinates.PositiveModulo(floor, WorldConstants.ChunkSize));
            Require((bedrock.Flags & WorldConstants.BedrockFlag) != 0 && bedrock.ForegroundId != WorldConstants.AirTileId,
                "Cave generation removed protected bedrock.");

            ChunkCoord[] order = { new(-2, -2), new(-1, -2), new(0, -2), new(-2, -1), new(-1, -1), new(0, -1) };
            WorldData forward = new(98765);
            WorldData reverse = new(98765);
            ulong[] hashes = new ulong[order.Length];
            for (int i = 0; i < order.Length; i++) hashes[i] = Hash(forward.GetOrCreateChunk(order[i]));
            for (int i = order.Length - 1; i >= 0; i--)
                Require(hashes[i] == Hash(reverse.GetOrCreateChunk(order[i])), "Two-dimensional chunk order changed generation output.");
        }

        private static BiomeDefinition FindBiome(TerrainGenerationSettings settings, BiomeKind kind)
        {
            foreach (BiomeDefinition biome in settings.Biomes) if (biome.Kind == kind) return biome;
            throw new InvalidOperationException($"Missing biome {kind}.");
        }

        private static void VerifyAutotiling()
        {
            WorldData world = new(24680);
            int x = 10;
            int y = world.GetSurfaceHeight(x) + 20;
            ChunkData chunk = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(x, y));
            SetTileForCoreTest(world, x, y, new TileData(WorldConstants.StoneTileId));
            Require(TerrainAutotile.GetMask(world, x, y, WorldConstants.StoneTileId, TerrainVisualLayer.Foreground) == 0,
                "An isolated autotile acquired neighbours.");
            SetTileForCoreTest(world, x + 1, y, new TileData(WorldConstants.StoneTileId));
            SetTileForCoreTest(world, x, y + 1, new TileData(WorldConstants.StoneTileId));
            SetTileForCoreTest(world, x + 1, y + 1, new TileData(WorldConstants.StoneTileId));
            byte expected = TerrainAutotile.North | TerrainAutotile.East | TerrainAutotile.NorthEast;
            Require(TerrainAutotile.GetMask(world, x, y, WorldConstants.StoneTileId, TerrainVisualLayer.Foreground) == expected,
                "Eight-neighbour corner mask is incorrect.");

            byte first = TerrainAutotile.GetVariation(world.Seed, -64, y, WorldConstants.DirtTileId, TerrainVisualLayer.Foreground);
            byte repeated = TerrainAutotile.GetVariation(world.Seed, -64, y, WorldConstants.DirtTileId, TerrainVisualLayer.Foreground);
            Require(first == repeated && first < TerrainAutotile.VariationCount, "Cosmetic variation is not deterministic.");

            int borderX = WorldConstants.ChunkSize - 1;
            SetTileForCoreTest(world, borderX, y, new TileData(WorldConstants.DirtTileId));
            SetTileForCoreTest(world, borderX + 1, y, new TileData(WorldConstants.DirtTileId));
            Require((TerrainAutotile.GetMask(world, borderX, y, WorldConstants.DirtTileId, TerrainVisualLayer.Foreground) & TerrainAutotile.East) != 0,
                "Autotiling did not cross a chunk boundary.");
            Require(chunk != null, "Autotile test chunk was not created.");
        }

        private static void VerifyWorldSaving()
        {
            string directory = Path.Combine(Path.GetTempPath(), "FarmGameSaveTest-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "world.save");
            try
            {
                WorldData original = new(13579);
                using (WorldSaveService save = new(path))
                {
                    original.AttachSaveService(save);
                    ChangeTestTile(original, 70, 12, new TileData(WorldConstants.StoneTileId, WorldConstants.DirtTileId, 7));
                    ChangeTestTile(original, -70, -12, new TileData(WorldConstants.DirtTileId, WorldConstants.StoneTileId, 9));
                    original.GetOrCreateChunk(new ChunkCoord(8, 8)); // generated, never edited
                    save.SaveAllModifiedAsync().GetAwaiter().GetResult();
                    Require(save.PersistedChunkCount == 2, "An unedited chunk was persisted.");
                }

                File.WriteAllBytes(path + ".tmp", new byte[] { 1, 2, 3 }); // interrupted future write
                using (WorldSaveService loaded = new(path))
                {
                    Require(loaded.PersistedChunkCount == 2, "Modified chunks were not loaded.");
                    WorldData restored = new(13579);
                    restored.AttachSaveService(loaded);
                    CompareChunks(original.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(70, 12)), restored.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(70, 12)));
                    CompareChunks(original.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(-70, -12)), restored.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(-70, -12)));
                }

                // A second durable write creates the recoverable previous-generation backup.
                using (WorldSaveService second = new(path))
                {
                    WorldData world = new(13579);
                    world.AttachSaveService(second);
                    second.SaveAllModifiedAsync().GetAwaiter().GetResult();
                }
                byte[] valid = File.ReadAllBytes(path);
                File.WriteAllBytes(path, new byte[] { 1, 2, 3 });
                using (WorldSaveService recovered = new(path))
                    Require(recovered.LastDiagnostic.Contains("recovered backup"), "A corrupt primary did not recover its backup.");

                string truncatedPath = Path.Combine(directory, "truncated.save");
                File.WriteAllBytes(truncatedPath, new byte[] { 1, 2, 3 });
                RequireThrows<SaveLoadException>(() => new WorldSaveService(truncatedPath), "A truncated save was accepted.");

                string futurePath = Path.Combine(directory, "future.save");
                byte[] future = (byte[])valid.Clone();
                byte[] version = System.BitConverter.GetBytes(999);
                Buffer.BlockCopy(version, 0, future, 8, version.Length);
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] checksum = sha.ComputeHash(future, 0, future.Length - 32);
                    Buffer.BlockCopy(checksum, 0, future, future.Length - 32, 32);
                }
                File.WriteAllBytes(futurePath, future);
                RequireThrows<UnsupportedSaveVersionException>(() => new WorldSaveService(futurePath), "An unknown save version was accepted.");
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static void ChangeTestTile(WorldData world, int x, int y, TileData tile)
        {
            ChunkData chunk = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(x, y));
            WorldCoordinates.ToLocal(x, y, out int localX, out int localY);
            Require(chunk.SetTile(localX, localY, tile), "Test edit did not change its tile.");
        }

        private static void CompareChunks(ChunkData expected, ChunkData actual)
        {
            for (int y = 0; y < WorldConstants.ChunkSize; y++)
            for (int x = 0; x < WorldConstants.ChunkSize; x++)
                Require(expected.GetTile(x, y) == actual.GetTile(x, y), $"Loaded chunk differs at local ({x}, {y}).");
        }

        private static void RequireThrows<T>(System.Action action, string message) where T : System.Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException(message);
        }

        private static OreDefinition FindOre(BiomeDefinition biome, ushort tileId)
        {
            foreach (OreDefinition ore in biome.Ores) if (ore.TileId == tileId) return ore;
            throw new InvalidOperationException($"Biome {biome.Kind} has no ore tile {tileId}.");
        }

        private static ulong Hash(ChunkData chunk)
        {
            const ulong offset = 14695981039346656037ul;
            const ulong prime = 1099511628211ul;
            ulong hash = offset;
            for (int y = 0; y < WorldConstants.ChunkSize; y++)
            for (int x = 0; x < WorldConstants.ChunkSize; x++)
            {
                TileData tile = chunk.GetTile(x, y);
                hash = (hash ^ tile.ForegroundId) * prime;
                hash = (hash ^ tile.BackgroundId) * prime;
                hash = (hash ^ tile.Flags) * prime;
            }
            return hash;
        }

        private static bool SetTileForCoreTest(WorldData world, int globalX, int globalY, TileData tile)
        {
            ChunkData chunk = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(globalX, globalY));
            WorldCoordinates.ToLocal(globalX, globalY, out int localX, out int localY);
            return chunk.SetTile(localX, localY, tile);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
