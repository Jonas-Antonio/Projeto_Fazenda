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

        public static TerrainGenerationSettings CreateDefault(int seed) => new() { Seed = seed };

        public TerrainGenerationSettings Clone() => new()
        {
            Seed = Seed,
            BaseHeight = BaseHeight,
            HeightAmplitude = HeightAmplitude,
            BroadFrequency = BroadFrequency,
            DetailFrequency = DetailFrequency,
            DetailWeight = DetailWeight,
            DirtDepth = DirtDepth,
            MinimumWorldY = MinimumWorldY
        };

        public void Validate()
        {
            if (HeightAmplitude < 0) throw new ArgumentOutOfRangeException(nameof(HeightAmplitude));
            if (BroadFrequency <= 0d || BroadFrequency > 1d) throw new ArgumentOutOfRangeException(nameof(BroadFrequency));
            if (DetailFrequency <= 0d || DetailFrequency > 1d) throw new ArgumentOutOfRangeException(nameof(DetailFrequency));
            if (DetailWeight < 0d || DetailWeight > 1d) throw new ArgumentOutOfRangeException(nameof(DetailWeight));
            if (DirtDepth < 0) throw new ArgumentOutOfRangeException(nameof(DirtDepth));
            if (MinimumWorldY > BaseHeight - HeightAmplitude - DirtDepth - 1)
                throw new ArgumentOutOfRangeException(nameof(MinimumWorldY), "The world floor must remain below the terrain layers.");
        }
    }
}
