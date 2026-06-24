using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmGame.Terrain.Rendering
{
    [DisallowMultipleComponent]
    public sealed class ChunkView : MonoBehaviour
    {
        private static readonly ProfilerMarker FullSyncMarker = new("Terrain.ChunkView.FullSync");
        private static readonly ProfilerMarker LocalSyncMarker = new("Terrain.ChunkView.LocalSync");

        private readonly HashSet<Vector2Int> pendingCells = new();
        private ChunkData data;
        private TerrainTilePalette palette;
        private WorldData world;
        private Tilemap foreground;
        private Tilemap background;
        private bool fullSyncRequested;

        public ChunkData Data => data;
        public Tilemap Foreground => foreground;
        public Tilemap Background => background;

        public void Initialize(TerrainTilePalette tilePalette)
        {
            palette = tilePalette ?? throw new ArgumentNullException(nameof(tilePalette));
            EnsureTilemaps();
        }

        public void SetWorld(WorldData worldData)
        {
            if (world == worldData) return;
            if (world != null) world.TileEdited -= OnWorldTileEdited;
            world = worldData;
            if (world != null) world.TileEdited += OnWorldTileEdited;
            if (data != null) RequestFullRebuild();
        }

        public void Bind(ChunkData chunk, bool syncImmediately = true)
        {
            if (chunk == null) throw new ArgumentNullException(nameof(chunk));
            if (palette == null) throw new InvalidOperationException("Initialize the view before binding it.");
            Unbind();
            data = chunk;
            data.TileChanged += OnTileChanged;
            transform.position = new Vector3(
                chunk.Coord.X * WorldConstants.ChunkSize,
                chunk.Coord.Y * WorldConstants.ChunkSize,
                0f);
            name = $"Chunk {chunk.Coord}";
            RequestFullRebuild();
            if (syncImmediately) SyncNow();
        }

        public void Unbind()
        {
            if (data != null) data.TileChanged -= OnTileChanged;
            data = null;
            pendingCells.Clear();
            fullSyncRequested = false;
            if (foreground != null) foreground.ClearAllTiles();
            if (background != null) background.ClearAllTiles();
        }

        /// <summary>Explicit fallback for palette changes or a newly associated view.</summary>
        public void RequestFullRebuild()
        {
            if (data != null) fullSyncRequested = true;
        }

        public void SyncNow()
        {
            if (data == null) return;
            if (fullSyncRequested) FullSync();
            else if (pendingCells.Count > 0) LocalSync();
        }

        private void LateUpdate() => SyncNow();

        private void OnDestroy()
        {
            Unbind();
            if (world != null) world.TileEdited -= OnWorldTileEdited;
        }

        private void OnTileChanged(ChunkData changedChunk, int localX, int localY)
        {
            if (changedChunk == data) QueueNeighborhood(localX, localY);
        }

        private void OnWorldTileEdited(int globalX, int globalY)
        {
            if (data == null) return;
            int originX = data.Coord.X * WorldConstants.ChunkSize;
            int originY = data.Coord.Y * WorldConstants.ChunkSize;
            QueueNeighborhood(globalX - originX, globalY - originY);
        }

        private void QueueNeighborhood(int localX, int localY)
        {
            int size = WorldConstants.ChunkSize;
            for (int y = localY - 1; y <= localY + 1; y++)
            for (int x = localX - 1; x <= localX + 1; x++)
                if ((uint)x < size && (uint)y < size) pendingCells.Add(new Vector2Int(x, y));
        }

        public void RequestBorderRefresh()
        {
            int last = WorldConstants.ChunkSize - 1;
            for (int i = 0; i <= last; i++)
            {
                pendingCells.Add(new Vector2Int(i, 0));
                pendingCells.Add(new Vector2Int(i, last));
                pendingCells.Add(new Vector2Int(0, i));
                pendingCells.Add(new Vector2Int(last, i));
            }
        }

        private void FullSync()
        {
            using (FullSyncMarker.Auto())
            {
                int size = WorldConstants.ChunkSize;
                BoundsInt bounds = new(0, 0, 0, size, size, 1);
                TileBase[] foregroundTiles = new TileBase[size * size];
                TileBase[] backgroundTiles = new TileBase[size * size];
                uint revision = data.Revision;

                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    TileData tile = data.GetTile(x, y);
                    int index = x + y * size;
                    foregroundTiles[index] = Resolve(tile.ForegroundId, x, y, TerrainVisualLayer.Foreground);
                    backgroundTiles[index] = Resolve(tile.BackgroundId, x, y, TerrainVisualLayer.Background);
                }

                foreground.SetTilesBlock(bounds, foregroundTiles);
                background.SetTilesBlock(bounds, backgroundTiles);
                pendingCells.Clear();
                fullSyncRequested = false;
                if (data.Revision == revision) data.MarkClean();
            }
        }

        private void LocalSync()
        {
            using (LocalSyncMarker.Auto())
            {
                uint revision = data.Revision;
                foreach (Vector2Int cell in pendingCells)
                {
                    TileData tile = data.GetTile(cell.x, cell.y);
                    Vector3Int position = new(cell.x, cell.y, 0);
                    foreground.SetTile(position, Resolve(tile.ForegroundId, cell.x, cell.y, TerrainVisualLayer.Foreground));
                    background.SetTile(position, Resolve(tile.BackgroundId, cell.x, cell.y, TerrainVisualLayer.Background));
                }
                pendingCells.Clear();
                if (data.Revision == revision) data.MarkClean();
            }
        }

        private TileBase Resolve(ushort id, int localX, int localY, TerrainVisualLayer layer)
        {
            if (id == WorldConstants.AirTileId) return null;
            int globalX = data.Coord.X * WorldConstants.ChunkSize + localX;
            int globalY = data.Coord.Y * WorldConstants.ChunkSize + localY;
            byte mask = world != null ? TerrainAutotile.GetMask(world, globalX, globalY, id, layer) : (byte)0;
            byte variation = world != null ? TerrainAutotile.GetVariation(world.Seed, globalX, globalY, id, layer) : (byte)0;
            return palette.Resolve(id, mask, variation, layer);
        }

        private void EnsureTilemaps()
        {
            if (foreground != null && background != null) return;
            Grid grid = GetComponent<Grid>();
            if (grid == null) grid = gameObject.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
            background = CreateLayer("Background", -1);
            foreground = CreateLayer("Foreground", 0);
        }

        private Tilemap CreateLayer(string layerName, int sortingOrder)
        {
            Transform existing = transform.Find(layerName);
            GameObject layer = existing != null ? existing.gameObject : new GameObject(layerName);
            layer.transform.SetParent(transform, false);
            Tilemap tilemap = layer.GetComponent<Tilemap>();
            if (tilemap == null) tilemap = layer.AddComponent<Tilemap>();
            TilemapRenderer renderer = layer.GetComponent<TilemapRenderer>();
            if (renderer == null) renderer = layer.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            if (layerName == "Foreground") EnsureChunkCollision(layer);
            return tilemap;
        }

        private static void EnsureChunkCollision(GameObject layer)
        {
            Rigidbody2D body = layer.GetComponent<Rigidbody2D>();
            if (body == null) body = layer.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            body.simulated = true;

            CompositeCollider2D composite = layer.GetComponent<CompositeCollider2D>();
            if (composite == null) composite = layer.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;

            TilemapCollider2D tilemapCollider = layer.GetComponent<TilemapCollider2D>();
            if (tilemapCollider == null) tilemapCollider = layer.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            tilemapCollider.extrusionFactor = 0.01f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.8f);
            Vector3 center = transform.position + Vector3.one * (WorldConstants.ChunkSize * 0.5f);
            center.z = 0f;
            Gizmos.DrawWireCube(center, new Vector3(WorldConstants.ChunkSize, WorldConstants.ChunkSize, 0f));
#if UNITY_EDITOR
            if (data != null) UnityEditor.Handles.Label(transform.position + Vector3.up, $"Chunk {data.Coord}");
#endif
        }
    }
}
