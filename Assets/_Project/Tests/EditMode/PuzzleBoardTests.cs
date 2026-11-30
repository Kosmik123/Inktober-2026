using Inktober2026.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class PuzzleBoardTests
    {
        private GameObject host;
        private PuzzleBoard board;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Puzzle Board");
            board = host.AddComponent<PuzzleBoard>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
        }

        [Test]
        public void TheRelicWinsTheRoundOnlyWhenNoPieceIsLeft()
        {
            var flowHost = new GameObject("Game Flow");
            var flow = flowHost.AddComponent<Inktober2026.Game.GameFlow>();
            var serialized = new UnityEditor.SerializedObject(board);
            serialized.FindProperty("gameFlow").objectReferenceValue = flow;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            board.SetSize(new Vector3Int(3, 3, 3));
            // OnEnable does not run in edit mode, so the board makes its grid when it is told to.
            typeof(PuzzleBoard).GetMethod("CreateGrid", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(board, null);
            int blocked = 0;
            board.OnRelicBlocked += () => blocked++;

            Assert.IsFalse(board.TryTakeRelic());
            Assert.AreEqual(1, blocked);

            bool isRemoving = true;
            while (isRemoving)
            {
                isRemoving = false;
                foreach (var piece in new System.Collections.Generic.List<ArrowPiece>(board.Grid.Pieces))
                    if (board.Grid.CanRemove(piece))
                        isRemoving |= board.TryRemove(piece);
            }

            Assert.AreEqual(0, board.Grid.Pieces.Count);
            Assert.AreEqual(Inktober2026.Game.GameState.Playing, flow.State, "the last piece does not win");
            Assert.IsTrue(board.TryTakeRelic());
            Assert.AreEqual(Inktober2026.Game.GameState.Won, flow.State);
            Assert.IsFalse(board.TryTakeRelic(), "only once");
            Assert.AreEqual(1, blocked);

            Object.DestroyImmediate(flowHost);
        }

        [Test]
        public void SizeStartsAsFiveByFiveByFive()
        {
            Assert.AreEqual(new Vector3Int(5, 5, 5), board.Size);
        }

        [Test]
        public void SetSizeChangesTheSizeOfTheNextGrid()
        {
            board.SetSize(new Vector3Int(3, 7, 4));

            Assert.AreEqual(new Vector3Int(3, 7, 4), board.Size);
        }

        [Test]
        public void SetSizeKeepsEveryAxisBetweenOneAndTheMaximum()
        {
            board.SetSize(new Vector3Int(0, -3, 500));

            Assert.AreEqual(1, board.Size.x);
            Assert.AreEqual(1, board.Size.y);
            Assert.AreEqual(12, board.Size.z);
        }
    }
}
