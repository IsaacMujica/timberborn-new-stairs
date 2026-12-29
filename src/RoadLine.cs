using System;
using System.Collections.Generic;
using System.Reflection;
using Timberborn.AssetSystem;
using Timberborn.BaseComponentSystem;
using Timberborn.BuildingsNavigation;
using Timberborn.LevelVisibilitySystem;
using Timberborn.Navigation;
using UnityEngine;

namespace NewStairs
{
    /// <summary>
    /// Draws the coloured road line of a district over our stairs, along the steps. The game's own drawer knows one flat mark per tile,
    /// so it left a gap between two floors and drew the marks of the floors beside the way. Every other tile stays with the game.
    /// Runs before the game's drawer in the same frame, because that one joins the end of the list each time it is asked to draw.
    /// </summary>
    public sealed class RoadLine : BaseComponent, ILateUpdatableComponent
    {
        private const string Drawer = "Timberborn.BuildingsNavigation.DistrictPathNavRangeDrawer";
        private const string StraightMark = "Markers/PathMarkers/PathMarker0P0P";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly Vector3Int[] Sides = { Vector3Int.down, Vector3Int.left, Vector3Int.up, Vector3Int.right };
        private static bool _failed;

        private readonly StairsMap _map;
        private readonly StairsFinder _finder;
        private readonly ILevelVisibilityService _levels;
        private readonly INavMeshService _ways;
        private readonly DistanceToColorConverter _colors;
        private readonly IAssetLoader _assets;
        private readonly Dictionary<Vector3Int, Stop> _stops = new Dictionary<Vector3Int, Stop>();
        private readonly HashSet<StackStairs> _pieces = new HashSet<StackStairs>();
        private Stock _stock;
        private RibbonMesh _ribbon;
        private bool _drawn;

        public RoadLine(StairsMap map, StairsFinder finder, ILevelVisibilityService levels, INavMeshService ways, DistanceToColorConverter colors, IAssetLoader assets)
        {
            _map = map;
            _finder = finder;
            _levels = levels;
            _ways = ways;
            _colors = colors;
            _assets = assets;
        }

        public void LateUpdate()
        {
            if (_failed)
            {
                return;
            }
            try
            {
                _stock ??= Stock.Of(this);
                if (!_stock.IsDrawing)
                {
                    return;
                }
                if (_stock.IsDirty && !(_map.IsEmpty && !_stock.IsPreview && !_drawn))
                {
                    Build();
                    _stock.IsDirty = false;
                }
                if (_drawn)
                {
                    _ribbon.Draw(_stock.Material);
                }
            }
            catch (Exception exception)
            {
                // the game's own line is still there, only without our steps
                _failed = true;
                Debug.LogWarning("[NewStairs] the road line over the stairs is off: " + exception);
            }
        }

        private void Build()
        {
            _stops.Clear();
            _pieces.Clear();
            _stock.UpdateNodes();
            _stock.Reset();
            foreach (var node in _stock.Nodes)
            {
                var tile = node.Coordinates;
                if (_finder.TryGetPlace(tile, _stock.IsPreview, out var piece, out var place))
                {
                    _stops[tile] = new Stop(place, node.Distance, _levels.BlockIsVisible(tile));
                    _pieces.Add(piece);
                }
                else
                {
                    _stock.AddTile(node);
                }
            }
            _stock.Finish();
            var strips = new Strips();
            foreach (var piece in _pieces)
            {
                foreach (var flight in piece.Flights)
                {
                    if (_stops.TryGetValue(flight.Bottom, out var bottom) && _stops.TryGetValue(flight.Top, out var top) && bottom.IsVisible && AreConnected(flight.Bottom, flight.Top))
                    {
                        strips.AddFlight(flight, bottom, top);
                    }
                }
            }
            foreach (var (tile, stop) in _stops)
            {
                if (stop.IsVisible)
                {
                    AddSides(strips, tile, stop);
                }
            }
            _ribbon ??= new RibbonMesh(_assets.Load<Mesh>(StraightMark), _colors);
            _ribbon.Build(strips.Join());
            _drawn = strips.Count > 0;
        }

        private void AddSides(Strips strips, Vector3Int tile, Stop stop)
        {
            foreach (var side in Sides)
            {
                if (_stock.ConnectionKey(tile, side) == 0)
                {
                    continue;
                }
                var next = tile + side;
                if (!_stops.TryGetValue(next, out var other))
                {
                    // the game's mark on the next tile ends in the middle of the shared edge
                    var edge = new Vector3(tile.x + 0.5f + side.x * 0.5f, tile.z, tile.y + 0.5f + side.y * 0.5f);
                    strips.AddEdge(tile, stop, edge);
                }
                else if (side.x + side.y > 0)
                {
                    strips.AddFloor(tile, stop, next, other);
                }
            }
        }

        private bool AreConnected(Vector3Int a, Vector3Int b) => _stock.IsPreview ? _ways.AreConnectedRoadPreview(a, b) : _ways.AreConnectedRoadInstant(a, b);

        /// <summary>Where the line passes on one tile, and how far that tile is from the district centre.</summary>
        public readonly struct Stop
        {
            public Stop(Vector3 place, float distance, bool isVisible)
            {
                Place = place;
                Distance = distance;
                IsVisible = isVisible;
            }

            public Vector3 Place { get; }
            public float Distance { get; }
            public bool IsVisible { get; }
        }

        /// <summary>The game's drawer on the same district centre. It is internal, so it is reached by name; its steps are kept as they are.</summary>
        private sealed class Stock
        {
            private readonly BaseComponent _drawer;
            private readonly FieldInfo _dirty;
            private readonly FieldInfo _parameters;
            private readonly PropertyInfo _isPreview;
            private readonly Action[] _reset;
            private readonly Action[] _build;

            private Stock(BaseComponent drawer)
            {
                _drawer = drawer;
                var type = drawer.GetType();
                _dirty = Field(type, "_dirty");
                _parameters = Field(type, "_drawingParameters");
                _isPreview = _parameters.FieldType.GetProperty("IsPreview", Hidden) ?? throw new MissingMemberException("IsPreview");
                Nodes = (HashSet<WeightedCoordinates>)Field(type, "_roadNodes").GetValue(drawer);
                UpdateNodes = Bind<Action>(drawer, "UpdateAllNodes");
                AddTile = Bind<Action<WeightedCoordinates>>(drawer, "AddTile");
                ConnectionKey = Bind<Func<Vector3Int, Vector3Int, byte>>(drawer, "RegularConnectionKey");
                var drawers = new[] { Field(type, "_regularMeshDrawer").GetValue(drawer), Field(type, "_stairsMeshDrawer").GetValue(drawer) };
                _reset = Array.ConvertAll(drawers, part => Bind<Action>(part, "Reset"));
                _build = Array.ConvertAll(drawers, part => Bind<Action>(part, "Build"));
                Material = (Material)Field(drawers[0].GetType(), "_material").GetValue(drawers[0]);
            }

            public HashSet<WeightedCoordinates> Nodes { get; }
            public Action UpdateNodes { get; }
            public Action<WeightedCoordinates> AddTile { get; }
            public Func<Vector3Int, Vector3Int, byte> ConnectionKey { get; }
            public Material Material { get; }
            public bool IsDrawing => _drawer.Enabled;
            public bool IsPreview => (bool)_isPreview.GetValue(_parameters.GetValue(_drawer));

            public bool IsDirty
            {
                get => (bool)_dirty.GetValue(_drawer);
                set => _dirty.SetValue(_drawer, value);
            }

            public static Stock Of(BaseComponent center)
            {
                foreach (var component in center.AllComponents)
                {
                    if (component is BaseComponent candidate && candidate.GetType().FullName == Drawer)
                    {
                        return new Stock(candidate);
                    }
                }
                throw new MissingMemberException(Drawer);
            }

            public void Reset() => Array.ForEach(_reset, part => part());

            public void Finish() => Array.ForEach(_build, part => part());

            private static FieldInfo Field(Type type, string name) => type.GetField(name, Hidden) ?? throw new MissingFieldException(type.FullName, name);

            private static T Bind<T>(object target, string name) where T : Delegate =>
                (T)Delegate.CreateDelegate(typeof(T), target, target.GetType().GetMethod(name, Hidden) ?? throw new MissingMethodException(target.GetType().FullName, name));
        }
    }
}
