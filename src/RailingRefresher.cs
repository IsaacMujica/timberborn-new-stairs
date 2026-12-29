using System.Collections.Generic;
using Timberborn.BlockSystem;
using Timberborn.SingletonSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>Railings look for the edge again when something beside them is built or goes. The game tells them only about their own level, not about the floor next to them.</summary>
    public sealed class RailingRefresher : ILoadableSingleton
    {
        private static readonly Vector3Int[] Sides = { Vector3Int.down, Vector3Int.left, Vector3Int.up, Vector3Int.right };

        private readonly EventBus _events;
        private readonly Dictionary<Vector3Int, EdgeRailing> _railings = new Dictionary<Vector3Int, EdgeRailing>();

        public RailingRefresher(EventBus events) => _events = events;

        public void Load() => _events.Register(this);

        public void Add(Vector3Int tile, EdgeRailing railing) => _railings[tile] = railing;

        public void Remove(Vector3Int tile) => _railings.Remove(tile);

        [OnEvent]
        public void OnBlockObjectSet(BlockObjectSetEvent change) => Refresh(change.BlockObject);

        [OnEvent]
        public void OnBlockObjectUnset(BlockObjectUnsetEvent change) => Refresh(change.BlockObject);

        private void Refresh(BlockObject changed)
        {
            if (_railings.Count == 0)
            {
                return;
            }
            foreach (var block in changed.PositionedBlocks.GetAllBlocks())
            {
                foreach (var side in Sides)
                {
                    Refresh(block.Coordinates + side);
                    Refresh(block.Coordinates + side + Vector3Int.forward);
                }
            }
        }

        private void Refresh(Vector3Int tile)
        {
            if (_railings.TryGetValue(tile, out var railing))
            {
                railing.UpdateModel();
            }
        }
    }
}
