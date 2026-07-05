# SAVE SYSTEM — Schema Reference

Save file path: `Application.persistentDataPath/savegame.json`

---

## Schema (v1.0.0)

```json
{
  "SaveVersion": "1.0.0",
  "SaveTimestamp": "2024-01-15T10:30:00.0000000Z",

  "PlayerLevel": 1,
  "PlayerXP": 0,
  "Coins": 0,

  "CurrentLevelID": 1,

  "UnlockedLevels": [
    false,
    true,
    false,
    false,
    false,
    false
  ],

  "OwnedWeapons": [
    true,
    false,
    false,
    false,
    false,
    false,
    false,
    false
  ],

  "Settings": {
    "MasterVolume": 1.0,
    "MusicVolume": 0.7,
    "SFXVolume": 1.0,
    "MouseSensitivity": 2.0,
    "InvertY": false,
    "QualityLevel": 2,
    "ShowFPS": false
  },

  "ExtensionData": ""
}
```

---

## Field Reference

| Field | Type | Default | Description |
|---|---|---|---|
| SaveVersion | string | "1.0.0" | Schema version for migration |
| SaveTimestamp | string | UTC ISO-8601 | Last save time |
| PlayerLevel | int | 1 | Current player level |
| PlayerXP | int | 0 | XP within current level |
| Coins | int | 0 | Total coins collected |
| CurrentLevelID | int | 1 | Last played level (maps to LevelID enum) |
| UnlockedLevels | bool[6] | [F,T,F,F,F,F] | Index 0=MainMenu, 1–5=Level01–05 |
| OwnedWeapons | bool[8] | [T,F,F,F,F,F,F,F] | Index maps to WeaponType enum. Size 8 allows Phase 2+ expansion |
| Settings.MasterVolume | float | 1.0 | 0–1 |
| Settings.MusicVolume | float | 0.7 | 0–1 |
| Settings.SFXVolume | float | 1.0 | 0–1 |
| Settings.MouseSensitivity | float | 2.0 | Applied to PlayerController |
| Settings.InvertY | bool | false | Reserved |
| Settings.QualityLevel | int | 2 | Unity QualitySettings index |
| Settings.ShowFPS | bool | false | Reserved Phase 2+ |
| ExtensionData | string | "" | JSON payload for Phase 2/3 expansion without breaking schema |

---

## LevelID Enum Mapping

| Value | LevelID | Scene |
|---|---|---|
| 0 | MainMenu | MainMenu |
| 1 | Level01_Street | Level01_Street |
| 2 | Level02_Parking | Level02_Parking |
| 3 | Level03_Market | Level03_Market |
| 4 | Level04_Warehouse | Level04_Warehouse |
| 5 | Level05_Police | Level05_Police |

---

## Autosave Triggers

| Event | System | Method |
|---|---|---|
| Mission Complete | GameManager.HandleMissionComplete() | SaveManager.SaveGame() |
| Quit Game | GameManager.QuitGame() | SaveManager.SaveGame() |
| Settings Changed | SettingsPanel.Apply() | SaveManager.SaveSettings() |
| Manual (future) | Phase 2 checkpoint | SaveManager.SaveGame() |

---

## Forward Compatibility Rules

1. New Phase 2/3 fields are **appended** to `SaveData` class — never inserted in the middle.
2. All new fields must have a **default value** so old saves that lack them still deserialise correctly via `JsonUtility.FromJson<SaveData>()`.
3. The `MigrateSave()` method in `SaveManager` handles patching old saves on load.
4. `ExtensionData` string holds a secondary JSON payload for complex Phase 2/3 data (e.g. inventory items, crafting state) that can be deserialised independently without touching the main schema.
5. `SaveVersion` is bumped only on breaking changes. Non-breaking additions do not require a version bump.

---

## Example: New Game Save (fresh install)

```json
{
  "SaveVersion": "1.0.0",
  "SaveTimestamp": "2024-01-15T10:00:00.0000000Z",
  "PlayerLevel": 1,
  "PlayerXP": 0,
  "Coins": 0,
  "CurrentLevelID": 1,
  "UnlockedLevels": [false, true, false, false, false, false],
  "OwnedWeapons": [true, false, false, false, false, false, false, false],
  "Settings": {
    "MasterVolume": 1.0, "MusicVolume": 0.7, "SFXVolume": 1.0,
    "MouseSensitivity": 2.0, "InvertY": false, "QualityLevel": 2, "ShowFPS": false
  },
  "ExtensionData": ""
}
```

## Example: After Completing Level 2

```json
{
  "SaveVersion": "1.0.0",
  "SaveTimestamp": "2024-01-15T10:45:22.0000000Z",
  "PlayerLevel": 3,
  "PlayerXP": 45,
  "Coins": 125,
  "CurrentLevelID": 3,
  "UnlockedLevels": [false, true, true, true, false, false],
  "OwnedWeapons": [true, false, false, false, false, false, false, false],
  "Settings": {
    "MasterVolume": 0.9, "MusicVolume": 0.6, "SFXVolume": 1.0,
    "MouseSensitivity": 2.5, "InvertY": false, "QualityLevel": 2, "ShowFPS": false
  },
  "ExtensionData": ""
}
```
