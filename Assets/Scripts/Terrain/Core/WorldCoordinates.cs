using System;
namespace FarmGame.Terrain
{
    public static class WorldCoordinates
    {
        public static int FloorDivide(int value, int divisor)
        {
            if (divisor <= 0) throw new ArgumentOutOfRangeException(nameof(divisor), "Divisor must be positive.");
            int quotient = value / divisor;
            int remainder = value % divisor;
            return remainder < 0 ? quotient - 1 : quotient;
        }
        public static int PositiveModulo(int value, int divisor)
        {
            if (divisor <= 0) throw new ArgumentOutOfRangeException(nameof(divisor), "Divisor must be positive.");
            int remainder = value % divisor;
            return remainder < 0 ? remainder + divisor : remainder;
        }
        public static ChunkCoord ToChunkCoord(int globalX, int globalY) => new(FloorDivide(globalX, WorldConstants.ChunkSize), FloorDivide(globalY, WorldConstants.ChunkSize));
        public static void ToLocal(int globalX, int globalY, out int localX, out int localY)
        {
            localX = PositiveModulo(globalX, WorldConstants.ChunkSize);
            localY = PositiveModulo(globalY, WorldConstants.ChunkSize);
        }
        public static void ToGlobal(ChunkCoord chunk, int localX, int localY, out int globalX, out int globalY)
        {
            ValidateLocal(localX, nameof(localX)); ValidateLocal(localY, nameof(localY));
            globalX = checked(chunk.X * WorldConstants.ChunkSize + localX);
            globalY = checked(chunk.Y * WorldConstants.ChunkSize + localY);
        }
        private static void ValidateLocal(int value, string parameterName)
        {
            if ((uint)value >= WorldConstants.ChunkSize) throw new ArgumentOutOfRangeException(parameterName, value, $"Local coordinate must be between 0 and {WorldConstants.ChunkSize - 1}.");
        }
    }
}
