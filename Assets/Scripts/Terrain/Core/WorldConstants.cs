namespace FarmGame.Terrain
{
    public static class WorldConstants
    {
        public const int ChunkSize = 64;
        public const ushort AirTileId = 0;
        public const ushort DirtTileId = 1;
        public const ushort GrassTileId = 2;
        public const ushort StoneTileId = 3;
        public const byte BedrockFlag = 1 << 0;
    }
}
