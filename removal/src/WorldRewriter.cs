using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.Coordinates;
using Timberborn.SerializationSystem;
using Timberborn.WorldSerialization;
using UnityEngine;

namespace SafeRemoval
{
    /// What the running game knows about the cells around a building.
    public readonly struct Surroundings
    {
        public bool SharesCells { get; }
        public bool CarriesObjects { get; }

        public Surroundings(bool sharesCells, bool carriesObjects)
        {
            SharesCells = sharesCells;
            CarriesObjects = carriesObjects;
        }
    }

    /// Moves mod buildings out of the entity list into a singleton the base game ignores, leaving base-game stand-ins, and back.
    public class WorldRewriter
    {
        private const string EntitiesProperty = "Entities";
        private const string InventoryPrefix = "Inventory:";
        private const string SelectedGoodComponent = "SingleGoodAllower";

        private readonly string _key;
        private readonly Dictionary<string, StandInRule> _map;
        private readonly Func<Guid, Surroundings> _getSurroundings;

        /// key names both the singleton with the originals and the marker component on every stand-in.
        public WorldRewriter(string key, Dictionary<string, StandInRule> map, Func<Guid, Surroundings> getSurroundings)
        {
            _key = key;
            _map = map;
            _getSurroundings = getSurroundings;
        }

        public bool HasStoredBuildings(SerializedWorld world)
        {
            return world.HasSingleton(_key);
        }

        /// entities is the world's own list. It changes only after everything has been converted.
        public void Store(SerializedWorld world, List<SerializedEntity> entities)
        {
            var kept = new List<SerializedEntity>(entities.Count);
            var stored = new List<SerializedObject>();
            foreach (var entity in entities)
            {
                if (_map.TryGetValue(entity.TemplateName, out var rule))
                {
                    stored.Add(Serialize(entity));
                    // Construction sites get no stand-in: that would hand out finished buildings.
                    if (IsFinished(entity) && ChooseStandIn(rule, _getSurroundings(entity.Id)) is StandIn standIn)
                    {
                        kept.AddRange(standIn.IsTiled ? CreateTiles(entity, standIn) : new[] { CreateSingle(entity, standIn) });
                    }
                }
                else
                {
                    kept.Add(entity);
                }
            }
            if (stored.Count > 0)
            {
                world.GetOrAddSingleton(_key).SetArray(EntitiesProperty, stored.ToArray());
                Replace(entities, kept);
            }
        }

        public int Restore(SerializedWorld world, List<SerializedEntity> entities)
        {
            var stored = world.GetSingleton(_key).GetArray<SerializedObject>(EntitiesProperty);
            var restored = entities.Where(entity => !entity.HasComponent(_key)).ToList();
            restored.AddRange(stored.Select(Deserialize));
            Replace(entities, restored);
            return stored.Length;
        }

        private static StandIn ChooseStandIn(StandInRule rule, Surroundings surroundings)
        {
            if (surroundings.CarriesObjects && rule.Carrier != null)
            {
                return rule.Carrier;
            }
            return rule.ClosestNeedsFreeCells && surroundings.SharesCells ? null : rule.Closest;
        }

        private static void Replace(List<SerializedEntity> entities, List<SerializedEntity> replacement)
        {
            entities.Clear();
            entities.AddRange(replacement);
        }

        private static bool IsFinished(SerializedEntity entity)
        {
            return !entity.HasComponent("BlockObjectState")
                   || entity.GetComponent("BlockObjectState").Value.GetOrDefault("Finished", true);
        }

        /// Keeps the id, so workers and visitors still find their building.
        private SerializedEntity CreateSingle(SerializedEntity original, StandIn standIn)
        {
            var entity = new SerializedEntity(original.Id, standIn.TemplateName);
            foreach (var name in original.Components())
            {
                // The base-game building accepts other goods, so it starts empty and with no good selected.
                if (!name.StartsWith(InventoryPrefix, StringComparison.Ordinal) && name != SelectedGoodComponent)
                {
                    entity.AddComponent(original.GetComponent(name));
                }
            }
            Mark(entity);
            return entity;
        }

        private IEnumerable<SerializedEntity> CreateTiles(SerializedEntity original, StandIn standIn)
        {
            var placement = original.GetComponent("BlockObject").Value;
            var origin = placement.Get<Vector3Int>("Coordinates");
            var orientation = placement.GetOrDefault("Orientation", Orientation.Cw0);
            var flipped = placement.GetOrDefault("Flipped", false);
            for (var x = 0; x < standIn.TilesX; x++)
            {
                for (var y = 0; y < standIn.TilesY; y++)
                {
                    for (var z = 0; z < standIn.Levels; z++)
                    {
                        if (standIn.Exchanged is StandInTile exchanged && z == 0 && exchanged.X == (flipped ? standIn.TilesX - 1 - x : x) && exchanged.Y == y)
                        {
                            yield return CreateExchanged(exchanged, origin + orientation.Transform(new Vector3Int(x, y, z)), orientation, flipped);
                            continue;
                        }
                        var tile = new SerializedEntity(Guid.NewGuid(), z == standIn.Levels - 1 ? standIn.TopTemplateName : standIn.TemplateName);
                        // A flipped building covers the same full rectangle, so the flip does not matter for a grid tile.
                        tile.GetOrAddComponent("BlockObject").Value.Set("Coordinates", origin + orientation.Transform(new Vector3Int(x, y, z)));
                        Mark(tile);
                        yield return tile;
                    }
                }
            }
        }

        private SerializedEntity CreateExchanged(StandInTile exchanged, Vector3Int coordinates, Orientation orientation, bool flipped)
        {
            var tile = new SerializedEntity(Guid.NewGuid(), exchanged.TemplateName);
            var placement = tile.GetOrAddComponent("BlockObject").Value;
            placement.Set("Coordinates", coordinates);
            // The game mirrors first and turns then, so a turn inside a mirrored building goes the other way round.
            var own = flipped ? (4 - (int)exchanged.Orientation) % 4 : (int)exchanged.Orientation;
            var turned = (Orientation)(((int)orientation + own) % 4);
            if (turned != Orientation.Cw0)
            {
                placement.Set("Orientation", turned);
            }
            if (flipped)
            {
                placement.Set("Flipped", true);
            }
            Mark(tile);
            return tile;
        }

        private void Mark(SerializedEntity entity)
        {
            entity.GetOrAddComponent(_key).Value.Set("StandIn", true);
        }

        private static SerializedObject Serialize(SerializedEntity entity)
        {
            var components = new SerializedObject();
            foreach (var name in entity.Components())
            {
                components.Set(name, entity.GetComponent(name).Value);
            }
            var result = new SerializedObject();
            result.Set("Id", entity.Id);
            result.Set("Template", entity.TemplateName);
            result.Set("Components", components);
            return result;
        }

        private static SerializedEntity Deserialize(SerializedObject stored)
        {
            var entity = new SerializedEntity(stored.Get<Guid>("Id"), stored.Get<string>("Template"));
            var components = stored.Get<SerializedObject>("Components");
            foreach (var name in components.Properties())
            {
                entity.AddComponent(new SerializedComponent(name, components.Get<SerializedObject>(name)));
            }
            return entity;
        }
    }
}
