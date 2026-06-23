using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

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
            Debug.Log("Terrain core self-test passed: coordinates, data access and deterministic procedural generation are valid.");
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
                Require(chunk.GetTile(localX, localY).ForegroundId == WorldConstants.GrassTileId, $"Surface discontinuity at x={x}.");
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
