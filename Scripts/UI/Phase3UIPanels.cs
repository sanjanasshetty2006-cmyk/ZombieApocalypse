// ============================================================
// Phase3UIPanels.cs — All Phase 3 UI panel classes
// Follows same IUIPanel contract as Phase 1 & 2 panels.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.UI
{
    // ============================================================
    // BossHealthPanel — full-width boss health bar at top of screen
    // ============================================================
    public class BossHealthPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private Slider          _bossHealthBar;
        [SerializeField] private TextMeshProUGUI _bossNameText;
        [SerializeField] private TextMeshProUGUI _bossHealthText;
        [SerializeField] private Image[]         _phaseIndicators;  // 4 pip images
        [SerializeField] private Animator        _panelAnimator;

        public bool IsVisible => gameObject.activeSelf;

        private void OnEnable()
        {
            GameEvents.OnBossHealthChanged  += HandleBossHealth;
            GameEvents.OnBossPhaseChanged   += HandlePhaseChanged;
            GameEvents.OnBossIntroStarted   += Show;
            GameEvents.OnBossDefeated       += HandleBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.OnBossHealthChanged  -= HandleBossHealth;
            GameEvents.OnBossPhaseChanged   -= HandlePhaseChanged;
            GameEvents.OnBossIntroStarted   -= Show;
            GameEvents.OnBossDefeated       -= HandleBossDefeated;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            _panelAnimator?.SetTrigger("SlideIn");
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Refresh() { }

        private void HandleBossHealth(float current, float max)
        {
            if (!IsVisible) Show();
            if (_bossHealthBar)  _bossHealthBar.value = max > 0f ? current / max : 0f;
            if (_bossHealthText) _bossHealthText.text  = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void HandlePhaseChanged(int phase)
        {
            if (_phaseIndicators == null) return;
            for (int i = 0; i < _phaseIndicators.Length; i++)
            {
                if (_phaseIndicators[i] == null) continue;
                _phaseIndicators[i].color = i < phase ? Color.red : Color.gray;
            }
        }

        private void HandleBossDefeated()
        {
            StartCoroutine(DelayedHide(2f));
        }

        private IEnumerator DelayedHide(float delay)
        {
            yield return new WaitForSeconds(delay);
            Hide();
        }
    }

    // ============================================================
    // SurvivorStatusPanel — HUD panel showing all active survivors
    // ============================================================
    public class SurvivorStatusPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private Transform       _survivorListRoot;
        [SerializeField] private GameObject      _survivorRowPrefab;
        [SerializeField] private TextMeshProUGUI _survivorCountText;

        public bool IsVisible => gameObject.activeSelf;

        private readonly Dictionary<string, SurvivorHealthRow> _rows
            = new Dictionary<string, SurvivorHealthRow>();

        private void OnEnable()
        {
            GameEvents.OnSurvivorHealthChanged      += HandleSurvivorHealth;
            GameEvents.OnSurvivorDied               += HandleSurvivorDied;
            GameEvents.OnActiveSurvivorCountChanged += HandleCountChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnSurvivorHealthChanged      -= HandleSurvivorHealth;
            GameEvents.OnSurvivorDied               -= HandleSurvivorDied;
            GameEvents.OnActiveSurvivorCountChanged -= HandleCountChanged;
        }

        public void Show()  { gameObject.SetActive(true);  }
        public void Hide()  { gameObject.SetActive(false); }
        public void Refresh(){ }

        private void HandleSurvivorHealth(string id, float current, float max)
        {
            if (!_rows.TryGetValue(id, out var row))
            {
                // Create a new row
                if (_survivorRowPrefab == null) return;
                var go = Instantiate(_survivorRowPrefab, _survivorListRoot);
                row    = go.GetComponent<SurvivorHealthRow>();
                if (row != null) _rows[id] = row;
            }
            row?.UpdateHealth(id, current, max);
        }

        private void HandleSurvivorDied(string id)
        {
            if (_rows.TryGetValue(id, out var row))
            {
                Destroy(row.gameObject, 1f);
                _rows.Remove(id);
            }
        }

        private void HandleCountChanged(int count)
        {
            if (_survivorCountText) _survivorCountText.text = $"Survivors: {count}";
        }
    }

    public class SurvivorHealthRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private Slider          _healthBar;

        public void UpdateHealth(string id, float current, float max)
        {
            if (_nameText)  _nameText.text  = id;
            if (_healthBar) _healthBar.value = max > 0f ? current / max : 0f;
        }
    }

    // ============================================================
    // DefenseObjectivePanel — shows defense objective HP and wave
    // ============================================================
    public class DefenseObjectivePanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private Slider          _objectiveHealthBar;
        [SerializeField] private TextMeshProUGUI _objectiveHealthText;
        [SerializeField] private TextMeshProUGUI _waveText;
        [SerializeField] private TextMeshProUGUI _repairHintText;

        public bool IsVisible => gameObject.activeSelf;

        private void OnEnable()
        {
            GameEvents.OnDefenseObjectiveHealthChanged += HandleObjectiveHealth;
            GameEvents.OnWaveChanged                   += HandleWaveChanged;
            GameEvents.OnDefenseObjectiveDestroyed     += HandleObjectiveDestroyed;
        }

        private void OnDisable()
        {
            GameEvents.OnDefenseObjectiveHealthChanged -= HandleObjectiveHealth;
            GameEvents.OnWaveChanged                   -= HandleWaveChanged;
            GameEvents.OnDefenseObjectiveDestroyed     -= HandleObjectiveDestroyed;
        }

        public void Show()  { gameObject.SetActive(true);  }
        public void Hide()  { gameObject.SetActive(false); }
        public void Refresh(){ }

        private void HandleObjectiveHealth(float current, float max)
        {
            if (_objectiveHealthBar)  _objectiveHealthBar.value  = max > 0f ? current / max : 0f;
            if (_objectiveHealthText) _objectiveHealthText.text   = $"{Mathf.CeilToInt(current)}";
            bool low = current / max < 0.4f;
            if (_repairHintText) _repairHintText.gameObject.SetActive(low);
        }

        private void HandleWaveChanged(int current, int total)
        {
            if (_waveText) _waveText.text = $"Wave {current} / {total}";
        }

        private void HandleObjectiveDestroyed()
        {
            if (_objectiveHealthBar)  _objectiveHealthBar.value  = 0f;
            if (_objectiveHealthText) _objectiveHealthText.text   = "DESTROYED";
        }
    }

    // ============================================================
    // MissionBriefingPanel — shows before each mission starts
    // ============================================================
    public class MissionBriefingPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private TextMeshProUGUI _missionTitleText;
        [SerializeField] private TextMeshProUGUI _missionDescText;
        [SerializeField] private Transform       _objectivesRoot;
        [SerializeField] private GameObject      _objectiveLinePrefab;
        [SerializeField] private Button          _startButton;
        [SerializeField] private float           _autoCloseAfter = 0f;  // 0 = manual only

        public bool IsVisible => gameObject.activeSelf;

        private void Start()
        {
            _startButton?.onClick.AddListener(Hide);
        }

        public void Show()  { gameObject.SetActive(true);  }
        public void Hide()
        {
            gameObject.SetActive(false);
            GameManager.Instance?.SetPlaying();
        }
        public void Refresh() { }

        public void SetBriefing(MissionBriefingData data)
        {
            if (_missionTitleText) _missionTitleText.text = data.MissionTitle;
            if (_missionDescText)  _missionDescText.text  = data.MissionDescription;

            if (_objectivesRoot != null && _objectiveLinePrefab != null && data.Objectives != null)
            {
                foreach (Transform child in _objectivesRoot) Destroy(child.gameObject);
                foreach (var obj in data.Objectives)
                {
                    var line = Instantiate(_objectiveLinePrefab, _objectivesRoot);
                    var tmp  = line.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp) tmp.text = $"• {obj}";
                }
            }

            if (_autoCloseAfter > 0f) StartCoroutine(AutoClose(_autoCloseAfter));
        }

        private IEnumerator AutoClose(float delay)
        {
            yield return new WaitForSeconds(delay);
            Hide();
        }
    }

    // ============================================================
    // AchievementPopupPanel — transient toast for achievement unlock
    // ============================================================
    public class AchievementPopupPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private CanvasGroup     _canvasGroup;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _descText;
        [SerializeField] private float           _displayDuration = 4f;
        [SerializeField] private float           _fadeDuration    = 0.4f;

        public bool IsVisible => gameObject.activeSelf;

        private Coroutine _activeRoutine;

        private void OnEnable()
        {
            GameEvents.OnAchievementUnlocked += HandleAchievementUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnAchievementUnlocked -= HandleAchievementUnlocked;
        }

        private void Awake()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            SetAlpha(0f);
        }

        public void Show()  { }
        public void Hide()  { SetAlpha(0f); }
        public void Refresh() { }

        private void HandleAchievementUnlocked(AchievementData data)
        {
            if (_titleText) _titleText.text = $"Achievement: {data.Title}";
            if (_descText)  _descText.text  = data.Description;

            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            yield return StartCoroutine(Fade(0f, 1f, _fadeDuration));
            yield return new WaitForSeconds(_displayDuration);
            yield return StartCoroutine(Fade(1f, 0f, _fadeDuration));
        }

        private IEnumerator Fade(float from, float to, float duration)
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

        private void SetAlpha(float a) { if (_canvasGroup) _canvasGroup.alpha = a; }
    }

    // ============================================================
    // FinalStatsPanel — campaign completion statistics screen
    // ============================================================
    public class FinalStatsPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private TextMeshProUGUI _killsText;
        [SerializeField] private TextMeshProUGUI _deathsText;
        [SerializeField] private TextMeshProUGUI _survivorsText;
        [SerializeField] private TextMeshProUGUI _defensesText;
        [SerializeField] private TextMeshProUGUI _accuracyText;
        [SerializeField] private TextMeshProUGUI _timeText;
        [SerializeField] private TextMeshProUGUI _coinsText;
        [SerializeField] private Button          _continueButton;

        public bool IsVisible => gameObject.activeSelf;

        private void Start()
        {
            _continueButton?.onClick.AddListener(Hide);
            GameEvents.OnCampaignComplete += HandleCampaignComplete;
        }

        private void OnDestroy()
        {
            GameEvents.OnCampaignComplete -= HandleCampaignComplete;
        }

        public void Show()  { gameObject.SetActive(true); Refresh(); }
        public void Hide()  { gameObject.SetActive(false); }

        public void Refresh()
        {
            var stats = SaveManager.Instance?.GetCampaignStats();
            if (stats == null) return;

            if (_killsText)     _killsText.text     = $"Zombies Killed: {stats.TotalKills}";
            if (_deathsText)    _deathsText.text    = $"Deaths: {stats.TotalDeaths}";
            if (_survivorsText) _survivorsText.text = $"Survivors Rescued: {stats.SurvivorsRescued}";
            if (_defensesText)  _defensesText.text  = $"Defenses Completed: {stats.ObjectivesDefended}";
            if (_accuracyText)  _accuracyText.text  = $"Accuracy: {stats.Accuracy * 100f:F1}%";
            if (_coinsText)     _coinsText.text     = $"Total Coins: {stats.TotalCoinsEarned}";

            if (_timeText)
            {
                int h = (int)(stats.TotalTimePlayed / 3600f);
                int m = (int)((stats.TotalTimePlayed % 3600f) / 60f);
                int s = (int)(stats.TotalTimePlayed % 60f);
                _timeText.text = $"Play Time: {h:00}:{m:00}:{s:00}";
            }
        }

        private void HandleCampaignComplete(CampaignStats stats) => Refresh();
    }

    // ============================================================
    // CreditsPanel — scrolling credits roll
    // ============================================================
    public class CreditsPanel : MonoBehaviour, IUIPanel
    {
        [SerializeField] private RectTransform  _creditsContent;
        [SerializeField] private float          _scrollSpeed    = 60f;   // pixels per second
        [SerializeField] private float          _creditsDuration = 30f;
        [SerializeField] private TextMeshProUGUI _creditsText;

        public bool IsVisible => gameObject.activeSelf;

        private Coroutine _scrollRoutine;

        private const string CREDITS_TEXT = @"
ZOMBIE APOCALYPSE SURVIVAL GAME

A 25-Level Zombie Survival Experience

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

GAME DESIGN
Lead Designer

PROGRAMMING
Lead Programmer

ART DIRECTION
Art Director

AUDIO DESIGN
Audio Director

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

BUILT WITH UNITY 2022.3 LTS

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

Thank you for surviving the apocalypse.

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
";

        private void OnEnable()
        {
            GameEvents.OnCreditsStarted += Show;
        }

        private void OnDisable()
        {
            GameEvents.OnCreditsStarted -= Show;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            if (_creditsText != null) _creditsText.text = CREDITS_TEXT;
            if (_scrollRoutine != null) StopCoroutine(_scrollRoutine);
            _scrollRoutine = StartCoroutine(ScrollRoutine());
        }

        public void Hide()  { gameObject.SetActive(false); }
        public void Refresh(){ }

        private IEnumerator ScrollRoutine()
        {
            if (_creditsContent == null) yield break;

            Vector2 start = _creditsContent.anchoredPosition;
            float   total = _creditsDuration;
            float   elapsed = 0f;

            while (elapsed < total)
            {
                elapsed += Time.unscaledDeltaTime;
                _creditsContent.anchoredPosition = start + Vector2.up * (_scrollSpeed * elapsed);
                yield return null;
            }
        }
    }
}
