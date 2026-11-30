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

        private static void AssertMappedForTextures(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            var uvs = mesh.uv;
            var triangles = mesh.triangles;
            Assert.AreEqual(vertices.Length, uvs.Length);
            Assert.AreEqual(vertices.Length, tangents.Length);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var firstUv = uvs[b] - uvs[a];
                var secondUv = uvs[c] - uvs[a];
                float area = firstUv.x * secondUv.y - firstUv.y * secondUv.x;

                // Front faces go clockwise, and so they do on the texture when it is not mirrored.
                Assert.Less(area, 0f, $"uv of triangle {i / 3}");

                var firstEdge = vertices[b] - vertices[a];
                var secondEdge = vertices[c] - vertices[a];
                var alongU = ((firstEdge * secondUv.y - secondEdge * firstUv.y) / area).normalized;
                var alongV = ((secondEdge * firstUv.x - firstEdge * secondUv.x) / area).normalized;
                var tangent = (Vector3)tangents[a];
                var bitangent = Vector3.Cross(normals[a], tangent) * tangents[a].w;

                Assert.AreEqual(1f, tangent.magnitude, Tolerance, $"tangent of triangle {i / 3}");
                Assert.AreEqual(0f, Vector3.Dot(tangent, normals[a]), Tolerance, $"tangent of triangle {i / 3}");
                Assert.Greater(Vector3.Dot(tangent, alongU), 0.7f, $"tangent along U, triangle {i / 3}");
                Assert.Greater(Vector3.Dot(bitangent, alongV), 0.7f, $"bitangent along V, triangle {i / 3}");
            }
        }

        [Test]
        public void TheBodyTheHeadAndTheBallCanBeTextured()
        {
            var ball = ScriptableObject.CreateInstance<SphereProceduralMesh>();
            AssertMappedForTextures(body.SharedMesh);
            AssertMappedForTextures(head.SharedMesh);
            AssertMappedForTextures(ball.SharedMesh);
            Object.DestroyImmediate(ball);
        }

        [Test]
        public void AFaceOfACellWideBlockTakesTheWholeTexture()
        {
            body.BaseWidth = 1f;
            body.Bevel = 0f;
            var mesh = body.SharedMesh;
            var vertices = mesh.vertices;
            var uvs = mesh.uv;
            var normals = mesh.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                Assert.AreEqual(0.5f, Mathf.Abs(uvs[i].x - 0.5f), Tolerance);
                Assert.AreEqual(0.5f, Mathf.Abs(uvs[i].y - 0.5f), Tolerance);
                if (normals[i] == Vector3.back)
                    Assert.AreEqual(0f, Vector2.Distance(new Vector2(vertices[i].x + 0.5f, vertices[i].y + 0.5f), uvs[i]), Tolerance);
            }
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
