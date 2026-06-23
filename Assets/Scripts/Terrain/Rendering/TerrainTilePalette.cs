using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmGame.Terrain.Rendering
{
    /// <summary>Translates stable data IDs into replaceable visual Tile assets.</summary>
    public sealed class TerrainTilePalette : System.IDisposable
    {
        private static readonly Color32 Dirt = new(132, 82, 47, 255);
        private static readonly Color32 Grass = new(79, 151, 67, 255);
        private static readonly Color32 Stone = new(112, 116, 128, 255);

        private readonly Dictionary<ushort, TileBase> tiles = new();
        private readonly List<Object> runtimeObjects = new();

        public TerrainTilePalette(TileRegistry registry)
        {
            if (registry == null) throw new System.ArgumentNullException(nameof(registry));
            foreach (TileDefinition definition in registry.Definitions)
            {
                if (definition == null) continue;
                Sprite sprite = definition.Sprite != null ? definition.Sprite : CreateFallbackSprite(definition.Id);
                Tile tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = $"Runtime Tile - {definition.DisplayName}";
                tile.sprite = sprite;
                tile.colliderType = definition.IsSolid ? Tile.ColliderType.Sprite : Tile.ColliderType.None;
                tiles.Add(definition.Id, tile);
                runtimeObjects.Add(tile);
            }
        }

        public TileBase Resolve(ushort id)
        {
            if (id == WorldConstants.AirTileId) return null;
            if (tiles.TryGetValue(id, out TileBase tile)) return tile;
            throw new KeyNotFoundException($"Tile ID {id} has no visual definition.");
        }

        public void Dispose()
        {
            foreach (Object item in runtimeObjects)
            {
                if (item != null) Object.Destroy(item);
            }
            runtimeObjects.Clear();
            tiles.Clear();
        }

        private Sprite CreateFallbackSprite(ushort id)
        {
            const int size = 8;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Runtime Terrain Color {id}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color baseColor = ColorFor(id);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color color = baseColor;
                int noise = (x * 17 + y * 31 + id * 13) % 11;
                if (id == 2 && y >= 5) color = new Color32(91, 174, 75, 255);
                else if (noise == 0) color *= 0.78f;
                else if (noise == 1) color = Color.Lerp(color, Color.white, 0.12f);
                texture.SetPixel(x, y, color);
            }
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = $"Runtime Terrain Sprite {id}";
            runtimeObjects.Add(sprite);
            runtimeObjects.Add(texture);
            return sprite;
        }

        private static Color ColorFor(ushort id) => id switch
        {
            1 => Dirt,
            2 => Grass,
            3 => Stone,
            _ => new Color32(255, 0, 255, 255)
        };
    }
}
