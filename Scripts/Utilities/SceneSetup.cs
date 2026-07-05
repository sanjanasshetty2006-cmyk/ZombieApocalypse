// ============================================================
// SceneSetup.cs — Per-scene wiring script
// Place on a GameObject in EVERY gameplay level scene.
// Registers scene-local UI panels with the persistent UIManager
// and resolves the player spawn position for LevelManager.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;
using ZombieApocalypse.UI;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Utilities
{
    public class SceneSetup : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("UI Panels (assign in this scene's Canvas)")]
        [SerializeField] private HUDPanel             _hudPanel;
        [SerializeField] private PauseMenuPanel       _pauseMenuPanel;
        [SerializeField] private GameOverPanel        _gameOverPanel;
        [SerializeField] private MissionCompletePanel _missionCompletePanel;
        [SerializeField] private SettingsPanel        _settingsPanel;

        [Header("Phase 2 UI Panels")]
        [SerializeField] private ShopPanel          _shopPanel;
        [SerializeField] private SkillTreePanel     _skillTreePanel;
        [SerializeField] private WeaponSelectPanel  _weaponSelectPanel;

        [Header("Phase 3 UI Panels")]
        [SerializeField] private BossHealthPanel       _bossHealthPanel;
        [SerializeField] private SurvivorStatusPanel   _survivorStatusPanel;
        [SerializeField] private DefenseObjectivePanel _defenseObjectivePanel;
        [SerializeField] private MissionBriefingPanel  _missionBriefingPanel;
        [SerializeField] private AchievementPopupPanel _achievementPopupPanel;
        [SerializeField] private FinalStatsPanel       _finalStatsPanel;
        [SerializeField] private CreditsPanel          _creditsPanel;

        [Header("Phase 3 Mission (optional — assign only in relevant level scenes)")]
        [SerializeField] private bool _hasStatsTracker = true;

        [Header("Player Spawn")]
        [SerializeField] private Transform _playerSpawnPoint;

        [Header("Ambient Audio")]
        [SerializeField] private AudioClip _levelAmbientClip;

        // ── Lifecycle ─────────────────────────────────────────

        private void Awake()
        {
            // Register panels with UIManager so the persistent singleton
            // can drive UI without needing hard scene references.
            UIManager.Instance?.RegisterPanels(
                _hudPanel,
                _pauseMenuPanel,
                _gameOverPanel,
                _missionCompletePanel,
                _settingsPanel
            );

            // Register Phase 2 extended panels
            UIManager.Instance?.RegisterExtendedPanels(
                _shopPanel,
                _skillTreePanel,
                _weaponSelectPanel
            );

            // Register Phase 3 panels
            UIManager.Instance?.RegisterPhase3Panels(
                _bossHealthPanel,
                _survivorStatusPanel,
                _defenseObjectivePanel,
                _missionBriefingPanel,
                _achievementPopupPanel,
                _finalStatsPanel,
                _creditsPanel
            );

            // Register player spawn position
            if (_playerSpawnPoint != null)
                LevelManager.Instance?.RegisterPlayerSpawnPoint(_playerSpawnPoint);
        }

        private void Start()
        {
            // Play ambient audio for this level
            if (_levelAmbientClip != null)
                AudioManager.Instance?.PlayAmbient(_levelAmbientClip);
        }

        // ── Gizmo (editor only) ───────────────────────────────
        private void OnDrawGizmosSelected()
        {
            if (_playerSpawnPoint == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_playerSpawnPoint.position, 0.6f);
            Gizmos.DrawLine(
                _playerSpawnPoint.position,
                _playerSpawnPoint.position + _playerSpawnPoint.forward * 2f
            );
        }
    }
}
