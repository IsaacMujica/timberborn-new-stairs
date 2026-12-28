using System.Collections.Generic;
using Timberborn.Common;
using Timberborn.Navigation;
using Timberborn.SingletonSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>Makes beavers follow the steps of our stairs. Every other path is left to the game.</summary>
    public sealed class StackStairsPath : IPathTransformer, ILoadableSingleton
    {
        private const int LongestLink = 4;

        private readonly StairsMap _map;
        private readonly NavMeshGroupService _groups;
        private int _walkGroup;

        public StackStairsPath(StairsMap map, NavMeshGroupService groups)
        {
            _map = map;
            _groups = groups;
        }

        public void Load()
        {
            _walkGroup = _groups.GetDefaultGroupId();
            Debug.Log("[NewStairs] ready");
        }

        public bool Transform(ref int index, ReadOnlyList<FlowFieldPathNode> path, List<PathCorner> corners)
        {
            if (_map.IsEmpty || index >= path.Count - 1)
            {
                return false;
            }
            var onSteps = index == 0 && StartOnSteps(ref index, path, corners);
            if (onSteps && index > 0)
            {
                return true;
            }
            var tile = Tile(path, index);
            var next = Tile(path, index + 1);
            var flight = _map.FlightBetween(tile, next);
            if (flight != null)
            {
                if (index == 0 && !onSteps)
                {
                    Add(corners, path[0].Position);
                }
                var up = next.z > tile.z;
                Follow(flight.Steps, up ? 0 : flight.Steps.Length - 1, up, corners);
                index = AfterClimb(index + 1, path);
                return true;
            }
            // the first and last positions are the beaver's own and its goal, so they stay
            if (index > 0 && _map.TryGetPlace(tile, out var place))
            {
                Add(corners, place);
                index++;
                return true;
            }
            return false;
        }

        /// <summary>A beaver can get a new route halfway up. It goes on from the step it stands on, not from the bottom.</summary>
        private bool StartOnSteps(ref int index, ReadOnlyList<FlowFieldPathNode> path, List<PathCorner> corners)
        {
            var start = path[0].Position;
            if (!TryFindFlight(start, path, out var flight, out var up, out var node))
            {
                return false;
            }
            Add(corners, start);
            flight.NearestStretch(start, out var stretch);
            Follow(flight.Steps, up ? stretch : stretch - 1, up, corners);
            index = AfterClimb(node, path);
            return true;
        }

        private bool TryFindFlight(Vector3 start, ReadOnlyList<FlowFieldPathNode> path, out Flight flight, out bool up, out int node)
        {
            flight = null;
            up = false;
            node = 0;
            var used = false;
            var nearest = float.PositiveInfinity;
            var tile = NavigationCoordinateSystem.WorldToGridInt(start);
            // close below a floor the position already counts as the floor's tile, so the piece below is asked too
            for (var below = 0; below < 2; below++)
            {
                var piece = _map.PieceAt(below == 0 ? tile : tile + Vector3Int.back);
                if (piece == null || (below == 1 && piece == _map.PieceAt(tile)))
                {
                    continue;
                }
                foreach (var candidate in piece.Flights)
                {
                    if (!candidate.Carries(start))
                    {
                        continue;
                    }
                    var distance = candidate.NearestStretch(start, out _);
                    var climbs = LeavesBy(candidate, path, out var candidateUp, out var candidateNode);
                    // two flights can share their first steps: the one the route climbs wins, then the nearest
                    if (flight == null || (climbs && !used) || (climbs == used && distance < nearest))
                    {
                        (flight, up, node, used, nearest) = (candidate, candidateUp, candidateNode, climbs, distance);
                    }
                }
            }
            return flight != null;
        }

        /// <summary>Whether the route goes on at the top or at the bottom of this flight, and from which node. True if the route uses this flight.</summary>
        private static bool LeavesBy(Flight flight, ReadOnlyList<FlowFieldPathNode> path, out bool up, out int node)
        {
            for (node = 0; node < path.Count && node <= LongestLink; node++)
            {
                var tile = Tile(path, node);
                if (tile != flight.Bottom && tile != flight.Top)
                {
                    continue;
                }
                up = tile == flight.Top;
                if (node < path.Count - 1 && Tile(path, node + 1) == (up ? flight.Bottom : flight.Top))
                {
                    up = !up;
                    node++;
                    return true;
                }
                return false;
            }
            // the route goes on beside this flight, on the floor of its first tile: under the steps, or on top just below the end
            up = Tile(path, 0).z == flight.Top.z;
            node = 0;
            return false;
        }

        /// <summary>The flight already ends on this tile, so it is skipped, unless the path ends there or another flight starts there.</summary>
        private int AfterClimb(int node, ReadOnlyList<FlowFieldPathNode> path) =>
            node < path.Count - 1 && _map.FlightBetween(Tile(path, node), Tile(path, node + 1)) == null ? node + 1 : node;

        private static Vector3Int Tile(ReadOnlyList<FlowFieldPathNode> path, int index) =>
            NavigationCoordinateSystem.WorldToGridInt(path[index].Position);

        private void Follow(Vector3[] steps, int first, bool up, List<PathCorner> corners)
        {
            for (var i = first; i >= 0 && i < steps.Length; i += up ? 1 : -1)
            {
                Add(corners, steps[i]);
            }
        }

        private void Add(List<PathCorner> corners, Vector3 position)
        {
            // one flight ends where the next begins
            if (corners.Count == 0 || (corners[corners.Count - 1].Position - position).sqrMagnitude > 1e-6f)
            {
                corners.Add(new PathCorner(position, 1f, _walkGroup));
            }
        }
    }
}
