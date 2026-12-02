using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Sells the wet Daniel portrait with animated running streaks and a glossy property block.
    /// The drips are independent quads so the effect does not require a custom shader or a new
    /// texture import, and it remains readable in the existing URP lighting.
    /// </summary>
    public class WetPortraitEffect : MonoBehaviour
    {
        [Header("Portrait")]
        [SerializeField] private Renderer portraitRenderer;
        [SerializeField] private Color dryTint = new Color(0.78f, 0.76f, 0.72f, 1f);
        [SerializeField] private Color wetTint = new Color(0.52f, 0.58f, 0.58f, 1f);

        [Header("Drips")]
        [SerializeField] private Transform[] dripTransforms;
        [SerializeField] private Renderer[] dripRenderers;
        [SerializeField] private Color dripColor = new Color(0.12f, 0.16f, 0.15f, 0.55f);
        [SerializeField, Min(0.01f)] private float dripSpeed = 0.22f;
        [SerializeField, Min(0.01f)] private float dripCycleSeconds = 6.5f;

        private readonly float[] _phases = new float[16];
        private readonly float[] _lengths = new float[16];
        private readonly float[] _tops = new float[16];
        private MaterialPropertyBlock _portraitBlock;
        private MaterialPropertyBlock _dripBlock;
        private bool _examined;
        private float _elapsed;

        private void Awake()
        {
            _portraitBlock = new MaterialPropertyBlock();
            _dripBlock = new MaterialPropertyBlock();
            CacheDripGeometry();
            ApplyPortraitLook(false);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime * Mathf.Max(0.05f, dripSpeed) * 4.5f * (_examined ? 1.8f : 1f);
            AnimateDrips();
        }

        public void SetExamined(bool examined)
        {
            _examined = examined;
            ApplyPortraitLook(examined);
        }

        public void ResetEffect()
        {
            _examined = false;
            _elapsed = 0f;
            ApplyPortraitLook(false);
        }

        private void CacheDripGeometry()
        {
            if (dripTransforms == null)
            {
                return;
            }

            for (int i = 0; i < dripTransforms.Length && i < _phases.Length; i++)
            {
                Transform drip = dripTransforms[i];
                if (drip == null)
                {
                    continue;
                }

                _phases[i] = (i * 0.618f) % 1f;
                _lengths[i] = Mathf.Max(0.04f, drip.localScale.y);
                _tops[i] = drip.localPosition.y + _lengths[i] * 0.5f;
            }
        }

        private void AnimateDrips()
        {
            if (dripTransforms == null)
            {
                return;
            }

            for (int i = 0; i < dripTransforms.Length && i < _phases.Length; i++)
            {
                Transform drip = dripTransforms[i];
                if (drip == null)
                {
                    continue;
                }

                float cycle = Mathf.Repeat(_elapsed / Mathf.Max(0.01f, dripCycleSeconds) + _phases[i], 1f);
                float growth = Mathf.SmoothStep(0.18f, 1f, cycle);
                float length = _lengths[i] * growth;
                Vector3 scale = drip.localScale;
                scale.y = length;
                drip.localScale = scale;

                Vector3 position = drip.localPosition;
                position.y = _tops[i] - length * 0.5f;
                drip.localPosition = position;

                if (dripRenderers != null && i < dripRenderers.Length && dripRenderers[i] != null)
                {
                    float alpha = dripColor.a * Mathf.Lerp(0.55f, 1f, growth);
                    Color color = dripColor;
                    color.a = alpha;
                    _dripBlock.SetColor("_BaseColor", color);
                    dripRenderers[i].SetPropertyBlock(_dripBlock);
                }
            }
        }

        private void ApplyPortraitLook(bool examined)
        {
            if (portraitRenderer == null)
            {
                return;
            }

            Color tint = examined ? wetTint : dryTint;
            portraitRenderer.GetPropertyBlock(_portraitBlock);
            _portraitBlock.SetColor("_BaseColor", tint);
            _portraitBlock.SetFloat("_Smoothness", examined ? 0.96f : 0.88f);
            _portraitBlock.SetFloat("_Metallic", 0.04f);
            portraitRenderer.SetPropertyBlock(_portraitBlock);
        }
    }
}
