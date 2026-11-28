using Bipolar.ProceduralMeshes;
using UnityEngine;

namespace Inktober2026.Relic
{
    public class BodyBlockProceduralMesh : ProceduralMesh
    {
        [SerializeField]
        private float baseWidth = 1f;
        
        [SerializeField]
        private float bevel = 0.1f;

        public override void BuildMesh(Mesh mesh)
        {



        }
    }
}
