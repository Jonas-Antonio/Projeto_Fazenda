using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    [RequireComponent(typeof(FarmTile))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class FarmTileDebugVisual : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float tileSize = 1.05f;
        [SerializeField] private Color emptyColor = new(0.35f, 0.24f, 0.16f);
        [SerializeField] private Color preparedColor = new(0.56f, 0.36f, 0.22f);
        [SerializeField] private Color plantedColor = new(0.28f, 0.48f, 0.25f);
        [SerializeField] private Color growingColor = new(0.18f, 0.62f, 0.28f);
        [SerializeField] private Color readyColor = new(0.95f, 0.78f, 0.25f);

        private FarmTile farmTile;
        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            farmTile = GetComponent<FarmTile>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyTileSize();
            ApplyColor(farmTile.State);
        }

        private void OnEnable()
        {
            if (farmTile == null)
            {
                farmTile = GetComponent<FarmTile>();
            }

            farmTile.stateChanged.AddListener(ApplyColor);
        }

        private void OnDisable()
        {
            if (farmTile != null)
            {
                farmTile.stateChanged.RemoveListener(ApplyColor);
            }
        }

        private void OnValidate()
        {
            FarmTile tile = GetComponent<FarmTile>();
            ApplyTileSize();

            if (spriteRenderer != null && tile != null)
            {
                spriteRenderer.color = GetColor(tile.State);
            }
        }

        private void ApplyColor(FarmTileState tileState)
        {
            BreakableTileDebug breakableTile = GetComponent<BreakableTileDebug>();
            if (breakableTile != null && breakableTile.IsBroken)
            {
                return;
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            spriteRenderer.color = GetColor(tileState);
        }

        public void Refresh()
        {
            ApplyTileSize();
            ApplyColor(farmTile != null ? farmTile.State : FarmTileState.Empty);
        }

        public void ConfigureTileSize(float size)
        {
            tileSize = Mathf.Max(0.1f, size);
            Refresh();
        }

        private void ApplyTileSize()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.drawMode = SpriteDrawMode.Simple;

                if (spriteRenderer.sprite != null)
                {
                    Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
                    if (spriteSize.x > 0f && spriteSize.y > 0f)
                    {
                        transform.localScale = new Vector3(
                            tileSize / spriteSize.x,
                            tileSize / spriteSize.y,
                            1f);
                    }
                }
                else
                {
                    transform.localScale = new Vector3(tileSize, tileSize, 1f);
                }
            }

            if (TryGetComponent(out BoxCollider2D boxCollider))
            {
                Vector3 scale = transform.localScale;
                float colliderWidth = scale.x > 0f ? tileSize / scale.x : tileSize;
                float colliderHeight = scale.y > 0f ? tileSize / scale.y : tileSize;
                boxCollider.size = new Vector2(colliderWidth, colliderHeight);
            }
        }

        private Color GetColor(FarmTileState tileState)
        {
            return tileState switch
            {
                FarmTileState.Prepared => preparedColor,
                FarmTileState.Planted => plantedColor,
                FarmTileState.Growing => growingColor,
                FarmTileState.Ready => readyColor,
                _ => emptyColor
            };
        }
    }
}
