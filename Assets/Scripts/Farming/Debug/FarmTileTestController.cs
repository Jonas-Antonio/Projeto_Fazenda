using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    public sealed class FarmTileTestController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private bool rebuildWorldOnPlay = true;
        [SerializeField, Min(4)] private int worldWidth = 32;
        [SerializeField, Min(1)] private int groundLayers = 4;
        [SerializeField, Min(0.1f)] private float tileSize = 0.4f;
        [SerializeField, Min(0.1f)] private float playerMoveSpeed = 5f;
        [SerializeField, Min(0.1f)] private float playerJumpForce = 8f;

        private Sprite tileSprite;
        private Sprite plantSprite;
        private GameObject generatedWorld;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            tileSprite = CreateRuntimeSquareSprite("Runtime World Tile Sprite");
            plantSprite = CreateRuntimeSquareSprite("Runtime Sprout Sprite");

            if (rebuildWorldOnPlay)
            {
                BuildRuntimeWorld();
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

            if (hit == null || !hit.TryGetComponent(out BreakableWorldTile tile))
            {
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                tile.Break();
                return;
            }

            if (Input.GetMouseButtonDown(1))
            {
                tile.Plant(plantSprite);
            }
        }

        private void BuildRuntimeWorld()
        {
            HideExistingGrid("Farm Grid 3x3");
            HideExistingGrid("Farm Tilemap Test Grid");
            HideExistingGrid("Platform Farm Test World");

            generatedWorld = new GameObject("Platform Farm Test World");

            float startX = -(worldWidth - 1) * tileSize * 0.5f;

            for (int layer = 0; layer < groundLayers; layer++)
            {
                for (int x = 0; x < worldWidth; x++)
                {
                    CreateWorldTile(
                        generatedWorld.transform,
                        new Vector2(startX + x * tileSize, -layer * tileSize),
                        layer == 0 ? new Color(0.34f, 0.22f, 0.13f) : new Color(0.22f, 0.15f, 0.1f));
                }
            }

            CreatePlatform(startX + 5 * tileSize, 2.0f, 7);
            CreatePlatform(startX + 17 * tileSize, 3.2f, 6);
            CreatePlatform(startX + 24 * tileSize, 1.25f, 4);
            CreateColumn(startX + 14 * tileSize, 0.4f, 3);

            CreateRuntimePlayer(new Vector2(startX + 3 * tileSize, tileSize * 2.4f));
            ConfigureCamera();
        }

        private void CreatePlatform(float startX, float y, int width)
        {
            for (int i = 0; i < width; i++)
            {
                CreateWorldTile(
                    generatedWorld.transform,
                    new Vector2(startX + i * tileSize, y),
                    new Color(0.38f, 0.25f, 0.15f));
            }
        }

        private void CreateColumn(float x, float topY, int height)
        {
            for (int i = 0; i < height; i++)
            {
                CreateWorldTile(
                    generatedWorld.transform,
                    new Vector2(x, topY - i * tileSize),
                    new Color(0.28f, 0.18f, 0.12f));
            }
        }

        private void CreateWorldTile(Transform parent, Vector2 position, Color color)
        {
            GameObject tileObject = new("World Tile");
            tileObject.transform.SetParent(parent);
            tileObject.transform.position = position;
            tileObject.transform.localScale = Vector3.one * tileSize;

            SpriteRenderer renderer = tileObject.AddComponent<SpriteRenderer>();
            renderer.sprite = tileSprite;
            renderer.color = color;
            renderer.sortingOrder = 0;

            BoxCollider2D collider = tileObject.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;

            BreakableWorldTile tile = tileObject.AddComponent<BreakableWorldTile>();
            tile.Configure(tileSize);
        }

        private void CreateRuntimePlayer(Vector2 position)
        {
            GameObject player = new("Test Player");
            player.transform.position = position;
            player.transform.localScale = new Vector3(tileSize * 0.75f, tileSize * 1.5f, 1f);

            SpriteRenderer renderer = player.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateRuntimeSquareSprite("Runtime Player Sprite");
            renderer.color = new Color(0.18f, 0.42f, 0.95f);
            renderer.sortingOrder = 10;

            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.gravityScale = 3.2f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D collider = player.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;

            PlayerTestController playerController = player.AddComponent<PlayerTestController>();
            playerController.Configure(playerMoveSpeed, playerJumpForce);
        }

        private void ConfigureCamera()
        {
            if (targetCamera == null)
            {
                return;
            }

            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = new Color(0.1f, 0.13f, 0.16f);
            targetCamera.orthographic = true;
            targetCamera.orthographicSize = 4.2f;
            targetCamera.transform.position = new Vector3(0f, 1.1f, -10f);
        }

        private void HideExistingGrid(string gridName)
        {
            GameObject grid = GameObject.Find(gridName);
            if (grid != null)
            {
                grid.SetActive(false);
            }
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
    }
}
