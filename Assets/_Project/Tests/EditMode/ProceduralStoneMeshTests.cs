using Inktober2026.Relic;
using NUnit.Framework;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class ProceduralStoneMeshTests
    {
        private const float Tolerance = 0.001f;

        private BodyBlockProceduralMesh body;
        private HeadProceduralMesh head;

        [SetUp]
        public void SetUp()
        {
            body = ScriptableObject.CreateInstance<BodyBlockProceduralMesh>();
            head = ScriptableObject.CreateInstance<HeadProceduralMesh>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(body);
            Object.DestroyImmediate(head);
        }

        // Both solids are convex and centered, so every face must turn away from the origin.
        private static void AssertClosedAndFacingOutward(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            var areaSum = Vector3.zero;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                var geometric = Vector3.Cross(b - a, c - a);
                areaSum += geometric;

                Assert.Greater(Vector3.Dot(normals[triangles[i]], (a + b + c) / 3f), 0f, $"normal of triangle {i / 3}");
                Assert.Greater(Vector3.Dot(geometric, (a + b + c) / 3f), 0f, $"winding of triangle {i / 3}");
            }

            Assert.AreEqual(0f, areaSum.magnitude, Tolerance, "a closed surface has no leftover area");
        }

        [Test]
        public void BodyBlockIsAChamferedCube()
        {
            body.BaseWidth = 0.9f;
            body.Bevel = 0.1f;
            var mesh = body.SharedMesh;

            Assert.AreEqual(6 * 2 + 12 * 2 + 8, mesh.triangles.Length / 3);
            Assert.AreEqual(0f, Vector3.Distance(Vector3.one * 0.9f, mesh.bounds.size), Tolerance);
            Assert.AreEqual(0f, mesh.bounds.center.magnitude, Tolerance);
            AssertClosedAndFacingOutward(mesh);
        }

        [Test]
        public void BodyBlockWithoutBevelIsAPlainCube()
        {
            body.Bevel = 0f;
            var mesh = body.SharedMesh;

            Assert.AreEqual(12, mesh.triangles.Length / 3);
            AssertClosedAndFacingOutward(mesh);
        }

        [Test]
        public void BevelIsLimitedToHalfOfTheWidth()
        {
            body.Bevel = 10f;

            Assert.AreEqual(body.BaseWidth * 0.5f, body.Bevel, Tolerance);
            AssertClosedAndFacingOutward(body.SharedMesh);
        }

        [TestCase(0.3f, 0.25f, 0.07f)]
        [TestCase(0f, 0.25f, 0f)]
        [TestCase(0.3f, 0f, 0.1f)]
        [TestCase(1f, 0.25f, 0.1f)]
        public void HeadIsClosedAndKeepsItsSize(float baseLength, float tipWidth, float bevel)
        {
            head.BaseLength = baseLength;
            head.TipWidth = tipWidth;
            head.Bevel = bevel;
            var mesh = head.SharedMesh;

            Assert.AreEqual(0f, Vector3.Distance(Vector3.one, mesh.bounds.size), Tolerance);
            AssertClosedAndFacingOutward(mesh);
        }
    }
}
