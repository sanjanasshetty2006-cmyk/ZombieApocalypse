# SCENE HIERARCHY SPECIFICATION — Phase 1

All scenes follow the same structural pattern. Scene-specific
geometry lives under "Environment"; all systems are wired
via SceneSetup and the persistent manager singletons.

---

## SCENE: MainMenu

```
MainMenu (Scene)
├── [BOOTSTRAP]
│   └── GameBootstrapper          <GameBootstrapper>         ← runs ONCE, destroys self
│
├── [PERSISTENT MANAGERS]         ← Created by GameBootstrapper (DontDestroyOnLoad)
│   ├── [GameManager]             <GameManager>
│   ├── [LevelManager]            <LevelManager>
│   ├── [UIManager]               <UIManager>
│   ├── [AudioManager]            <AudioManager>
│   │   ├── AudioSource_Music
│   │   ├── AudioSource_SFX
│   │   └── AudioSource_Ambient
│   └── [SaveManager]             <SaveManager>
│
├── UI_Root                       Canvas (Screen Space – Overlay)
│   ├── MainMenu_Panel
│   │   ├── Title_Text            TextMeshPro – "DEAD ZONE"
│   │   ├── Btn_NewGame           Button + <MainMenuController>
│   │   ├── Btn_Continue          Button
│   │   ├── Btn_Settings          Button
│   │   └── Btn_Quit              Button
│   ├── LevelSelect_Panel         (hidden by default)
│   │   ├── Level1_Btn            <LevelSelectButton> (LevelID.Level01_Street)
│   │   ├── Level2_Btn            <LevelSelectButton> (LevelID.Level02_Parking)
│   │   ├── Level3_Btn            <LevelSelectButton> (LevelID.Level03_Market)
│   │   ├── Level4_Btn            <LevelSelectButton> (LevelID.Level04_Warehouse)
│   │   └── Level5_Btn            <LevelSelectButton> (LevelID.Level05_Police)
│   └── Settings_Panel            <SettingsPanel> (hidden by default)
│       ├── Slider_MasterVolume
│       ├── Slider_Music
│       ├── Slider_SFX
│       ├── Slider_Sensitivity
│       ├── Btn_Apply
│       └── Btn_Back
│
└── Environment
    ├── Directional Light
    └── MenuBackdrop              (static mesh / skybox)
```

---

## SCENE: Level01_Street  (template for all level scenes)

```
Level01_Street (Scene)
│
├── [SCENE_SETUP]
│   └── SceneSetup_Root           <SceneSetup>
│       → _hudPanel, _pauseMenuPanel, _gameOverPanel, etc.
│       → _playerSpawnPoint (assign Transform below)
│       → _levelAmbientClip (assign AudioClip)
│
├── [PLAYER]
│   └── Player                    (tag: "Player", Layer: Default)
│       ├── <CharacterController>
│       ├── <PlayerController>    → _cameraHolder, _groundCheck, _groundMask
│       ├── <PlayerHealth>        → _respawnPoint
│       ├── <PlayerStatsManager>
│       └── CameraHolder          Transform
│           └── MainCamera        Camera + AudioListener
│               └── WeaponSocket  Transform
│                   └── Pistol_Model
│                       ├── <Pistol>  → _playerCamera, _muzzlePoint, _shootableLayers
│                       └── MuzzlePoint  Transform
│
├── [SPAWN_POINTS]
│   ├── SpawnPoint_A              (tag: "SpawnPoint") <SpawnPoint> type=EnemySpawn
│   ├── SpawnPoint_B              (tag: "SpawnPoint") <SpawnPoint>
│   ├── SpawnPoint_C              (tag: "SpawnPoint") <SpawnPoint>
│   ├── SpawnPoint_D              (tag: "SpawnPoint") <SpawnPoint>
│   └── PlayerRespawn             (tag: "Respawn")   <SpawnPoint> type=PlayerRespawn
│
├── [UI_CANVAS]                   Canvas (Screen Space – Overlay)
│   ├── HUDPanel                  <HUDPanel>
│   │   ├── HealthBar_BG
│   │   │   └── HealthBar         Slider → _healthBar
│   │   ├── HealthText            TextMeshPro → _healthText
│   │   ├── AmmoText              TextMeshPro → _ammoText
│   │   ├── ReloadText            TextMeshPro → _reloadingText (hidden default)
│   │   ├── XPBar                 Slider → _xpBar
│   │   ├── LevelText             TextMeshPro → _levelText
│   │   ├── CoinsText             TextMeshPro → _coinsText
│   │   ├── ObjectiveText         TextMeshPro → _objectiveText
│   │   ├── ObjectiveBar          Slider → _objectiveBar
│   │   ├── Crosshair             <CrosshairController>
│   │   │   ├── Crosshair_Top     RectTransform
│   │   │   ├── Crosshair_Bottom  RectTransform
│   │   │   ├── Crosshair_Left    RectTransform
│   │   │   └── Crosshair_Right   RectTransform
│   │   ├── DamageFlash           Image (red, alpha 0) <DamageFlash>
│   │   └── LevelUpNotifier       <LevelUpNotifier> CanvasGroup
│   ├── PauseMenu_Panel           <PauseMenuPanel>  (hidden default)
│   │   ├── Btn_Resume
│   │   ├── Btn_Settings
│   │   ├── Btn_MainMenu
│   │   └── Btn_Quit
│   ├── GameOver_Panel            <GameOverPanel>   (hidden default)
│   │   ├── Title_Text            "YOU DIED"
│   │   ├── Btn_Retry
│   │   └── Btn_MainMenu
│   ├── MissionComplete_Panel     <MissionCompletePanel> (hidden default)
│   │   ├── Title_Text            "MISSION COMPLETE!"
│   │   ├── Stats_Text
│   │   ├── Btn_NextLevel
│   │   └── Btn_MainMenu
│   └── Settings_Panel            <SettingsPanel>   (hidden default)
│       ├── Slider_MasterVolume
│       ├── Slider_Music
│       ├── Slider_SFX
│       ├── Slider_Sensitivity
│       ├── Btn_Apply
│       └── Btn_Back
│
└── [ENVIRONMENT]
    ├── Directional Light         (warm tinted, angle ~45°)
    ├── Ground                    NavMesh surface (Layer: Ground)
    ├── Street_Geometry           (static, colliders, Layer: Ground)
    │   ├── Road
    │   ├── Sidewalks
    │   ├── Buildings_A
    │   └── Abandoned_Cars
    └── Atmosphere
        ├── Fog (Window > Rendering > Lighting > Environment)
        └── SkyboxVolume          (horror/dusk skybox material)
```

---

## LEVEL CONFIGS (per scene)

| Scene | Display Name | Objective | Target | Max Enemies | Spawn Interval |
|---|---|---|---|---|---|
| Level01_Street | Abandoned Street | Kill Count | 10 | 15 | 5s |
| Level02_Parking | Parking Garage | Kill Count | 20 | 25 | 4s |
| Level03_Market | Supermarket | Kill Count | 30 | 35 | 4s |
| Level04_Warehouse | Warehouse | Survival | 5 min | 40 | 3s |
| Level05_Police | Police Station | Kill Count | 50 | 60 | 2s |

Level 2–5 scenes use the identical hierarchy above. Only the
Environment child varies per level.

---

## NavMesh Bake Settings (recommended)

- Agent Radius: 0.4
- Agent Height: 1.8
- Max Slope: 45°
- Step Height: 0.4
- Bake after placing all static geometry.
