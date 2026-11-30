using Inktober2026.Puzzle;
using UnityEngine;

namespace Inktober2026.Relic
{
    /// <summary>
    /// Builds a flat-shaded ball centered on the origin: an icosahedron whose triangles are split into four
    /// as many times as asked, with every point pushed out onto the sphere.
    /// </summary>
    public static class IcosphereBuilder
    {
        private static readonly float Golden = (1f + Mathf.Sqrt(5f)) * 0.5f;

        private static readonly Vector3[] Corners =
        {
            new Vector3(-1f, Golden, 0f), new Vector3(1f, Golden, 0f), new Vector3(-1f, -Golden, 0f), new Vector3(1f, -Golden, 0f),
            new Vector3(0f, -1f, Golden), new Vector3(0f, 1f, Golden), new Vector3(0f, -1f, -Golden), new Vector3(0f, 1f, -Golden),
            new Vector3(Golden, 0f, -1f), new Vector3(Golden, 0f, 1f), new Vector3(-Golden, 0f, -1f), new Vector3(-Golden, 0f, 1f),
        };

        private static readonly int[] Faces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        /// <param name="mesh">An empty mesh to fill.</param>
        /// <param name="diameter">Distance across the ball, in cells.</param>
        /// <param name="subdivisions">How many times every triangle is split into four. Zero gives an icosahedron.</param>
        public static void Build(Mesh mesh, float diameter, int subdivisions)
        {
            var builder = new FlatMeshBuilder();
            float radius = diameter * 0.5f;
            for (int i = 0; i < Faces.Length; i += 3)
                AddFace(builder, Corners[Faces[i]].normalized, Corners[Faces[i + 1]].normalized, Corners[Faces[i + 2]].normalized, radius, subdivisions);

            builder.WriteTo(mesh);
        }

        private static void AddFace(FlatMeshBuilder builder, Vector3 a, Vector3 b, Vector3 c, float radius, int subdivisions)
        {
            if (subdivisions <= 0)
            {
                builder.AddTriangle(a * radius, b * radius, c * radius, a + b + c);
                return;
            }

            var ab = (a + b).normalized;
            var bc = (b + c).normalized;
            var ca = (c + a).normalized;
            int rest = subdivisions - 1;
            AddFace(builder, a, ab, ca, radius, rest);
            AddFace(builder, ab, b, bc, radius, rest);
            AddFace(builder, ca, bc, c, radius, rest);
            AddFace(builder, ab, bc, ca, radius, rest);
        }
    }
}
