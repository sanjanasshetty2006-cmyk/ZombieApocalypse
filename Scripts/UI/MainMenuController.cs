// ============================================================
// MainMenuController.cs — Drives the Main Menu scene
// New Game, Continue, Settings, Quit
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button _newGameBtn;
        [SerializeField] private Button _continueBtn;
        [SerializeField] private Button _settingsBtn;
        [SerializeField] private Button _quitBtn;

        [Header("Settings Panel")]
        [SerializeField] private SettingsPanel _settingsPanel;

        [Header("Level Select Panel")]
        [SerializeField] private GameObject     _levelSelectPanel;
        [SerializeField] private LevelSelectButton[] _levelButtons;

        [Header("Title")]
        [SerializeField] private TextMeshProUGUI _versionText;

        // ── Lifecycle ─────────────────────────────────────────
        private void Start()
        {
            _newGameBtn?.onClick.AddListener(OnNewGame);
            _continueBtn?.onClick.AddListener(OnContinue);
            _settingsBtn?.onClick.AddListener(OnSettings);
            _quitBtn?.onClick.AddListener(OnQuit);

            // Show continue only if save exists
            bool hasSave = SaveManager.Instance?.SaveExists() ?? false;
            if (_continueBtn) _continueBtn.interactable = hasSave;

            if (_versionText) _versionText.text = $"v{Application.version}";

            // Hide sub-panels
            _settingsPanel?.Hide();
            if (_levelSelectPanel) _levelSelectPanel.SetActive(false);

            RefreshLevelButtons();
        }

        // ── Button Handlers ──────────────────────────────────

        private void OnNewGame()
        {
            Click();
            SaveManager.Instance?.DeleteSave();
            ShowLevelSelect();
        }

        private void OnContinue()
        {
            Click();
            ShowLevelSelect();
        }

        private void OnSettings()
        {
            Click();
            _settingsPanel?.Show();
        }

        private void OnQuit()
        {
            Click();
            GameManager.Instance.QuitGame();
        }

        private void ShowLevelSelect()
        {
            RefreshLevelButtons();
            if (_levelSelectPanel) _levelSelectPanel.SetActive(true);
        }

        private void RefreshLevelButtons()
        {
            if (_levelButtons == null) return;
            foreach (var btn in _levelButtons)
                btn?.Refresh();
        }

        private void Click()
            => GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick);
    }

    // ── Level Select Button ───────────────────────────────────
    [System.Serializable]
    public class LevelSelectButton : MonoBehaviour
    {
        [SerializeField] private LevelID        _levelId;
        [SerializeField] private Button         _button;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private GameObject     _lockIcon;

        public void Refresh()
        {
            bool unlocked = SaveManager.Instance?.IsLevelUnlocked(_levelId) ?? false;
            var config    = GameManager.Instance?.GetLevelConfig(_levelId);

            if (_button)   _button.interactable = unlocked;
            if (_lockIcon) _lockIcon.SetActive(!unlocked);
            if (_label && config != null) _label.text = config.DisplayName;

            _button?.onClick.RemoveAllListeners();
            _button?.onClick.AddListener(() =>
            {
                GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick);
                GameManager.Instance.StartGame(_levelId);
            });
        }
    }
}
