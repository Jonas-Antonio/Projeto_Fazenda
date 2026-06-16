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
            if (!Input.GetMouseButtonDown(0) || targetCamera == null)
            {
                return;
            }

            Vector3 worldPoint = targetCamera.ScreenToWorldPoint(Input.mousePosition);
            Vector2 point = new(worldPoint.x, worldPoint.y);
            Collider2D hit = Physics2D.OverlapPoint(point);

            if (hit == null || !hit.TryGetComponent(out FarmTile tile))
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
