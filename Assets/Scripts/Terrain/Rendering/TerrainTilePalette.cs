using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmGame.Terrain.Rendering
{
    /// <summary>Resolves material + 8-neighbour mask + deterministic variation into a visual tile.</summary>
    public sealed class TerrainTilePalette : IDisposable
    {
        private readonly struct VisualKey : IEquatable<VisualKey>
        {
            public readonly ushort Material;
            public readonly byte Mask;
            public readonly byte Variation;
            public readonly TerrainVisualLayer Layer;

            public VisualKey(ushort material, byte mask, byte variation, TerrainVisualLayer layer)
            { Material = material; Mask = mask; Variation = variation; Layer = layer; }
            public bool Equals(VisualKey other) => Material == other.Material && Mask == other.Mask && Variation == other.Variation && Layer == other.Layer;
            public override bool Equals(object obj) => obj is VisualKey other && Equals(other);
            public override int GetHashCode() => HashCode.Combine(Material, Mask, Variation, (byte)Layer);
        }

        private readonly Dictionary<ushort, TileDefinition> definitions = new();
        private readonly Dictionary<VisualKey, TileBase> tiles = new();
        private readonly List<UnityEngine.Object> runtimeObjects = new();

        public TerrainTilePalette(TileRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            foreach (TileDefinition definition in registry.Definitions)
                if (definition != null) definitions.Add(definition.Id, definition);
        }

        public TileBase Resolve(ushort id) => Resolve(id, 0, 0, TerrainVisualLayer.Foreground);

        /// <summary>Returns a cached visual; creating a new mask variant happens only on its first use.</summary>
        public TileBase Resolve(ushort id, byte mask, byte variation, TerrainVisualLayer layer)
        {
            if (id == WorldConstants.AirTileId) return null;
            if (!definitions.TryGetValue(id, out TileDefinition definition))
                throw new KeyNotFoundException($"Tile ID {id} has no visual definition.");
            VisualKey key = new(id, mask, (byte)(variation % TerrainAutotile.VariationCount), layer);
            if (tiles.TryGetValue(key, out TileBase existing)) return existing;

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = $"Runtime Tile {id} M{mask:X2} V{variation} {layer}";
            tile.sprite = definition.Sprite != null ? definition.Sprite : CreateAutotileSprite(key);
            tile.colliderType = definition.IsSolid && layer == TerrainVisualLayer.Foreground ? Tile.ColliderType.Sprite : Tile.ColliderType.None;
            tiles.Add(key, tile);
            runtimeObjects.Add(tile);
            return tile;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object item in runtimeObjects)
                if (item != null) UnityEngine.Object.Destroy(item);
            runtimeObjects.Clear();
            tiles.Clear();
            definitions.Clear();
        }

        private Sprite CreateAutotileSprite(VisualKey key)
        {
            const int size = 8;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Terrain {key.Material} M{key.Mask:X2} V{key.Variation}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color baseColor = ColorFor(key.Material);
            if (key.Layer == TerrainVisualLayer.Background) baseColor = Color.Lerp(baseColor, new Color(0.10f, 0.12f, 0.16f), 0.38f);
            int salt = key.Material * 37 + key.Variation * 101 + (int)key.Layer * 211;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int noise = PositiveModulo(x * 17 + y * 31 + salt, 19);
                Color color = noise == 0 ? baseColor * 0.76f : noise <= 2 ? Color.Lerp(baseColor, Color.white, 0.10f) : baseColor;
                color = ApplyEdges(color, x, y, size, key.Mask, key.Layer);
                if (key.Material == WorldConstants.GrassTileId && (key.Mask & TerrainAutotile.North) == 0 && y >= size - 2)
                    color = Color.Lerp(color, new Color32(100, 190, 76, 255), 0.78f);
                if (key.Material == WorldConstants.SnowTileId && (key.Mask & TerrainAutotile.North) == 0 && y == size - 1)
                    color = Color.Lerp(color, Color.white, 0.72f);
                texture.SetPixel(x, y, color);
            }
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = texture.name + " Sprite";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            runtimeObjects.Add(sprite);
            runtimeObjects.Add(texture);
            return sprite;
        }

        private static Color ApplyEdges(Color color, int x, int y, int size, byte mask, TerrainVisualLayer layer)
        {
            float darken = layer == TerrainVisualLayer.Foreground ? 0.66f : 0.78f;
            if (y == size - 1 && (mask & TerrainAutotile.North) == 0) color *= 1.12f;
            if (y == 0 && (mask & TerrainAutotile.South) == 0) color *= darken;
            if (x == 0 && (mask & TerrainAutotile.West) == 0) color *= 0.80f;
            if (x == size - 1 && (mask & TerrainAutotile.East) == 0) color *= 0.72f;
            if (x == size - 1 && y == size - 1 && (mask & TerrainAutotile.NorthEast) == 0 && (mask & (TerrainAutotile.North | TerrainAutotile.East)) == (TerrainAutotile.North | TerrainAutotile.East)) color *= 0.70f;
            if (x == 0 && y == size - 1 && (mask & TerrainAutotile.NorthWest) == 0 && (mask & (TerrainAutotile.North | TerrainAutotile.West)) == (TerrainAutotile.North | TerrainAutotile.West)) color *= 0.70f;
            if (x == size - 1 && y == 0 && (mask & TerrainAutotile.SouthEast) == 0 && (mask & (TerrainAutotile.South | TerrainAutotile.East)) == (TerrainAutotile.South | TerrainAutotile.East)) color *= 0.62f;
            if (x == 0 && y == 0 && (mask & TerrainAutotile.SouthWest) == 0 && (mask & (TerrainAutotile.South | TerrainAutotile.West)) == (TerrainAutotile.South | TerrainAutotile.West)) color *= 0.62f;
            return color;
        }

        private static int PositiveModulo(int value, int divisor) => (value % divisor + divisor) % divisor;

        private static Color ColorFor(ushort id) => id switch
        {
            1 => new Color32(132, 82, 47, 255), 2 => new Color32(79, 151, 67, 255),
            3 => new Color32(112, 116, 128, 255), 4 => new Color32(218, 188, 105, 255),
            5 => new Color32(218, 235, 244, 255), 6 => new Color32(64, 67, 74, 255),
            7 => new Color32(194, 105, 60, 255), 8 => new Color32(154, 125, 105, 255),
            9 => new Color32(111, 73, 42, 255), 10 => new Color32(58, 142, 72, 255),
            _ => new Color32(255, 0, 255, 255)
        };
    }
}
