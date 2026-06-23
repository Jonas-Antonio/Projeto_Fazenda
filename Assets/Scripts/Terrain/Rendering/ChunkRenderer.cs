using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    [DisallowMultipleComponent]
    public sealed class ChunkRenderer : MonoBehaviour
    {
        [SerializeField] private TileRegistry registry;
        private readonly Dictionary<ChunkCoord, ChunkView> views = new();
        private readonly Stack<ChunkView> pool = new();
        private TerrainTilePalette palette;

        public int ActiveViewCount => views.Count;
        public int PooledViewCount => pool.Count;
        public int TotalViewCount => views.Count + pool.Count;

        public void Configure(TileRegistry tileRegistry) => registry = tileRegistry;

        public void Initialize(TileRegistry tileRegistry)
        {
            if (tileRegistry == null) throw new ArgumentNullException(nameof(tileRegistry));
            if (palette != null) throw new InvalidOperationException("ChunkRenderer is already initialized.");
            registry = tileRegistry;
            palette = new TerrainTilePalette(registry);
        }

        public ChunkView Show(ChunkData chunk, bool syncImmediately = true)
        {
            EnsureInitialized();
            if (views.TryGetValue(chunk.Coord, out ChunkView current))
            {
                if (current.Data != chunk) current.Bind(chunk, syncImmediately);
                return current;
            }
            ChunkView view = pool.Count > 0 ? pool.Pop() : CreateView();
            view.gameObject.SetActive(true);
            view.Bind(chunk, syncImmediately);
            views.Add(chunk.Coord, view);
            return view;
        }

        public bool Hide(ChunkCoord coord)
        {
            if (!views.Remove(coord, out ChunkView view)) return false;
            view.Unbind();
            view.gameObject.SetActive(false);
            pool.Push(view);
            return true;
        }

        public bool TryGetView(ChunkCoord coord, out ChunkView view) => views.TryGetValue(coord, out view);

        public void HideAll()
        {
            if (views.Count == 0) return;
            ChunkCoord[] coords = new ChunkCoord[views.Count];
            views.Keys.CopyTo(coords, 0);
            for (int i = 0; i < coords.Length; i++) Hide(coords[i]);
        }

        private ChunkView CreateView()
        {
            GameObject instance = new("Chunk View");
            instance.transform.SetParent(transform, false);
            ChunkView view = instance.AddComponent<ChunkView>();
            view.Initialize(palette);
            return view;
        }

        private void EnsureInitialized()
        {
            if (palette == null) Initialize(registry);
        }

        private void OnDestroy()
        {
            foreach (ChunkView view in views.Values)
                if (view != null) Destroy(view.gameObject);
            views.Clear();
            while (pool.Count > 0)
            {
                ChunkView view = pool.Pop();
                if (view != null) Destroy(view.gameObject);
            }
            palette?.Dispose();
            palette = null;
        }
    }
}
