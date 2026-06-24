using System;
namespace FarmGame.Terrain
{
    public sealed class ChunkData
    {
        private readonly TileData[] tiles;
        public event Action<ChunkData, int, int> TileChanged;
        public ChunkCoord Coord { get; }
        public int TileCount => tiles.Length;
        public bool IsDirty { get; private set; }
        public bool IsGenerated { get; private set; }
        public bool HasPlayerChanges { get; private set; }
        public uint Revision { get; private set; }
        public ChunkData(ChunkCoord coord) { Coord = coord; tiles = new TileData[WorldConstants.ChunkSize * WorldConstants.ChunkSize]; }
        public TileData GetTile(int localX, int localY) => tiles[GetIndex(localX, localY)];
        public bool SetTile(int localX, int localY, TileData value)
        {
            int index = GetIndex(localX, localY);
            if (tiles[index] == value) return false;
            tiles[index] = value;
            IsDirty = true;
            if (IsGenerated) HasPlayerChanges = true;
            Revision++;
            TileChanged?.Invoke(this, localX, localY);
            return true;
        }
        internal TileData[] CreateSnapshot()
        {
            TileData[] copy = new TileData[tiles.Length];
            Array.Copy(tiles, copy, tiles.Length);
            return copy;
        }
        internal void ApplyPersistedSnapshot(TileData[] snapshot)
        {
            if (snapshot == null || snapshot.Length != tiles.Length)
                throw new ArgumentException("Persisted chunk has an invalid tile count.", nameof(snapshot));
            Array.Copy(snapshot, tiles, tiles.Length);
            IsGenerated = true;
            HasPlayerChanges = true;
            IsDirty = true;
            Revision++;
        }
        public void MarkClean() => IsDirty = false;
        internal void MarkDirty() => IsDirty = true;
        internal void MarkGenerated()
        {
            IsGenerated = true;
            HasPlayerChanges = false;
            IsDirty = true;
        }
        private static int GetIndex(int localX, int localY)
        {
            if ((uint)localX >= WorldConstants.ChunkSize) throw new ArgumentOutOfRangeException(nameof(localX), localX, "Coordinate is outside the chunk.");
            if ((uint)localY >= WorldConstants.ChunkSize) throw new ArgumentOutOfRangeException(nameof(localY), localY, "Coordinate is outside the chunk.");
            return localY * WorldConstants.ChunkSize + localX;
        }
    }
}
