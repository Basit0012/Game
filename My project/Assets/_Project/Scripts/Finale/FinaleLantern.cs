using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Transfers the attic table lantern into the player's hand and provides the warm practical
    /// light used through the face reveal. The lantern is optional to finish the finale but is
    /// part of the authored sequence and the strongest visual anchor in the attic.
    /// </summary>
    public class FinaleLantern : MonoBehaviour
    {
        [SerializeField] private FinaleManager finaleManager;
        [SerializeField] private GameObject tableLantern;
        [SerializeField] private Light tableLanternLight;
        [SerializeField] private GameObject handLanternRoot;
        [SerializeField] private Light handLanternLight;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pickupClip;

        private float _tableLightBaselineIntensity = 4f;
        private bool _isLit;

        public bool IsLit => _isLit;

        private void Awake()
        {
            if (tableLanternLight != null)
            {
                _tableLightBaselineIntensity = tableLanternLight.intensity;
            }

            ResetLantern();
        }

        public void PickUp()
        {
            if (_isLit)
            {
                return;
            }

            _isLit = true;

            if (tableLantern != null)
            {
                tableLantern.SetActive(false);
            }

            if (tableLanternLight != null)
            {
                tableLanternLight.enabled = false;
            }

            if (handLanternRoot != null)
            {
                handLanternRoot.SetActive(true);
            }

            if (handLanternLight != null)
            {
                handLanternLight.enabled = true;
            }

            if (audioSource != null && pickupClip != null)
            {
                audioSource.PlayOneShot(pickupClip, 0.85f);
            }

            if (finaleManager == null)
            {
                finaleManager = FindFirstObjectByType<FinaleManager>();
            }
            finaleManager?.NotifyLanternLit();

            Debug.Log("[Finale] Lantern taken. Warm practical light is now carried.");
        }

        public void ResetLantern()
        {
            _isLit = false;

            if (tableLantern != null)
            {
                tableLantern.SetActive(true);
            }

            if (tableLanternLight != null)
            {
                tableLanternLight.enabled = true;
                tableLanternLight.intensity = _tableLightBaselineIntensity;
            }

            if (handLanternRoot != null)
            {
                handLanternRoot.SetActive(false);
            }

            if (handLanternLight != null)
            {
                handLanternLight.enabled = false;
            }
        }
    }
}
