// ============================================================
// DamageFlash.cs — Red vignette overlay on player hit
// Attach to a full-screen Image UI element (red tinted, alpha 0).
// Subscribes to OnPlayerHealthChanged and briefly flashes.
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.UI
{
    public class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Image _flashImage;
        [SerializeField] private float _flashAlpha    = 0.4f;
        [SerializeField] private float _flashDuration = 0.2f;

        private float  _previousHealth    = 100f;
        private bool   _initialized       = false;
        private Coroutine _activeRoutine;

        // ── Lifecycle ─────────────────────────────────────────

        private void Awake()
        {
            if (_flashImage == null) _flashImage = GetComponent<Image>();
            SetAlpha(0f);
        }

        private void OnEnable()  => GameEvents.OnPlayerHealthChanged += HandleHealthChanged;
        private void OnDisable() => GameEvents.OnPlayerHealthChanged -= HandleHealthChanged;

        // ── Handler ──────────────────────────────────────────

        private void HandleHealthChanged(float current, float max)
        {
            if (!_initialized)
            {
                _previousHealth = current;
                _initialized    = true;
                return;
            }

            bool tookDamage = current < _previousHealth;
            _previousHealth = current;

            if (tookDamage)
            {
                if (_activeRoutine != null) StopCoroutine(_activeRoutine);
                _activeRoutine = StartCoroutine(FlashRoutine());
            }
        }

        // ── Routine ──────────────────────────────────────────

        private IEnumerator FlashRoutine()
        {
            SetAlpha(_flashAlpha);

            float elapsed = 0f;
            while (elapsed < _flashDuration)
            {
                elapsed += Time.deltaTime;
                SetAlpha(Mathf.Lerp(_flashAlpha, 0f, elapsed / _flashDuration));
                yield return null;
            }

            SetAlpha(0f);
        }

        private void SetAlpha(float a)
        {
            if (_flashImage == null) return;
            var c = _flashImage.color;
            c.a = a;
            _flashImage.color = c;
        }
    }
}
