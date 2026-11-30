using System.Collections.Generic;
using Inktober2026.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class RelicGuardiansTests
    {
        private static readonly Vector3Int Size = new Vector3Int(5, 5, 5);
        private static readonly Vector3Int Relic = new Vector3Int(2, 2, 2);

        [Test]
        public void TheTwoPiecesCoverAllSixSidesAndNeverBlockEachOtherOrAimAtTheRelic()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var paths = RelicGuardians.CreatePaths(Relic, new System.Random(seed));
                var cells = new HashSet<Vector3Int>();
                foreach (var path in paths)
                    foreach (var cell in path)
                        Assert.IsTrue(cells.Add(cell), "no cell twice");

                Assert.AreEqual(10, cells.Count);
                foreach (var direction in DirectionUtility.All)
                    Assert.IsTrue(cells.Contains(Relic + direction), $"side {direction}, seed {seed}");

                // Both ends of both pieces can be the head: with only the two of them in the grid every line has to be clear.
                foreach (var path in paths)
                {
                    foreach (var oriented in new[] { path, Reversed(path) })
                    {
                        var grid = new ArrowGrid(Size, Relic);
                        var piece = new ArrowPiece(oriented, oriented[4] - oriented[3]);
                        var other = paths[path == paths[0] ? 1 : 0];
                        Assert.IsTrue(grid.TryAdd(piece));
                        Assert.IsTrue(grid.TryAdd(new ArrowPiece(other, other[4] - other[3])));
                        Assert.IsTrue(grid.CanRemove(piece), $"seed {seed}");
                    }
                }
            }
        }

        [TestCase(5, 5, 5)]
        [TestCase(9, 5, 7)]
        public void AGeneratedGridHasBothGuardiansIsFullAndCanBeSolved(int x, int y, int z)
        {
            var settings = new PuzzleGenerationSettings(new Vector3Int(x, y, z), 3, 7, 0.3f, 40, true, 0.5f);
            for (int seed = 0; seed < 3; seed++)
            {
                var grid = ArrowPuzzleGenerator.Generate(settings, seed);

                Assert.AreEqual(0, grid.EmptyCellCount);
                Assert.IsTrue(grid.IsSolvable());
                Assert.AreEqual(2, FindGuardians(grid).Count);
                foreach (var guardian in FindGuardians(grid))
                    Assert.Greater(BurialDepth.CountRequiredRemovals(grid, guardian), 0, $"seed {seed}: not free at the start");
            }
        }

        [Test]
        public void AGridWithoutRoomAroundTheRelicIsGeneratedWithoutGuardians()
        {
            var settings = new PuzzleGenerationSettings(new Vector3Int(5, 2, 5), 3, 7, 0.3f, 40, true);

            var grid = ArrowPuzzleGenerator.Generate(settings, 1);

            Assert.IsTrue(grid.IsSolvable());
        }

        [Test]
        public void BurialDepthCountsTheWholeChainOfBlockers()
        {
            var grid = new ArrowGrid(new Vector3Int(6, 3, 1), new Vector3Int(0, 2, 0));
            var first = new ArrowPiece(new[] { new Vector3Int(0, 0, 0) }, Vector3Int.right);
            var second = new ArrowPiece(new[] { new Vector3Int(2, 0, 0) }, Vector3Int.up);
            var third = new ArrowPiece(new[] { new Vector3Int(2, 1, 0) }, Vector3Int.right);
            var aside = new ArrowPiece(new[] { new Vector3Int(5, 2, 0) }, Vector3Int.up);
            foreach (var piece in new[] { first, second, third, aside })
                Assert.IsTrue(grid.TryAdd(piece));

            Assert.AreEqual(2, BurialDepth.CountRequiredRemovals(grid, first));
            Assert.AreEqual(0, BurialDepth.CountRequiredRemovals(grid, third));
        }

        private static List<Vector3Int> Reversed(List<Vector3Int> path)
        {
            var reversed = new List<Vector3Int>(path);
            reversed.Reverse();
            return reversed;
        }

        /// <summary>The pieces of five cells that stay next to the relic, over a side or an edge of it.</summary>
        private static List<ArrowPiece> FindGuardians(ArrowGrid grid)
        {
            var guardians = new List<ArrowPiece>();
            foreach (var piece in grid.Pieces)
            {
                bool wraps = piece.Cells.Count == 5;
                foreach (var cell in piece.Cells)
                    wraps &= (cell - grid.RelicCell).sqrMagnitude <= 2;

                if (wraps)
                    guardians.Add(piece);
            }

            return guardians;
        }
    }
}
