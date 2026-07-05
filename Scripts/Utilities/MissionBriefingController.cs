// ============================================================
// MissionBriefingController.cs — Shows MissionBriefingPanel at level start
// Place in any Phase 3 level scene alongside SceneSetup.
// Pauses game during briefing, resumes when player presses Start.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;
using ZombieApocalypse.UI;

namespace ZombieApocalypse.Utilities
{
    public class MissionBriefingController : MonoBehaviour
    {
        [SerializeField] private MissionBriefingData _briefingData;
        [SerializeField] private float               _showDelay = 0.5f;

        private void Start()
        {
            // Wait for SceneSetup to register panels, then show briefing
            StartCoroutine(ShowBriefingRoutine());
        }

        private System.Collections.IEnumerator ShowBriefingRoutine()
        {
            yield return new WaitForSeconds(_showDelay);

            // Pause game during briefing
            Time.timeScale = 0f;
            GameEvents.PublishAudioEvent(AudioEventType.MissionBriefingChime, Vector3.zero);

            // Show briefing via UIManager
            UIManager.Instance?.ShowScreen(UIScreen.MissionBriefing);

            // Find the panel directly and set data
            var panel = FindObjectOfType<MissionBriefingPanel>();
            if (panel != null)
            {
                panel.SetBriefing(_briefingData);
            }

            // Game resumes when player presses Start button in MissionBriefingPanel
            // (panel calls GameManager.SetPlaying() on hide, which sets timeScale = 1)
        }
    }
}
