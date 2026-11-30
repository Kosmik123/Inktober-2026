using System.Collections.Generic;
using UnityEngine;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// How deep a piece is buried: the number of pieces the player has to remove before it. These are the pieces on the line
    /// of its head, the pieces on their lines, and so on. No order of play can do with fewer.
    /// </summary>
    public static class BurialDepth
    {
        public static int CountRequiredRemovals(ArrowGrid grid, ArrowPiece piece)
        {
            return CountRequiredRemovals(grid, piece, piece);
        }

        /// <summary>
        /// The same for a piece that is not in the grid yet: <paramref name="piece"/> is where its line is read from,
        /// and <paramref name="ignored"/> is the piece of the grid that stands for it and never blocks it.
        /// </summary>
        public static int CountRequiredRemovals(ArrowGrid grid, ArrowPiece piece, ArrowPiece ignored)
        {
            var found = new HashSet<ArrowPiece>();
            var toRead = new Stack<ArrowPiece>();
            toRead.Push(piece);
            while (toRead.Count > 0)
            {
                var current = toRead.Pop();
                for (var cell = current.Head + current.Direction; grid.IsInside(cell); cell += current.Direction)
                {
                    var blocker = grid.GetPiece(cell);
                    if (blocker == null || blocker == current || blocker == ignored || blocker == piece)
                        continue;

                    if (found.Add(blocker))
                        toRead.Push(blocker);
                }
            }

            return found.Count;
        }
    }
}
