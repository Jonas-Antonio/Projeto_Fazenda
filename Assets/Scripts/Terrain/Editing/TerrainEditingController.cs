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
        }
    }
}
