using UnityEngine;
using FarmGame.Terrain.Editing;

namespace FarmGame.Terrain.Rendering
{
    [DisallowMultipleComponent]
    public sealed class TerrainRenderingDemo : MonoBehaviour
    {
        [SerializeField] private TileRegistry registry;
        [SerializeField] private TerrainGenerationSettings generation = new();
        private WorldData world;
        private ChunkRenderer chunkRenderer;
        private ChunkStreamingController streaming;
        private Transform player;
        private bool testBlockIsStone;
        private int seedChanges;
        private WorldEditService editService;
        private TerrainEditingController editingController;

        public void Configure(TileRegistry tileRegistry) => registry = tileRegistry;

        private void Start()
        {
            Application.runInBackground = true;
            chunkRenderer = GetComponent<ChunkRenderer>();
            if (chunkRenderer == null) chunkRenderer = gameObject.AddComponent<ChunkRenderer>();
            chunkRenderer.Initialize(registry);
            RecreateWorld(generation.Seed);
            player = CreatePlayer(new Vector2(0.5f, world.GetSurfaceHeight(0) + 3f)).transform;
            streaming = GetComponent<ChunkStreamingController>();
            if (streaming == null) streaming = gameObject.AddComponent<ChunkStreamingController>();
            streaming.Configure(4, 6, 8, 1, 1);
            streaming.Initialize(player, chunkRenderer, world);
            ConfigureCamera(player);
            ConfigureEditing();
        }

        private void Update()
        {
            if (world == null || player == null) return;
            if (Input.GetKeyDown(KeyCode.T))
            {
                int x = Mathf.FloorToInt(player.position.x + 3f);
                int y = world.GetSurfaceHeight(x) + 1;
                testBlockIsStone = !testBlockIsStone;
                // Kept as a visual smoke test, routed through the same domain service as player input.
                TemporaryBlockInventory inventory = new();
                inventory.Add(WorldConstants.StoneTileId);
                PlayerEditContext context = new(x + 0.5f, y + 0.5f, 1f, float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue);
                if (testBlockIsStone) editService.Place(new TilePosition(x, y), TileLayer.Foreground, WorldConstants.StoneTileId, context, inventory);
                else editService.AdvanceMining(new TilePosition(x, y), TileLayer.Foreground, 1f, context, new MiningTool(100f));
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                int nextSeed = unchecked((int)StableNoise.Hash(world.Seed, ++seedChanges));
                RecreateWorld(nextSeed);
                player.position = new Vector2(0.5f, world.GetSurfaceHeight(0) + 3f);
            }
        }

        private void OnGUI()
        {
            GUIStyle title = new(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            GUIStyle hint = new(GUI.skin.label) { fontSize = 14 };
            hint.normal.textColor = new Color(0.88f, 0.93f, 1f);
            GUI.Box(new Rect(18, 18, 650, 202), GUIContent.none);
            GUI.Label(new Rect(32, 27, 320, 28), "Terrain Sandbox", title);
            GUI.Label(new Rect(32, 57, 330, 24), "A/D ou setas: andar   Espaço: pular", hint);
            GUI.Label(new Rect(32, 77, 330, 22), "T: testar atualização localizada", hint);
            GUI.Label(new Rect(32, 97, 470, 22), "R: recriar o sandbox com outra seed", hint);
            GUI.Label(new Rect(32, 117, 600, 22), "Mouse esq.: minerar   Mouse dir.: colocar   1/2: terra/pedra   Tab: camada", hint);
            if (world != null)
            {
                GUI.Label(new Rect(32, 141, 600, 22), $"Seed {world.Seed}  |  Chunk {streaming?.Center}  |  Dados {world.LoadedChunkCount}  |  Views {chunkRenderer.ActiveViewCount}/{chunkRenderer.TotalViewCount}", hint);
                GUI.Label(new Rect(32, 163, 600, 22), $"Filas G:{streaming?.GenerationQueueCount} R:{streaming?.RenderQueueCount}  |  Tempos G:{streaming?.LastGenerationMilliseconds:F2} ms R:{streaming?.LastRenderMilliseconds:F2} ms", hint);
                if (editingController != null)
                    GUI.Label(new Rect(32, 185, 620, 22), $"Alvo {editingController.PointedTile} | {editingController.SelectedLayer} | Bloco {editingController.SelectedTileId} | {editingController.LastFailure}", hint);
            }
        }

        private void RecreateWorld(int seed)
        {
            generation.Seed = seed;
            world = new WorldData(generation);
            if (streaming != null) streaming.ResetWorld(world);
            if (player != null) ConfigureEditing();
        }

        private static GameObject CreatePlayer(Vector2 position)
        {
            GameObject player = new("Sandbox Player");
            player.transform.position = position;
            SpriteRenderer bodyRenderer = player.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = TerrainRuntimeVisuals.CreateSolidSprite("Player Body");
            bodyRenderer.color = new Color(0.22f, 0.48f, 0.92f);
            bodyRenderer.sortingOrder = 20;
            player.transform.localScale = new Vector3(0.72f, 1.45f, 1f);

            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.gravityScale = 3.2f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            BoxCollider2D collider = player.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.88f, 0.96f);
            collider.offset = new Vector2(0f, 0.02f);
            player.AddComponent<TerrainSandboxPlayer>().Configure(7f, 11f);

            CreatePlayerDetail(player.transform, "Hat", new Vector2(0f, 0.48f), new Vector2(1.18f, 0.2f), new Color(0.96f, 0.68f, 0.2f));
            CreatePlayerDetail(player.transform, "Eye", new Vector2(0.23f, 0.17f), new Vector2(0.12f, 0.12f), Color.white);
            return player;
        }

        private static void CreatePlayerDetail(Transform parent, string detailName, Vector2 position, Vector2 scale, Color color)
        {
            GameObject detail = new(detailName);
            detail.transform.SetParent(parent, false);
            detail.transform.localPosition = position;
            detail.transform.localScale = scale;
            SpriteRenderer renderer = detail.AddComponent<SpriteRenderer>();
            renderer.sprite = TerrainRuntimeVisuals.CreateSolidSprite(detailName);
            renderer.color = color;
            renderer.sortingOrder = 21;
        }

        private void ConfigureEditing()
        {
            editService = new WorldEditService(world, registry);
            editingController = GetComponent<TerrainEditingController>();
            if (editingController == null) editingController = gameObject.AddComponent<TerrainEditingController>();
            editingController.Initialize(editService, Camera.main, player, player.GetComponent<Collider2D>());
            TerrainEditFeedback feedback = GetComponent<TerrainEditFeedback>();
            if (feedback == null) feedback = gameObject.AddComponent<TerrainEditFeedback>();
            feedback.Initialize(editService);
        }

        private static void ConfigureCamera(Transform target)
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            camera.orthographic = true;
            camera.orthographicSize = 9f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.28f, 0.55f, 0.78f);
            TerrainSandboxCamera follow = camera.GetComponent<TerrainSandboxCamera>();
            if (follow == null) follow = camera.gameObject.AddComponent<TerrainSandboxCamera>();
            follow.Configure(target, new Vector3(0f, 2.5f, -10f));
        }

    }
}
