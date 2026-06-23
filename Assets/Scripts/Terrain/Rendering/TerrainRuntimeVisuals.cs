using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    public static class TerrainRuntimeVisuals
    {
        public static Sprite CreateSolidSprite(string spriteName)
        {
            Texture2D texture = new(1, 1, TextureFormat.RGBA32, false)
            {
                name = spriteName + " Texture", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
