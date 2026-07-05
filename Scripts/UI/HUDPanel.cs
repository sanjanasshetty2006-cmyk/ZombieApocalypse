// ============================================================
// HUDPanel.cs — In-game heads-up display
// Updates health bar, ammo counter, XP bar, coins, objective.
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.UI
{
    public class HUDPanel : MonoBehaviour, IUIPanel
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Health")]
        [SerializeField] private Slider    _healthBar;
        [SerializeField] private TextMeshProUGUI _healthText;

        [Header("Ammo")]
        [SerializeField] private TextMeshProUGUI _ammoText;       // "12 / 120"
        [SerializeField] private TextMeshProUGUI _reloadingText;

        [Header("XP & Level")]
        [SerializeField] private Slider    _xpBar;
        [SerializeField] private TextMeshProUGUI _levelText;

        [Header("Coins")]
        [SerializeField] private TextMeshProUGUI _coinsText;

        [Header("Objective")]
        [SerializeField] private TextMeshProUGUI _objectiveText;
        [SerializeField] private Slider          _objectiveBar;

        [Header("Crosshair")]
        [SerializeField] private RectTransform _crosshair;

        [Header("Reload Indicator")]
        [SerializeField] private GameObject _reloadIndicator;

        // ── IUIPanel ──────────────────────────────────────────
        public bool IsVisible => gameObject.activeSelf;
        public void Show()    { gameObject.SetActive(true);  }
        public void Hide()    { gameObject.SetActive(false); }
        public void Refresh() { /* values driven by events */ }

        // ── Lifecycle ─────────────────────────────────────────
        private void Awake()
        {
            GameEvents.OnWeaponReloadStart += HandleReloadStart;
            GameEvents.OnWeaponReloadEnd   += HandleReloadEnd;
        }

        private void OnDestroy()
        {
            GameEvents.OnWeaponReloadStart -= HandleReloadStart;
            GameEvents.OnWeaponReloadEnd   -= HandleReloadEnd;
        }

        private void HandleReloadStart() => SetReloadIndicator(true);
        private void HandleReloadEnd()   => SetReloadIndicator(false);

        // ── Public Update Methods (called by UIManager) ───────

        public void UpdateHealth(float current, float max)
        {
            if (_healthBar)  _healthBar.value  = max > 0 ? current / max : 0f;
            if (_healthText) _healthText.text  = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        public void UpdateAmmo(int current, int reserve)
        {
            if (_ammoText) _ammoText.text = $"{current} <size=70%>/ {reserve}</size>";
        }

        public void UpdateXP(int current, int toNext)
        {
            if (_xpBar) _xpBar.value = toNext > 0 ? (float)current / toNext : 0f;
        }

        public void UpdateLevel(int level)
        {
            if (_levelText) _levelText.text = $"LVL {level}";
        }

        public void UpdateCoins(int coins)
        {
            if (_coinsText) _coinsText.text = $"${coins}";
        }

        public void UpdateObjective(ObjectiveData data)
        {
            if (_objectiveText)
            {
                string progress = data.Type == ObjectiveType.KillCount
                    ? $"{data.Current} / {data.Target}"
                    : FormatTime(data.Current);

                _objectiveText.text = $"{data.Description}\n{progress}";
            }

            if (_objectiveBar)
                _objectiveBar.value = data.Progress;
        }

        // ── Helpers ──────────────────────────────────────────

        private void SetReloadIndicator(bool active)
        {
            if (_reloadIndicator) _reloadIndicator.SetActive(active);
            if (_reloadingText)   _reloadingText.gameObject.SetActive(active);
        }

        private string FormatTime(int totalSeconds)
        {
            int m = totalSeconds / 60;
            int s = totalSeconds % 60;
            return $"{m:00}:{s:00}";
        }
    }
}
