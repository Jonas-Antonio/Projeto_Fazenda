using System;

namespace FarmGame.Terrain
{
    /// <summary>
    /// Deterministic, order-independent terrain pipeline. Every pass samples only the seed and
    /// global coordinates, so neighboring chunks meet regardless of generation order.
    /// </summary>
    public sealed class BasicTerrainGenerator
    {
        private const int ClimateSalt = unchecked((int)0x48B2A1D5u);
        private const int ClimateWarpSalt = unchecked((int)0x91E10DA5u);
        private const int DetailSalt = unchecked((int)0xA511E9B3u);
        private const int CaveSalt = unchecked((int)0xC4A9B51Du);
        private const int TunnelSalt = unchecked((int)0x71F32A19u);
        private const int DecorationSalt = unchecked((int)0xD3C04A7Bu);

        private readonly TerrainGenerationSettings settings;

        public BasicTerrainGenerator(TerrainGenerationSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            settings.Validate();
        }

        public BiomeDefinition GetBiome(int globalX) => GetBiomeBlend(globalX, out _, out _);

        public int GetSurfaceHeight(int globalX)
        {
            BiomeDefinition primary = GetBiomeBlend(globalX, out BiomeDefinition secondary, out double blend);
            double broad = StableNoise.Sample1D(settings.Seed, globalX * settings.BroadFrequency);
            double detail = StableNoise.Sample1D(settings.Seed ^ DetailSalt, globalX * settings.DetailFrequency);
            double normalized = (broad + detail * settings.DetailWeight) / (1d + settings.DetailWeight);
            double relief = Lerp(primary.ReliefMultiplier, secondary.ReliefMultiplier, blend);
            double offset = Lerp(primary.HeightOffset, secondary.HeightOffset, blend);
            return settings.BaseHeight + (int)Math.Round(offset + normalized * settings.HeightAmplitude * relief, MidpointRounding.AwayFromZero);
        }

        public GenerationDebugSample GetDebugSample(int globalX, int globalY)
        {
            BiomeDefinition biome = GetBiome(globalX);
            int surface = GetSurfaceHeight(globalX);
            int depth = surface - globalY;
            bool cave = depth > biome.SubsurfaceDepth && IsCave(globalX, globalY, depth, biome);
            ushort ore = depth > biome.SubsurfaceDepth ? SelectOre(globalX, globalY, depth, biome) : WorldConstants.AirTileId;
            return new GenerationDebugSample(biome.Kind, surface, depth, cave, ore);
        }

        public void Generate(ChunkData chunk)
        {
            if (chunk == null) throw new ArgumentNullException(nameof(chunk));
            for (int localX = 0; localX < WorldConstants.ChunkSize; localX++)
            {
                WorldCoordinates.ToGlobal(chunk.Coord, localX, 0, out int globalX, out _);
                BiomeDefinition biome = GetBiome(globalX);
                int surface = GetSurfaceHeight(globalX);
                int decorationHeight = GetDecorationHeight(globalX, biome);
                for (int localY = 0; localY < WorldConstants.ChunkSize; localY++)
                {
                    WorldCoordinates.ToGlobal(chunk.Coord, localX, localY, out _, out int globalY);
                    chunk.SetTile(localX, localY, CreateTile(globalX, globalY, surface, decorationHeight, biome));
                }
            }
        }

        private TileData CreateTile(int globalX, int globalY, int surface, int decorationHeight, BiomeDefinition biome)
        {
            if (globalY < settings.MinimumWorldY) return TileData.Empty;
            if (globalY == settings.MinimumWorldY)
                return new TileData(WorldConstants.StoneTileId, WorldConstants.StoneTileId, WorldConstants.BedrockFlag);

            if (globalY > surface)
            {
                int aboveSurface = globalY - surface;
                return decorationHeight > 0 && aboveSurface <= decorationHeight
                    ? new TileData(biome.DecorationTileId)
                    : TileData.Empty;
            }

            int depth = surface - globalY;
            if (depth == 0) return new TileData(biome.SurfaceTileId, biome.SubsurfaceTileId);
            if (depth <= biome.SubsurfaceDepth)
                return new TileData(biome.SubsurfaceTileId, biome.SubsurfaceTileId);

            ushort foreground = SelectOre(globalX, globalY, depth, biome);
            if (foreground == WorldConstants.AirTileId) foreground = biome.DeepTileId;
            // Cave carving never removes the background wall or the protected bedrock row.
            if (IsCave(globalX, globalY, depth, biome)) foreground = WorldConstants.AirTileId;
            return new TileData(foreground, biome.DeepTileId);
        }

        private BiomeDefinition GetBiomeBlend(int globalX, out BiomeDefinition secondary, out double blend)
        {
            double warp = StableNoise.Sample1D(settings.Seed ^ ClimateWarpSalt, globalX * settings.ClimateWarpFrequency) * settings.ClimateWarpStrength;
            double climate = StableNoise.Sample1D(settings.Seed ^ ClimateSalt, globalX * settings.ClimateFrequency) + warp;
            BiomeDefinition[] biomes = settings.Biomes;

            int nearest = 0;
            double nearestDistance = Math.Abs(climate - biomes[0].ClimateCenter);
            for (int i = 1; i < biomes.Length; i++)
            {
                double distance = Math.Abs(climate - biomes[i].ClimateCenter);
                if (distance < nearestDistance) { nearest = i; nearestDistance = distance; }
            }

            BiomeDefinition primary = biomes[nearest];
            int neighbor = climate < primary.ClimateCenter ? nearest - 1 : nearest + 1;
            if (neighbor < 0 || neighbor >= biomes.Length)
            {
                secondary = primary;
                blend = 0d;
                return primary;
            }

            secondary = biomes[neighbor];
            double span = Math.Abs(secondary.ClimateCenter - primary.ClimateCenter);
            double raw = span <= 0d ? 0d : Math.Abs(climate - primary.ClimateCenter) / span;
            // Blend only near the material frontier while the dominant biome remains unambiguous.
            double start = Math.Max(0d, 0.5d - settings.BiomeBlendWidth);
            blend = 0.5d * SmoothStep(start, 0.5d, Math.Min(raw, 0.5d));
            return primary;
        }

        private bool IsCave(int globalX, int globalY, int depth, BiomeDefinition biome)
        {
            if (depth < settings.CaveMinimumDepth || globalY <= settings.MinimumWorldY) return false;
            double cave = StableNoise.Sample2D(settings.Seed ^ CaveSalt,
                globalX * settings.CaveFrequency, globalY * settings.CaveVerticalFrequency);
            double depthFade = Math.Min(1d, (depth - settings.CaveMinimumDepth) / 12d);
            bool chamber = cave > biome.CaveThreshold + (1d - depthFade) * 0.18d;
            double tunnel = StableNoise.Sample2D(settings.Seed ^ TunnelSalt,
                globalX * settings.TunnelFrequency, globalY * settings.TunnelFrequency * 1.7d);
            bool connector = Math.Abs(tunnel) < settings.TunnelWidth * depthFade;
            return chamber || connector;
        }

        private ushort SelectOre(int globalX, int globalY, int depth, BiomeDefinition biome)
        {
            ushort selected = WorldConstants.AirTileId;
            for (int i = 0; i < biome.Ores.Length; i++)
            {
                OreDefinition ore = biome.Ores[i];
                if (depth < ore.MinimumDepth || depth > ore.MaximumDepth) continue;
                double vein = StableNoise.Sample2D(settings.Seed ^ ore.SeedSalt,
                    globalX * ore.Frequency, globalY * ore.Frequency * 0.82d);
                if (vein > ore.Threshold) selected = ore.TileId;
            }
            return selected;
        }

        private int GetDecorationHeight(int globalX, BiomeDefinition biome)
        {
            if (biome.DecorationTileId == WorldConstants.AirTileId || biome.DecorationChance <= 0f) return 0;
            uint hash = StableNoise.Hash(settings.Seed ^ DecorationSalt, globalX);
            double roll = hash / (double)uint.MaxValue;
            if (roll >= biome.DecorationChance) return 0;
            int range = Math.Max(1, biome.DecorationMaxHeight - biome.DecorationMinHeight + 1);
            return biome.DecorationMinHeight + (int)(StableNoise.Hash(settings.Seed ^ DecorationSalt, globalX, 1) % (uint)range);
        }

        private static double SmoothStep(double start, double end, double value)
        {
            if (end <= start) return value >= end ? 1d : 0d;
            double t = Math.Max(0d, Math.Min(1d, (value - start) / (end - start)));
            return t * t * (3d - 2d * t);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
