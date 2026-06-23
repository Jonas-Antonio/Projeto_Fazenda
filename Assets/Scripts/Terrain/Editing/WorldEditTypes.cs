using System;

namespace FarmGame.Terrain.Editing
{
    public enum TileLayer : byte { Foreground, Background }

    public enum EditFailure : byte
    {
        None,
        OutOfRange,
        ChunkUnavailable,
        NoTile,
        Bedrock,
        MissingTool,
        TileOccupied,
        NoSupport,
        InventoryEmpty,
        UnknownTile
    }

    public enum EditEffectKind : byte { MiningHit, TileMined, TilePlaced }

    public readonly struct TilePosition : IEquatable<TilePosition>
    {
        public int X { get; }
        public int Y { get; }
        public TilePosition(int x, int y) { X = x; Y = y; }
        public bool Equals(TilePosition other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is TilePosition other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X}, {Y})";
        public static bool operator ==(TilePosition left, TilePosition right) => left.Equals(right);
        public static bool operator !=(TilePosition left, TilePosition right) => !left.Equals(right);
    }

    public readonly struct PlayerEditContext
    {
        public float OriginX { get; }
        public float OriginY { get; }
        public float Reach { get; }
        public float BoundsMinX { get; }
        public float BoundsMinY { get; }
        public float BoundsMaxX { get; }
        public float BoundsMaxY { get; }

        public PlayerEditContext(float originX, float originY, float reach,
            float boundsMinX, float boundsMinY, float boundsMaxX, float boundsMaxY)
        {
            OriginX = originX;
            OriginY = originY;
            Reach = Math.Max(0f, reach);
            BoundsMinX = boundsMinX;
            BoundsMinY = boundsMinY;
            BoundsMaxX = boundsMaxX;
            BoundsMaxY = boundsMaxY;
        }

        public bool ContainsTile(TilePosition position) =>
            BoundsMinX < position.X + 1f && BoundsMaxX > position.X &&
            BoundsMinY < position.Y + 1f && BoundsMaxY > position.Y;

        public bool IsInRange(TilePosition position)
        {
            float dx = position.X + 0.5f - OriginX;
            float dy = position.Y + 0.5f - OriginY;
            return dx * dx + dy * dy <= Reach * Reach;
        }
    }

    public readonly struct MiningTool
    {
        public float Power { get; }
        public MiningTool(float power) => Power = Math.Max(0f, power);
    }

    public readonly struct TileChangedEvent
    {
        public TilePosition Position { get; }
        public TileData Previous { get; }
        public TileData Current { get; }
        public TileLayer Layer { get; }
        public TileChangedEvent(TilePosition position, TileData previous, TileData current, TileLayer layer)
        { Position = position; Previous = previous; Current = current; Layer = layer; }
    }

    public readonly struct EditEffectEvent
    {
        public TilePosition Position { get; }
        public EditEffectKind Kind { get; }
        public ushort TileId { get; }
        public EditEffectEvent(TilePosition position, EditEffectKind kind, ushort tileId)
        { Position = position; Kind = kind; TileId = tileId; }
    }

    public readonly struct EditResult
    {
        public bool Succeeded { get; }
        public EditFailure Failure { get; }
        public float Progress { get; }
        private EditResult(bool succeeded, EditFailure failure, float progress)
        { Succeeded = succeeded; Failure = failure; Progress = progress; }
        public static EditResult Success() => new(true, EditFailure.None, 1f);
        public static EditResult InProgress(float progress) => new(false, EditFailure.None, progress);
        public static EditResult Rejected(EditFailure failure) => new(false, failure, 0f);
    }

    public interface IBlockInventory
    {
        int Count(ushort tileId);
        bool TryConsume(ushort tileId, int amount = 1);
        void Add(ushort tileId, int amount = 1);
    }
}
