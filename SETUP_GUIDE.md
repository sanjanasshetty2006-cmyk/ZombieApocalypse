# PROJECT SETUP GUIDE — Zombie Apocalypse Survival Game

This document describes how to wire the Phase 1 scripts into Unity scenes,
prefabs, and project settings. Code is complete; this guide covers the
Editor-side configuration needed to make it playable.

---

## 1. Unity Version & Packages

- Unity 2022.3 LTS or newer (URP or Built-in render pipeline both work)
- Required packages (Package Manager):
  - `TextMeshPro` (for all UI text — import TMP Essentials when prompted)
  - `AI Navigation` / NavMesh components (for `WalkerZombie`'s `NavMeshAgent`)

## 2. Tags Required

Create these Tags in **Edit > Project Settings > Tags and Layers**:

| Tag | Used By |
|---|---|
| `Player` | `WalkerZombie` (`GameObject.FindWithTag("Player")`), `Pistol` hit detection |
| `SpawnPoint` | `LevelManager.RefreshSpawnPoints()` — enemy spawn locations |
| `Respawn` | `PlayerHealth.Respawn()` — player respawn fallback location |

## 3. Layers Required

| Layer | Used By |
|---|---|
| `Ground` | `PlayerController._groundMask` (ground check sphere) |
| `Shootable` | `Pistol._shootableLayers` (raycast hit mask — should include `Ground`, `Enemy`, default geometry) |
| `Enemy` | Optional dedicated layer for zombies, useful for future Phase 2 AI layer masks |

## 4. Input Manager

No custom input setup required. The project uses Unity's **default**
Input Manager axes, present in every new project:
`Horizontal`, `Vertical`, `Mouse X`, `Mouse Y`, `Jump` (Space), `Fire1` (Left Mouse).

## 5. Scene Wiring Checklist (per gameplay level scene)

Each `Level0X_*` scene needs:

1. **GameBootstrapper** — one instance ONLY in `MainMenu` scene (first scene loaded). Managers persist afterward via `DontDestroyOnLoad`.
2. **NavMesh baked** — Window > AI > Navigation > Bake, after level geometry is placed.
3. **Player prefab** instance placed at a spawn position (or rely on `LevelManager.GetPlayerSpawnPosition()` if a `SpawnPoint` with type `PlayerRespawn` exists — tag it `Respawn`).
4. **Empty GameObjects tagged `SpawnPoint`** scattered around the level for zombie spawning (visualized via `SpawnPoint.cs` gizmo).
5. **Canvas with UI Panels**: `HUDPanel`, `PauseMenuPanel`, `GameOverPanel`, `MissionCompletePanel`, `SettingsPanel` — all children of one Canvas, registered on `UIManager` via the Inspector array fields (assign per-scene, since `UIManager` persists but panels do not).
6. **LevelManager** Inspector fields: assign `_walkerZombiePrefab` (drag `Prefabs/Enemies/WalkerZombie.prefab`).
7. **AudioManager** Inspector fields: assign 3 `AudioSource` components (music/SFX/ambient) on the AudioManager GameObject, plus populate `_audioLibrary` with `AudioEntry` items mapping each `AudioEventType` to clip(s).

## 6. MainMenu Scene Wiring

1. `GameBootstrapper` instance (see above).
2. `MainMenuController` on a UI controller GameObject, with all Button references assigned.
3. `SettingsPanel` instance (shared UI pattern with in-game settings).
4. `LevelSelectButton` instances — one per level, each with its `_levelId` set appropriately.

## 7. Player Prefab Wiring

GameObject `Player` (tag: `Player`) requires:
- `CharacterController` component
- `PlayerController` (assign `_cameraHolder`, `_groundCheck` child transform, `_groundMask`)
- `PlayerHealth`
- Child `Camera` under `_cameraHolder`
- Child weapon socket holding the `Pistol` component (assign `_playerCamera`, `_muzzlePoint`, `_shootableLayers`)

## 8. WalkerZombie Prefab Wiring

GameObject `WalkerZombie`:
- `NavMeshAgent` (auto-required)
- `Animator` (auto-required) with parameters: `Speed` (float), `Attack` (trigger), `Die` (trigger), `Hit` (trigger)
- `WalkerZombie` script with `_stats` defaulted to design values (Health 50, Damage 10, Speed slow)
- `Collider` for raycast hit detection (must be on `Shootable` layer)
- Optional `_patrolPoints` array per-placement, or leave empty (zombie stays Idle until player detected)

## 9. Save File Location

`Application.persistentDataPath/savegame.json`
- Windows: `%userprofile%\AppData\LocalLow\<CompanyName>\<ProductName>\savegame.json`
- Mac: `~/Library/Application Support/<CompanyName>/<ProductName>/savegame.json`

---

This guide will be extended, never replaced, in future phases.
