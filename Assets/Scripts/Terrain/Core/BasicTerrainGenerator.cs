using System;

namespace FarmGame.Terrain
{
    public sealed class BasicTerrainGenerator
    {
        private readonly TerrainGenerationSettings settings;

        public BasicTerrainGenerator(TerrainGenerationSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            settings.Validate();
        }

        public int GetSurfaceHeight(int globalX)
        {
            double broad = StableNoise.Sample1D(settings.Seed, globalX * settings.BroadFrequency);
            double detail = StableNoise.Sample1D(settings.Seed ^ unchecked((int)0xA511E9B3u), globalX * settings.DetailFrequency);
            double normalized = (broad + detail * settings.DetailWeight) / (1d + settings.DetailWeight);
            return settings.BaseHeight + (int)Math.Round(normalized * settings.HeightAmplitude, MidpointRounding.AwayFromZero);
        }

        public void Generate(ChunkData chunk)
        {
            if (chunk == null) throw new ArgumentNullException(nameof(chunk));
            for (int localX = 0; localX < WorldConstants.ChunkSize; localX++)
            {
                WorldCoordinates.ToGlobal(chunk.Coord, localX, 0, out int globalX, out _);
                int surface = GetSurfaceHeight(globalX);
                for (int localY = 0; localY < WorldConstants.ChunkSize; localY++)
                {
                    WorldCoordinates.ToGlobal(chunk.Coord, localX, localY, out _, out int globalY);
                    chunk.SetTile(localX, localY, CreateTile(globalY, surface));
                }
            }
        }

        /// <summary>
        /// MinimumWorldY is an immutable, solid bedrock row. Coordinates below it are
        /// outside the playable vertical world and resolve to air if such a chunk is requested.
        /// </summary>
        private TileData CreateTile(int globalY, int surface)
        {
            if (globalY < settings.MinimumWorldY) return TileData.Empty;
            if (globalY == settings.MinimumWorldY)
                return new TileData(WorldConstants.StoneTileId, WorldConstants.StoneTileId, WorldConstants.BedrockFlag);
            if (globalY > surface) return TileData.Empty;
            if (globalY == surface)
                return new TileData(WorldConstants.GrassTileId, WorldConstants.DirtTileId);
            if (globalY >= surface - settings.DirtDepth)
                return new TileData(WorldConstants.DirtTileId, WorldConstants.DirtTileId);
            return new TileData(WorldConstants.StoneTileId, WorldConstants.StoneTileId);
        }
    }
}
