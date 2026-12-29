using System.Collections.Generic;
using Timberborn.BlockSystem;
using Timberborn.Navigation;
using UnityEngine;

namespace NewStairs
{
    /// <summary>Paths beside a top floor look again at their railing once the ways have changed. The game does this only for what stands at the level of the piece itself.</summary>
    public sealed class PathRefresher : ISingletonPreviewNavMeshListener
    {
        private readonly IBlockService _blocks;
        private readonly HashSet<Vector3Int> _waiting = new HashSet<Vector3Int>();

        public PathRefresher(IBlockService blocks) => _blocks = blocks;

        public void Add(Vector3Int tile) => _waiting.Add(tile);

        public void OnPreviewNavMeshUpdated(NavMeshUpdate navMeshUpdate)
        {
            if (_waiting.Count == 0)
            {
                return;
            }
            foreach (var tile in _waiting)
            {
                Refresh(tile);
            }
            _waiting.Clear();
        }

        public void Refresh(Vector3Int tile) => _blocks.GetFirstObjectWithComponentAt<OpenToStairs>(tile)?.Refresh();
    }
}
