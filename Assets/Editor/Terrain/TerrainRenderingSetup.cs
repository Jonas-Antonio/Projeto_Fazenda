using System;
using Stopwatch = System.Diagnostics.Stopwatch;
using FarmGame.Terrain.Rendering;
using FarmGame.Terrain.Editing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace FarmGame.Terrain.Editor
{
    public static class TerrainRenderingSetup
    {
        private const string RegistryPath = "Assets/Data/Terrain/DefaultTileRegistry.asset";
        private const string ScenePath = "Assets/Scenes/TerrainRenderingSandbox.unity";

        [MenuItem("Tools/Farm Game/Terrain/Create Rendering Sandbox")]
        public static void CreateSandbox()
        {
            TileRegistry registry = AssetDatabase.LoadAssetAtPath<TileRegistry>(RegistryPath);
            if (registry == null) throw new InvalidOperationException($"Missing tile registry at {RegistryPath}.");
            registry.RebuildIndex();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "TerrainRenderingSandbox";

            GameObject cameraObject = new("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 9f;
            camera.backgroundColor = new Color(0.28f, 0.55f, 0.78f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            cameraObject.transform.position = new Vector3(0f, 5f, -10f);

            GameObject terrain = new("Terrain Rendering Demo");
            ChunkRenderer chunkRenderer = terrain.AddComponent<ChunkRenderer>();
            TerrainRenderingDemo demo = terrain.AddComponent<TerrainRenderingDemo>();
            chunkRenderer.Configure(registry);
            demo.Configure(registry);
            EditorUtility.SetDirty(demo);
            EditorUtility.SetDirty(chunkRenderer);
            EditorSceneManager.MarkSceneDirty(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Created {ScenePath}. Enter Play Mode to see six aligned chunks and localized runtime edits.");
        }

        [MenuItem("Tools/Farm Game/Terrain/Run Rendering Self-Test")]
        public static void RunRenderingSelfTest()
        {
            TileRegistry registry = AssetDatabase.LoadAssetAtPath<TileRegistry>(RegistryPath);
            if (registry == null) throw new InvalidOperationException("Default tile registry is missing.");

            TileData original = new(1, 2);
            ChunkData negative = new(new ChunkCoord(-1, -1));
            negative.SetTile(0, 0, original);
            negative.SetTile(63, 63, new TileData(2, 1));

            GameObject root = new("Rendering Self-Test");
            double fullSyncMilliseconds = 0d;
            double localSyncMilliseconds = 0d;
            try
            {
                ChunkRenderer renderer = root.AddComponent<ChunkRenderer>();
                renderer.Initialize(registry);
                long fullSyncStart = Stopwatch.GetTimestamp();
                ChunkView view = renderer.Show(negative);
                fullSyncMilliseconds = ElapsedMilliseconds(fullSyncStart);

                Require(view.transform.position == new Vector3(-64f, -64f, 0f), "Negative chunk was positioned incorrectly.");
                Require(view.Foreground.GetTile(new Vector3Int(0, 0, 0)) != null, "Foreground was not rendered.");
                Require(view.Foreground.GetComponent<TilemapCollider2D>() != null, "Foreground has no collision component.");
                Require(view.Foreground.GetComponent<CompositeCollider2D>() != null, "Chunk collision is not consolidated by a CompositeCollider2D.");
                Require(view.Background.GetTile(new Vector3Int(0, 0, 0)) != null, "Background was not rendered.");
                Require(negative.GetTile(0, 0) == original, "Rendering modified ChunkData.");

                TileBase untouched = view.Foreground.GetTile(new Vector3Int(63, 63, 0));
                negative.SetTile(0, 0, new TileData(3, 2));
                long localSyncStart = Stopwatch.GetTimestamp();
                view.SyncNow();
                localSyncMilliseconds = ElapsedMilliseconds(localSyncStart);
                Require(view.Foreground.GetTile(new Vector3Int(0, 0, 0)) != null, "Localized foreground update failed.");
                Require(view.Foreground.GetTile(new Vector3Int(63, 63, 0)) == untouched, "Localized update changed an unrelated cell.");
                Require(!negative.IsDirty, "A synchronized chunk remained dirty.");

                ChunkData neighbor = new(new ChunkCoord(0, -1));
                neighbor.SetTile(0, 0, new TileData(1));
                ChunkView neighborView = renderer.Show(neighbor);
                Require(neighborView.transform.position.x - view.transform.position.x == WorldConstants.ChunkSize, "Neighbor chunks contain a gap or overlap.");
                Require(renderer.Hide(negative.Coord), "View release failed.");
                Require(renderer.ActiveViewCount == 1, "Released view remained active.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            Debug.Log($"Terrain rendering self-test passed. Full chunk sync: {fullSyncMilliseconds:F3} ms; one-cell sync: {localSyncMilliseconds:F3} ms. Layers, negative placement, pooling and data authority are valid.");
        }

        [MenuItem("Tools/Farm Game/Terrain/Run Streaming Self-Test")]
        public static void RunStreamingSelfTest()
        {
            TileRegistry registry = AssetDatabase.LoadAssetAtPath<TileRegistry>(RegistryPath);
            if (registry == null) throw new InvalidOperationException("Default tile registry is missing.");

            GameObject root = new("Streaming Self-Test");
            GameObject player = new("Streaming Test Player");
            try
            {
                ChunkRenderer renderer = root.AddComponent<ChunkRenderer>();
                renderer.Initialize(registry);
                ChunkStreamingController streaming = root.AddComponent<ChunkStreamingController>();
                streaming.Configure(2, 3, 4, 1, 1);
                WorldData world = new(12345);
                streaming.Initialize(player.transform, renderer, world);

                StepUntilSettled(streaming, player.transform, new Vector3(-1f, 0f), 40);
                Require(streaming.Center == new ChunkCoord(-1, 0), "Negative world position selected the wrong chunk.");
                Require(renderer.ActiveViewCount == streaming.DesiredChunkCount, "Initial streaming set did not settle.");

                ChunkCoord modifiedCoord = streaming.Center;
                ChunkData modified = world.GetOrCreateChunk(modifiedCoord);
                modified.SetTile(0, 63, new TileData(WorldConstants.StoneTileId));
                StepUntilSettled(streaming, player.transform, new Vector3(WorldConstants.ChunkSize * 20f, 0f), 60);
                Require(world.TryGetChunk(modifiedCoord, out ChunkData retained) && retained.HasPlayerChanges,
                    "A modified chunk was discarded after releasing its view.");
                Require(renderer.ActiveViewCount == streaming.DesiredChunkCount, "Views did not settle after teleport.");
                int allocatedAfterFirstTeleport = renderer.TotalViewCount;

                StepUntilSettled(streaming, player.transform, new Vector3(-WorldConstants.ChunkSize * 20f, 0f), 60);
                Require(renderer.TotalViewCount <= allocatedAfterFirstTeleport + 4,
                    "Repeated teleport caused unbounded ChunkView allocation.");
                Require(streaming.GenerationQueueCount == 0 && streaming.RenderQueueCount == 0,
                    "Streaming queues retained obsolete work.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(player);
                UnityEngine.Object.DestroyImmediate(root);
            }

            Debug.Log("Terrain streaming self-test passed: budgets, teleport cancellation, negative coordinates, view pooling and modified-data retention are valid.");
        }

        public static void BuildAndTestBatch()
        {
            CreateSandbox();
            TerrainCoreSelfTest.Run();
            RunRenderingSelfTest();
            RunStreamingSelfTest();
            RunEditingSelfTest();
            RunCreativeModeSelfTest();
        }

        [MenuItem("Tools/Farm Game/Terrain/Run Creative Mode Self-Test")]
        public static void RunCreativeModeSelfTest()
        {
            GameObject playerObject = new("Creative Mode Test Player");
            GameObject controllerObject = new("Creative Mode Test Controller");
            try
            {
                Rigidbody2D body = playerObject.AddComponent<Rigidbody2D>();
                body.gravityScale = 3.2f;
                BoxCollider2D collider = playerObject.AddComponent<BoxCollider2D>();
                TerrainSandboxPlayer player = playerObject.AddComponent<TerrainSandboxPlayer>();
                player.ConfigureCreative(14f, 3f);
                player.SetCreativeMode(true, Vector2.zero);
                Require(player.IsCreativeMode && body.bodyType == RigidbodyType2D.Kinematic && body.gravityScale == 0f && !collider.enabled,
                    "Creative mode did not enable flight and noclip.");

                WorldData world = new(12345);
                CreativeModeController controller = controllerObject.AddComponent<CreativeModeController>();
                controller.Initialize(player, world, null);
                player.Teleport(new Vector2(15.5f, -100f));
                controller.ReturnToSurface();
                Require(Mathf.Abs(player.transform.position.y - (world.GetSurfaceHeight(15) + 4f)) < 0.01f,
                    "Creative surface return selected the wrong height.");

                player.SetCreativeMode(false, new Vector2(15.5f, world.GetSurfaceHeight(15) + 4f));
                Require(!player.IsCreativeMode && body.bodyType == RigidbodyType2D.Dynamic &&
                    Mathf.Abs(body.gravityScale - 3.2f) < 0.001f && collider.enabled,
                    "Leaving creative mode did not restore normal physics.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(controllerObject);
                UnityEngine.Object.DestroyImmediate(playerObject);
            }
            Debug.Log("Creative mode self-test passed: flight, noclip, surface return and physics restoration are valid.");
        }

        [MenuItem("Tools/Farm Game/Terrain/Run Editing Self-Test")]
        public static void RunEditingSelfTest()
        {
            TileRegistry registry = AssetDatabase.LoadAssetAtPath<TileRegistry>(RegistryPath);
            if (registry == null) throw new InvalidOperationException("Default tile registry is missing.");
            WorldData world = new(12345);
            WorldEditService edits = new(world, registry);
            PlayerEditContext nearby = new(63.5f, 100.5f, 80f, -1000f, -1000f, -999f, -999f);
            MiningTool tool = new(10f);
            TemporaryBlockInventory inventory = new();
            inventory.Add(WorldConstants.DirtTileId, 200);
            inventory.Add(WorldConstants.StoneTileId, 200);

            PrepareTile(world, 10, 100, new TileData(WorldConstants.StoneTileId));
            TileChangedEvent observed = default;
            int eventCount = 0;
            edits.TileChanged += change => { observed = change; eventCount++; };
            EditResult mining = edits.AdvanceMining(new TilePosition(10, 100), TileLayer.Foreground, 1f, nearby, tool);
            Require(mining.Succeeded && world.GetTile(10, 100).ForegroundId == WorldConstants.AirTileId,
                "Hardness-based mining did not remove the foreground tile.");
            Require(eventCount == 1 && observed.Position == new TilePosition(10, 100) &&
                observed.Previous.ForegroundId == WorldConstants.StoneTileId && observed.Current.ForegroundId == WorldConstants.AirTileId,
                "TileChanged did not include the position and before/after states.");

            PrepareTile(world, 62, 100, new TileData(WorldConstants.StoneTileId));
            ChunkData left = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(63, 100));
            ChunkData right = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(64, 100));
            left.MarkClean();
            right.MarkClean();
            Require(edits.Place(new TilePosition(63, 100), TileLayer.Foreground, WorldConstants.DirtTileId, nearby, inventory).Succeeded,
                "Placement at the right chunk edge failed.");
            Require(right.IsDirty, "Editing a chunk edge did not dirty its loaded neighbor.");
            right.MarkClean();
            Require(edits.Place(new TilePosition(64, 100), TileLayer.Foreground, WorldConstants.StoneTileId, nearby, inventory).Succeeded,
                "Placement at the left chunk edge failed.");
            Require(left.IsDirty, "Editing the opposite side of a chunk boundary did not dirty its neighbor.");

            PlayerEditContext farAway = new(0f, 0f, 2f, -1f, -1f, 1f, 1f);
            Require(edits.ValidateMine(new TilePosition(63, 100), TileLayer.Foreground, farAway, tool) == EditFailure.OutOfRange,
                "Out-of-range editing was accepted.");
            PrepareTile(world, 20, 99, new TileData(WorldConstants.StoneTileId));
            PlayerEditContext occupied = new(20.5f, 100.5f, 3f, 20.1f, 100.1f, 20.9f, 100.9f);
            Require(edits.ValidatePlacement(new TilePosition(20, 100), TileLayer.Foreground, WorldConstants.DirtTileId, occupied, inventory) == EditFailure.TileOccupied,
                "Placement intersecting the player was accepted.");

            PrepareTile(world, 30, 100, new TileData(WorldConstants.StoneTileId));
            for (int i = 0; i < 100; i++)
            {
                TilePosition position = new(31, 100);
                EditResult placed = edits.Place(position, TileLayer.Foreground, WorldConstants.DirtTileId, nearby, inventory);
                Require(placed.Succeeded, "Rapid placement failed.");
                EditResult mined = edits.AdvanceMining(position, TileLayer.Foreground, 1f, nearby, tool);
                Require(mined.Succeeded, "Rapid mining failed.");
            }

            Debug.Log("Terrain editing self-test passed: mining, placement, events, reach, occupancy, boundaries, dirty propagation and rapid edits are valid.");
        }

        private static void PrepareTile(WorldData world, int globalX, int globalY, TileData tile)
        {
            ChunkData chunk = world.GetOrCreateChunk(WorldCoordinates.ToChunkCoord(globalX, globalY));
            WorldCoordinates.ToLocal(globalX, globalY, out int localX, out int localY);
            chunk.SetTile(localX, localY, tile);
        }

        private static void StepUntilSettled(ChunkStreamingController streaming, Transform player, Vector3 position, int frames)
        {
            player.position = position;
            for (int i = 0; i < frames; i++) streaming.StreamStep(position);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static double ElapsedMilliseconds(long startTimestamp) =>
            (Stopwatch.GetTimestamp() - startTimestamp) * 1000d / Stopwatch.Frequency;
    }
}
