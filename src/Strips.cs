using System.Collections.Generic;
using UnityEngine;

namespace NewStairs
{
    /// <summary>The pieces of road line over our stairs, joined where two of them meet on a tile. A point is a position and, last, the distance from the district centre.</summary>
    public sealed class Strips
    {
        private readonly List<Strip> _strips = new List<Strip>();

        public int Count => _strips.Count;

        public void AddFlight(Flight flight, RoadLine.Stop bottom, RoadLine.Stop top)
        {
            var points = new List<Vector4> { At(bottom.Place, bottom.Distance) };
            var length = 0f;
            var steps = flight.Steps;
            for (var i = 1; i < steps.Length; i++)
            {
                length += (steps[i] - steps[i - 1]).magnitude;
            }
            var along = 0f;
            for (var i = 0; i < steps.Length; i++)
            {
                along += i > 0 ? (steps[i] - steps[i - 1]).magnitude : 0f;
                Add(points, At(steps[i], Mathf.Lerp(bottom.Distance, top.Distance, along / length)));
            }
            Add(points, At(top.Place, top.Distance));
            _strips.Add(new Strip(points, flight.Bottom, flight.Top));
        }

        public void AddEdge(Vector3Int tile, RoadLine.Stop stop, Vector3 edge) =>
            _strips.Add(new Strip(new List<Vector4> { At(stop.Place, stop.Distance), At(edge, stop.Distance) }, tile, null));

        public void AddFloor(Vector3Int tile, RoadLine.Stop stop, Vector3Int next, RoadLine.Stop other) =>
            _strips.Add(new Strip(new List<Vector4> { At(stop.Place, stop.Distance), At(other.Place, other.Distance) }, tile, next));

        /// <summary>Two pieces that end on the same tile become one, so the line bends there instead of breaking. Flights come first in the list, so they are joined first.</summary>
        public List<List<Vector4>> Join()
        {
            var open = new Dictionary<Vector3Int, Strip>();
            var full = new HashSet<Vector3Int>();
            foreach (var added in _strips)
            {
                var strip = added;
                foreach (var tile in new[] { strip.Start, strip.End })
                {
                    if (!tile.HasValue || full.Contains(tile.Value))
                    {
                        continue;
                    }
                    if (!open.TryGetValue(tile.Value, out var other) || other.Root() == strip.Root())
                    {
                        open[tile.Value] = strip;
                        continue;
                    }
                    other.Root().Take(strip.Root(), tile.Value);
                    full.Add(tile.Value);
                }
            }
            var lines = new List<List<Vector4>>();
            foreach (var strip in _strips)
            {
                if (strip.Root() == strip)
                {
                    lines.Add(strip.Points);
                }
            }
            return lines;
        }

        private static Vector4 At(Vector3 position, float distance) => new Vector4(position.x, position.y, position.z, distance);

        private static void Add(List<Vector4> points, Vector4 point)
        {
            if (((Vector3)(points[points.Count - 1] - point)).sqrMagnitude > 1e-4f)
            {
                points.Add(point);
            }
        }

        private sealed class Strip
        {
            private Strip _root;

            public Strip(List<Vector4> points, Vector3Int start, Vector3Int? end)
            {
                Points = points;
                Start = start;
                End = end;
            }

            public List<Vector4> Points { get; }
            public Vector3Int? Start { get; private set; }
            public Vector3Int? End { get; private set; }

            public Strip Root()
            {
                var strip = this;
                while (strip._root != null)
                {
                    strip = strip._root;
                }
                return strip;
            }

            public void Take(Strip other, Vector3Int tile)
            {
                if (End != tile)
                {
                    Turn();
                }
                if (other.Start != tile)
                {
                    other.Turn();
                }
                for (var i = 0; i < other.Points.Count; i++)
                {
                    Add(Points, other.Points[i]);
                }
                End = other.End;
                other._root = this;
            }

            private void Turn()
            {
                Points.Reverse();
                (Start, End) = (End, Start);
            }
        }
    }
}
