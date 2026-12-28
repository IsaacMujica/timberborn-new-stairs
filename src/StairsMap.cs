using System.Collections.Concurrent;
using UnityEngine;

namespace NewStairs
{
    /// <summary>All finished pieces by tile. Buildings change it on the main thread; path building may read it from any thread.</summary>
    public sealed class StairsMap
    {
        private readonly ConcurrentDictionary<Vector3Int, StackStairs> _pieces = new ConcurrentDictionary<Vector3Int, StackStairs>();

        public bool IsEmpty => _pieces.IsEmpty;

        public StackStairs PieceAt(Vector3Int tile) => _pieces.TryGetValue(tile, out var piece) ? piece : null;

        public void Add(StackStairs piece)
        {
            foreach (var tile in piece.Tiles)
            {
                _pieces[tile] = piece;
            }
            RefreshTops(piece);
        }

        public void Remove(StackStairs piece)
        {
            foreach (var tile in piece.Tiles)
            {
                if (PieceAt(tile) == piece)
                {
                    _pieces.TryRemove(tile, out _);
                }
            }
            RefreshTops(piece);
        }

        /// <summary>The way up between two tiles, or null.</summary>
        public Flight FlightBetween(Vector3Int from, Vector3Int to)
        {
            if (from.z == to.z)
            {
                return null;
            }
            var bottom = from.z < to.z ? from : to;
            var top = from.z < to.z ? to : from;
            var flights = PieceAt(bottom)?.Flights;
            for (var i = 0; flights != null && i < flights.Length; i++)
            {
                if (flights[i].Bottom == bottom && flights[i].Top == top)
                {
                    return flights[i];
                }
            }
            return null;
        }

        /// <summary>Where to stand on a tile of a piece or on its top floor.</summary>
        public bool TryGetPlace(Vector3Int tile, out Vector3 place)
        {
            place = default;
            return PieceAt(tile)?.Places.TryGetValue(tile, out place) == true
                   || PieceAt(tile + Vector3Int.back)?.Places.TryGetValue(tile, out place) == true;
        }

        private void RefreshTops(StackStairs piece)
        {
            piece.ShowTop(PieceAt);
            foreach (var tile in piece.Tiles)
            {
                PieceAt(tile + Vector3Int.back)?.ShowTop(PieceAt);
            }
        }
    }
}
