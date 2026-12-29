using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockObjectModelSystem;
using Timberborn.BlockSystem;
using Timberborn.BlueprintSystem;
using Timberborn.TerrainSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>Marks the railing that is built on its own.</summary>
    public record EdgeRailingSpec : ComponentSpec;

    /// <summary>A railing that finds the edge: it closes every side of its tile where the platform or roof ends. Where nothing ends, it stands on the front side.</summary>
    public sealed class EdgeRailing : BaseComponent, IAwakableComponent, IModelUpdater, IPostPlacementChangeListener, IFinishedStateListener
    {
        private static readonly Vector3Int[] Sides = { Vector3Int.down, Vector3Int.left, Vector3Int.up, Vector3Int.right };
        private static readonly string[] Names = { "#RailFront", "#RailLeft", "#RailBack", "#RailRight" };

        private readonly IBlockService _blocks;
        private readonly StackableBlockService _stackable;
        private readonly ITerrainService _terrain;
        private readonly RailingRefresher _refresher;
        private BlockObject _blockObject;
        private Transform[] _models;

        public EdgeRailing(IBlockService blocks, StackableBlockService stackable, ITerrainService terrain, RailingRefresher refresher)
        {
            _blocks = blocks;
            _stackable = stackable;
            _terrain = terrain;
            _refresher = refresher;
        }

        public void Awake()
        {
            _blockObject = GetComponent<BlockObject>();
            _models = Array.ConvertAll(Names, name => Find(Transform, name));
            Show(side => side == 0);
        }

        public void OnEnterFinishedState()
        {
            _refresher.Add(_blockObject.Coordinates, this);
            UpdateModel();
        }

        public void OnExitFinishedState() => _refresher.Remove(_blockObject.Coordinates);

        public void OnPostPlacementChanged() => UpdateModel();

        public void UpdateModel()
        {
            if (!_blockObject.Positioned)
            {
                return;
            }
            var ends = Array.ConvertAll(Sides, side => IsDrop(_blockObject.TransformCoordinates(side)));
            var findsEdge = Array.IndexOf(ends, true) >= 0;
            Show(side => findsEdge ? ends[side] : side == 0);
        }

        private bool IsDrop(Vector3Int tile) =>
            !_blocks.Contains(tile) || (!_terrain.OnGround(tile) && !_terrain.Underground(tile) && !_stackable.IsStackableBlockAt(tile + Vector3Int.back) && _blocks.GetObjectsAt(tile).Count == 0);

        private void Show(Func<int, bool> isShown)
        {
            for (var side = 0; side < _models.Length; side++)
            {
                _models[side].gameObject.SetActive(isShown(side));
            }
        }

        private static Transform Find(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                var found = child.name == name ? child : Find(child, name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }
}
