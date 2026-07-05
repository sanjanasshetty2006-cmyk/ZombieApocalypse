// ============================================================
// CrosshairController.cs — Dynamic crosshair behaviour
// Expands when firing, contracts when idle.
// Hides when paused or dead.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.UI
{
    public class CrosshairController : MonoBehaviour
    {
        [Header("Crosshair Arms (RectTransform children)")]
        [SerializeField] private RectTransform _top;
        [SerializeField] private RectTransform _bottom;
        [SerializeField] private RectTransform _left;
        [SerializeField] private RectTransform _right;

        [Header("Spread")]
        [SerializeField] private float _baseSpread    = 20f;
        [SerializeField] private float _maxSpread     = 60f;
        [SerializeField] private float _expandAmount  = 30f;    // added on fire
        [SerializeField] private float _contractSpeed = 120f;   // units per second recovery

        private float _currentSpread;
        private bool  _visible = true;

        // ── Lifecycle ─────────────────────────────────────────

        private void Awake()
        {
            _currentSpread = _baseSpread;
        }

        private void OnEnable()
        {
            GameEvents.OnWeaponFired     += HandleWeaponFired;
            GameEvents.OnGamePaused      += Hide;
            GameEvents.OnGameResumed     += Show;
            GameEvents.OnPlayerDied      += Hide;
        }

        private void OnDisable()
        {
            GameEvents.OnWeaponFired     -= HandleWeaponFired;
            GameEvents.OnGamePaused      -= Hide;
            GameEvents.OnGameResumed     -= Show;
            GameEvents.OnPlayerDied      -= Hide;
        }

        private void Update()
        {
            // Contract back toward base spread
            if (_currentSpread > _baseSpread)
            {
                _currentSpread -= _contractSpeed * Time.deltaTime;
                _currentSpread  = Mathf.Max(_currentSpread, _baseSpread);
            }

            ApplySpread();
        }

        // ── Handlers ──────────────────────────────────────────

        private void HandleWeaponFired()
        {
            _currentSpread = Mathf.Min(_currentSpread + _expandAmount, _maxSpread);
        }

        private void Show() { gameObject.SetActive(true);  _visible = true;  }
        private void Hide() { gameObject.SetActive(false); _visible = false; }

        // ── Helpers ──────────────────────────────────────────

        private void ApplySpread()
        {
            if (_top)    _top.anchoredPosition    = new Vector2(0f,  _currentSpread);
            if (_bottom) _bottom.anchoredPosition = new Vector2(0f, -_currentSpread);
            if (_left)   _left.anchoredPosition   = new Vector2(-_currentSpread, 0f);
            if (_right)  _right.anchoredPosition  = new Vector2( _currentSpread, 0f);
        }
    }
}
