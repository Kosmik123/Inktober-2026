using System.Collections.Generic;
using UnityEngine;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// The two pieces that wrap the relic. Each is a U that covers three sides of it (one side, two edge cells
    /// and two more sides), in two planes across each other, like the seam of a tennis ball. Together they cover all six sides.
    /// Neither can ever block the other, and neither end points at the relic.
    /// </summary>
    public static class RelicGuardians
    {
        /// <summary>The relic needs a cell on each of its six sides.</summary>
        public static bool Fit(Vector3Int size, Vector3Int relicCell)
        {
            for (int axis = 0; axis < 3; axis++)
                if (relicCell[axis] < 1 || relicCell[axis] > size[axis] - 2)
                    return false;

            return true;
        }

        /// <summary>The cells of the two pieces, each from one end of the U to the other, turned at random.</summary>
        public static List<List<Vector3Int>> CreatePaths(Vector3Int relicCell, System.Random random)
        {
            var directions = new List<Vector3Int> { Vector3Int.right, Vector3Int.up, new Vector3Int(0, 0, 1) };
            var u = TakeRandom(directions, random);
            var v = TakeRandom(directions, random);
            var w = TakeRandom(directions, random);

            return new List<List<Vector3Int>>
            {
                // From the side v through the side w to the side -v.
                CreatePath(relicCell, v, v + w, w, w - v, -v),
                // From the side -u through the side -w to the side u.
                CreatePath(relicCell, -u, -u - w, -w, u - w, u),
            };
        }

        private static Vector3Int TakeRandom(List<Vector3Int> directions, System.Random random)
        {
            int index = random.Next(directions.Count);
            var direction = directions[index];
            directions.RemoveAt(index);
            return random.Next(2) == 0 ? direction : -direction;
        }

        private static List<Vector3Int> CreatePath(Vector3Int relicCell, params Vector3Int[] offsets)
        {
            var path = new List<Vector3Int>(offsets.Length);
            foreach (var offset in offsets)
                path.Add(relicCell + offset);

            return path;
        }
    }
}
