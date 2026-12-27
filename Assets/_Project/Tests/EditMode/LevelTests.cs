using Inktober2026.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class LevelTests
    {
        [Test]
        public void LandscapeScreenGetsTheLongestSidesAsXAndZ()
        {
            Assert.AreEqual(new Vector3Int(7, 5, 7), GridOrientation.Arrange(new Vector3Int(7, 7, 5), 16f / 9f));
            Assert.AreEqual(new Vector3Int(9, 5, 5), GridOrientation.Arrange(new Vector3Int(5, 5, 9), 16f / 9f));
        }

        [Test]
        public void PortraitScreenGetsTheLongestSideAsTheHeight()
        {
            Assert.AreEqual(new Vector3Int(7, 7, 5), GridOrientation.Arrange(new Vector3Int(7, 7, 5), 9f / 16f));
            Assert.AreEqual(new Vector3Int(5, 9, 5), GridOrientation.Arrange(new Vector3Int(5, 5, 9), 9f / 16f));
        }

        [Test]
        public void ProgressStartsAtTheFirstUnsolvedLevel()
        {
            Assert.AreEqual(0, new LevelProgress(9, 0).CurrentIndex);
            Assert.AreEqual(4, new LevelProgress(9, 4).CurrentIndex);
            Assert.AreEqual(8, new LevelProgress(9, 9).CurrentIndex, "the last level when all are solved");
            Assert.AreEqual(8, new LevelProgress(9, 100).CurrentIndex, "a saved number that is too big");
        }

        [Test]
        public void TheNextLevelOpensOnlyAfterTheCurrentOneIsSolved()
        {
            var progress = new LevelProgress(2, 0);

            Assert.IsFalse(progress.TryAdvance());

            progress.CompleteCurrent();

            Assert.IsTrue(progress.TryAdvance());
            Assert.AreEqual(1, progress.CurrentIndex);
            Assert.IsFalse(progress.HasNext);

            progress.CompleteCurrent();

            Assert.IsFalse(progress.TryAdvance(), "there is no level after the last one");
            Assert.AreEqual(2, progress.CompletedCount);
        }

        [Test]
        public void OnlyUnlockedLevelsCanBeSelected()
        {
            var progress = new LevelProgress(4, 1);

            Assert.IsTrue(progress.IsCompleted(0));
            Assert.IsFalse(progress.IsCompleted(1));
            Assert.IsTrue(progress.IsUnlocked(0));
            Assert.IsTrue(progress.IsUnlocked(1));
            Assert.IsFalse(progress.IsUnlocked(2));

            Assert.IsFalse(progress.TrySelect(-1));
            Assert.IsFalse(progress.TrySelect(2));
            Assert.AreEqual(1, progress.CurrentIndex);

            Assert.IsTrue(progress.TrySelect(0));
            Assert.AreEqual(0, progress.CurrentIndex);

            Assert.IsTrue(progress.TrySelect(1));
            Assert.AreEqual(1, progress.CurrentIndex);
        }
    }
}
