using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.Coordinates;
using Timberborn.EntitySystem;
using Timberborn.TransformControl;
using UnityEngine;

namespace NewStairs
{
    /// <summary>
    /// Moves a decoration from its tile to the middle of the trunk below it. A trunk stands where four tiles meet, and the game places only on tiles.
    /// Every building carries this; it does nothing unless it is a one tile decoration above a trunk.
    /// </summary>
    public sealed class TrunkDecoration : BaseComponent, IAwakableComponent, IPostPlacementChangeListener, IPostLoadableEntity, IDeletableEntity
    {
        // our own decoration mods move their buildings out of the game's group into one of their own when Better Toolbar is missing
        private static readonly string[] ToolGroups = { "Decoration", "DecorAndLeisure", "HousesAndDecorations" };
        private const float Size = 0.75f;   // beavers pass close by on the last steps

        private readonly IBlockService _blocks;
        private BlockObject _blockObject;
        private PositionModifier _position;
        private ScaleModifier _scale;

        public TrunkDecoration(IBlockService blocks) => _blocks = blocks;

        public void Awake() => _blockObject = GetComponent<BlockObject>();

        public void OnPostPlacementChanged() => StandOnTrunk();

        public void PostLoadEntity() => StandOnTrunk();

        public void DeleteEntity()
        {
            if (!_blockObject.IsPreview && IsDecoration(_blockObject))
            {
                TrunkBelow()?.ShowCrown(_blockObject);
            }
        }

        public static bool IsDecoration(BlockObject blockObject)
        {
            var size = blockObject.Blocks.Size;
            return size.x == 1 && size.y == 1 && Array.IndexOf(ToolGroups, blockObject.GetComponent<PlaceableBlockObjectSpec>()?.ToolGroupId) >= 0;
        }

        private void StandOnTrunk()
        {
            if (!IsDecoration(_blockObject))
            {
                return;
            }
            var trunk = TrunkBelow();
            if (trunk == null || !trunk.TryGetDecorationPlace(_blockObject.Coordinates, out var middle))
            {
                _position?.Reset();
                _scale?.Reset();
                return;
            }
            if (_position == null)
            {
                var controller = GetComponent<TransformController>();
                _position = controller.AddPositionModifier();
                _scale = controller.AddScaleModifier();
            }
            _position.Reset();
            _scale.Reset();
            var tile = CoordinateSystem.GridToWorld(_blockObject.Coordinates + new Vector3(0.5f, 0.5f, 0f));
            // the model hangs on a corner of its tile, so it also moves a little as it shrinks
            var corner = tile - Transform.position;
            corner.y = 0f;
            _position.Set(middle - tile + corner * (1f - Size));
            _scale.Set(Vector3.one * Size);
            if (!_blockObject.IsPreview)
            {
                trunk.ShowCrown();
            }
        }

        private StackStairs TrunkBelow() => _blocks.GetBottomObjectComponentAt<StackStairs>(_blockObject.Coordinates + Vector3Int.back);
    }
}
