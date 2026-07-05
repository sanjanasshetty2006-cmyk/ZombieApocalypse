// ============================================================
// Phase2UIPanels.cs — All Phase 2 UI panels in one file
// Follows same IUIPanel pattern as Phase 1 MenuPanels.cs.
// Each panel is a separate class in the ZombieApocalypse.UI namespace.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.UI
{
    // ============================================================
    // ShopPanel — displays ShopCatalog items, handles purchase UI
    // ============================================================
    public class ShopPanel : MonoBehaviour, IUIPanel
    {
        [Header("Layout")]
        [SerializeField] private Transform        _contentParent;
        [SerializeField] private GameObject       _shopItemRowPrefab;
        [SerializeField] private Button           _closeButton;
        [SerializeField] private TextMeshProUGUI  _coinDisplay;
        [SerializeField] private TextMeshProUGUI  _feedbackText;
        [SerializeField] private TabGroup         _tabGroup;   // optional tab bar by category

        public bool IsVisible => gameObject.activeSelf;

        private List<ShopItemData> _currentItems = new List<ShopItemData>();

        private void Start()
        {
            _closeButton?.onClick.AddListener(Hide);
            GameEvents.OnPlayerCoinsChanged += UpdateCoinDisplay;
            Hide();
        }

        private void OnDestroy()
        {
            GameEvents.OnPlayerCoinsChanged -= UpdateCoinDisplay;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Refresh();
            GameEvents.PublishShopOpened(true);
            GameEvents.PublishAudioEvent(AudioEventType.UIMenuOpen, Vector3.zero);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            GameEvents.PublishShopOpened(false);
            GameEvents.PublishAudioEvent(AudioEventType.UIMenuClose, Vector3.zero);
        }

        public void Refresh()
        {
            // Update coin display
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null && _coinDisplay != null)
                _coinDisplay.text = $"Coins: {save.Coins}";

            PopulateCategory(ShopCategory.Ammo); // default view
        }

        public void PopulateCategory(ShopCategory category)
        {
            // Clear existing rows
            foreach (Transform child in _contentParent)
                Destroy(child.gameObject);

            _currentItems = ShopManager.Instance.GetCatalogByCategory(category);

            foreach (var item in _currentItems)
            {
                var row = Instantiate(_shopItemRowPrefab, _contentParent);
                var ui  = row.GetComponent<ShopItemRow>();
                if (ui != null)
                    ui.Initialize(item, OnPurchasePressed);
            }
        }

        private void OnPurchasePressed(ShopItemData item)
        {
            bool success = ShopManager.Instance.TryPurchase(item);
            if (_feedbackText != null)
            {
                _feedbackText.text = success
                    ? $"Purchased: {item.DisplayName}"
                    : "Not enough coins!";
            }
        }

        private void UpdateCoinDisplay(int total)
        {
            if (_coinDisplay != null)
                _coinDisplay.text = $"Coins: {total}";
        }
    }

    // ── Shop Item Row ─────────────────────────────────────────

    public class ShopItemRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _costText;
        [SerializeField] private Button          _buyButton;

        private ShopItemData _item;
        private System.Action<ShopItemData> _onPurchase;

        public void Initialize(ShopItemData item, System.Action<ShopItemData> onPurchase)
        {
            _item       = item;
            _onPurchase = onPurchase;

            if (_nameText) _nameText.text = item.DisplayName;
            if (_costText) _costText.text = $"{item.Cost} coins";
            _buyButton?.onClick.AddListener(() => _onPurchase?.Invoke(_item));
        }
    }

    // ── Tab Group helper ─────────────────────────────────────

    public class TabGroup : MonoBehaviour
    {
        [SerializeField] private Button[] _tabs;
        [SerializeField] private ShopPanel _shopPanel;
        [SerializeField] private ShopCategory[] _categories;

        private void Start()
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                int idx = i;
                _tabs[i].onClick.AddListener(() =>
                    _shopPanel.PopulateCategory(_categories[idx]));
            }
        }
    }

    // ============================================================
    // SkillTreePanel — shows SkillData, allows spending skill points
    // ============================================================
    public class SkillTreePanel : MonoBehaviour, IUIPanel
    {
        [Header("Skill Buttons")]
        [SerializeField] private Button           _damagePlusBtn;
        [SerializeField] private Button           _healthPlusBtn;
        [SerializeField] private Button           _sprintPlusBtn;
        [SerializeField] private Button           _reloadPlusBtn;

        [Header("Level Labels")]
        [SerializeField] private TextMeshProUGUI  _damageLevelText;
        [SerializeField] private TextMeshProUGUI  _healthLevelText;
        [SerializeField] private TextMeshProUGUI  _sprintLevelText;
        [SerializeField] private TextMeshProUGUI  _reloadLevelText;

        [Header("Points")]
        [SerializeField] private TextMeshProUGUI  _skillPointsText;
        [SerializeField] private Button           _closeButton;

        private SkillSystem _skillSystem;

        public bool IsVisible => gameObject.activeSelf;

        private void Start()
        {
            _closeButton?.onClick.AddListener(Hide);
            _damagePlusBtn?.onClick.AddListener(() => Upgrade("Damage"));
            _healthPlusBtn?.onClick.AddListener(() => Upgrade("Health"));
            _sprintPlusBtn?.onClick.AddListener(() => Upgrade("Sprint"));
            _reloadPlusBtn?.onClick.AddListener(() => Upgrade("Reload"));

            GameEvents.OnSkillDataChanged += HandleSkillDataChanged;
            Hide();
        }

        private void OnDestroy()
        {
            GameEvents.OnSkillDataChanged -= HandleSkillDataChanged;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            _skillSystem = FindObjectOfType<SkillSystem>();
            Refresh();
            GameEvents.PublishAudioEvent(AudioEventType.UIMenuOpen, Vector3.zero);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            GameEvents.PublishAudioEvent(AudioEventType.UIMenuClose, Vector3.zero);
        }

        public void Refresh()
        {
            if (_skillSystem == null) return;
            UpdateDisplay(_skillSystem.SkillData);
        }

        private void Upgrade(string skillName)
        {
            _skillSystem?.TryUpgrade(skillName);
        }

        private void HandleSkillDataChanged(SkillData data)
        {
            UpdateDisplay(data);
        }

        private void UpdateDisplay(SkillData data)
        {
            if (_skillPointsText) _skillPointsText.text = $"Skill Points: {data.SkillPoints}";
            if (_damageLevelText) _damageLevelText.text = $"Damage Lv.{data.DamageLevel}/{SkillData.MaxSkillLevel}";
            if (_healthLevelText) _healthLevelText.text = $"Health Lv.{data.HealthLevel}/{SkillData.MaxSkillLevel}";
            if (_sprintLevelText) _sprintLevelText.text = $"Sprint Lv.{data.SprintLevel}/{SkillData.MaxSkillLevel}";
            if (_reloadLevelText) _reloadLevelText.text = $"Reload Lv.{data.ReloadSpeedLevel}/{SkillData.MaxSkillLevel}";
        }
    }

    // ============================================================
    // WeaponSelectPanel — shows owned weapons, lets player switch
    // ============================================================
    public class WeaponSelectPanel : MonoBehaviour, IUIPanel
    {
        [Header("Weapon Slots")]
        [SerializeField] private Button[]          _weaponButtons;   // one per WeaponType (excl. Grenade)
        [SerializeField] private TextMeshProUGUI[] _weaponLabels;
        [SerializeField] private Image[]           _lockedOverlays;

        [SerializeField] private Button            _closeButton;

        private ZombieApocalypse.Weapons.WeaponManager _weaponManager;

        public bool IsVisible => gameObject.activeSelf;

        private void Start()
        {
            _closeButton?.onClick.AddListener(Hide);
            GameEvents.OnWeaponEquipped += HandleWeaponEquipped;
            Hide();
        }

        private void OnDestroy()
        {
            GameEvents.OnWeaponEquipped -= HandleWeaponEquipped;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            _weaponManager = FindObjectOfType<ZombieApocalypse.Weapons.WeaponManager>();
            Refresh();
            GameEvents.PublishAudioEvent(AudioEventType.UIMenuOpen, Vector3.zero);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            GameEvents.PublishAudioEvent(AudioEventType.UIMenuClose, Vector3.zero);
        }

        public void Refresh()
        {
            var types = new[] { WeaponType.Pistol, WeaponType.Shotgun, WeaponType.AssaultRifle };

            for (int i = 0; i < types.Length && i < _weaponButtons.Length; i++)
            {
                bool owned = SaveManager.Instance.OwnsWeapon(types[i]);
                int  idx   = i;
                WeaponType wt = types[i];

                _weaponButtons[i].interactable = owned;
                _weaponButtons[i].onClick.RemoveAllListeners();
                _weaponButtons[i].onClick.AddListener(() =>
                {
                    _weaponManager?.EquipWeapon(wt);
                    Hide();
                });

                if (_weaponLabels != null && i < _weaponLabels.Length)
                    _weaponLabels[i].text = owned ? wt.ToString() : "LOCKED";

                if (_lockedOverlays != null && i < _lockedOverlays.Length)
                    _lockedOverlays[i].gameObject.SetActive(!owned);
            }
        }

        private void HandleWeaponEquipped(WeaponType type) => Refresh();
    }

    // ============================================================
    // GrenadeCounter — HUD widget showing remaining grenades
    // ============================================================
    public class GrenadeCounter : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private GameObject      _container;  // hide when 0

        private void OnEnable()  => GameEvents.OnGrenadeCountChanged += UpdateDisplay;
        private void OnDisable() => GameEvents.OnGrenadeCountChanged -= UpdateDisplay;

        private void Start() => UpdateDisplay(0);

        private void UpdateDisplay(int count)
        {
            if (_countText)  _countText.text = $"x{count}";
            if (_container)  _container.SetActive(count > 0);
        }
    }

    // ============================================================
    // PoisonIndicator — HUD overlay when player is poisoned
    // ============================================================
    public class PoisonIndicator : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private float       _flashSpeed = 2f;

        private bool  _isPoisoned = false;
        private float _alpha      = 0f;

        private void OnEnable()  => GameEvents.OnPlayerPoisoned += HandlePoisoned;
        private void OnDisable() => GameEvents.OnPlayerPoisoned -= HandlePoisoned;

        private void Awake()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null) _canvasGroup.alpha = 0f;
        }

        private void Update()
        {
            if (_canvasGroup == null) return;
            _alpha = _isPoisoned
                ? Mathf.Abs(Mathf.Sin(Time.time * _flashSpeed))
                : Mathf.MoveTowards(_alpha, 0f, Time.deltaTime * 2f);
            _canvasGroup.alpha = _alpha;
        }

        private void HandlePoisoned(bool isPoisoned) => _isPoisoned = isPoisoned;
    }

    // ============================================================
    // EscapeTimerHUD — shows countdown for Level14 special mission
    // ============================================================
    public class EscapeTimerHUD : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private Image           _timerBar;
        [SerializeField] private Color           _normalColor  = Color.white;
        [SerializeField] private Color           _urgentColor  = Color.red;
        [SerializeField] private float           _totalTime    = 300f;

        private void OnEnable()
        {
            GameEvents.OnEscapeTimerUpdated += UpdateTimer;
            GameEvents.OnEscapeComplete     += Hide;
            GameEvents.OnEscapeFailed       += Hide;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            GameEvents.OnEscapeTimerUpdated -= UpdateTimer;
            GameEvents.OnEscapeComplete     -= Hide;
            GameEvents.OnEscapeFailed       -= Hide;
        }

        private void UpdateTimer(float seconds)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            int   m     = Mathf.FloorToInt(seconds / 60f);
            int   s     = Mathf.FloorToInt(seconds % 60f);
            bool  urgent = seconds < 60f;

            if (_timerText)
            {
                _timerText.text  = $"{m:00}:{s:00}";
                _timerText.color = urgent ? _urgentColor : _normalColor;
            }

            if (_timerBar)
                _timerBar.fillAmount = Mathf.Clamp01(seconds / _totalTime);
        }

        private void Hide() => gameObject.SetActive(false);
    }

    // ============================================================
    // ArmorDisplay — HUD widget showing armor tier and reduction %
    // ============================================================
    public class ArmorDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _armorText;
        [SerializeField] private GameObject      _noArmorContainer;

        private void OnEnable()  => GameEvents.OnArmorChanged += UpdateDisplay;
        private void OnDisable() => GameEvents.OnArmorChanged -= UpdateDisplay;

        private void Start() => UpdateDisplay(0f);

        private void UpdateDisplay(float reduction)
        {
            bool hasArmor = reduction > 0f;
            if (_armorText)           _armorText.text = $"Armor: {reduction * 100f:F0}%";
            if (_noArmorContainer)    _noArmorContainer.SetActive(!hasArmor);
        }
    }
}
