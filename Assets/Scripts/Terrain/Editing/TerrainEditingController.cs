using FarmGame.Terrain.Rendering;
using UnityEngine;

namespace FarmGame.Terrain.Editing
{
    [DisallowMultipleComponent]
    public sealed class TerrainEditingController : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float reach = 6f;
        [SerializeField, Min(0.01f)] private float toolPower = 2f;
        private WorldEditService edits;
        private TemporaryBlockInventory inventory;
        private Camera worldCamera;
        private Transform player;
        private Collider2D playerCollider;
        private SpriteRenderer highlight;
        private SpriteRenderer cracks;
        private Sprite[] crackSprites;
        private TilePosition pointedTile;
        private TileLayer selectedLayer;
        private ushort selectedTileId = WorldConstants.DirtTileId;
        private float miningProgress;
        private EditFailure lastFailure;

        public TilePosition PointedTile => pointedTile;
        public TileLayer SelectedLayer => selectedLayer;
        public ushort SelectedTileId => selectedTileId;
        public float MiningProgress => miningProgress;
        public EditFailure LastFailure => lastFailure;
        public IBlockInventory Inventory => inventory;

        public void Initialize(WorldEditService service, Camera camera, Transform playerTransform, Collider2D collider)
        {
            edits = service;
            worldCamera = camera;
            player = playerTransform;
            playerCollider = collider;
            inventory = new TemporaryBlockInventory();
            inventory.Add(WorldConstants.DirtTileId, 100);
            inventory.Add(WorldConstants.StoneTileId, 100);
            if (highlight == null) CreateHighlight();
        }

        private void Update()
        {
            if (edits == null || worldCamera == null || player == null) return;
            if (SimpleControlsMenu.BlocksGameplayInput)
            {
                edits.CancelMining();
                miningProgress = 0f;
                return;
            }
            Vector3 worldPoint = worldCamera.ScreenToWorldPoint(Input.mousePosition);
            pointedTile = new TilePosition(Mathf.FloorToInt(worldPoint.x), Mathf.FloorToInt(worldPoint.y));
            highlight.transform.position = new Vector3(pointedTile.X + 0.5f, pointedTile.Y + 0.5f, -0.5f);

            if (Input.GetKeyDown(KeyCode.Tab)) selectedLayer = selectedLayer == TileLayer.Foreground ? TileLayer.Background : TileLayer.Foreground;
            if (Input.GetKeyDown(KeyCode.Alpha1)) selectedTileId = WorldConstants.DirtTileId;
            if (Input.GetKeyDown(KeyCode.Alpha2)) selectedTileId = WorldConstants.StoneTileId;

            PlayerEditContext context = BuildContext();
            if (Input.GetMouseButton(0))
            {
                EditResult result = edits.AdvanceMining(pointedTile, selectedLayer, Time.deltaTime, context, new MiningTool(toolPower));
                miningProgress = result.Progress;
                lastFailure = result.Failure;
            }
            else
            {
                edits.CancelMining();
                miningProgress = 0f;
                lastFailure = edits.ValidateMine(pointedTile, selectedLayer, context, new MiningTool(toolPower));
            }

            UpdateCracks();

            if (Input.GetMouseButtonDown(1))
            {
                EditResult result = edits.Place(pointedTile, selectedLayer, selectedTileId, context, inventory);
                lastFailure = result.Failure;
            }

            UpdateHighlight(context);
        }

        private PlayerEditContext BuildContext()
        {
            Bounds bounds = playerCollider != null ? playerCollider.bounds : new Bounds(player.position, Vector3.zero);
            return new PlayerEditContext(player.position.x, player.position.y, reach,
                bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
        }

        private void UpdateHighlight(PlayerEditContext context)
        {
            EditFailure mineFailure = edits.ValidateMine(pointedTile, selectedLayer, context, new MiningTool(toolPower));
            EditFailure placeFailure = edits.ValidatePlacement(pointedTile, selectedLayer, selectedTileId, context, inventory);
            bool valid = mineFailure == EditFailure.None || placeFailure == EditFailure.None;
            Color color = valid ? new Color(1f, 0.9f, 0.22f, 0.35f) : new Color(1f, 0.2f, 0.18f, 0.28f);
            color.a = Mathf.Lerp(color.a, 0.72f, miningProgress);
            highlight.color = color;
        }

        private void CreateHighlight()
        {
            GameObject marker = new("Pointed Tile");
            marker.transform.SetParent(transform, false);
            marker.transform.localScale = Vector3.one * 0.94f;
            highlight = marker.AddComponent<SpriteRenderer>();
            highlight.sprite = TerrainRuntimeVisuals.CreateSolidSprite("Tile Highlight");
            highlight.sortingOrder = 50;

            GameObject crackMarker = new("Mining Cracks");
            crackMarker.transform.SetParent(transform, false);
            cracks = crackMarker.AddComponent<SpriteRenderer>();
            cracks.sortingOrder = 49;
            cracks.color = new Color(0.12f, 0.08f, 0.06f, 0.9f);
            cracks.enabled = false;
            crackSprites = new Sprite[3];
            for (int i = 0; i < crackSprites.Length; i++)
                crackSprites[i] = CreateCrackSprite(i + 1);
        }

        private void UpdateCracks()
        {
            if (cracks == null) return;
            cracks.transform.position = new Vector3(pointedTile.X + 0.5f, pointedTile.Y + 0.5f, -0.35f);
            cracks.enabled = miningProgress > 0f && miningProgress < 1f;
            if (cracks.enabled) cracks.sprite = crackSprites[Mathf.Clamp(Mathf.FloorToInt(miningProgress * crackSprites.Length), 0, crackSprites.Length - 1)];
        }

        private static Sprite CreateCrackSprite(int stage)
        {
            const int size = 16;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            { name = $"Mining Cracks {stage}", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color clear = new(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) texture.SetPixel(x, y, clear);
            DrawCrack(texture, 8, 8, stage * 2 + 2, 0x51f15e + stage * 97);
            if (stage >= 2) DrawCrack(texture, 8, 8, stage + 2, 0x19ab31 + stage * 53);
            if (stage >= 3) DrawCrack(texture, 7, 9, 4, 0x73ce11);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static void DrawCrack(Texture2D texture, int x, int y, int length, int seed)
        {
            Color ink = Color.white;
            for (int i = 0; i < length; i++)
            {
                texture.SetPixel(Mathf.Clamp(x, 0, texture.width - 1), Mathf.Clamp(y, 0, texture.height - 1), ink);
                uint hash = StableNoise.Hash(seed, i, length);
                x += (int)(hash % 3u) - 1;
                y += (int)((hash >> 4) % 3u) - 1;
                if ((hash & 1u) == 0) y += y >= texture.height / 2 ? 1 : -1;
            }
        }
    }
}
