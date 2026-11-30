using System.Collections.Generic;
using UnityEngine;

namespace Inktober2026.Puzzle
{
    /// <summary>
    /// Collects flat-shaded triangles (every triangle has its own vertices and one normal) and writes them into a mesh.
    /// The UVs are a box mapping: a triangle is projected along the axis its normal is closest to, so that, seen from outside,
    /// U goes right and V goes up (on the top and the bottom, V goes toward +Z and -Z). One unit of the mesh is one unit
    /// of UV, and the point straight ahead of the origin is in the middle of the texture.
    /// </summary>
    public sealed class FlatMeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector4> tangents = new List<Vector4>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        /// <summary>Adds a flat triangle that faces the side the outward vector points to.</summary>
        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, outward) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }

            normal.Normalize();
            GetMappingAxes(normal, out var right, out var up);
            var tangent = (Vector4)Vector3.ProjectOnPlane(right, normal).normalized;
            tangent.w = Vector3.Dot(Vector3.Cross(normal, tangent), up) < 0f ? -1f : 1f;

            int index = vertices.Count;
            AddVertex(a, normal, tangent, right, up);
            AddVertex(b, normal, tangent, right, up);
            AddVertex(c, normal, tangent, right, up);
            triangles.Add(index);
            triangles.Add(index + 1);
            triangles.Add(index + 2);
        }

        /// <summary>Adds a flat quad given by its corners in the order around it; it faces the side the outward vector points to.</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            AddTriangle(a, b, c, outward);
            AddTriangle(a, c, d, outward);
        }

        /// <summary>Puts the collected triangles into an empty mesh.</summary>
        public void WriteTo(Mesh mesh)
        {
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private void AddVertex(Vector3 position, Vector3 normal, Vector4 tangent, Vector3 right, Vector3 up)
        {
            vertices.Add(position);
            normals.Add(normal);
            tangents.Add(tangent);
            uvs.Add(new Vector2(Vector3.Dot(position, right) + 0.5f, Vector3.Dot(position, up) + 0.5f));
        }

        // The directions of U and V of the side of the box that the normal is closest to.
        private static void GetMappingAxes(Vector3 normal, out Vector3 right, out Vector3 up)
        {
            float x = Mathf.Abs(normal.x);
            float y = Mathf.Abs(normal.y);
            float z = Mathf.Abs(normal.z);
            Vector3 side;
            if (y > x && y > z)
            {
                side = new Vector3(0f, Mathf.Sign(normal.y), 0f);
                up = new Vector3(0f, 0f, side.y);
            }
            else
            {
                side = x > z ? new Vector3(Mathf.Sign(normal.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(normal.z));
                up = Vector3.up;
            }

            right = Vector3.Cross(up, -side);
        }
    }
}
