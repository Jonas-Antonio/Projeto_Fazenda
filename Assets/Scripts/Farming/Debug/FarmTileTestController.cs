using FarmGame.Items;
using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    public sealed class FarmTileTestController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private PlantData testPlant;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        private void Update()
        {
            if ((!Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1)) || targetCamera == null)
            {
                return;
            }

            Vector3 worldPoint = targetCamera.ScreenToWorldPoint(Input.mousePosition);
            Vector2 point = new(worldPoint.x, worldPoint.y);
            Collider2D hit = Physics2D.OverlapPoint(point);

            if (hit == null)
            {
                return;
            }

            hit.TryGetComponent(out BreakableTileDebug breakableTile);

            if (Input.GetMouseButtonDown(1) && hit.TryGetComponent(out FarmTile _))
            {
                if (breakableTile == null)
                {
                    breakableTile = hit.gameObject.AddComponent<BreakableTileDebug>();
                }

                breakableTile.ToggleBroken();

                if (!breakableTile.IsBroken && hit.TryGetComponent(out FarmTileDebugVisual visual))
                {
                    visual.Refresh();
                }

                return;
            }

            if (!hit.TryGetComponent(out FarmTile tile))
            {
                return;
            }

            if (breakableTile != null && breakableTile.IsBroken)
            {
                return;
            }

            AdvanceTile(tile);
        }

        private void AdvanceTile(FarmTile tile)
        {
            if (tile.State == FarmTileState.Empty)
            {
                tile.PrepareSoil();
                return;
            }

            if (tile.State == FarmTileState.Prepared)
            {
                tile.Plant(testPlant);
                return;
            }

            if (tile.State == FarmTileState.Ready)
            {
                tile.Harvest();
            }
        }
    }
}
