using Bipolar.ProceduralMeshes;
using UnityEngine;

namespace Inktober2026.Relic
{
    /// <summary>A faceted ball centered on the origin, used as the joint between the stones of a snake.</summary>
    [CreateAssetMenu(menuName = "Inktober 2026/Relic/Sphere Procedural Mesh")]
    public class SphereProceduralMesh : ProceduralMesh
    {
        private const int MaxSubdivisions = 4;

        [Tooltip("Distance across the ball. The view scales it by its joint size, so 1 makes that size the real diameter.")]
        [SerializeField]
        [Min(0)]
        private float diameter = 1f;
        public float Diameter
        {
            get => diameter;
            set => SetValue(ref diameter, value);
        }

        [Tooltip("How many times every triangle of the icosahedron is split into four.")]
        [SerializeField]
        [Range(0, MaxSubdivisions)]
        private int subdivisions = 1;
        public int Subdivisions
        {
            get => subdivisions;
            set => SetValue(ref subdivisions, value);
        }

        public override void Validate()
        {
            diameter = Mathf.Max(diameter, 0f);
            subdivisions = Mathf.Clamp(subdivisions, 0, MaxSubdivisions);
        }

        public override void BuildMesh(Mesh mesh)
        {
            IcosphereBuilder.Build(mesh, diameter, subdivisions);
        }
    }
}
