// ============================================================
// UIManager.cs — Central UI coordinator
// Controls which screen is visible; bridges GameEvents to UI panels
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.UI;

namespace ZombieApocalypse.Managers
{
    public class UIManager : Singleton<UIManager>
    {
        // ── Panel References (assigned per-scene) ─────────────
        [Header("UI Panels")]
        [SerializeField] private HUDPanel            _hudPanel;
        [SerializeField] private PauseMenuPanel      _pauseMenuPanel;
        [SerializeField] private GameOverPanel        _gameOverPanel;
        [SerializeField] private MissionCompletePanel _missionCompletePanel;
        [SerializeField] private SettingsPanel        _settingsPanel;

        // Phase 2 panels (registered via RegisterExtendedPanels)
        private ShopPanel           _shopPanel;
        private SkillTreePanel      _skillTreePanel;
        private WeaponSelectPanel   _weaponSelectPanel;

        // Phase 3 panels (registered via RegisterPhase3Panels)
        private BossHealthPanel       _bossHealthPanel;
        private SurvivorStatusPanel   _survivorStatusPanel;
        private DefenseObjectivePanel _defenseObjectivePanel;
        private MissionBriefingPanel  _missionBriefingPanel;
        private AchievementPopupPanel _achievementPopupPanel;
        private FinalStatsPanel       _finalStatsPanel;
        private CreditsPanel          _creditsPanel;

        private UIScreen _currentScreen = UIScreen.None;

        // ── Lifecycle ─────────────────────────────────────────
        protected override void OnInitialize()
        {
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            GameEvents.OnPlayerHealthChanged     += OnPlayerHealthChanged;
            GameEvents.OnPlayerXPChanged         += OnPlayerXPChanged;
            GameEvents.OnPlayerLevelUp           += OnPlayerLevelUp;
            GameEvents.OnPlayerCoinsChanged      += OnPlayerCoinsChanged;
            GameEvents.OnAmmoChanged             += OnAmmoChanged;
            GameEvents.OnObjectiveUpdated        += OnObjectiveUpdated;
            GameEvents.OnGameStateChanged        += OnGameStateChanged;
            GameEvents.OnGamePaused              += OnGamePaused;
            GameEvents.OnGameResumed             += OnGameResumed;
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.OnPlayerHealthChanged     -= OnPlayerHealthChanged;
            GameEvents.OnPlayerXPChanged         -= OnPlayerXPChanged;
            GameEvents.OnPlayerLevelUp           -= OnPlayerLevelUp;
            GameEvents.OnPlayerCoinsChanged      -= OnPlayerCoinsChanged;
            GameEvents.OnAmmoChanged             -= OnAmmoChanged;
            GameEvents.OnObjectiveUpdated        -= OnObjectiveUpdated;
            GameEvents.OnGameStateChanged        -= OnGameStateChanged;
            GameEvents.OnGamePaused              -= OnGamePaused;
            GameEvents.OnGameResumed             -= OnGameResumed;
        }

        // ── Public API ───────────────────────────────────────

        public void ShowScreen(UIScreen screen)
        {
            HideAll();
            _currentScreen = screen;

            switch (screen)
            {
                case UIScreen.HUD:              _hudPanel?.Show();             break;
                case UIScreen.PauseMenu:        _pauseMenuPanel?.Show();       break;
                case UIScreen.GameOver:         _gameOverPanel?.Show();        break;
                case UIScreen.MissionComplete:  _missionCompletePanel?.Show(); break;
                case UIScreen.Settings:         _settingsPanel?.Show();        break;
                case UIScreen.Shop:             _shopPanel?.Show();            break;
                case UIScreen.SkillTree:        _skillTreePanel?.Show();       break;
                case UIScreen.WeaponSelect:     _weaponSelectPanel?.Show();    break;
                case UIScreen.BossHealth:       _bossHealthPanel?.Show();      break;
                case UIScreen.SurvivorStatus:   _survivorStatusPanel?.Show();  break;
                case UIScreen.DefenseObjective: _defenseObjectivePanel?.Show();break;
                case UIScreen.MissionBriefing:  _missionBriefingPanel?.Show(); break;
                case UIScreen.FinalStats:       _finalStatsPanel?.Show();      break;
                case UIScreen.Credits:          _creditsPanel?.Show();         break;
            }

            GameEvents.PublishAudioEvent(AudioEventType.UIMenuOpen);
        }

        public void HideAll()
        {
            _hudPanel?.Hide();
            _pauseMenuPanel?.Hide();
            _gameOverPanel?.Hide();
            _missionCompletePanel?.Hide();
            _settingsPanel?.Hide();
            _shopPanel?.Hide();
            _skillTreePanel?.Hide();
            _weaponSelectPanel?.Hide();
            _bossHealthPanel?.Hide();
            _survivorStatusPanel?.Hide();
            _defenseObjectivePanel?.Hide();
            _missionBriefingPanel?.Hide();
            _finalStatsPanel?.Hide();
            _creditsPanel?.Hide();
            // AchievementPopup manages its own visibility
        }

        /// <summary>Called by scene-level UI scripts to register their panels.</summary>
        public void RegisterPanels(HUDPanel hud, PauseMenuPanel pause,
                                   GameOverPanel gameOver, MissionCompletePanel missionComplete,
                                   SettingsPanel settings)
        {
            _hudPanel             = hud;
            _pauseMenuPanel       = pause;
            _gameOverPanel        = gameOver;
            _missionCompletePanel = missionComplete;
            _settingsPanel        = settings;
        }

        /// <summary>Phase 2: register shop/skill/weapon panels.</summary>
        public void RegisterExtendedPanels(ShopPanel shop, SkillTreePanel skillTree,
                                           WeaponSelectPanel weaponSelect)
        {
            _shopPanel         = shop;
            _skillTreePanel    = skillTree;
            _weaponSelectPanel = weaponSelect;
        }

        /// <summary>Phase 3: register endgame panels.</summary>
        public void RegisterPhase3Panels(BossHealthPanel boss, SurvivorStatusPanel survivor,
                                         DefenseObjectivePanel defense, MissionBriefingPanel briefing,
                                         AchievementPopupPanel achievement, FinalStatsPanel stats,
                                         CreditsPanel credits)
        {
            _bossHealthPanel       = boss;
            _survivorStatusPanel   = survivor;
            _defenseObjectivePanel = defense;
            _missionBriefingPanel  = briefing;
            _achievementPopupPanel = achievement;
            _finalStatsPanel       = stats;
            _creditsPanel          = credits;
        }

        // ── Event Handlers ────────────────────────────────────

        private void OnPlayerHealthChanged(float current, float max)
            => _hudPanel?.UpdateHealth(current, max);

        private void OnPlayerXPChanged(int current, int toNext)
            => _hudPanel?.UpdateXP(current, toNext);

        private void OnPlayerLevelUp(int newLevel)
            => _hudPanel?.UpdateLevel(newLevel);

        private void OnPlayerCoinsChanged(int total)
            => _hudPanel?.UpdateCoins(total);

        private void OnAmmoChanged(int current, int reserve)
            => _hudPanel?.UpdateAmmo(current, reserve);

        private void OnObjectiveUpdated(ObjectiveData data)
            => _hudPanel?.UpdateObjective(data);

        private void OnGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Playing:
                    ShowScreen(UIScreen.HUD);
                    break;
                case GameState.GameOver:
                    // Delay handled by GameManager coroutine — panel shown via ShowScreen call
                    break;
                case GameState.MissionComplete:
                    break;
            }
        }

        private void OnGamePaused()  => ShowScreen(UIScreen.PauseMenu);
        private void OnGameResumed() => ShowScreen(UIScreen.HUD);

        private void Update()
        {
            // Escape toggles pause during gameplay
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (GameManager.Instance.IsPlaying)
                    GameManager.Instance.PauseGame();
                else if (GameManager.Instance.IsPaused)
                    GameManager.Instance.ResumeGame();
            }
        }
    }
}
