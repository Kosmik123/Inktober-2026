using Inktober2026.Cameras;
using Inktober2026.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class VictoryTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void ARayTellsWhenTheRelicIsWhatItMeetsFirst()
        {
            var grid = new ArrowGrid(new Vector3Int(3, 3, 3), new Vector3Int(1, 1, 1));
            var direction = Vector3.forward;

            Assert.IsFalse(grid.TryRaycast(new Vector3(1f, 1f, -5f), direction, out _, out bool hitsRelic));
            Assert.IsTrue(hitsRelic);

            Assert.IsFalse(grid.TryRaycast(new Vector3(0f, 1f, -5f), direction, out _, out hitsRelic), "past the relic");
            Assert.IsFalse(hitsRelic);

            Assert.IsTrue(grid.TryAdd(new ArrowPiece(new[] { new Vector3Int(1, 1, 0) }, Vector3Int.right)));

            Assert.IsTrue(grid.TryRaycast(new Vector3(1f, 1f, -5f), direction, out var piece, out hitsRelic), "a piece in front");
            Assert.IsNotNull(piece);
            Assert.IsFalse(hitsRelic);
        }

        [Test]
        public void TheCameraGoesFromTheStartToTheEndAsTheCurveSays()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1.2f), new Keyframe(1f, 1f));

            Assert.AreEqual(-20f, VictoryCamera.Evaluate(-20f, -4f, curve, 0f), Tolerance);
            Assert.AreEqual(-0.8f, VictoryCamera.Evaluate(-20f, -4f, curve, 0.5f), Tolerance, "overshoot");
            Assert.AreEqual(-4f, VictoryCamera.Evaluate(-20f, -4f, curve, 1f), Tolerance);
        }
    }
}
