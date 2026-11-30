using UnityEngine;

namespace Inktober2026.Levels
{
    /// <summary>
    /// Makes the glow of a relic pulse: the emission color of every material under this object is multiplied by a strength
    /// that goes smoothly up and down. The materials are not changed; they need their emission switched on.
    /// </summary>
    public class RelicEmissionPulse : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("The emission color of the material is multiplied by a value between these two.")]
        [SerializeField, Min(0f)]
        private float minIntensity = 0.3f;

        [SerializeField, Min(0f)]
        private float maxIntensity = 1.5f;

        [Tooltip("Seconds from one brightest moment to the next.")]
        [SerializeField, Min(0.1f)]
        private float period = 2f;

        private Renderer[] renderers;
        private Color[] baseColors;
        private MaterialPropertyBlock propertyBlock;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var material = renderers[i].sharedMaterial;
                baseColors[i] = material && material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.black;
            }

            propertyBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            Apply(CalculateIntensity(Time.time, period, minIntensity, maxIntensity));
        }

        /// <summary>The strength at the time: a sine wave that starts halfway between the two limits and goes up first.</summary>
        public static float CalculateIntensity(float time, float period, float min, float max)
        {
            float wave = (Mathf.Sin(time / period * 2f * Mathf.PI) + 1f) * 0.5f;
            return Mathf.Lerp(min, max, wave);
        }

        private void Apply(float intensity)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(EmissionColorId, baseColors[i] * intensity);
                renderers[i].SetPropertyBlock(propertyBlock);
            }
        }

        private void OnDisable()
        {
            foreach (var affected in renderers)
                if (affected)
                    affected.SetPropertyBlock(null);
        }
    }
}
