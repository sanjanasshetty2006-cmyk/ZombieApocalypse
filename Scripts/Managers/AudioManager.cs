// ============================================================
// AudioManager.cs — Centralized audio system
// Subscribes to GameEvents and plays appropriate clips.
// Supports random pitch variance and volume control per category.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using ZombieApocalypse.Core;

namespace ZombieApocalypse.Managers
{
    public class AudioManager : Singleton<AudioManager>
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Audio Sources")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioSource _ambientSource;

        [Header("Audio Library")]
        [SerializeField] private AudioEntry[] _audioLibrary;

        [Header("Music Clips")]
        [SerializeField] private AudioClip _menuMusic;
        [SerializeField] private AudioClip _gameplayMusic;
        [SerializeField] private AudioClip _gameOverMusic;

        // Phase 3 Music
        [SerializeField] private AudioClip _bossIntroMusic;
        [SerializeField] private AudioClip _bossLoopMusic;
        [SerializeField] private AudioClip _finalBattleMusic;
        [SerializeField] private AudioClip _victoryMusic;
        [SerializeField] private AudioClip _creditsMusic;
        [SerializeField] private AudioClip _endingMusic;

        // ── Internal ──────────────────────────────────────────
        private Dictionary<AudioEventType, AudioEntry> _audioMap;
        private GameSettings _settings;

        // ── Lifecycle ─────────────────────────────────────────
        protected override void OnInitialize()
        {
            BuildAudioMap();
            LoadSettings();
            SubscribeToEvents();
            PlayMenuMusic();
        }

        private void OnDestroy()
        {
            GameEvents.OnAudioEvent      -= HandleAudioEvent;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnGameSaved       -= OnGameSaved;
            GameEvents.OnGameLoaded      -= OnGameLoaded;
            // Phase 3
            GameEvents.OnBossIntroStarted  -= HandleBossIntro;
            GameEvents.OnBossDefeated      -= HandleBossDefeated;
            GameEvents.OnCreditsStarted    -= HandleCreditsStarted;
        }

        private void SubscribeToEvents()
        {
            GameEvents.OnAudioEvent       += HandleAudioEvent;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnGameSaved        += OnGameSaved;
            GameEvents.OnGameLoaded       += OnGameLoaded;
        }

        // ── Public API ───────────────────────────────────────

        public void PlaySFX(AudioEventType eventType, Vector3 position = default)
        {
            if (!_audioMap.TryGetValue(eventType, out AudioEntry entry)) return;
            if (entry.Clips == null || entry.Clips.Length == 0) return;

            AudioClip clip = entry.Clips[Random.Range(0, entry.Clips.Length)];
            if (clip == null) return;

            float pitch  = 1f + Random.Range(-entry.PitchVariance, entry.PitchVariance);
            float volume = entry.Volume * _settings.SFXVolume * _settings.MasterVolume;

            if (position != default && position != Vector3.zero)
                AudioSource.PlayClipAtPoint(clip, position, volume);
            else
            {
                _sfxSource.pitch  = pitch;
                _sfxSource.volume = volume;
                _sfxSource.PlayOneShot(clip);
            }
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || _musicSource.clip == clip) return;
            _musicSource.clip   = clip;
            _musicSource.loop   = loop;
            _musicSource.volume = _settings.MusicVolume * _settings.MasterVolume;
            _musicSource.Play();
        }

        public void PlayMenuMusic()  => PlayMusic(_menuMusic);
        public void PlayGameMusic()  => PlayMusic(_gameplayMusic);
        public void PlayGameOverMusic()    => PlayMusic(_gameOverMusic,    loop: false);

        // Phase 3 Music Methods
        public void PlayBossIntroMusic()   => PlayMusic(_bossIntroMusic,    loop: false);
        public void PlayBossLoopMusic()    => PlayMusic(_bossLoopMusic,     loop: true);
        public void PlayFinalBattleMusic() => PlayMusic(_finalBattleMusic,  loop: true);
        public void PlayVictoryMusic()     => PlayMusic(_victoryMusic,      loop: false);
        public void PlayCreditsMusic()     => PlayMusic(_creditsMusic,      loop: false);
        public void PlayEndingMusic()      => PlayMusic(_endingMusic,       loop: false);
        public void StopMusic()            { if (_musicSource != null) _musicSource.Stop(); }

        public void PlayAmbient(AudioClip clip)
        {
            if (clip == null) return;
            _ambientSource.clip   = clip;
            _ambientSource.loop   = true;
            _ambientSource.volume = _settings.MusicVolume * _settings.MasterVolume * 0.5f;
            _ambientSource.Play();
        }

        public void SetMasterVolume(float v)
        {
            _settings.MasterVolume = Mathf.Clamp01(v);
            ApplyVolumeSettings();
        }

        public void SetMusicVolume(float v)
        {
            _settings.MusicVolume = Mathf.Clamp01(v);
            ApplyVolumeSettings();
        }

        public void SetSFXVolume(float v)
        {
            _settings.SFXVolume = Mathf.Clamp01(v);
        }

        public void StopMusic()  => _musicSource.Stop();
        public void StopAmbient() => _ambientSource.Stop();

        // ── Event Handlers ───────────────────────────────────

        private void HandleAudioEvent(AudioEventType type, Vector3 pos)
            => PlaySFX(type, pos);

        private void HandleGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.MainMenu:
                    PlayMenuMusic();
                    break;
                case GameState.Playing:
                    PlayGameMusic();
                    break;
                case GameState.GameOver:
                    PlayGameOverMusic();
                    break;
                case GameState.MissionComplete:
                    PlaySFX(AudioEventType.UIMenuOpen);
                    break;
            }
        }

        private void OnGameSaved()  { /* Reserved for save feedback SFX */ }
        private void OnGameLoaded()
        {
            LoadSettings();
            ApplyVolumeSettings();
        }

        // ── Helpers ──────────────────────────────────────────

        private void BuildAudioMap()
        {
            _audioMap = new Dictionary<AudioEventType, AudioEntry>();
            if (_audioLibrary == null) return;
            foreach (var entry in _audioLibrary)
                _audioMap[entry.EventType] = entry;
        }

        private void LoadSettings()
        {
            _settings = SaveManager.Instance != null
                ? SaveManager.Instance.GetSettings()
                : new GameSettings();
        }

        private void ApplyVolumeSettings()
        {
            if (_musicSource)
                _musicSource.volume = _settings.MusicVolume * _settings.MasterVolume;
            if (_ambientSource)
                _ambientSource.volume = _settings.MusicVolume * _settings.MasterVolume * 0.5f;
        }
    }
}
