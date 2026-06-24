using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    public enum TerrainVisualLayer : byte { Foreground, Background }

    /// <summary>Pure, allocation-free 8-neighbour autotile rules.</summary>
    public static class TerrainAutotile
    {
        public const byte North = 1 << 0;
        public const byte East = 1 << 1;
        public const byte South = 1 << 2;
        public const byte West = 1 << 3;
        public const byte NorthEast = 1 << 4;
        public const byte SouthEast = 1 << 5;
        public const byte SouthWest = 1 << 6;
        public const byte NorthWest = 1 << 7;
        public const int VariationCount = 4;

        public static byte GetMask(WorldData world, int globalX, int globalY, ushort material, TerrainVisualLayer layer)
        {
            if (world == null || material == WorldConstants.AirTileId) return 0;
            byte mask = 0;
            if (Matches(world, globalX, globalY + 1, material, layer)) mask |= North;
            if (Matches(world, globalX + 1, globalY, material, layer)) mask |= East;
            if (Matches(world, globalX, globalY - 1, material, layer)) mask |= South;
            if (Matches(world, globalX - 1, globalY, material, layer)) mask |= West;

            // A diagonal is meaningful only when both adjoining cardinal cells connect.
            if ((mask & (North | East)) == (North | East) && Matches(world, globalX + 1, globalY + 1, material, layer)) mask |= NorthEast;
            if ((mask & (South | East)) == (South | East) && Matches(world, globalX + 1, globalY - 1, material, layer)) mask |= SouthEast;
            if ((mask & (South | West)) == (South | West) && Matches(world, globalX - 1, globalY - 1, material, layer)) mask |= SouthWest;
            if ((mask & (North | West)) == (North | West) && Matches(world, globalX - 1, globalY + 1, material, layer)) mask |= NorthWest;
            return mask;
        }

        public static byte GetVariation(int seed, int globalX, int globalY, ushort material, TerrainVisualLayer layer)
        {
            int saltedSeed = unchecked(seed ^ material * 486187739 ^ (int)layer * 16777619);
            return (byte)(StableNoise.Hash(saltedSeed, globalX, globalY) % VariationCount);
        }

        private static bool Matches(WorldData world, int x, int y, ushort material, TerrainVisualLayer layer)
        {
            TileData tile = world.GetTile(x, y);
            return (layer == TerrainVisualLayer.Foreground ? tile.ForegroundId : tile.BackgroundId) == material;
        }
    }
}
