namespace FarmGame.Terrain
{
    public static class WorldConstants
    {
        public const int ChunkSize = 64;
        public const ushort AirTileId = 0;
        public const ushort DirtTileId = 1;
        public const ushort GrassTileId = 2;
        public const ushort StoneTileId = 3;
        public const ushort SandTileId = 4;
        public const ushort SnowTileId = 5;
        public const ushort CoalOreTileId = 6;
        public const ushort CopperOreTileId = 7;
        public const ushort IronOreTileId = 8;
        public const ushort WoodTileId = 9;
        public const ushort CactusTileId = 10;
        public const byte BedrockFlag = 1 << 0;
    }
}
