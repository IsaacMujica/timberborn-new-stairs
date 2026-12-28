using System.Collections.Immutable;
using Timberborn.BlueprintSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>How beavers walk on a piece. Everything is in tiles of the unturned piece, height last.</summary>
    public record StackStairsSpec : ComponentSpec
    {
        [Serialize]
        public ImmutableArray<StackStairsFlightSpec> Flights { get; init; }

        /// <summary>Where a beaver stands on a tile whose middle is a post or a railing.</summary>
        [Serialize]
        public ImmutableArray<StackStairsPlaceSpec> Places { get; init; }

        /// <summary>The tile on top that carries one decoration, and the middle of the trunk, where it stands. Empty for stairs without a trunk.</summary>
        [Serialize]
        public ImmutableArray<StackStairsPlaceSpec> Decorations { get; init; }

        /// <summary>True when stairs and paths may not stand on top.</summary>
        [Serialize]
        public bool IsLast { get; init; }
    }

    /// <summary>One way up: from a tile to a tile one level higher, along the steps.</summary>
    public record StackStairsFlightSpec
    {
        [Serialize]
        public Vector3Int Bottom { get; init; }

        [Serialize]
        public Vector3Int Top { get; init; }

        [Serialize]
        public ImmutableArray<Vector3> Steps { get; init; }
    }

    public record StackStairsPlaceSpec
    {
        [Serialize]
        public Vector3Int Tile { get; init; }

        [Serialize]
        public Vector3 Position { get; init; }
    }
}
