using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    [RequireComponent(typeof(FarmTile))]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FarmTileDebugVisual : MonoBehaviour
    {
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
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            FarmTile tile = GetComponent<FarmTile>();

            if (renderer != null && tile != null)
            {
                renderer.color = GetColor(tile.State);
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
            ApplyColor(farmTile != null ? farmTile.State : FarmTileState.Empty);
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
