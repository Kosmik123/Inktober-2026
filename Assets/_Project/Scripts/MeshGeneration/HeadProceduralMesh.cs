using Bipolar.ProceduralMeshes;
using UnityEngine;

namespace Inktober2026.Relic
{
    /// <summary>
    /// The head of a snake, pointing along +Z and centered on the origin: a thick base, and a pyramid that is cut short
    /// at the tip. The edges are chamfered like the ones of the body.
    /// </summary>
    [CreateAssetMenu(menuName = "Inktober 2026/Relic/Head Procedural Mesh")]
    public class HeadProceduralMesh : ProceduralMesh
    {
        [Tooltip("Length along Z, in cells.")]
        [SerializeField]
        [Min(0)]
        private float length = 1f;
        public float Length
        {
            get => length;
            set => SetValue(ref length, value);
        }

        [Tooltip("Edge of the square base at the back, in cells.")]
        [SerializeField]
        [Min(0)]
        private float baseWidth = 1f;
        public float BaseWidth
        {
            get => baseWidth;
            set => SetValue(ref baseWidth, value);
        }

        [Tooltip("How long the base keeps its full width before it starts to narrow, measured from the back.")]
        [SerializeField]
        [Min(0)]
        private float baseLength = 0.3f;
        public float BaseLength
        {
            get => baseLength;
            set => SetValue(ref baseLength, value);
        }

        [Tooltip("Edge of the small square at the front, in cells. Zero gives a sharp tip.")]
        [SerializeField]
        [Min(0)]
        private float tipWidth = 0.25f;
        public float TipWidth
        {
            get => tipWidth;
            set => SetValue(ref tipWidth, value);
        }

        [Tooltip("How far the chamfer cuts into the edges, in cells. Toward the tip it gets smaller together with the width.")]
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
            length = Mathf.Max(length, 0f);
            baseWidth = Mathf.Max(baseWidth, 0f);
            tipWidth = Mathf.Clamp(tipWidth, 0f, baseWidth);
            baseLength = Mathf.Clamp(baseLength, 0f, length);
            bevel = Mathf.Clamp(bevel, 0f, Mathf.Min(baseWidth, length) * 0.5f);
        }

        public override void BuildMesh(Mesh mesh)
        {
            float back = -length * 0.5f;
            float front = length * 0.5f;
            float baseHalf = baseWidth * 0.5f;
            float tipHalf = tipWidth * 0.5f;
            float tipBevel = baseWidth > 0f ? bevel * tipWidth / baseWidth : 0f;
            // The base cannot start to narrow before the chamfer of its back edges ends.
            float baseEnd = back + Mathf.Max(baseLength, bevel);

            ChamferedLoft.Build(mesh, new[]
            {
                new ChamferedSection(back, baseHalf - bevel, 0f),
                new ChamferedSection(back + bevel, baseHalf, bevel),
                new ChamferedSection(baseEnd, baseHalf, bevel),
                new ChamferedSection(front, tipHalf, tipBevel),
            });
        }
    }
}
