# PREFAB SPECIFICATIONS — Phase 1

All prefabs live under `Assets/Prefabs/`. Sub-folders match categories.
Each entry lists the GameObject hierarchy, required components, and
Inspector fields that must be wired.

---

## Prefabs/Player/

### Player.prefab

```
Player                              (Tag: Player | Layer: Default)
├── CharacterController             radius=0.4, height=1.8, center=(0, 0.9, 0)
├── PlayerController                
│   ├── _walkSpeed          = 5
│   ├── _sprintSpeed        = 9
│   ├── _jumpHeight         = 1.5
│   ├── _gravity            = -19.62
│   ├── _groundDistance     = 0.4
│   ├── _groundMask         = [Ground layer]
│   ├── _cameraHolder       → ref CameraHolder (child)
│   ├── _groundCheck        → ref GroundCheck (child)
│   ├── _footstepInterval   = 0.5
│   └── _sprintFootstepMul  = 0.7
├── PlayerHealth
│   ├── _maxHealth          = 100
│   ├── _iFrameDuration     = 0.5
│   ├── _respawnDelay       = 3
│   └── _respawnPoint       → (leave null; auto-found via "Respawn" tag at runtime)
├── PlayerStatsManager              (no Inspector refs needed)
│
├── GroundCheck                     Transform (pos: 0, 0.05, 0)
│
└── CameraHolder                    Transform (pos: 0, 1.7, 0)
    └── MainCamera                  Camera + AudioListener
        ├── Field Of View   = 70
        ├── Near Clip       = 0.05
        └── WeaponSocket    Transform (pos: 0, -0.15, 0.3)
            └── PistolModel         (visual mesh — no physics)
                ├── MuzzlePoint     Transform (tip of barrel)
                ├── Pistol
                │   ├── _stats      (Damage=25, Mag=12, Reserve=120, FireRate=2, Reload=1.5)
                │   ├── _playerCamera   → ref MainCamera
                │   ├── _muzzlePoint    → ref MuzzlePoint
                │   ├── _muzzleFlashPrefab  → ref MuzzleFlash.prefab
                │   ├── _bulletImpactPrefab → ref BulletImpact_Concrete.prefab
                │   ├── _shootableLayers    = [Ground + Enemy + Default]
                │   └── _weaponAnimator     → ref Animator on this GO (optional)
                └── Animator            (if weapon has fire/reload animations)
```

---

## Prefabs/Enemies/

### WalkerZombie.prefab

```
WalkerZombie                        (Tag: Untagged | Layer: Enemy)
├── NavMeshAgent
│   ├── Speed               = 1.5  (overridden by WalkerZombie.Awake)
│   ├── Stopping Distance   = 1.6
│   ├── Angular Speed       = 200
│   └── Acceleration        = 8
├── CapsuleCollider         radius=0.4, height=1.8, Layer: Shootable
├── Animator                controller → ZombieAnimController.controller
├── WalkerZombie
│   ├── _stats
│   │   ├── EnemyName       = "Walker Zombie"
│   │   ├── MaxHealth       = 50
│   │   ├── MovementSpeed   = 1.5
│   │   ├── AttackDamage    = 10
│   │   ├── AttackRange     = 1.8
│   │   ├── AttackRate      = 0.8
│   │   ├── DetectionRange  = 10
│   │   ├── PatrolRadius    = 5
│   │   ├── XPReward        = 10
│   │   └── CoinReward      = 5
│   ├── _bodyRenderer       → ref SkinnedMeshRenderer (child)
│   ├── _hitFlashColor      = (255, 0, 0)
│   ├── _hitFlashDuration   = 0.1
│   └── _patrolPoints       → (leave empty; filled per-instance in scene)
│
└── ZombieModel             SkinnedMeshRenderer
    └── (rigged zombie mesh — import from Models/Enemies/)

Animator Controller parameters required:
  Speed     float   (0 = idle, 0.4 = walk, 1 = run)
  Attack    trigger
  Die       trigger
  Hit       trigger
```

---

## Prefabs/Weapons/

### MuzzleFlash.prefab

```
MuzzleFlash                         (no tag, no layer required)
└── ParticleSystem
    ├── Duration        = 0.05
    ├── Looping         = false
    ├── Start Lifetime  = 0.05
    ├── Start Speed     = 0
    ├── Emission: Burst = 1 particle at t=0
    └── Renderer: Material → MuzzleFlash_Mat (additive blend)
Note: Pistol.cs calls Destroy(flash, 0.05f) — no self-destruct component needed.
```

### BulletImpact_Concrete.prefab

```
BulletImpact_Concrete
├── ParticleSystem          (dust/debris burst, 0.2s lifetime)
└── Decal (optional)        (bullet hole, projected onto surface)
Note: Pistol.cs calls Destroy(impact, 2f).
```

### BulletImpact_Flesh.prefab  *(optional — same structure, different particles)*

---

## Prefabs/UI/

### HUD_Canvas.prefab

```
Canvas                              ScreenSpace–Overlay, Sort Order 0
├── EventSystem
└── HUD_Root
    ├── HUDPanel                    <HUDPanel>
    │   ├── TopLeft
    │   │   ├── HealthBar_BG        Image (dark background)
    │   │   │   └── HealthBar       Slider → _healthBar
    │   │   └── HealthText          TextMeshPro → _healthText "100 / 100"
    │   ├── TopRight
    │   │   ├── AmmoText            TextMeshPro → _ammoText "12 / 120"
    │   │   └── ReloadingText       TextMeshPro → _reloadingText (hidden)
    │   ├── BottomLeft
    │   │   ├── XPBar               Slider → _xpBar
    │   │   ├── LevelText           TextMeshPro → _levelText "Level 1"
    │   │   └── CoinsText           TextMeshPro → _coinsText "Coins: 0"
    │   └── TopCenter
    │       ├── ObjectiveText       TextMeshPro → _objectiveText
    │       └── ObjectiveBar        Slider → _objectiveBar
    ├── Crosshair_Root              <CrosshairController>
    │   ├── Crosshair_Top           RectTransform (white Image, 2x10px)
    │   ├── Crosshair_Bottom        RectTransform
    │   ├── Crosshair_Left          RectTransform (10x2px)
    │   └── Crosshair_Right         RectTransform
    ├── DamageFlash                 Image (full-screen, red #FF0000 alpha 0) <DamageFlash>
    └── LevelUpNotifier             CanvasGroup (alpha 0) <LevelUpNotifier>
        └── LevelUpText             TextMeshPro "LEVEL UP!"
```

### PauseMenu_Panel.prefab

```
PauseMenu_Panel                     <PauseMenuPanel> (hidden by default)
├── Background                      Image (semi-transparent dark)
├── Title                           TextMeshPro "PAUSED"
├── Btn_Resume                      Button → _resumeButton
├── Btn_Settings                    Button → _settingsButton
├── Btn_MainMenu                    Button → _mainMenuButton
└── Btn_Quit                        Button → _quitButton
```

### GameOver_Panel.prefab

```
GameOver_Panel                      <GameOverPanel> (hidden by default)
├── Background                      Image (full dark overlay)
├── Title                           TextMeshPro "YOU DIED" (red)
├── Btn_Retry                       Button → _retryButton
└── Btn_MainMenu                    Button → _mainMenuButton
```

### MissionComplete_Panel.prefab

```
MissionComplete_Panel               <MissionCompletePanel> (hidden by default)
├── Background                      Image (semi-transparent)
├── Title                           TextMeshPro "MISSION COMPLETE!"
├── StatsText                       TextMeshPro → _statsText
├── Btn_NextLevel                   Button → _nextLevelButton
└── Btn_MainMenu                    Button → _mainMenuButton
```

### Settings_Panel.prefab

```
Settings_Panel                      <SettingsPanel> (hidden by default)
├── Title                           TextMeshPro "SETTINGS"
├── Slider_MasterVolume             Slider → _masterVolumeSlider
├── Slider_Music                    Slider → _musicVolumeSlider
├── Slider_SFX                      Slider → _sfxVolumeSlider
├── Slider_Sensitivity              Slider → _sensitivitySlider
├── Btn_Apply                       Button → _applyButton
└── Btn_Back                        Button → _backButton
```

---

## Prefabs/Environment/

### SpawnPoint.prefab
```
SpawnPoint                          (Tag: SpawnPoint)
└── <SpawnPoint> type=EnemySpawn    (Gizmo: red sphere)
```

### PlayerRespawn.prefab
```
PlayerRespawn                       (Tag: Respawn)
└── <SpawnPoint> type=PlayerRespawn (Gizmo: green sphere)
```

---

## Layer Setup Summary

| Layer Name | Index | Usage |
|---|---|---|
| Default | 0 | General geometry, player |
| Ground | 8 | Ground surfaces (PlayerController ground check) |
| Enemy | 9 | Zombie colliders |
| Shootable | 10 | Everything the pistol raycast can hit |

In PlayerController Inspector: `_groundMask` = Ground (layer 8)  
In Pistol Inspector: `_shootableLayers` = Default + Enemy + Shootable (layers 0, 9, 10)
