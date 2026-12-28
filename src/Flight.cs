using UnityEngine;

namespace NewStairs
{
    /// <summary>One way up of a finished piece, in the world. It never changes, so path building may read it from any thread.</summary>
    public sealed class Flight
    {
        public Flight(Vector3Int bottom, Vector3Int top, Vector3[] steps)
        {
            Bottom = bottom;
            Top = top;
            Steps = steps;
        }

        public Vector3Int Bottom { get; }
        public Vector3Int Top { get; }
        public Vector3[] Steps { get; }

        /// <summary>True when a beaver at this position is on its way along the steps, not at one of their ends.</summary>
        public bool Carries(Vector3 position)
        {
            const float closeOnSteps = 0.3f, closeOnFloor = 0.05f;
            Vector3 bottom = Steps[0], top = Steps[Steps.Length - 1];
            var distance = NearestStretch(position, out _);
            var onFloor = position.y < bottom.y + 0.02f || position.y > top.y - 0.02f;
            return onFloor
                ? distance < closeOnFloor && (position - bottom).magnitude > closeOnFloor && (position - top).magnitude > closeOnFloor
                : distance < closeOnSteps;
        }

        /// <summary>Finds the stretch nearest to a position: stretch 1 runs from step 0 to step 1.</summary>
        public float NearestStretch(Vector3 position, out int stretch)
        {
            stretch = 1;
            var nearest = float.PositiveInfinity;
            for (var i = 1; i < Steps.Length; i++)
            {
                var line = Steps[i] - Steps[i - 1];
                var along = line.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(position - Steps[i - 1], line) / line.sqrMagnitude) : 0f;
                var distance = (Steps[i - 1] + line * along - position).magnitude;
                if (distance < nearest)
                {
                    nearest = distance;
                    stretch = i;
                }
            }
            return nearest;
        }
    }
}
