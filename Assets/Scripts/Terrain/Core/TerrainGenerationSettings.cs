using System;

namespace FarmGame.Terrain
{
    [Serializable]
    public sealed class TerrainGenerationSettings
    {
        public int Seed = 20260621;
        public int BaseHeight = 8;
        public int HeightAmplitude = 10;
        public float BroadFrequency = 0.018f;
        public float DetailFrequency = 0.065f;
        public float DetailWeight = 0.35f;
        public int DirtDepth = 5;
        public int MinimumWorldY = -256;
        public float ClimateFrequency = 0.0025f;
        public float ClimateWarpFrequency = 0.009f;
        public float ClimateWarpStrength = 0.22f;
        public float BiomeBlendWidth = 0.16f;
        public int CaveMinimumDepth = 8;
        public float CaveFrequency = 0.055f;
        public float CaveVerticalFrequency = 0.045f;
        public float TunnelFrequency = 0.018f;
        public float TunnelWidth = 0.055f;
        public BiomeDefinition[] Biomes = CreateDefaultBiomes();

        public static TerrainGenerationSettings CreateDefault(int seed) => new() { Seed = seed };

        public TerrainGenerationSettings Clone()
        {
            TerrainGenerationSettings copy = new()
            {
            Seed = Seed,
            BaseHeight = BaseHeight,
            HeightAmplitude = HeightAmplitude,
            BroadFrequency = BroadFrequency,
            DetailFrequency = DetailFrequency,
            DetailWeight = DetailWeight,
            DirtDepth = DirtDepth,
            MinimumWorldY = MinimumWorldY,
            ClimateFrequency = ClimateFrequency,
            ClimateWarpFrequency = ClimateWarpFrequency,
            ClimateWarpStrength = ClimateWarpStrength,
            BiomeBlendWidth = BiomeBlendWidth,
            CaveMinimumDepth = CaveMinimumDepth,
            CaveFrequency = CaveFrequency,
            CaveVerticalFrequency = CaveVerticalFrequency,
            TunnelFrequency = TunnelFrequency,
            TunnelWidth = TunnelWidth
            };
            copy.Biomes = new BiomeDefinition[Biomes?.Length ?? 0];
            for (int i = 0; i < copy.Biomes.Length; i++) copy.Biomes[i] = Biomes[i]?.Clone();
            return copy;
        }

        public void Validate()
        {
            if (HeightAmplitude < 0) throw new ArgumentOutOfRangeException(nameof(HeightAmplitude));
            if (BroadFrequency <= 0d || BroadFrequency > 1d) throw new ArgumentOutOfRangeException(nameof(BroadFrequency));
            if (DetailFrequency <= 0d || DetailFrequency > 1d) throw new ArgumentOutOfRangeException(nameof(DetailFrequency));
            if (DetailWeight < 0d || DetailWeight > 1d) throw new ArgumentOutOfRangeException(nameof(DetailWeight));
            if (DirtDepth < 0) throw new ArgumentOutOfRangeException(nameof(DirtDepth));
            if (ClimateFrequency <= 0f || ClimateWarpFrequency <= 0f) throw new ArgumentOutOfRangeException(nameof(ClimateFrequency));
            if (BiomeBlendWidth < 0f || BiomeBlendWidth > 0.5f) throw new ArgumentOutOfRangeException(nameof(BiomeBlendWidth));
            if (CaveMinimumDepth < 1 || CaveFrequency <= 0f || CaveVerticalFrequency <= 0f || TunnelFrequency <= 0f)
                throw new ArgumentOutOfRangeException(nameof(CaveMinimumDepth));
            if (Biomes == null || Biomes.Length != 3) throw new ArgumentException("Exactly snow, forest and desert biomes are required.", nameof(Biomes));
            for (int i = 0; i < Biomes.Length; i++)
            {
                BiomeDefinition biome = Biomes[i] ?? throw new ArgumentException("Biome definitions cannot be null.", nameof(Biomes));
                if (biome.SubsurfaceDepth < 0 || biome.ReliefMultiplier < 0f) throw new ArgumentOutOfRangeException(nameof(Biomes));
                if (biome.Ores == null) throw new ArgumentException("Ore lists cannot be null.", nameof(Biomes));
                foreach (OreDefinition ore in biome.Ores)
                    if (ore == null || ore.TileId == WorldConstants.AirTileId || ore.MinimumDepth < 0 || ore.MaximumDepth < ore.MinimumDepth || ore.Frequency <= 0f)
                        throw new ArgumentException("Invalid ore definition.", nameof(Biomes));
            }
            if (MinimumWorldY > BaseHeight - HeightAmplitude - DirtDepth - 1)
                throw new ArgumentOutOfRangeException(nameof(MinimumWorldY), "The world floor must remain below the terrain layers.");
        }

        private static BiomeDefinition[] CreateDefaultBiomes()
        {
            OreDefinition[] CommonOres() => new[]
            {
                new OreDefinition { TileId = WorldConstants.CoalOreTileId, MinimumDepth = 8, MaximumDepth = 110, Frequency = 0.085f, Threshold = 0.48f, SeedSalt = 101 },
                new OreDefinition { TileId = WorldConstants.CopperOreTileId, MinimumDepth = 22, MaximumDepth = 180, Frequency = 0.095f, Threshold = 0.54f, SeedSalt = 211 },
                new OreDefinition { TileId = WorldConstants.IronOreTileId, MinimumDepth = 55, MaximumDepth = 255, Frequency = 0.075f, Threshold = 0.59f, SeedSalt = 307 }
            };
            return new[]
            {
                new BiomeDefinition { Kind = BiomeKind.Snow, DisplayName = "Neve", ClimateCenter = -0.68f, SurfaceTileId = WorldConstants.SnowTileId, SubsurfaceTileId = WorldConstants.DirtTileId, HeightOffset = 5, ReliefMultiplier = 1.35f, SubsurfaceDepth = 6, CaveThreshold = 0.34f, DecorationTileId = WorldConstants.WoodTileId, DecorationChance = 0.045f, DecorationMinHeight = 3, DecorationMaxHeight = 5, Ores = CommonOres() },
                new BiomeDefinition { Kind = BiomeKind.Forest, DisplayName = "Floresta", ClimateCenter = 0f, SurfaceTileId = WorldConstants.GrassTileId, SubsurfaceTileId = WorldConstants.DirtTileId, HeightOffset = 0, ReliefMultiplier = 1f, SubsurfaceDepth = 5, CaveThreshold = 0.31f, DecorationTileId = WorldConstants.WoodTileId, DecorationChance = 0.07f, DecorationMinHeight = 3, DecorationMaxHeight = 5, Ores = CommonOres() },
                new BiomeDefinition { Kind = BiomeKind.Desert, DisplayName = "Deserto", ClimateCenter = 0.68f, SurfaceTileId = WorldConstants.SandTileId, SubsurfaceTileId = WorldConstants.SandTileId, HeightOffset = -3, ReliefMultiplier = 0.62f, SubsurfaceDepth = 9, CaveThreshold = 0.37f, DecorationTileId = WorldConstants.CactusTileId, DecorationChance = 0.055f, DecorationMinHeight = 2, DecorationMaxHeight = 4, Ores = CommonOres() }
            };
        }
    }
}
