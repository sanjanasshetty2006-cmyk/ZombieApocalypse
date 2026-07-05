// ============================================================
// ObjectiveTracker.cs — Standalone HUD widget for objective text
// Alternative to the objective section in HUDPanel for designers
// who want objective display as a separate Canvas element.
// Subscribes to GameEvents.OnObjectiveUpdated directly.
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.UI
{
    public class ObjectiveTracker : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private TextMeshProUGUI _progressText;
        [SerializeField] private Slider          _progressBar;
        [SerializeField] private GameObject      _completeOverlay;   // optional "COMPLETE!" flash

        // ── Lifecycle ─────────────────────────────────────────

        private void OnEnable()
        {
            GameEvents.OnObjectiveUpdated  += HandleObjectiveUpdated;
            GameEvents.OnMissionComplete   += HandleMissionComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnObjectiveUpdated  -= HandleObjectiveUpdated;
            GameEvents.OnMissionComplete   -= HandleMissionComplete;
        }

        // ── Handlers ──────────────────────────────────────────

        private void HandleObjectiveUpdated(ObjectiveData data)
        {
            if (_descriptionText) _descriptionText.text = data.Description;

            if (_progressText)
            {
                _progressText.text = data.Type == ObjectiveType.KillCount
                    ? $"{data.Current} / {data.Target}"
                    : FormatSeconds(data.Current);
            }

            if (_progressBar) _progressBar.value = data.Progress;

            if (_completeOverlay) _completeOverlay.SetActive(data.IsComplete);
        }

        private void HandleMissionComplete()
        {
            if (_completeOverlay) _completeOverlay.SetActive(true);
        }

        // ── Helpers ──────────────────────────────────────────

        private string FormatSeconds(int totalSeconds)
        {
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:00}:{seconds:00}";
        }
    }
}
