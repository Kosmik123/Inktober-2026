using Bipolar.ProceduralMeshes;
using UnityEngine;

namespace Inktober2026.Relic
{
    /// <summary>A stone of the body of a snake: a cube with chamfered edges and corners, centered on the origin.</summary>
    [CreateAssetMenu(menuName = "Inktober 2026/Relic/Body Block Procedural Mesh")]
    public class BodyBlockProceduralMesh : ProceduralMesh
    {
        [Tooltip("Edge of the cube, in cells.")]
        [SerializeField]
        [Min(0)]
        private float baseWidth = 1f;
        public float BaseWidth
        {
            get => baseWidth;
            set => SetValue(ref baseWidth, value);
        }

        [Tooltip("How far the chamfer cuts into every edge, in cells. At most half of the width.")]
        [SerializeField]
        [Min(0)]
        private float bevel = 0.1f;
        public float Bevel
        {
            get => bevel;
            set => SetValue(ref bevel, value);
        }

        public override void Validate()
        {
            baseWidth = Mathf.Max(baseWidth, 0f);
            bevel = Mathf.Clamp(bevel, 0f, baseWidth * 0.5f);
        }

        public override void BuildMesh(Mesh mesh)
        {
            float half = baseWidth * 0.5f;
            float inner = half - bevel;

            ChamferedLoft.Build(mesh, new[]
            {
                new ChamferedSection(-half, inner, 0f),
                new ChamferedSection(-inner, half, bevel),
                new ChamferedSection(inner, half, bevel),
                new ChamferedSection(half, inner, 0f),
            });
        }
    }
}
