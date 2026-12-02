using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Small authored flame used when the ledger burns. It is two crossed quads with a flame
    /// texture and a flickering point light, so the Acceptance ending has a visible source of
    /// light without adding a new render pipeline feature or a custom shader.
    /// </summary>
    public class AtticFireEffect : MonoBehaviour
    {
        [SerializeField] private Light fireLight;
        [SerializeField] private Transform[] flameQuads;
        [SerializeField] private float baseLightIntensity = 3.2f;
        [SerializeField] private float flickerSpeed = 9f;
        [SerializeField] private float flameGrowth = 0.08f;

        private bool _active;
        private float _time;
        private Vector3[] _baseScales;

        private void Awake()
        {
            _baseScales = new Vector3[flameQuads != null ? flameQuads.Length : 0];
            for (int i = 0; i < _baseScales.Length; i++)
            {
                if (flameQuads[i] != null)
                {
                    _baseScales[i] = flameQuads[i].localScale;
                }
            }

            Deactivate();
        }

        private void Update()
        {
            if (!_active)
            {
                return;
            }

            _time += Time.deltaTime * flickerSpeed;
            float flicker = 0.82f + Mathf.PerlinNoise(_time, 0.37f) * 0.35f;

            if (fireLight != null)
            {
                fireLight.intensity = baseLightIntensity * flicker;
            }

            for (int i = 0; i < _baseScales.Length; i++)
            {
                if (flameQuads[i] == null)
                {
                    continue;
                }

                float pulse = 1f + Mathf.Sin(_time * (1.1f + i * 0.17f)) * flameGrowth;
                Vector3 scale = _baseScales[i];
                scale.y *= pulse;
                flameQuads[i].localScale = scale;
            }
        }

        public void Activate()
        {
            _active = true;
            _time = 0f;

            if (fireLight != null)
            {
                fireLight.enabled = true;
                fireLight.intensity = baseLightIntensity;
            }

            for (int i = 0; i < _baseScales.Length; i++)
            {
                if (flameQuads[i] != null)
                {
                    flameQuads[i].gameObject.SetActive(true);
                }
            }

            Debug.Log("[Finale] Ledger fire lit.");
        }

        public void Deactivate()
        {
            _active = false;

            if (fireLight != null)
            {
                fireLight.enabled = false;
            }

            for (int i = 0; i < _baseScales.Length; i++)
            {
                if (flameQuads[i] != null)
                {
                    flameQuads[i].gameObject.SetActive(false);
                }
            }
        }

        public bool IsActive => _active;
    }
}
