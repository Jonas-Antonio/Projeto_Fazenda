using System;

namespace FarmGame.Terrain
{
    public enum BiomeKind : byte { Snow, Forest, Desert }

    [Serializable]
    public sealed class OreDefinition
    {
        public ushort TileId;
        public int MinimumDepth;
        public int MaximumDepth;
        public float Frequency;
        public float Threshold;
        public int SeedSalt;

        public OreDefinition Clone() => (OreDefinition)MemberwiseClone();
    }

    /// <summary>Versionable biome parameters consumed by deterministic generation passes.</summary>
    [Serializable]
    public sealed class BiomeDefinition
    {
        public BiomeKind Kind;
        public string DisplayName;
        public float ClimateCenter;
        public ushort SurfaceTileId;
        public ushort SubsurfaceTileId;
        public ushort DeepTileId = WorldConstants.StoneTileId;
        public int HeightOffset;
        public float ReliefMultiplier = 1f;
        public int SubsurfaceDepth = 5;
        public float CaveThreshold = 0.3f;
        public ushort DecorationTileId;
        public float DecorationChance;
        public int DecorationMinHeight = 2;
        public int DecorationMaxHeight = 4;
        public OreDefinition[] Ores = Array.Empty<OreDefinition>();

        public BiomeDefinition Clone()
        {
            BiomeDefinition copy = (BiomeDefinition)MemberwiseClone();
            copy.Ores = new OreDefinition[Ores?.Length ?? 0];
            for (int i = 0; i < copy.Ores.Length; i++) copy.Ores[i] = Ores[i]?.Clone();
            return copy;
        }
    }

    public readonly struct GenerationDebugSample
    {
        public readonly BiomeKind Biome;
        public readonly int SurfaceHeight;
        public readonly int Depth;
        public readonly bool IsCave;
        public readonly ushort OreTileId;

        public GenerationDebugSample(BiomeKind biome, int surfaceHeight, int depth, bool isCave, ushort oreTileId)
        { Biome = biome; SurfaceHeight = surfaceHeight; Depth = depth; IsCave = isCave; OreTileId = oreTileId; }
    }
}
