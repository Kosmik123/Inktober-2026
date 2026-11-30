using Inktober2026.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class BackgroundGenerationTests
    {
        private static PuzzleGenerationSettings SettingsFor(Vector3Int size)
        {
            return new PuzzleGenerationSettings(size, 3, 7, 0.3f, 40);
        }

        private static PuzzleGenerationJob CreateJob(Vector3Int size)
        {
            return new PuzzleGenerationJob(SettingsFor(size), 7);
        }

        private static void AssertSamePuzzle(ArrowGrid expected, ArrowGrid actual)
        {
            Assert.AreEqual(expected.Size, actual.Size);
            Assert.AreEqual(expected.Pieces.Count, actual.Pieces.Count);
            for (int i = 0; i < expected.Pieces.Count; i++)
            {
                CollectionAssert.AreEqual(expected.Pieces[i].Cells, actual.Pieces[i].Cells);
                Assert.AreEqual(expected.Pieces[i].Direction, actual.Pieces[i].Direction);
            }
        }

        [Test]
        public void WorkInShortStepsGivesTheSamePuzzleAsAllAtOnce()
        {
            var size = new Vector3Int(5, 5, 7);
            var job = CreateJob(size);

            int calls = 0;
            while (job.IsDone == false)
            {
                job.Advance(0);
                calls++;
            }

            Assert.Greater(calls, 10, "the work is cut into many steps");
            AssertSamePuzzle(ArrowPuzzleGenerator.Generate(SettingsFor(size), 7), job.Result);
        }

        [Test]
        public void ATurnedPuzzleHasTheNewSizeAndCanStillBeSolved()
        {
            var grid = ArrowPuzzleGenerator.Generate(SettingsFor(new Vector3Int(7, 5, 3)), 4);
            var size = new Vector3Int(3, 7, 5);

            var turned = GridTurner.Turn(grid, size);

            Assert.AreEqual(size, turned.Size);
            Assert.AreEqual(new Vector3Int(1, 3, 2), turned.RelicCell);
            Assert.AreEqual(grid.Pieces.Count, turned.Pieces.Count);
            Assert.AreEqual(grid.EmptyCellCount, turned.EmptyCellCount);
            Assert.IsTrue(turned.IsSolvable());
        }

        [Test]
        public void PreparedPuzzlesAreMadeInTheOrderOfUrgency()
        {
            var first = new Vector3Int(5, 5, 5);
            var second = new Vector3Int(3, 3, 3);
            var puzzles = new PreparedPuzzles();
            puzzles.Prepare(new[] { first, second }, CreateJob);

            while (puzzles.IsReady(first) == false)
            {
                Assert.IsFalse(puzzles.IsReady(second));
                puzzles.Advance(0);
            }

            while (puzzles.IsReady(second) == false)
                puzzles.Advance(0);
        }

        [Test]
        public void APreparedPuzzleIsTakenOnceAlsoUnfinishedAndTurned()
        {
            var puzzles = new PreparedPuzzles();
            puzzles.Prepare(new[] { new Vector3Int(5, 3, 3) }, CreateJob);

            Assert.IsTrue(puzzles.TryTake(new Vector3Int(3, 5, 3), out var grid, out int seed));
            Assert.AreEqual(new Vector3Int(3, 5, 3), grid.Size);
            Assert.AreEqual(7, seed);
            Assert.IsFalse(puzzles.TryTake(new Vector3Int(3, 5, 3), out _, out _));
        }

        [Test]
        public void PreparingAgainKeepsWhatFitsAndDropsTheRest()
        {
            int created = 0;
            PuzzleGenerationJob Count(Vector3Int size)
            {
                created++;
                return CreateJob(size);
            }

            var puzzles = new PreparedPuzzles();
            puzzles.Prepare(new[] { new Vector3Int(5, 5, 7), new Vector3Int(3, 3, 3) }, Count);
            puzzles.Prepare(new[] { new Vector3Int(5, 7, 5), new Vector3Int(4, 4, 4) }, Count);

            Assert.AreEqual(3, created, "the 5x5x7 one is kept, turned or not");
            Assert.AreEqual(2, puzzles.Count);
            Assert.IsFalse(puzzles.TryTake(new Vector3Int(3, 3, 3), out _, out _));
        }
    }
}
