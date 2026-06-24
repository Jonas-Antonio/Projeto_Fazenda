using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    [DisallowMultipleComponent]
    public sealed class ChunkStreamingController : MonoBehaviour
    {
        private readonly struct WorkItem
        {
            public readonly ChunkCoord Coord;
            public readonly float Priority;
            public WorkItem(ChunkCoord coord, float priority) { Coord = coord; Priority = priority; }
        }

        [Header("Radii (chunks)")]
        [SerializeField, Min(1)] private int loadRadius = 4;
        [SerializeField, Min(2)] private int unloadRadius = 6;
        [SerializeField, Min(3)] private int dataRetentionRadius = 8;
        [Header("Frame budget")]
        [SerializeField, Min(1)] private int generationsPerFrame = 1;
        [SerializeField, Min(1)] private int rendersPerFrame = 1;
        [SerializeField, Min(1)] private int unloadsPerFrame = 4;

        private readonly HashSet<ChunkCoord> desired = new();
        private readonly List<WorkItem> generationQueue = new();
        private readonly List<WorkItem> renderQueue = new();
        private readonly List<ChunkCoord> scratchCoords = new();
        private Transform player;
        private ChunkRenderer chunkRenderer;
        private WorldData world;
        private Vector3 previousPlayerPosition;
        private Vector2 movementDirection;
        private ChunkCoord center;
        private bool refreshRequested = true;
        private float lastGenerationMilliseconds;
        private float lastRenderMilliseconds;

        public int LoadRadius => loadRadius;
        public int UnloadRadius => unloadRadius;
        public int GenerationQueueCount => generationQueue.Count;
        public int RenderQueueCount => renderQueue.Count;
        public int DesiredChunkCount => desired.Count;
        public float LastGenerationMilliseconds => lastGenerationMilliseconds;
        public float LastRenderMilliseconds => lastRenderMilliseconds;
        public ChunkCoord Center => center;
        public WorldData World => world;

        public void Configure(int visibleRadius, int releaseRadius, int retainedDataRadius,
            int generationBudget = 1, int renderBudget = 1)
        {
            loadRadius = Mathf.Max(1, visibleRadius);
            unloadRadius = Mathf.Max(loadRadius + 1, releaseRadius);
            dataRetentionRadius = Mathf.Max(unloadRadius + 1, retainedDataRadius);
            generationsPerFrame = Mathf.Max(1, generationBudget);
            rendersPerFrame = Mathf.Max(1, renderBudget);
            refreshRequested = true;
        }

        public void Initialize(Transform playerTransform, ChunkRenderer renderer, WorldData worldData)
        {
            player = playerTransform != null ? playerTransform : throw new ArgumentNullException(nameof(playerTransform));
            chunkRenderer = renderer != null ? renderer : throw new ArgumentNullException(nameof(renderer));
            ResetWorld(worldData);
            previousPlayerPosition = player.position;
        }

        public void ResetWorld(WorldData worldData)
        {
            if (worldData == null) throw new ArgumentNullException(nameof(worldData));
            if (chunkRenderer != null) chunkRenderer.HideAll();
            world = worldData;
            if (chunkRenderer != null) chunkRenderer.SetWorld(world);
            desired.Clear();
            generationQueue.Clear();
            renderQueue.Clear();
            refreshRequested = true;
        }

        private void Update()
        {
            if (player == null || world == null || chunkRenderer == null) return;
            StreamStep(player.position);
        }

        public void StreamStep(Vector3 playerPosition)
        {
            Vector2 delta = playerPosition - previousPlayerPosition;
            if (delta.sqrMagnitude > 0.0001f) movementDirection = delta.normalized;
            previousPlayerPosition = playerPosition;
            ChunkCoord nextCenter = WorldCoordinates.ToChunkCoord(
                Mathf.FloorToInt(playerPosition.x), Mathf.FloorToInt(playerPosition.y));
            if (refreshRequested || nextCenter != center)
            {
                center = nextCenter;
                RebuildQueues();
                refreshRequested = false;
            }
            ReleaseDistantViews();
            ProcessGenerationQueue();
            ProcessRenderQueue();
            ReleaseDistantData();
        }

        private void RebuildQueues()
        {
            desired.Clear();
            generationQueue.Clear();
            renderQueue.Clear();
            int radiusSquared = loadRadius * loadRadius;
            for (int y = -loadRadius; y <= loadRadius; y++)
            for (int x = -loadRadius; x <= loadRadius; x++)
            {
                if (x * x + y * y > radiusSquared) continue;
                ChunkCoord coord = new(center.X + x, center.Y + y);
                desired.Add(coord);
                float priority = CalculatePriority(x, y);
                if (!world.TryGetChunk(coord, out ChunkData chunk) || !chunk.IsGenerated)
                    generationQueue.Add(new WorkItem(coord, priority));
                else if (!chunkRenderer.TryGetView(coord, out _))
                    renderQueue.Add(new WorkItem(coord, priority));
            }
            generationQueue.Sort(CompareWork);
            renderQueue.Sort(CompareWork);
        }

        private float CalculatePriority(int offsetX, int offsetY)
        {
            float distance = offsetX * offsetX + offsetY * offsetY;
            if (movementDirection.sqrMagnitude < 0.01f || distance < 0.01f) return distance;
            Vector2 towardChunk = new Vector2(offsetX, offsetY).normalized;
            return distance - Mathf.Max(0f, Vector2.Dot(movementDirection, towardChunk)) * loadRadius;
        }

        private static int CompareWork(WorkItem left, WorkItem right) => left.Priority.CompareTo(right.Priority);

        private void ProcessGenerationQueue()
        {
            lastGenerationMilliseconds = 0f;
            int processed = 0;
            while (processed < generationsPerFrame && generationQueue.Count > 0)
            {
                WorkItem item = PopFirst(generationQueue);
                if (!desired.Contains(item.Coord)) continue;
                long started = Stopwatch.GetTimestamp();
                ChunkData chunk = world.GetOrCreateChunkData(item.Coord);
                world.GenerateChunk(chunk);
                lastGenerationMilliseconds += ElapsedMilliseconds(started);
                if (!chunkRenderer.TryGetView(item.Coord, out _)) InsertSorted(renderQueue, item);
                processed++;
            }
        }

        private void ProcessRenderQueue()
        {
            lastRenderMilliseconds = 0f;
            int processed = 0;
            while (processed < rendersPerFrame && renderQueue.Count > 0)
            {
                WorkItem item = PopFirst(renderQueue);
                if (!desired.Contains(item.Coord) || chunkRenderer.TryGetView(item.Coord, out _)) continue;
                if (!world.TryGetChunk(item.Coord, out ChunkData chunk) || !chunk.IsGenerated) continue;
                long started = Stopwatch.GetTimestamp();
                ChunkView view = chunkRenderer.Show(chunk, false);
                view.SyncNow();
                lastRenderMilliseconds += ElapsedMilliseconds(started);
                processed++;
            }
        }

        private void ReleaseDistantViews()
        {
            int radiusSquared = unloadRadius * unloadRadius;
            int released = 0;
            foreach (ChunkCoord coord in world.LoadedCoords)
            {
                if (released >= unloadsPerFrame) break;
                int dx = coord.X - center.X;
                int dy = coord.Y - center.Y;
                if (dx * dx + dy * dy > radiusSquared && chunkRenderer.Hide(coord)) released++;
            }
        }

        private void ReleaseDistantData()
        {
            int radiusSquared = dataRetentionRadius * dataRetentionRadius;
            scratchCoords.Clear();
            foreach (ChunkCoord coord in world.LoadedCoords)
            {
                int dx = coord.X - center.X;
                int dy = coord.Y - center.Y;
                if (dx * dx + dy * dy > radiusSquared && !chunkRenderer.TryGetView(coord, out _))
                    scratchCoords.Add(coord);
            }
            for (int i = 0; i < scratchCoords.Count; i++) world.SaveAndReleaseChunk(scratchCoords[i]);
        }

        private static WorkItem PopFirst(List<WorkItem> queue)
        {
            WorkItem item = queue[0];
            queue.RemoveAt(0);
            return item;
        }

        private static void InsertSorted(List<WorkItem> queue, WorkItem item)
        {
            int index = queue.BinarySearch(item, WorkItemComparer.Instance);
            queue.Insert(index < 0 ? ~index : index, item);
        }

        private static float ElapsedMilliseconds(long start) =>
            (float)((Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency);

        private sealed class WorkItemComparer : IComparer<WorkItem>
        {
            public static readonly WorkItemComparer Instance = new();
            public int Compare(WorkItem x, WorkItem y) => CompareWork(x, y);
        }
    }
}
