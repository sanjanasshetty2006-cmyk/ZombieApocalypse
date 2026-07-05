// ============================================================
// LevelUpNotifier.cs — Transient on-screen level-up banner
// Subscribe to OnPlayerLevelUp, animate in/out then hide itself.
// Lives on a Canvas element (e.g. a panel with a CanvasGroup).
// ============================================================

using System.Collections;
using UnityEngine;
using TMPro;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.UI
{
    public class LevelUpNotifier : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private CanvasGroup     _canvasGroup;
        [SerializeField] private TextMeshProUGUI _levelText;

        [Header("Timing")]
        [SerializeField] private float _fadeInDuration  = 0.3f;
        [SerializeField] private float _holdDuration    = 1.5f;
        [SerializeField] private float _fadeOutDuration = 0.5f;

        private Coroutine _activeRoutine;

        // ── Lifecycle ─────────────────────────────────────────

        private void OnEnable()  => GameEvents.OnPlayerLevelUp += HandleLevelUp;
        private void OnDisable() => GameEvents.OnPlayerLevelUp -= HandleLevelUp;

        private void Awake()
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();

            SetAlpha(0f);
        }

        // ── Handler ──────────────────────────────────────────

        private void HandleLevelUp(int newLevel)
        {
            if (_levelText) _levelText.text = $"LEVEL UP!\nLevel {newLevel}";

            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(NotifyRoutine());
        }

        // ── Routine ──────────────────────────────────────────

        private IEnumerator NotifyRoutine()
        {
            // Fade in
            yield return StartCoroutine(FadeRoutine(0f, 1f, _fadeInDuration));

            // Hold
            yield return new WaitForSeconds(_holdDuration);

            // Fade out
            yield return StartCoroutine(FadeRoutine(1f, 0f, _fadeOutDuration));
        }

        private IEnumerator FadeRoutine(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                SetAlpha(Mathf.Lerp(from, to, elapsed / duration));
                yield return null;
            }
            SetAlpha(to);
        }

        private void SetAlpha(float a)
        {
            if (_canvasGroup != null) _canvasGroup.alpha = a;
        }
    }
}
