using FarmGame.Items;
using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    public sealed class FarmTileTestController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private PlantData testPlant;
        [SerializeField] private bool rebuildGridOnPlay = true;
        [SerializeField, Min(1)] private int gridWidth = 18;
        [SerializeField, Min(1)] private int gridHeight = 10;
        [SerializeField, Min(0.1f)] private float tileSize = 0.45f;
        [SerializeField, Min(0f)] private float tileGap = 0.02f;
        [SerializeField, Min(0.1f)] private float playerMoveSpeed = 4f;

        private GameObject generatedGrid;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (testPlant == null)
            {
                testPlant = CreateRuntimeTestPlant();
            }

            if (rebuildGridOnPlay)
            {
                BuildRuntimeTestScene();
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

            if (Input.GetMouseButtonDown(0) && hit.TryGetComponent(out FarmTile _))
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

            if (!Input.GetMouseButtonDown(1) || !hit.TryGetComponent(out FarmTile tile))
            {
                return;
            }

            if (breakableTile != null && breakableTile.IsBroken)
            {
                return;
            }

            AdvanceTile(tile);
        }

        private void BuildRuntimeTestScene()
        {
            HideExistingGrid("Farm Grid 3x3");
            HideExistingGrid("Farm Tilemap Test Grid");

            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.backgroundColor = new Color(0.08f, 0.11f, 0.12f);
                targetCamera.orthographic = true;
                targetCamera.orthographicSize = Mathf.Max(3.2f, gridHeight * (tileSize + tileGap) * 0.35f);
                targetCamera.transform.position = new Vector3(0f, 0f, -10f);
            }

            generatedGrid = new GameObject("Farm Tilemap Test Grid");
            Sprite tileSprite = CreateRuntimeSquareSprite("Runtime Tile Sprite");
            float step = tileSize + tileGap;
            Vector2 origin = new(
                -(gridWidth - 1) * step * 0.5f,
                -(gridHeight - 1) * step * 0.5f);

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    GameObject tileObject = new($"Tile {x},{y}");
                    tileObject.transform.SetParent(generatedGrid.transform);
                    tileObject.transform.position = new Vector3(origin.x + x * step, origin.y + y * step, 0f);

                    SpriteRenderer renderer = tileObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = tileSprite;
                    renderer.sortingOrder = 0;

                    tileObject.AddComponent<BoxCollider2D>();
                    tileObject.AddComponent<FarmTile>();
                    FarmTileDebugVisual visual = tileObject.AddComponent<FarmTileDebugVisual>();
                    visual.ConfigureTileSize(tileSize);
                }
            }

            CreateRuntimePlayer();
        }

        private void HideExistingGrid(string gridName)
        {
            GameObject grid = GameObject.Find(gridName);
            if (grid != null)
            {
                grid.SetActive(false);
            }
        }

        private void CreateRuntimePlayer()
        {
            GameObject player = new("Test Player");
            SpriteRenderer renderer = player.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateRuntimeSquareSprite("Runtime Player Sprite");
            renderer.color = new Color(0.18f, 0.42f, 0.95f);
            renderer.sortingOrder = 10;
            player.transform.position = Vector3.zero;
            player.transform.localScale = Vector3.one * 0.35f;

            PlayerTestController playerController = player.AddComponent<PlayerTestController>();
            playerController.Configure(playerMoveSpeed);
        }

        private Sprite CreateRuntimeSquareSprite(string spriteName)
        {
            Texture2D texture = new(8, 8)
            {
                name = spriteName + " Texture",
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[64];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                8f);
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private PlantData CreateRuntimeTestPlant()
        {
            PlantData plant = ScriptableObject.CreateInstance<PlantData>();
            plant.plantId = "runtime_test_seed";
            plant.displayName = "Runtime Test Seed";
            plant.growthTime = 3f;
            plant.harvestAmount = 1;
            plant.element = PlantElement.Earth;
            plant.rarity = PlantRarity.Common;
            return plant;
        }

        private void AdvanceTile(FarmTile tile)
        {
            if (tile.State == FarmTileState.Empty)
            {
                tile.PrepareSoil();
                tile.Plant(testPlant);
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
