using Inktober2026.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class GridCameraFitTests
    {
        [Test]
        public void Radius_OfOddCube_IsHalfDiagonal()
        {
            // 5x5x5 with the relic in the middle (cell 2): the grid reaches 2.5 units along every axis.
            float radius = GridCameraFit.CalculateRadius(new Vector3Int(5, 5, 5), new Vector3Int(2, 2, 2));
            Assert.AreEqual(2.5f * Mathf.Sqrt(3f), radius, 1e-4f);
        }

        [Test]
        public void Radius_GrowsWithGridSize()
        {
            float small = GridCameraFit.CalculateRadius(new Vector3Int(5, 5, 5), new Vector3Int(2, 2, 2));
            float large = GridCameraFit.CalculateRadius(new Vector3Int(12, 12, 12), new Vector3Int(6, 6, 6));
            Assert.Greater(large, small);
        }

        [Test]
        public void Distance_UsesTheNarrowerFieldOfView()
        {
            float landscape = GridCameraFit.CalculateDistance(3f, 60f, 16f / 9f);
            float portrait = GridCameraFit.CalculateDistance(3f, 60f, 9f / 16f);
            Assert.AreEqual(3f / Mathf.Sin(30f * Mathf.Deg2Rad), landscape, 1e-3f);
            Assert.Greater(portrait, landscape);
        }
    }
}
