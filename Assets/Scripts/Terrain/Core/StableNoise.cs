using System;

namespace FarmGame.Terrain
{
    public static class StableNoise
    {
        public static double Sample1D(int seed, double coordinate)
        {
            int left = checked((int)Math.Floor(coordinate));
            double t = coordinate - left;
            double smooth = t * t * (3d - 2d * t);
            return Lerp(HashToSignedUnit(seed, left), HashToSignedUnit(seed, left + 1), smooth);
        }

        public static double Sample2D(int seed, double x, double y)
        {
            int left = checked((int)Math.Floor(x));
            int bottom = checked((int)Math.Floor(y));
            double tx = Smooth(x - left);
            double ty = Smooth(y - bottom);
            double a = Lerp(HashToSignedUnit(seed, left, bottom), HashToSignedUnit(seed, left + 1, bottom), tx);
            double b = Lerp(HashToSignedUnit(seed, left, bottom + 1), HashToSignedUnit(seed, left + 1, bottom + 1), tx);
            return Lerp(a, b, ty);
        }

        public static uint Hash(int seed, int x, int y = 0)
        {
            unchecked
            {
                uint value = (uint)seed ^ 0x9E3779B9u;
                value ^= (uint)x * 0x85EBCA6Bu;
                value = RotateLeft(value, 13);
                value ^= (uint)y * 0xC2B2AE35u;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                return value ^ (value >> 16);
            }
        }

        private static double HashToSignedUnit(int seed, int x, int y = 0) => Hash(seed, x, y) / (double)uint.MaxValue * 2d - 1d;
        private static double Smooth(double value) => value * value * (3d - 2d * value);
        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
        private static uint RotateLeft(uint value, int count) => (value << count) | (value >> (32 - count));
    }
}
