using System;
using UnityEngine;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// Gives a puzzle other axes, by swapping them. Every line stays a line and blocks the same pieces,
    /// so the turned puzzle is solved in the same order. The relic stays in the middle.
    /// </summary>
    public static class GridTurner
    {
        // For every axis of the new grid, the axis of the old one it takes.
        private static readonly Vector3Int[] AxisOrders =
        {
            new Vector3Int(0, 1, 2), new Vector3Int(0, 2, 1), new Vector3Int(1, 0, 2),
            new Vector3Int(1, 2, 0), new Vector3Int(2, 0, 1), new Vector3Int(2, 1, 0),
        };

        public static bool HaveSameSides(Vector3Int a, Vector3Int b)
        {
            return TryFindOrder(a, b, out _);
        }

        /// <summary>The grid with the sides in the order of the size. The same grid when it already has that size.</summary>
        public static ArrowGrid Turn(ArrowGrid grid, Vector3Int size)
        {
            if (grid.Size == size)
                return grid;

            if (TryFindOrder(grid.Size, size, out var order) == false)
                throw new ArgumentException($"A grid of the size {grid.Size} cannot be turned into {size}.");

            var turned = new ArrowGrid(size, Reorder(grid.RelicCell, order));
            foreach (var piece in grid.Pieces)
            {
                var cells = new Vector3Int[piece.Cells.Count];
                for (int i = 0; i < cells.Length; i++)
                    cells[i] = Reorder(piece.Cells[i], order);

                turned.TryAdd(new ArrowPiece(cells, Reorder(piece.Direction, order)));
            }

            return turned;
        }

        private static bool TryFindOrder(Vector3Int from, Vector3Int to, out Vector3Int order)
        {
            foreach (var candidate in AxisOrders)
            {
                if (Reorder(from, candidate) != to)
                    continue;

                order = candidate;
                return true;
            }

            order = default;
            return false;
        }

        private static Vector3Int Reorder(Vector3Int value, Vector3Int order)
        {
            return new Vector3Int(value[order.x], value[order.y], value[order.z]);
        }
    }
}
