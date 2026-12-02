using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// Builds a puzzle that can always be solved. First the volume (without the relic cell) is cut into bent paths.
    /// Then the arrows are "peeled" in a simulated solution: from the paths that have a clear line at their end,
    /// one is picked at random, gets that end as its head, and is taken out. What is taken out later
    /// is therefore never in the way of what was taken out earlier, so the order of picking is a solution.
    /// </summary>
    public static class ArrowPuzzleGenerator
    {
        /// <summary>
        /// Tries to fill the whole volume. After the given number of attempts it takes the one with the fewest holes
        /// (cells with no piece), and among those the one that buries the guardians deepest. It stops earlier at a grid
        /// without holes that reaches the burial goal, or has no guardians. The same seed gives the same puzzle.
        /// </summary>
        public static ArrowGrid Generate(PuzzleGenerationSettings settings, int seed)
        {
            using var steps = GenerateInSteps(settings, seed);
            ArrowGrid best = null;
            while (steps.MoveNext())
                best = steps.Current ?? best;

            return best;
        }

        /// <summary>
        /// The same work cut into short steps, so that it can be spread over many frames. A step that ends an attempt
        /// gives the best grid so far, the other steps give null. The last grid given is the one
        /// <see cref="Generate"/> returns for the seed.
        /// </summary>
        public static IEnumerator<ArrowGrid> GenerateInSteps(PuzzleGenerationSettings settings, int seed)
        {
            var random = new System.Random(seed);
            bool hasGuardians = settings.hasGuardians && RelicGuardians.Fit(settings.size, settings.RelicCell);
            ArrowGrid best = null;
            float bestBurial = 0f;
            for (int attempt = 0; attempt < settings.attempts; attempt++)
            {
                var guardians = hasGuardians ? RelicGuardians.CreatePaths(settings.RelicCell, random) : new List<List<Vector3Int>>();
                var paths = BuildPaths(settings, guardians, random);
                yield return null;

                var result = new ArrowGrid(settings.size, settings.RelicCell);
                var guardianPieces = new List<ArrowPiece>();
                var peel = PeelInSteps(paths, guardians.Count, result, guardianPieces, settings, random);
                while (peel.MoveNext())
                    yield return null;

                float burial = hasGuardians ? RateBurial(result, guardianPieces, guardians.Count) : 0f;
                if (best == null || result.EmptyCellCount < best.EmptyCellCount
                    || (result.EmptyCellCount == best.EmptyCellCount && burial > bestBurial))
                {
                    best = result;
                    bestBurial = burial;
                }

                yield return best;

                if (best.EmptyCellCount == 0 && (hasGuardians == false || bestBurial >= settings.burialGoal))
                    break;
            }
        }

        /// <summary>The share of the other pieces that has to be removed before the guardian that is the easiest to reach.</summary>
        private static float RateBurial(ArrowGrid grid, List<ArrowPiece> guardians, int wantedCount)
        {
            if (guardians.Count < wantedCount || grid.Pieces.Count < 2)
                return 0f;

            int fewest = int.MaxValue;
            foreach (var guardian in guardians)
                fewest = Mathf.Min(fewest, BurialDepth.CountRequiredRemovals(grid, guardian));

            return fewest / (float)(grid.Pieces.Count - 1);
        }

        /// <summary>The given paths come first in the result, as they are; the rest of the volume is cut at random.</summary>
        private static List<List<Vector3Int>> BuildPaths(PuzzleGenerationSettings settings, List<List<Vector3Int>> givenPaths, System.Random random)
        {
            var size = settings.size;
            var relic = settings.RelicCell;
            var assigned = new bool[size.x, size.y, size.z];
            assigned[relic.x, relic.y, relic.z] = true;

            var paths = new List<List<Vector3Int>>(givenPaths);
            foreach (var path in givenPaths)
                foreach (var cell in path)
                    assigned[cell.x, cell.y, cell.z] = true;

            foreach (var start in ShuffledCells(size, random))
            {
                if (assigned[start.x, start.y, start.z])
                    continue;

                int length = random.Next(settings.minLength, settings.maxLength + 1);
                paths.Add(GrowPath(start, length, assigned, size, settings.randomness, random));
            }

            return paths;
        }

        private static List<Vector3Int> ShuffledCells(Vector3Int size, System.Random random)
        {
            var cells = new List<Vector3Int>();
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    for (int z = 0; z < size.z; z++)
                        cells.Add(new Vector3Int(x, y, z));

            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            return cells;
        }

        private static List<Vector3Int> GrowPath(Vector3Int start, int length, bool[,,] assigned, Vector3Int size, float randomness, System.Random random)
        {
            var path = new List<Vector3Int> { start };
            assigned[start.x, start.y, start.z] = true;
            while (path.Count < length)
            {
                var next = ChooseNext(path[path.Count - 1], assigned, size, randomness, random);
                if (next.HasValue == false)
                    break;

                path.Add(next.Value);
                assigned[next.Value.x, next.Value.y, next.Value.z] = true;
            }

            return path;
        }

        /// <summary>
        /// Picks a free neighbor. Unless chosen at random, it is the one with the fewest free neighbors of its own,
        /// so cells that would stay alone get used first.
        /// </summary>
        private static Vector3Int? ChooseNext(Vector3Int from, bool[,,] assigned, Vector3Int size, float randomness, System.Random random)
        {
            var candidates = new List<Vector3Int>();
            foreach (var direction in DirectionUtility.All)
                if (IsFree(from + direction, assigned, size))
                    candidates.Add(from + direction);

            if (candidates.Count == 0)
                return null;

            if (random.NextDouble() < randomness)
                return candidates[random.Next(candidates.Count)];

            int fewest = int.MaxValue;
            var best = new List<Vector3Int>();
            foreach (var candidate in candidates)
            {
                int free = CountFreeNeighbors(candidate, assigned, size);
                if (free < fewest)
                {
                    fewest = free;
                    best.Clear();
                }

                if (free == fewest)
                {
                    best.Add(candidate);
                }
            }

            return best[random.Next(best.Count)];
        }

        private static int CountFreeNeighbors(Vector3Int cell, bool[,,] assigned, Vector3Int size)
        {
            int count = 0;
            foreach (var direction in DirectionUtility.All)
                if (IsFree(cell + direction, assigned, size))
                    count++;

            return count;
        }

        private static bool IsFree(Vector3Int cell, bool[,,] assigned, Vector3Int size)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.z >= 0
                && cell.x < size.x && cell.y < size.y && cell.z < size.z
                && assigned[cell.x, cell.y, cell.z] == false;
        }

        /// <summary>
        /// Simulates the solution and fills the result with the pieces in the order they were taken out, one in a step.
        /// The paths that cannot be taken out any more (when nothing has a clear line) are left out, so their cells become holes.
        /// The first paths are the guardians: they are taken only when nothing else can be, and with the end as the head
        /// that makes the player remove more pieces first.
        /// </summary>
        private static IEnumerator PeelInSteps(List<List<Vector3Int>> paths, int guardiansCount, ArrowGrid result,
            List<ArrowPiece> guardianPieces, PuzzleGenerationSettings settings, System.Random random)
        {
            var relic = settings.RelicCell;
            var work = new ArrowGrid(settings.size, relic);
            var remaining = new List<ArrowPiece>();
            foreach (var path in paths)
            {
                var piece = new ArrowPiece(path, GetEndDirection(path));
                work.TryAdd(piece);
                remaining.Add(piece);
            }

            var waitingGuardians = remaining.GetRange(0, guardiansCount);
            while (remaining.Count > 0)
            {
                var candidates = new List<(ArrowPiece source, List<ArrowPiece> options)>();
                foreach (var source in remaining)
                {
                    if (waitingGuardians.Contains(source))
                        continue;

                    var options = GetClearOrientations(work, source);
                    if (options.Count > 0)
                    {
                        candidates.Add((source, options));
                    }
                }

                bool isGuardianTurn = candidates.Count == 0;
                if (isGuardianTurn)
                {
                    foreach (var source in waitingGuardians)
                    {
                        var options = GetClearOrientations(work, source);
                        if (options.Count > 0)
                        {
                            candidates.Add((source, options));
                        }
                    }
                }

                if (candidates.Count == 0)
                    break;

                var chosen = candidates[random.Next(candidates.Count)];
                var oriented = isGuardianTurn
                    ? ChooseDeepest(result, chosen.options, random)
                    : chosen.options[random.Next(chosen.options.Count)];
                if (isGuardianTurn)
                {
                    waitingGuardians.Remove(chosen.source);
                    guardianPieces.Add(oriented);
                }

                work.Remove(chosen.source);
                remaining.Remove(chosen.source);
                result.TryAdd(oriented);
                yield return null;
            }
        }

        /// <summary>
        /// The orientation that is buried deepest. Everything that can block it is in the result already,
        /// because the line was clear at this moment of the simulated solution.
        /// </summary>
        private static ArrowPiece ChooseDeepest(ArrowGrid result, List<ArrowPiece> options, System.Random random)
        {
            var deepest = new List<ArrowPiece>();
            int most = -1;
            foreach (var option in options)
            {
                int depth = BurialDepth.CountRequiredRemovals(result, option, null);
                if (depth > most)
                {
                    most = depth;
                    deepest.Clear();
                }

                if (depth == most)
                {
                    deepest.Add(option);
                }
            }

            return deepest[random.Next(deepest.Count)];
        }

        /// <summary>The orientations (which end is the head) whose line is clear. A one-cell path can point in any direction.</summary>
        private static List<ArrowPiece> GetClearOrientations(ArrowGrid work, ArrowPiece source)
        {
            var options = new List<ArrowPiece>();
            var cells = source.Cells;
            if (cells.Count == 1)
            {
                foreach (var direction in DirectionUtility.All)
                    AddIfClear(work, source, cells, direction, options);

                return options;
            }

            AddIfClear(work, source, cells, GetEndDirection(cells), options);

            var reversed = new List<Vector3Int>(cells);
            reversed.Reverse();
            AddIfClear(work, source, reversed, GetEndDirection(reversed), options);
            return options;
        }

        private static void AddIfClear(ArrowGrid work, ArrowPiece source, IReadOnlyList<Vector3Int> cells, Vector3Int direction, List<ArrowPiece> options)
        {
            var piece = new ArrowPiece(cells, direction);
            if (piece.PointsAtItself == false && work.IsRayClear(piece.Head + direction, direction, source))
                options.Add(piece);
        }

        /// <summary>The direction of the last segment. A one-cell path gets an arbitrary one.</summary>
        private static Vector3Int GetEndDirection(IReadOnlyList<Vector3Int> cells)
        {
            int last = cells.Count - 1;
            return last == 0 ? Vector3Int.right : cells[last] - cells[last - 1];
        }
    }
}
