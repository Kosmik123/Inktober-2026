using System.Collections.Generic;
using Inktober2026.Puzzle;
using UnityEngine;

namespace Inktober2026.Relic
{
    /// <summary>
    /// Builds a flat-shaded solid along the Z axis by joining consecutive octagonal cross-sections and closing both ends.
    /// A cube with chamfered edges and the head of a snake are both such solids, they differ only in their sections.
    /// Points that fall on each other (a sharp corner, two equal sections) leave no triangles behind.
    /// </summary>
    public static class ChamferedLoft
    {
        private const int CornersCount = 8;
        private const float MinSqrArea = 1e-12f;
        private const float MinSqrDistance = 1e-10f;

        /// <param name="mesh">An empty mesh to fill.</param>
        /// <param name="sections">At least two sections of a convex solid, ordered from the back (lowest Z) to the front.</param>
        public static void Build(Mesh mesh, IReadOnlyList<ChamferedSection> sections)
        {
            var builder = new FlatMeshBuilder();
            var previous = new Vector3[CornersCount];
            var current = new Vector3[CornersCount];

            FillRing(previous, sections[0]);
            AddCap(builder, previous, Vector3.back);

            for (int i = 1; i < sections.Count; i++)
            {
                FillRing(current, sections[i]);
                AddBand(builder, previous, current);
                (previous, current) = (current, previous);
            }

            AddCap(builder, previous, Vector3.forward);
            builder.WriteTo(mesh);
        }

        // The points go counterclockwise in the XY plane, starting at the lower end of the right side.
        private static void FillRing(Vector3[] ring, ChamferedSection section)
        {
            float outer = section.HalfWidth;
            float inner = outer - section.Chamfer;
            float z = section.Z;

            ring[0] = new Vector3(outer, -inner, z);
            ring[1] = new Vector3(outer, inner, z);
            ring[2] = new Vector3(inner, outer, z);
            ring[3] = new Vector3(-inner, outer, z);
            ring[4] = new Vector3(-outer, inner, z);
            ring[5] = new Vector3(-outer, -inner, z);
            ring[6] = new Vector3(-inner, -outer, z);
            ring[7] = new Vector3(inner, -outer, z);
        }

        private static void AddBand(FlatMeshBuilder builder, Vector3[] back, Vector3[] front)
        {
            for (int i = 0; i < CornersCount; i++)
            {
                int next = (i + 1) % CornersCount;
                var sum = back[i] + back[next] + front[i] + front[next];
                var outward = new Vector3(sum.x, sum.y, 0f);

                AddTriangle(builder, back[i], back[next], front[next], outward);
                AddTriangle(builder, back[i], front[next], front[i], outward);
            }
        }

        private static void AddCap(FlatMeshBuilder builder, Vector3[] ring, Vector3 outward)
        {
            var points = new List<Vector3>(CornersCount);
            for (int i = 0; i < ring.Length; i++)
                if (points.Count == 0 || AreApart(points[points.Count - 1], ring[i]))
                    points.Add(ring[i]);

            if (points.Count > 1 && AreApart(points[0], points[points.Count - 1]) == false)
                points.RemoveAt(points.Count - 1);

            for (int i = 2; i < points.Count; i++)
                AddTriangle(builder, points[0], points[i - 1], points[i], outward);
        }

        private static void AddTriangle(FlatMeshBuilder builder, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude <= MinSqrArea)
                return;

            builder.AddTriangle(a, b, c, outward);
        }

        private static bool AreApart(Vector3 a, Vector3 b)
        {
            return (a - b).sqrMagnitude > MinSqrDistance;
        }
    }
}
