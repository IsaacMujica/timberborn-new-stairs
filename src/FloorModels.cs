using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.BlockSystem;
using Timberborn.Coordinates;
using Timberborn.GameFactionSystem;
using Timberborn.Navigation;
using Timberborn.PathSystem;
using Timberborn.TerrainSystem;
using UnityEngine;

namespace NewStairs
{
    /// <summary>
    /// The edges of the floors of one piece, the way the game does its paths: on platforms and roofs a railing on every side that leads nowhere,
    /// on the ground a trodden path that reaches to where a path joins and to the first step.
    /// </summary>
    public sealed class FloorModels
    {
        private static readonly string[] Variants = { "0000", "0010", "1010", "0011", "0111", "1111" };   // down, left, up, right, as in the game's own names

        private readonly Factory _services;
        private readonly BlockObject _blockObject;
        private readonly int _top;
        private readonly List<Rail> _rails = new List<Rail>();
        private readonly List<Ground> _grounds = new List<Ground>();

        private FloorModels(Factory services, StackStairsSpec spec, BlockObject blockObject, Func<string, GameObject> find)
        {
            _services = services;
            _blockObject = blockObject;
            foreach (var rail in spec.Rails)
            {
                var model = find(rail.Part);
                // before the piece stands, only the railings on top are sure
                model.SetActive(rail.Tile.z > 0);
                _rails.Add(new Rail(model, rail.Tile, rail.Tile + rail.Side));
                _top = Math.Max(_top, rail.Tile.z);
            }
            foreach (var ground in spec.Grounds)
            {
                _grounds.Add(new Ground(ground, find, services.PathMaterial));
            }
        }

        public void Update()
        {
            foreach (var rail in _rails)
            {
                var tile = _blockObject.TransformCoordinates(rail.Tile);
                rail.Model.SetActive(IsFree(rail.Tile.z, tile) && !IsWay(tile, rail.Beside));
            }
            foreach (var ground in _grounds)
            {
                var tile = _blockObject.TransformCoordinates(ground.Tile);
                ground.Show(_services.Terrain.OnGround(tile), side => IsWay(tile, ground.Tile + side));
            }
        }

        public IEnumerable<Vector3Int> TilesBesideTop() => _rails.Where(rail => rail.Tile.z == _top).Select(rail => _blockObject.TransformCoordinates(rail.Beside));

        private bool IsWay(Vector3Int tile, Vector3Int beside) => _services.Ways.AreConnectedRoadPreview(tile, _blockObject.TransformCoordinates(beside));

        /// <summary>At the foot the ground needs no railing, and the piece below already has one. On top a path brings its own.</summary>
        private bool IsFree(int level, Vector3Int tile)
        {
            if (level == 0)
            {
                return !_services.Terrain.OnGround(tile) && _services.Blocks.GetBottomObjectComponentAt<StackStairs>(tile + Vector3Int.back) == null;
            }
            var path = _services.Blocks.GetPathObjectAt(tile);
            return path == null || path.HasComponent<StackStairsSpec>();
        }

        public sealed class Factory
        {
            private readonly FactionService _factions;

            public Factory(IBlockService blocks, INavMeshService ways, ITerrainService terrain, FactionService factions)
            {
                Blocks = blocks;
                Ways = ways;
                Terrain = terrain;
                _factions = factions;
            }

            public IBlockService Blocks { get; }
            public INavMeshService Ways { get; }
            public ITerrainService Terrain { get; }
            public Material PathMaterial => _factions.Current.PathMaterial.Asset;

            public FloorModels Create(StackStairsSpec spec, BlockObject blockObject, Func<string, GameObject> find) => new FloorModels(this, spec, blockObject, find);
        }

        private sealed class Rail
        {
            public Rail(GameObject model, Vector3Int tile, Vector3Int beside)
            {
                Model = model;
                Tile = tile;
                Beside = beside;
            }

            public GameObject Model { get; }
            public Vector3Int Tile { get; }
            public Vector3Int Beside { get; }
        }

        private sealed class Ground
        {
            private static readonly Vector3Int[] Sides = { Vector3Int.down, Vector3Int.left, Vector3Int.up, Vector3Int.right };

            private readonly StackStairsGroundSpec _spec;
            private readonly NeighboredValues4<GameObject> _models = new NeighboredValues4<GameObject>();
            private GameObject _shown;

            public Ground(StackStairsGroundSpec spec, Func<string, GameObject> find, Material material)
            {
                _spec = spec;
                foreach (var variant in Variants)
                {
                    var model = find(spec.Models + variant);
                    model.GetComponentInChildren<Renderer>(true).sharedMaterial = material;
                    model.SetActive(false);
                    _models.AddVariants(model, variant[0] == '1', variant[1] == '1', variant[2] == '1', variant[3] == '1');
                }
            }

            public Vector3Int Tile => _spec.Tile;

            public void Show(bool isOnGround, Func<Vector3Int, bool> isWay)
            {
                if (_shown != null)
                {
                    _shown.SetActive(false);
                }
                _shown = null;
                if (!isOnGround)
                {
                    return;
                }
                var open = Array.ConvertAll(Sides, side => _spec.Inside.Contains(side) || (_spec.Outside.Contains(side) && isWay(side)));
                var (model, orientation) = _models.GetMatch(open[0], open[1], open[2], open[3]);
                model.transform.SetLocalPositionAndRotation(CoordinateSystem.GridToWorld(Tile) + CoordinateSystem.GridToWorld(orientation.ToPivotOffset()), orientation.ToWorldSpaceRotation());
                model.SetActive(true);
                _shown = model;
            }
        }
    }
}
