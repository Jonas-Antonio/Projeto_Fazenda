using System;
namespace FarmGame.Terrain
{
    [Serializable]
    public struct TileData : IEquatable<TileData>
    {
        public ushort ForegroundId;
        public ushort BackgroundId;
        public byte Flags;
        public TileData(ushort foregroundId, ushort backgroundId = WorldConstants.AirTileId, byte flags = 0) { ForegroundId = foregroundId; BackgroundId = backgroundId; Flags = flags; }
        public static TileData Empty => new(WorldConstants.AirTileId);
        public bool IsEmpty => ForegroundId == WorldConstants.AirTileId && BackgroundId == WorldConstants.AirTileId;
        public bool Equals(TileData other) => ForegroundId == other.ForegroundId && BackgroundId == other.BackgroundId && Flags == other.Flags;
        public override bool Equals(object obj) => obj is TileData other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(ForegroundId, BackgroundId, Flags);
        public static bool operator ==(TileData left, TileData right) => left.Equals(right);
        public static bool operator !=(TileData left, TileData right) => !left.Equals(right);
    }
}
