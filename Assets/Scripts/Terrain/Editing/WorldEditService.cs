using System;

namespace FarmGame.Terrain.Editing
{
    /// <summary>Authoritative entry point for all player-authored terrain changes.</summary>
    public sealed class WorldEditService
    {
        private readonly WorldData world;
        private readonly TileRegistry registry;
        private TilePosition miningTarget;
        private TileLayer miningLayer;
        private float miningWork;
        private bool hasMiningTarget;

        public event Action<TileChangedEvent> TileChanged;
        public event Action<EditEffectEvent> EffectRequested;

        public WorldEditService(WorldData worldData, TileRegistry tileRegistry)
        {
            world = worldData ?? throw new ArgumentNullException(nameof(worldData));
            registry = tileRegistry != null ? tileRegistry : throw new ArgumentNullException(nameof(tileRegistry));
            registry.RebuildIndex();
        }

        public EditFailure ValidateMine(TilePosition position, TileLayer layer,
            PlayerEditContext context, MiningTool tool)
        {
            EditFailure common = ValidateCommon(position, context);
            if (common != EditFailure.None) return common;
            if (tool.Power <= 0f) return EditFailure.MissingTool;
            TileData tile = world.GetTile(position.X, position.Y);
            ushort id = GetLayer(tile, layer);
            if (id == WorldConstants.AirTileId) return EditFailure.NoTile;
            if ((tile.Flags & WorldConstants.BedrockFlag) != 0) return EditFailure.Bedrock;
            return registry.TryGet(id, out _) ? EditFailure.None : EditFailure.UnknownTile;
        }

        public EditResult AdvanceMining(TilePosition position, TileLayer layer, float deltaTime,
            PlayerEditContext context, MiningTool tool)
        {
            EditFailure failure = ValidateMine(position, layer, context, tool);
            if (failure != EditFailure.None)
            {
                CancelMining();
                return EditResult.Rejected(failure);
            }
            if (!hasMiningTarget || miningTarget != position || miningLayer != layer)
            {
                miningTarget = position;
                miningLayer = layer;
                miningWork = 0f;
                hasMiningTarget = true;
            }

            TileData before = world.GetTile(position.X, position.Y);
            ushort id = GetLayer(before, layer);
            TileDefinition definition = registry.GetRequired(id);
            float requiredWork = Math.Max(0.05f, definition.Hardness);
            miningWork += Math.Max(0f, deltaTime) * tool.Power;
            EffectRequested?.Invoke(new EditEffectEvent(position, EditEffectKind.MiningHit, id));
            if (miningWork < requiredWork) return EditResult.InProgress(miningWork / requiredWork);

            TileData after = SetLayer(before, layer, WorldConstants.AirTileId);
            CancelMining();
            if (!Apply(position, layer, before, after)) return EditResult.Rejected(EditFailure.NoTile);
            EffectRequested?.Invoke(new EditEffectEvent(position, EditEffectKind.TileMined, id));
            return EditResult.Success();
        }

        public EditFailure ValidatePlacement(TilePosition position, TileLayer layer, ushort tileId,
            PlayerEditContext context, IBlockInventory inventory)
        {
            EditFailure common = ValidateCommon(position, context);
            if (common != EditFailure.None) return common;
            if (tileId == WorldConstants.AirTileId || !registry.TryGet(tileId, out _)) return EditFailure.UnknownTile;
            TileData current = world.GetTile(position.X, position.Y);
            if (GetLayer(current, layer) != WorldConstants.AirTileId) return EditFailure.NoTile;
            if (layer == TileLayer.Foreground && context.ContainsTile(position)) return EditFailure.TileOccupied;
            if (!HasSupport(position, layer, current)) return EditFailure.NoSupport;
            if (inventory == null || inventory.Count(tileId) <= 0) return EditFailure.InventoryEmpty;
            return EditFailure.None;
        }

        public EditResult Place(TilePosition position, TileLayer layer, ushort tileId,
            PlayerEditContext context, IBlockInventory inventory)
        {
            EditFailure failure = ValidatePlacement(position, layer, tileId, context, inventory);
            if (failure != EditFailure.None) return EditResult.Rejected(failure);
            TileData before = world.GetTile(position.X, position.Y);
            TileData after = SetLayer(before, layer, tileId);
            if (!inventory.TryConsume(tileId)) return EditResult.Rejected(EditFailure.InventoryEmpty);
            if (!Apply(position, layer, before, after))
            {
                inventory.Add(tileId);
                return EditResult.Rejected(EditFailure.NoTile);
            }
            EffectRequested?.Invoke(new EditEffectEvent(position, EditEffectKind.TilePlaced, tileId));
            return EditResult.Success();
        }

        public void CancelMining()
        {
            hasMiningTarget = false;
            miningWork = 0f;
        }

        private EditFailure ValidateCommon(TilePosition position, PlayerEditContext context)
        {
            if (!context.IsInRange(position)) return EditFailure.OutOfRange;
            ChunkCoord coord = WorldCoordinates.ToChunkCoord(position.X, position.Y);
            if (!world.TryGetChunk(coord, out ChunkData chunk) || !chunk.IsGenerated)
                return EditFailure.ChunkUnavailable;
            return EditFailure.None;
        }

        private bool HasSupport(TilePosition position, TileLayer layer, TileData current)
        {
            if (layer == TileLayer.Foreground && current.BackgroundId != WorldConstants.AirTileId) return true;
            TilePosition[] neighbors =
            {
                new(position.X - 1, position.Y), new(position.X + 1, position.Y),
                new(position.X, position.Y - 1), new(position.X, position.Y + 1)
            };
            foreach (TilePosition neighbor in neighbors)
            {
                TileData tile = world.GetTile(neighbor.X, neighbor.Y);
                ushort id = layer == TileLayer.Foreground ? tile.ForegroundId : tile.BackgroundId;
                if (id != WorldConstants.AirTileId) return true;
                if (layer == TileLayer.Background && tile.ForegroundId != WorldConstants.AirTileId) return true;
            }
            return false;
        }

        private bool Apply(TilePosition position, TileLayer layer, TileData before, TileData after)
        {
            if (!world.ApplyEdit(position.X, position.Y, after)) return false;
            MarkBoundaryNeighbors(position);
            TileChanged?.Invoke(new TileChangedEvent(position, before, after, layer));
            return true;
        }

        private void MarkBoundaryNeighbors(TilePosition position)
        {
            ChunkCoord owner = WorldCoordinates.ToChunkCoord(position.X, position.Y);
            WorldCoordinates.ToLocal(position.X, position.Y, out int localX, out int localY);
            if (localX == 0) world.MarkExistingChunkDirty(new ChunkCoord(owner.X - 1, owner.Y));
            if (localX == WorldConstants.ChunkSize - 1) world.MarkExistingChunkDirty(new ChunkCoord(owner.X + 1, owner.Y));
            if (localY == 0) world.MarkExistingChunkDirty(new ChunkCoord(owner.X, owner.Y - 1));
            if (localY == WorldConstants.ChunkSize - 1) world.MarkExistingChunkDirty(new ChunkCoord(owner.X, owner.Y + 1));
        }

        private static ushort GetLayer(TileData tile, TileLayer layer) =>
            layer == TileLayer.Foreground ? tile.ForegroundId : tile.BackgroundId;

        private static TileData SetLayer(TileData tile, TileLayer layer, ushort id)
        {
            if (layer == TileLayer.Foreground) tile.ForegroundId = id;
            else tile.BackgroundId = id;
            return tile;
        }
    }
}
