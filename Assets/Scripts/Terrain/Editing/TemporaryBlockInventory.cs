using System;
using System.Collections.Generic;

namespace FarmGame.Terrain.Editing
{
    public sealed class TemporaryBlockInventory : IBlockInventory
    {
        private readonly Dictionary<ushort, int> counts = new();

        public int Count(ushort tileId) => counts.TryGetValue(tileId, out int count) ? count : 0;

        public bool TryConsume(ushort tileId, int amount = 1)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int current = Count(tileId);
            if (current < amount) return false;
            counts[tileId] = current - amount;
            return true;
        }

        public void Add(ushort tileId, int amount = 1)
        {
            if (tileId == WorldConstants.AirTileId) throw new ArgumentOutOfRangeException(nameof(tileId));
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            counts[tileId] = checked(Count(tileId) + amount);
        }
    }
}
