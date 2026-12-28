using Timberborn.BlockSystem;
using Timberborn.Localization;
using Timberborn.PathSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>Our stairs carry stairs, paths and one decoration on a trunk, not houses: otherwise they would be the cheapest platforms in the game.</summary>
    public sealed class OnlyStairsOnTop : IBlockObjectValidator
    {
        private const string OnlyStairsKey = "NewStairs.OnlyStairsOnTop";
        private const string OnlyDecorationKey = "NewStairs.OnlyDecorationOnTop";

        private readonly IBlockService _blocks;
        private readonly ILoc _loc;

        public OnlyStairsOnTop(IBlockService blocks, ILoc loc)
        {
            _blocks = blocks;
            _loc = loc;
        }

        public bool IsValid(BlockObject blockObject, out string errorMessage)
        {
            errorMessage = string.Empty;
            // the game also asks while a save loads, and deletes what fails: only refuse new placements
            if (!blockObject.IsPreview)
            {
                return true;
            }
            foreach (var block in blockObject.PositionedBlocks.GetAllBlocks())
            {
                var stairs = _blocks.GetBottomObjectComponentAt<StackStairs>(block.Coordinates + Vector3Int.back);
                if (stairs != null && !MayStandOn(stairs, blockObject, block.Coordinates))
                {
                    errorMessage = _loc.T(stairs.IsLast ? OnlyDecorationKey : OnlyStairsKey);
                    return false;
                }
            }
            return true;
        }

        private static bool MayStandOn(StackStairs stairs, BlockObject blockObject, Vector3Int tile) =>
            (!stairs.IsLast && IsWay(blockObject)) || (TrunkDecoration.IsDecoration(blockObject) && stairs.TryGetDecorationPlace(tile, out _));

        private static bool IsWay(BlockObject blockObject)
        {
            var size = blockObject.Blocks.Size;
            return blockObject.HasComponent<StackStairsSpec>() || (blockObject.HasComponent<PathSpec>() && size.x == 1 && size.y == 1);
        }
    }
}
