using Timberborn.BaseComponentSystem;
using Timberborn.BlockObjectModelSystem;
using Timberborn.BlockSystem;
using Timberborn.BlueprintSystem;
using Timberborn.Navigation;
using Timberborn.PathSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>
    /// Marks the game's path. Only the path gets it (Path.optional.blueprint.json): the game allows one <see cref="IPathConnectionEnforcer"/> on a building
    /// and stops with an error at two. The Gate brings its own, and buildings of other mods may too.
    /// </summary>
    public record NewStairsOpenPathSpec : ComponentSpec;

    /// <summary>
    /// Opens the railing of the game's path towards the top floor of our stairs. No path object lies on that floor,
    /// so the game took it for a drop and closed the railing across the way.
    /// </summary>
    public sealed class OpenToStairs : BaseComponent, IAwakableComponent, IPathConnectionEnforcer
    {
        private readonly StairsFinder _finder;
        private readonly INavMeshService _ways;
        private BlockObject _blockObject;

        public OpenToStairs(StairsFinder finder, INavMeshService ways)
        {
            _finder = finder;
            _ways = ways;
        }

        public void Awake() => _blockObject = GetComponent<BlockObject>();

        public bool CanConnectPath(Vector3Int origin, Vector3Int target)
        {
            // the game asks the first object only, so what stands on the other tile is asked from here
            var other = _finder.OtherEnforcerAt(origin == _blockObject.Coordinates ? target : origin);
            return other?.CanConnectPath(origin, target)
                   ?? (_ways.AreConnectedRoadPreview(origin, target) && _finder.IsOurFloor(target));
        }

        public void Refresh() => GetComponent<BlockObjectModelController>()?.UpdateModel();
    }
}
