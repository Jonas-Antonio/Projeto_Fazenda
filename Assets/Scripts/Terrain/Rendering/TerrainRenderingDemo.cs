using System;
using System.IO;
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
        private TerrainGenerationDebugOverlay generationDebug;
        private CreativeModeController creativeMode;
        private WorldSaveService saveService;

        public void Configure(TileRegistry tileRegistry) => registry = tileRegistry;

        private void Start()
        {
            Application.runInBackground = true;
            chunkRenderer = GetComponent<ChunkRenderer>();
            if (chunkRenderer == null) chunkRenderer = gameObject.AddComponent<ChunkRenderer>();
            chunkRenderer.Initialize(registry);
            try
            {
                saveService = new WorldSaveService(Path.Combine(Application.persistentDataPath, "terrain-world.save"));
                int initialSeed = saveService.TryGetSavedSeed(out int savedSeed) ? savedSeed : generation.Seed;
                RecreateWorld(initialSeed, true);
                if (saveService.LastDiagnostic != null && saveService.LastDiagnostic.Contains("recovered backup"))
                    Debug.LogWarning(saveService.LastDiagnostic);
            }
            catch (SaveLoadException error)
            {
                Debug.LogError($"World save could not be loaded: {error}");
                saveService = new WorldSaveService(Path.Combine(Application.persistentDataPath, $"terrain-recovery-{DateTime.UtcNow:yyyyMMddHHmmss}.save"));
                RecreateWorld(generation.Seed, true);
            }
            player = CreatePlayer(new Vector2(0.5f, world.GetSurfaceHeight(0) + 3f)).transform;
            streaming = GetComponent<ChunkStreamingController>();
            if (streaming == null) streaming = gameObject.AddComponent<ChunkStreamingController>();
            streaming.Configure(4, 6, 8, 1, 1);
            streaming.Initialize(player, chunkRenderer, world);
            ConfigureCamera(player);
            ConfigureEditing();
            generationDebug = GetComponent<TerrainGenerationDebugOverlay>();
            if (generationDebug == null) generationDebug = gameObject.AddComponent<TerrainGenerationDebugOverlay>();
            generationDebug.Initialize(world, player);
            creativeMode = GetComponent<CreativeModeController>();
            if (creativeMode == null) creativeMode = gameObject.AddComponent<CreativeModeController>();
            creativeMode.Initialize(player.GetComponent<TerrainSandboxPlayer>(), world, streaming);
            if (GetComponent<SimpleControlsMenu>() == null) gameObject.AddComponent<SimpleControlsMenu>();
        }

        private void Update()
        {
            if (world == null || player == null) return;
            if (SimpleControlsMenu.BlocksGameplayInput) return;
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
                saveService?.Flush();
                RecreateWorld(nextSeed, false);
                player.position = new Vector2(0.5f, world.GetSurfaceHeight(0) + 3f);
            }
        }

        private void OnGUI()
        {
            if (SimpleControlsMenu.BlocksGameplayInput) return;
            GUIStyle title = new(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            GUIStyle hint = new(GUI.skin.label) { fontSize = 14 };
            hint.normal.textColor = new Color(0.88f, 0.93f, 1f);
            GUI.Box(new Rect(18, 18, 650, 224), GUIContent.none);
            GUI.Label(new Rect(32, 27, 320, 28), "Terrain Sandbox", title);
            GUI.Label(new Rect(32, 57, 330, 24), "A/D ou setas: andar   Espaço: pular", hint);
            GUI.Label(new Rect(32, 77, 330, 22), "T: testar atualização localizada", hint);
            GUI.Label(new Rect(32, 97, 470, 22), "R: recriar o sandbox com outra seed", hint);
            GUI.Label(new Rect(32, 117, 600, 22), "Mouse esq.: minerar   Mouse dir.: colocar   1/2: terra/pedra   Tab: camada", hint);
            GUI.Label(new Rect(32, 137, 600, 22), "F3: alternar depuracao de biomas, cavernas e minerios", hint);
            if (world != null)
            {
                GUI.Label(new Rect(32, 161, 600, 22), $"Seed {world.Seed}  |  Chunk {streaming?.Center}  |  Dados {world.LoadedChunkCount}  |  Views {chunkRenderer.ActiveViewCount}/{chunkRenderer.TotalViewCount}", hint);
                GUI.Label(new Rect(32, 183, 600, 22), $"Filas G:{streaming?.GenerationQueueCount} R:{streaming?.RenderQueueCount}  |  Tempos G:{streaming?.LastGenerationMilliseconds:F2} ms R:{streaming?.LastRenderMilliseconds:F2} ms", hint);
                if (editingController != null)
                    GUI.Label(new Rect(32, 205, 620, 22), $"Alvo {editingController.PointedTile} | {editingController.SelectedLayer} | Bloco {editingController.SelectedTileId} | {editingController.LastFailure}", hint);
            }
        }

        private void RecreateWorld(int seed, bool loadExisting)
        {
            generation.Seed = seed;
            world = new WorldData(generation);
            if (saveService != null)
            {
                if (loadExisting) world.AttachSaveService(saveService);
                else
                {
                    saveService.ResetForNewWorld(world);
                    world.AttachSaveService(saveService);
                }
            }
            if (chunkRenderer != null) chunkRenderer.SetWorld(world);
            if (streaming != null) streaming.ResetWorld(world);
            if (player != null) ConfigureEditing();
            if (generationDebug != null) generationDebug.Initialize(world, player);
            if (creativeMode != null) creativeMode.SetWorld(world);
        }

        private void OnApplicationQuit()
        {
            try { saveService?.Flush(); }
            catch (Exception error) { Debug.LogError($"Final world save failed: {error}"); }
        }

        private void OnDestroy()
        {
            try { saveService?.Dispose(); }
            catch (Exception error) { Debug.LogError($"World save shutdown failed: {error}"); }
            saveService = null;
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

    /// <summary>MVP exploration mode: flight, noclip, boost, surface return and status HUD.</summary>
    public sealed class CreativeModeController : MonoBehaviour
    {
        private TerrainSandboxPlayer player;
        private WorldData world;
        private ChunkStreamingController streaming;
        private string transientMessage;
        private float messageUntil;

        public bool IsEnabled => player != null && player.IsCreativeMode;

        public void Initialize(TerrainSandboxPlayer controlledPlayer, WorldData worldData, ChunkStreamingController chunkStreaming)
        {
            player = controlledPlayer;
            world = worldData;
            streaming = chunkStreaming;
            player.ConfigureCreative(14f, 3f);
        }

        public void SetWorld(WorldData worldData) => world = worldData;

        private void Update()
        {
            if (player == null || world == null) return;
            if (SimpleControlsMenu.BlocksGameplayInput) return;
            if (Input.GetKeyDown(KeyCode.F4)) Toggle();
            if (IsEnabled && Input.GetKeyDown(KeyCode.Home)) ReturnToSurface();
        }

        public void Toggle()
        {
            bool enable = !IsEnabled;
            int x = Mathf.FloorToInt(player.transform.position.x);
            Vector2 fallback = new(x + 0.5f, world.GetSurfaceHeight(x) + 3f);
            player.SetCreativeMode(enable, fallback);
            streaming?.Configure(4, 6, 8, enable ? 3 : 1, enable ? 2 : 1);
            ShowMessage(enable ? "Modo criativo ativado" : "Modo criativo desativado");
        }

        public void ReturnToSurface()
        {
            int x = Mathf.FloorToInt(player.transform.position.x);
            player.Teleport(new Vector2(x + 0.5f, world.GetSurfaceHeight(x) + 4f));
            streaming?.StreamStep(player.transform.position);
            ShowMessage("Retorno à superficie");
        }

        private void OnGUI()
        {
            if (player == null || world == null) return;
            int x = Mathf.FloorToInt(player.transform.position.x);
            int y = Mathf.FloorToInt(player.transform.position.y);
            int depth = world.GetSurfaceHeight(x) - y;
            GUIStyle style = new(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            style.normal.textColor = IsEnabled ? new Color(1f, 0.86f, 0.25f) : new Color(0.82f, 0.88f, 0.94f);
            Rect panel = new(18, Screen.height - 92, 650, 72);
            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(30, panel.y + 8, 620, 22),
                IsEnabled ? $"CRIATIVO | WASD voar | Shift acelerar ({player.CurrentCreativeSpeed:F0}) | Home superficie | F4 sair" : "F4: ativar modo criativo", style);
            GUI.Label(new Rect(30, panel.y + 34, 620, 22), $"X {x}  Y {y}  |  Bioma {world.GetBiome(x)}  |  Profundidade {Mathf.Max(0, depth)}", style);
            if (Time.unscaledTime < messageUntil)
                GUI.Label(new Rect(Screen.width * 0.5f - 120f, 20f, 240f, 24f), transientMessage, style);
        }

        private void ShowMessage(string message)
        {
            transientMessage = message;
            messageUntil = Time.unscaledTime + 2f;
        }
    }

    /// <summary>F3 cycles a global-coordinate preview of biome, cave and ore generation masks.</summary>
    public sealed class TerrainGenerationDebugOverlay : MonoBehaviour
    {
        private enum Mode : byte { Hidden, Biomes, Caves, Ores }
        private const int Width = 192;
        private const int Height = 96;
        private WorldData world;
        private Transform target;
        private Texture2D texture;
        private Mode mode;
        private float nextRefresh;

        public void Initialize(WorldData worldData, Transform trackedTarget)
        { world = worldData; target = trackedTarget; nextRefresh = 0f; }

        private void Update()
        {
            if (SimpleControlsMenu.BlocksGameplayInput) return;
            if (Input.GetKeyDown(KeyCode.F3)) { mode = (Mode)(((int)mode + 1) % 4); nextRefresh = 0f; }
            if (mode != Mode.Hidden && Time.unscaledTime >= nextRefresh)
            { Refresh(); nextRefresh = Time.unscaledTime + 0.25f; }
        }

        private void OnGUI()
        {
            if (mode == Mode.Hidden || texture == null) return;
            Rect panel = new(Screen.width - Width * 2 - 20, 20, Width * 2, Height * 2);
            GUI.Box(new Rect(panel.x - 6, panel.y - 6, panel.width + 12, panel.height + 34), GUIContent.none);
            GUI.DrawTexture(panel, texture, ScaleMode.StretchToFill, false);
            GUI.Label(new Rect(panel.x, panel.yMax + 2, panel.width, 22), $"F3: {mode} (coordenadas globais, 2 tiles/pixel)");
        }

        private void Refresh()
        {
            if (world == null || target == null) return;
            if (texture == null) texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            { name = "Terrain Generation Debug", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            int centerX = Mathf.FloorToInt(target.position.x);
            int centerY = Mathf.FloorToInt(target.position.y);
            for (int py = 0; py < Height; py++)
            for (int px = 0; px < Width; px++)
            {
                GenerationDebugSample sample = world.GetGenerationDebugSample(
                    centerX + (px - Width / 2) * 2, centerY + (py - Height / 2) * 2);
                texture.SetPixel(px, py, ResolveColor(sample));
            }
            texture.Apply(false, false);
        }

        private Color ResolveColor(GenerationDebugSample sample)
        {
            if (mode == Mode.Biomes) return sample.Biome switch
            {
                BiomeKind.Snow => new Color32(190, 226, 244, 255),
                BiomeKind.Desert => new Color32(224, 184, 82, 255),
                _ => new Color32(72, 157, 76, 255)
            };
            if (mode == Mode.Caves) return sample.Depth < 0 ? new Color32(88, 145, 190, 255) :
                sample.IsCave ? new Color32(245, 225, 118, 255) : new Color32(38, 42, 51, 255);
            if (sample.OreTileId == WorldConstants.CoalOreTileId) return new Color32(45, 48, 55, 255);
            if (sample.OreTileId == WorldConstants.CopperOreTileId) return new Color32(220, 105, 54, 255);
            if (sample.OreTileId == WorldConstants.IronOreTileId) return new Color32(186, 151, 128, 255);
            return sample.Depth < 0 ? new Color32(88, 145, 190, 255) : new Color32(100, 103, 112, 255);
        }

        private void OnDestroy() { if (texture != null) Destroy(texture); }
    }
}
