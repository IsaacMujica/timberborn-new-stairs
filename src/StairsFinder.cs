using System.Collections.Generic;
using Timberborn.BlockSystem;
using Timberborn.PathSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>Finds our stairs that are not finished yet, or only shown before placing. Main thread only; the finished ones are in StairsMap.</summary>
    public sealed class StairsFinder
    {
        private readonly IBlockService _blocks;
        private readonly PreviewBlockService _previews;

        public StairsFinder(IBlockService blocks, PreviewBlockService previews)
        {
            _blocks = blocks;
            _previews = previews;
        }

        /// <summary>The piece that carries the floor of a tile, and where the way passes there. A piece that starts on the tile goes before the one that ends below it.</summary>
        public bool TryGetPlace(Vector3Int tile, bool withPlanned, out StackStairs piece, out Vector3 place)
        {
            for (var below = 0; below < 2; below++)
            {
                piece = PieceAt(tile + Vector3Int.back * below, withPlanned);
                if (piece != null && piece.Places.TryGetValue(tile, out place))
                {
                    return true;
                }
            }
            piece = null;
            place = default;
            return false;
        }

        public bool IsOurFloor(Vector3Int tile) => TryGetPlace(tile, true, out _, out _);

        public StackStairs PieceAt(Vector3Int tile, bool withPlanned)
        {
            var piece = _blocks.GetBottomObjectComponentAt<StackStairs>(tile);
            if (piece == null && withPlanned)
            {
                piece = _previews.GetBottomObjectComponentAt<StackStairs>(tile);
            }
            if (piece == null || !piece.IsPlaced || (!withPlanned && !piece.IsFinished))
            {
                return null;
            }
            if (!piece.IsFinished)
            {
                piece.Measure();
            }
            return piece;
        }

        /// <summary>The first other object that decides which paths may join on a tile, such as the game's Gate.</summary>
        public IPathConnectionEnforcer OtherEnforcerAt(Vector3Int tile) => Other(_blocks.GetObjectsAt(tile)) ?? Other(_previews.GetPreviewsAt(tile));

        private static IPathConnectionEnforcer Other(IEnumerable<BlockObject> objects)
        {
            foreach (var blockObject in objects)
            {
                if (blockObject.TryGetComponent<IPathConnectionEnforcer>(out var enforcer) && !(enforcer is OpenToStairs))
                {
                    return enforcer;
                }
            }
            return null;
        }
    }
}
