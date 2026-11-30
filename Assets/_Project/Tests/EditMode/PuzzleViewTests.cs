using Inktober2026.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class PuzzleViewTests
    {
        private GameObject host;
        private PuzzleView view;
        private ArrowGrid grid;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Puzzle View");
            view = host.AddComponent<PuzzleView>();
            grid = ArrowPuzzleGenerator.Generate(PuzzleGenerationSettings.Default, 3);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
        }

        [Test]
        public void ShowMakesAStoneForEveryCellAndTheHeadPointsAlongTheDirection()
        {
            view.Show(grid);

            Assert.AreEqual(grid.Pieces.Count, host.transform.childCount);
            foreach (var piece in grid.Pieces)
            {
                var pieceObject = view.GetPieceObject(piece);
                Assert.AreEqual(2 * piece.Cells.Count - 1, pieceObject.transform.childCount, "stones and the joints between them");

                var head = pieceObject.transform.GetChild(piece.Cells.Count - 1);
                Assert.AreEqual(0f, Vector3.Distance((Vector3)piece.Direction, head.localRotation * Vector3.forward), 0.001f);
            }
        }

        [Test]
        public void BodyStonesLieNearTheirCellsAndTheHeadStaysCentered()
        {
            view.Show(grid);

            bool isAnyShifted = false;
            foreach (var piece in grid.Pieces)
            {
                var parts = view.GetPieceObject(piece).transform;
                int count = piece.Cells.Count;
                for (int i = 0; i < count; i++)
                {
                    var shift = parts.GetChild(i).GetChild(0).localPosition;
                    Assert.AreEqual(0f, Vector3.Distance((Vector3)piece.Cells[i], parts.GetChild(i).localPosition), 0.001f, "the moving object stays in the cell");
                    Assert.LessOrEqual(shift.magnitude, 0.0501f);
                    isAnyShifted |= shift != Vector3.zero;
                }

                Assert.AreEqual(Vector3.zero, parts.GetChild(count - 1).GetChild(0).localPosition, "head");
                for (int i = 0; i < count - 1; i++)
                {
                    var expected = (parts.GetChild(i).GetChild(0).localPosition + parts.GetChild(i + 1).GetChild(0).localPosition) * 0.5f;
                    Assert.AreEqual(0f, Vector3.Distance(expected, parts.GetChild(count + i).GetChild(0).localPosition), 0.001f, "joint");
                }
            }

            Assert.IsTrue(isAnyShifted);
        }

        [Test]
        public void TheViewPrefabHasAFadeShaderThatTheGraphicsDeviceCanUse()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Puzzle View.prefab");
            var serialized = new UnityEditor.SerializedObject(prefab.GetComponent<PuzzleView>());

            var shader = (Shader)serialized.FindProperty("fadeShader").objectReferenceValue;

            Assert.IsNotNull(shader);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
            var material = new Material(shader);
            for (int pass = 0; pass < material.passCount; pass++)
                UnityEditor.ShaderUtil.CompilePass(material, pass, true);

            var errors = string.Join("\n", System.Array.ConvertAll(UnityEditor.ShaderUtil.GetShaderMessages(shader), message => message.message));
            Object.DestroyImmediate(material);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader), errors);
        }

        [Test]
        public void RemoveTakesTheObjectAwayAtOnce()
        {
            view.Show(grid);
            var first = grid.Pieces[0];

            view.Remove(first);

            Assert.IsNull(view.GetPieceObject(first));
            Assert.AreEqual(grid.Pieces.Count - 1, host.transform.childCount);
        }

        [Test]
        public void SlideOutKeepsTheObjectUntilItsStonesAreOut()
        {
            view.Show(grid);
            var first = grid.Pieces[0];

            view.SlideOut(first);

            Assert.IsNull(view.GetPieceObject(first), "no longer a piece that can be bumped");
            Assert.AreEqual(grid.Pieces.Count, host.transform.childCount, "still sliding");
        }

        [Test]
        public void ClearTakesEverythingAwayIncludingSlidingPieces()
        {
            view.Show(grid);
            view.SlideOut(grid.Pieces[0]);

            view.Clear();

            Assert.AreEqual(0, host.transform.childCount);
        }
    }
}
