// ============================================================
// PauseMenuPanel.cs
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.UI
{
    public class PauseMenuPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private Button _resumeBtn;
        [SerializeField] private Button _settingsBtn;
        [SerializeField] private Button _mainMenuBtn;
        [SerializeField] private Button _quitBtn;

        public bool IsVisible => gameObject.activeSelf;
        public void Show()    { gameObject.SetActive(true);  }
        public void Hide()    { gameObject.SetActive(false); }
        public void Refresh() { }

        private void Awake()
        {
            _resumeBtn?.onClick.AddListener(OnResume);
            _settingsBtn?.onClick.AddListener(OnSettings);
            _mainMenuBtn?.onClick.AddListener(OnMainMenu);
            _quitBtn?.onClick.AddListener(OnQuit);
        }

        private void OnResume()   { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); GameManager.Instance.ResumeGame(); }
        private void OnSettings() { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); UIManager.Instance.ShowScreen(UIScreen.Settings); }
        private void OnMainMenu() { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); GameManager.Instance.LoadMainMenu(); }
        private void OnQuit()     { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); GameManager.Instance.QuitGame(); }
    }
}

// ============================================================
// GameOverPanel.cs
// ============================================================
namespace ZombieApocalypse.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;
    using ZombieApocalypse.Core;
    using ZombieApocalypse.Managers;

    public class GameOverPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private Button          _retryBtn;
        [SerializeField] private Button          _mainMenuBtn;
        [SerializeField] private TextMeshProUGUI _titleText;

        public bool IsVisible => gameObject.activeSelf;
        public void Show()
        {
            gameObject.SetActive(true);
            if (_titleText) _titleText.text = "YOU DIED";
        }
        public void Hide()    { gameObject.SetActive(false); }
        public void Refresh() { }

        private void Awake()
        {
            _retryBtn?.onClick.AddListener(OnRetry);
            _mainMenuBtn?.onClick.AddListener(OnMainMenu);
        }

        private void OnRetry()    { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); GameManager.Instance.RestartLevel(); }
        private void OnMainMenu() { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); GameManager.Instance.LoadMainMenu(); }
    }
}

// ============================================================
// MissionCompletePanel.cs
// ============================================================
namespace ZombieApocalypse.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;
    using ZombieApocalypse.Core;
    using ZombieApocalypse.Managers;

    public class MissionCompletePanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private Button          _nextLevelBtn;
        [SerializeField] private Button          _mainMenuBtn;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _statsText;

        public bool IsVisible => gameObject.activeSelf;
        public void Show()
        {
            gameObject.SetActive(true);
            if (_titleText) _titleText.text = "MISSION COMPLETE!";
            RefreshStats();
        }
        public void Hide()    { gameObject.SetActive(false); }
        public void Refresh() { RefreshStats(); }

        private void Awake()
        {
            _nextLevelBtn?.onClick.AddListener(OnNextLevel);
            _mainMenuBtn?.onClick.AddListener(OnMainMenu);
        }

        private void RefreshStats()
        {
            if (_statsText == null) return;
            var save = SaveManager.Instance?.CurrentSave;
            if (save == null) return;
            _statsText.text = $"Level: {save.PlayerLevel}    XP: {save.PlayerXP}    Coins: {save.Coins}";
        }

        private void OnNextLevel() { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); LevelManager.Instance.LoadNextLevel(); }
        private void OnMainMenu()  { GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick); GameManager.Instance.LoadMainMenu(); }
    }
}

// ============================================================
// SettingsPanel.cs
// ============================================================
namespace ZombieApocalypse.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using ZombieApocalypse.Core;
    using ZombieApocalypse.Managers;

    public class SettingsPanel : MonoBehaviour, IUIPanel
    {
        [Header("Sliders")]
        [SerializeField] private Slider _masterVolumeSlider;
        [SerializeField] private Slider _musicVolumeSlider;
        [SerializeField] private Slider _sfxVolumeSlider;
        [SerializeField] private Slider _sensitivitySlider;

        [Header("Buttons")]
        [SerializeField] private Button _backBtn;
        [SerializeField] private Button _applyBtn;

        public bool IsVisible => gameObject.activeSelf;
        public void Show()
        {
            gameObject.SetActive(true);
            LoadCurrentSettings();
        }
        public void Hide()    { gameObject.SetActive(false); }
        public void Refresh() { LoadCurrentSettings(); }

        private void Awake()
        {
            _backBtn?.onClick.AddListener(OnBack);
            _applyBtn?.onClick.AddListener(OnApply);
        }

        private void LoadCurrentSettings()
        {
            var s = SaveManager.Instance?.GetSettings() ?? new GameSettings();
            if (_masterVolumeSlider) _masterVolumeSlider.value = s.MasterVolume;
            if (_musicVolumeSlider)  _musicVolumeSlider.value  = s.MusicVolume;
            if (_sfxVolumeSlider)    _sfxVolumeSlider.value    = s.SFXVolume;
            if (_sensitivitySlider)  _sensitivitySlider.value  = s.MouseSensitivity;
        }

        private void OnApply()
        {
            GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick);
            var s = new GameSettings
            {
                MasterVolume     = _masterVolumeSlider?.value ?? 1f,
                MusicVolume      = _musicVolumeSlider?.value  ?? 0.7f,
                SFXVolume        = _sfxVolumeSlider?.value    ?? 1f,
                MouseSensitivity = _sensitivitySlider?.value  ?? 2f
            };

            AudioManager.Instance?.SetMasterVolume(s.MasterVolume);
            AudioManager.Instance?.SetMusicVolume(s.MusicVolume);
            AudioManager.Instance?.SetSFXVolume(s.SFXVolume);
            SaveManager.Instance?.SaveSettings(s);

            // Apply sensitivity to player if in game
            var pc = FindObjectOfType<Player.PlayerController>();
            pc?.SetSensitivity(s.MouseSensitivity);
        }

        private void OnBack()
        {
            GameEvents.PublishAudioEvent(AudioEventType.UIButtonClick);
            // Return to previous context
            if (GameManager.Instance.IsPaused)
                UIManager.Instance.ShowScreen(UIScreen.PauseMenu);
            else
                UIManager.Instance.ShowScreen(UIScreen.MainMenu);
        }
    }
}
