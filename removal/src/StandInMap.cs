using System;
using System.Collections.Generic;
using System.IO;
using Timberborn.Coordinates;

namespace SafeRemoval
{
    /// One base-game building, a grid of 1x1 ones, or a stack of such grids.
    public class StandIn
    {
        public string TemplateName { get; }
        public int TilesX { get; }
        public int TilesY { get; }
        public int Levels { get; }
        /// The building on the highest level; the same as TemplateName unless the rule names another.
        public string TopTemplateName { get; }
        /// Another building in place of the lowest one on one tile of the grid. Null when the grid is complete.
        public StandInTile Exchanged { get; }
        public bool IsTiled => TilesX * TilesY * Levels > 1 || Exchanged != null;

        private StandIn(string templateName, int tilesX, int tilesY, int levels, string topTemplateName, StandInTile exchanged)
        {
            Exchanged = exchanged;
            TemplateName = templateName;
            TilesX = tilesX;
            TilesY = tilesY;
            Levels = levels;
            TopTemplateName = topTemplateName;
        }

        /// "Stock.Folktails", "Stock.Folktails*3x3", or for 5 levels of 1 high buildings "Stock.Folktails*3x1x5",
        /// with another one as the highest level "Stock.Folktails*3x1x5^Top.Folktails",
        /// with a turned building on one tile of a single level "Stock.Folktails*2x2+Other.Folktails@0,1,Cw180"
        public static StandIn Parse(string text)
        {
            var gridAndTile = text.Split('+');
            var topAndRest = gridAndTile[0].Split('^');
            var parts = topAndRest[0].Split('*');
            var tiles = parts.Length > 1 ? parts[1].Split('x') : new[] { "1", "1" };
            return new StandIn(parts[0], int.Parse(tiles[0]), int.Parse(tiles[1]), tiles.Length > 2 ? int.Parse(tiles[2]) : 1,
                topAndRest.Length > 1 ? topAndRest[1] : parts[0],
                gridAndTile.Length > 1 ? StandInTile.Parse(gridAndTile[1]) : null);
        }
    }

    /// A building on one tile, turned on its own. Tile and turn are those of the unturned, unmirrored mod building.
    public class StandInTile
    {
        public string TemplateName { get; }
        public int X { get; }
        public int Y { get; }
        public Orientation Orientation { get; }

        private StandInTile(string templateName, int x, int y, Orientation orientation)
        {
            TemplateName = templateName;
            X = x;
            Y = y;
            Orientation = orientation;
        }

        /// "Stock.Folktails@0,1,Cw180"
        public static StandInTile Parse(string text)
        {
            var nameAndPlace = text.Split('@');
            var place = nameAndPlace[1].Split(',');
            return new StandInTile(nameAndPlace[0], int.Parse(place[0]), int.Parse(place[1]), (Orientation)Enum.Parse(typeof(Orientation), place[2]));
        }
    }

    /// What the save holds in place of one mod building.
    public class StandInRule
    {
        /// Null when nothing in the base game fits.
        public StandIn Closest { get; }

        /// Closest needs parts of the cells that the mod building leaves free, so nothing else may be in them.
        public bool ClosestNeedsFreeCells { get; }

        /// Used instead of Closest when something stands on the building. Null when Closest does for both.
        public StandIn Carrier { get; }

        private StandInRule(StandIn closest, bool closestNeedsFreeCells, StandIn carrier)
        {
            Closest = closest;
            ClosestNeedsFreeCells = closestNeedsFreeCells;
            Carrier = carrier;
        }

        /// "", "Closest", "Closest?" (needs free cells), each optionally followed by ";Carrier"
        public static StandInRule Parse(string text)
        {
            var parts = text.Split(';');
            var closest = parts[0].TrimEnd('?');
            return new StandInRule(closest.Length == 0 ? null : StandIn.Parse(closest), parts[0].EndsWith("?"),
                parts.Length > 1 ? StandIn.Parse(parts[1]) : null);
        }
    }

    public static class StandInMap
    {
        /// One "ModTemplate=rule" per line. Lines below "@Faction" replace the ones above when that faction is played.
        public static Dictionary<string, StandInRule> Parse(TextReader reader, string factionId = null)
        {
            var map = new Dictionary<string, StandInRule>();
            var applies = true;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.StartsWith("@", StringComparison.Ordinal))
                {
                    applies = line.Substring(1) == factionId;
                }
                else if (applies && line.Length > 0 && line[0] != '#')
                {
                    var parts = line.Split('=');
                    map[parts[0]] = StandInRule.Parse(parts[1]);
                }
            }
            return map;
        }

        public static Dictionary<string, StandInRule> ReadEmbedded(string factionId)
        {
            using (var stream = typeof(StandInMap).Assembly.GetManifestResourceStream("standins.txt")
                                ?? throw new InvalidOperationException("standins.txt is missing from " + typeof(StandInMap).Assembly.GetName().Name))
            using (var reader = new StreamReader(stream))
            {
                return Parse(reader, factionId);
            }
        }
    }
}
