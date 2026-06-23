using System;
using System.Collections.Generic;
using UnityEngine;
namespace FarmGame.Terrain
{
    [CreateAssetMenu(fileName = "Tile Registry", menuName = "Farm Game/Terrain/Tile Registry")]
    public sealed class TileRegistry : ScriptableObject
    {
        [SerializeField] private TileDefinition[] definitions = Array.Empty<TileDefinition>();
        private Dictionary<ushort, TileDefinition> byId;
        public IReadOnlyList<TileDefinition> Definitions => definitions;
        public bool TryGet(ushort id, out TileDefinition definition) { EnsureIndex(); return byId.TryGetValue(id, out definition); }
        public TileDefinition GetRequired(ushort id)
        {
            if (TryGet(id, out TileDefinition definition)) return definition;
            throw new KeyNotFoundException($"No tile definition is registered for ID {id}.");
        }
        public void RebuildIndex()
        {
            Dictionary<ushort, TileDefinition> next = new();
            foreach (TileDefinition definition in definitions)
            {
                if (definition == null) continue;
                if (definition.Id == WorldConstants.AirTileId) throw new InvalidOperationException($"'{definition.name}' uses reserved air ID {WorldConstants.AirTileId}.");
                if (!next.TryAdd(definition.Id, definition)) throw new InvalidOperationException($"Duplicate tile ID {definition.Id} in registry '{name}'.");
            }
            byId = next;
        }
        private void EnsureIndex() { if (byId == null) RebuildIndex(); }
#if UNITY_EDITOR
        private void OnValidate()
        {
            byId = null;
            try { RebuildIndex(); }
            catch (InvalidOperationException exception) { Debug.LogError(exception.Message, this); }
        }
#endif
    }
}
