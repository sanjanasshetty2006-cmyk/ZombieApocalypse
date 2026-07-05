// ============================================================
// EndingSystem.cs — Orchestrates the game ending sequence
// Triggered after Level25 boss defeat:
//   1. Cinematic sequence
//   2. Campaign stats screen
//   3. Credits roll
//   4. Campaign complete save
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Utilities
{
    public class EndingSystem : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField] private float _cinematicDuration = 8f;
        [SerializeField] private float _statsDisplayTime  = 5f;
        [SerializeField] private float _creditsDuration   = 30f;

        [Header("Helicopter Cinematic")]
        [SerializeField] private Transform _helicopterTransform;
        [SerializeField] private Vector3   _helicopterLiftTarget;
        [SerializeField] private float     _helicopterLiftSpeed = 3f;

        [Header("Audio")]
        [SerializeField] private AudioClip _endingMusicClip;
        [SerializeField] private AudioClip _creditsMusicClip;

        private bool _endingStarted = false;

        // ── Lifecycle ─────────────────────────────────────────

        private void OnEnable()
        {
            GameEvents.OnBossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.OnBossDefeated -= HandleBossDefeated;
        }

        // ── Entry Point ───────────────────────────────────────

        private void HandleBossDefeated()
        {
            if (_endingStarted) return;
            _endingStarted = true;
            StartCoroutine(EndingSequenceRoutine());
        }

        // ── Ending Sequence ───────────────────────────────────

        private IEnumerator EndingSequenceRoutine()
        {
            // 1. Lock player input
            GameManager.Instance.SetCinematic();

            // 2. Play ending music
            if (_endingMusicClip != null)
                AudioManager.Instance?.PlayMusic(_endingMusicClip);

            GameEvents.PublishAudioEvent(AudioEventType.MusicVictory, Vector3.zero);

            // 3. Helicopter cinematic
            yield return StartCoroutine(HelicopterCinematic());

            // 4. Fade to stats screen
            UIManager.Instance?.ShowScreen(UIScreen.FinalStats);

            var stats = SaveManager.Instance.GetCampaignStats();
            GameEvents.PublishCampaignComplete(stats);

            yield return new WaitForSecondsRealtime(_statsDisplayTime);

            // 5. Credits
            UIManager.Instance?.ShowScreen(UIScreen.Credits);
            GameEvents.PublishCreditsStarted();

            if (_creditsMusicClip != null)
                AudioManager.Instance?.PlayMusic(_creditsMusicClip);

            GameEvents.PublishAudioEvent(AudioEventType.MusicCredits, Vector3.zero);

            yield return new WaitForSecondsRealtime(_creditsDuration);

            // 6. Save campaign completion and unlock achievements
            SaveManager.Instance.SetCampaignComplete();
            AchievementSystem.Instance.TryUnlock(AchievementSystem.ACH_CAMPAIGN_COMPLETE);

            GameManager.Instance.SetGameComplete();

            // 7. Return to main menu after credits
            yield return new WaitForSecondsRealtime(3f);
            GameManager.Instance.LoadMainMenu();
        }

        private IEnumerator HelicopterCinematic()
        {
            if (_helicopterTransform == null)
            {
                yield return new WaitForSecondsRealtime(_cinematicDuration);
                yield break;
            }

            float elapsed = 0f;
            Vector3 startPos = _helicopterTransform.position;

            while (elapsed < _cinematicDuration)
            {
                _helicopterTransform.position = Vector3.Lerp(
                    startPos, startPos + _helicopterLiftTarget,
                    elapsed / _cinematicDuration);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
    }
}
