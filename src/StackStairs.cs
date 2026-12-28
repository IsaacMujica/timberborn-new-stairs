using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>A piece of our stairs: tells the map how to walk on it, and wears its top railing or roof only while no stairs stand on it.</summary>
    public sealed class StackStairs : BaseComponent, IAwakableComponent, IFinishedStateListener
    {
        private const string TopName = "#Top";
        private const string CrownName = "#Crown";

        private readonly StairsMap _map;
        private readonly IBlockService _blocks;
        private StackStairsSpec _spec;
        private BlockObject _blockObject;
        private GameObject _top;
        private GameObject _crown;

        public StackStairs(StairsMap map, IBlockService blocks)
        {
            _map = map;
            _blocks = blocks;
        }

        public bool IsLast => _spec.IsLast;

        public Vector3Int[] Tiles { get; private set; } = Array.Empty<Vector3Int>();
        public Flight[] Flights { get; private set; } = Array.Empty<Flight>();
        public Dictionary<Vector3Int, Vector3> Places { get; private set; } = new Dictionary<Vector3Int, Vector3>();

        public void Awake()
        {
            _spec = GetComponent<StackStairsSpec>();
            _blockObject = GetComponent<BlockObject>();
        }

        public void OnEnterFinishedState()
        {
            Tiles = _blockObject.PositionedBlocks.GetAllBlocks().Select(block => block.Coordinates).ToArray();
            Flights = _spec.Flights.Select(flight => new Flight(_blockObject.TransformCoordinates(flight.Bottom),
                                                                _blockObject.TransformCoordinates(flight.Top),
                                                                flight.Steps.Select(ToWorld).ToArray())).ToArray();
            Places = _spec.Places.ToDictionary(place => _blockObject.TransformCoordinates(place.Tile), place => ToWorld(place.Position));
            _map.Add(this);
            ShowCrown();
        }

        public void OnExitFinishedState() => _map.Remove(this);

        /// <summary>The railing across the steps, and the roof, are in the way of the next flight.</summary>
        public void ShowTop(Func<Vector3Int, StackStairs> pieceAt)
        {
            if (_top == null)
            {
                _top = Find(Transform, TopName);
            }
            if (_top != null)
            {
                _top.SetActive(!Tiles.Any(tile => pieceAt(tile + Vector3Int.forward) is StackStairs above && above != this));
            }
        }

        /// <summary>The middle of the trunk above this tile, for the one tile on top that carries a decoration.</summary>
        public bool TryGetDecorationPlace(Vector3Int tile, out Vector3 middle)
        {
            foreach (var place in _spec.Decorations)
            {
                if (_blockObject.TransformCoordinates(place.Tile) == tile)
                {
                    middle = ToWorld(place.Position);
                    return true;
                }
            }
            middle = default;
            return false;
        }

        /// <summary>A small trunk wears its leaves, and a small drum its lid, until a decoration takes their place.</summary>
        public void ShowCrown(BlockObject leaving = null)
        {
            if (_crown == null)
            {
                _crown = Find(Transform, CrownName);
            }
            if (_crown != null)
            {
                _crown.SetActive(!_spec.Decorations.Any(place => IsDecorated(_blockObject.TransformCoordinates(place.Tile), leaving)));
            }
        }

        // other things may lie on the tile too, such as the goods recovered from a demolished decoration
        private bool IsDecorated(Vector3Int tile, BlockObject leaving)
        {
            foreach (var other in _blocks.GetObjectsAt(tile))
            {
                if (other != leaving && TrunkDecoration.IsDecoration(other))
                {
                    return true;
                }
            }
            return false;
        }

        private static GameObject Find(Transform parent, string name)
        {
            for (var i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                var found = child.name == name ? child.gameObject : Find(child, name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        // the model's own transform also covers turning and mirroring
        private Vector3 ToWorld(Vector3 tile) => Transform.TransformPoint(new Vector3(tile.x, tile.z, tile.y));
    }
}
