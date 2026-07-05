// ============================================================
// DataStructures.cs — Shared data containers and value objects
// Structs / serialisable classes used across all systems
// ============================================================

using System;
using UnityEngine;

namespace ZombieApocalypse.Core
{
    // ── Damage ───────────────────────────────────────────────
    [Serializable]
    public struct DamageInfo
    {
        public float      Amount;
        public DamageType Type;
        public Vector3    HitPoint;
        public Vector3    HitNormal;
        public GameObject Instigator;  // who caused it

        public DamageInfo(float amount, DamageType type, Vector3 hitPoint,
                          Vector3 hitNormal, GameObject instigator = null)
        {
            Amount      = amount;
            Type        = type;
            HitPoint    = hitPoint;
            HitNormal   = hitNormal;
            Instigator  = instigator;
        }
    }

    // ── Player ───────────────────────────────────────────────
    [Serializable]
    public class PlayerStats
    {
        public float Health     = 100f;
        public float MaxHealth  = 100f;
        public int   Level      = 1;
        public int   XP         = 0;
        public int   Coins      = 0;

        // XP needed to reach next level (simple linear formula;
        // formula is here so future phases can tune it in one place)
        public int XPToNextLevel => Level * 100;

        public bool TryLevelUp()
        {
            if (XP < XPToNextLevel) return false;
            XP -= XPToNextLevel;
            Level++;
            MaxHealth += 10f;   // minor health bonus per level
            Health = MaxHealth; // heal on level up
            return true;
        }
    }

    // ── Weapon Stats ─────────────────────────────────────────
    [Serializable]
    public class WeaponStats
    {
        public string     WeaponName   = "Pistol";
        public WeaponType Type         = WeaponType.Pistol;
        public float      Damage       = 25f;
        public int        MagazineSize = 12;
        public int        ReserveAmmo  = 120;
        public float      FireRate     = 2f;   // shots per second
        public float      ReloadTime   = 1.5f;
        public float      Range        = 100f;
        public float      Spread       = 0.5f; // bullet spread angle
    }

    // ── Enemy Stats ──────────────────────────────────────────
    [Serializable]
    public class EnemyStats
    {
        public string    EnemyName      = "Walker Zombie";
        public EnemyType Type           = EnemyType.Walker;
        public float     MaxHealth      = 50f;
        public float     MovementSpeed  = 1.5f;
        public float     AttackDamage   = 10f;
        public float     AttackRange    = 1.8f;
        public float     AttackRate     = 0.8f; // attacks per second
        public float     DetectionRange = 10f;
        public float     PatrolRadius   = 5f;
        public int       XPReward       = 10;
        public int       CoinReward     = 5;
    }

    // ── Level Config ─────────────────────────────────────────
    [Serializable]
    public class LevelConfig
    {
        public LevelID    LevelId;
        public string     SceneName;
        public string     DisplayName;
        public ObjectiveType ObjectiveType;
        public int        ObjectiveTarget;  // e.g. 10 kills
        public int        MaxEnemies;
        public float      SpawnInterval;
        public bool       IsUnlocked;
    }

    // ── Mission Objective ─────────────────────────────────────
    [Serializable]
    public class ObjectiveData
    {
        public string        Description;
        public ObjectiveType Type;
        public int           Current;
        public int           Target;
        public bool          IsComplete => Current >= Target;
        public float         Progress   => Target > 0 ? (float)Current / Target : 0f;
    }

    // ── Audio Clip Entry ─────────────────────────────────────
    [Serializable]
    public class AudioEntry
    {
        public AudioEventType EventType;
        public AudioClip[]    Clips;           // random pick from array
        [Range(0f, 1f)] public float Volume = 1f;
        [Range(0.8f, 1.2f)] public float PitchVariance = 0.1f;
    }

    // ── Settings ─────────────────────────────────────────────
    [Serializable]
    public class GameSettings
    {
        public float MasterVolume      = 1f;
        public float MusicVolume       = 0.7f;
        public float SFXVolume         = 1f;
        public float MouseSensitivity  = 2f;
        public bool  InvertY           = false;
        public int   QualityLevel      = 2;     // Unity quality index
        public bool  ShowFPS           = false; // reserved Phase 2+
    }
}

// ============================================================
// PHASE 2 DATA STRUCTURES — appended below Phase 1 definitions
// ============================================================

namespace ZombieApocalypse.Core
{
    // ── Skill System ─────────────────────────────────────────
    [System.Serializable]
    public class SkillData
    {
        public int   SkillPoints        = 0;
        public int   DamageLevel        = 0;   // 0–5, each +10% damage
        public int   HealthLevel        = 0;   // 0–5, each +20 max HP
        public int   SprintLevel        = 0;   // 0–5, each +0.5 sprint speed
        public int   ReloadSpeedLevel   = 0;   // 0–5, each -10% reload time

        public const int MaxSkillLevel  = 5;

        public float DamageMultiplier   => 1f + (DamageLevel * 0.10f);
        public float BonusMaxHealth     => HealthLevel * 20f;
        public float SprintBonus        => SprintLevel * 0.5f;
        public float ReloadSpeedMult    => 1f - (ReloadSpeedLevel * 0.10f); // 1.0 → 0.5
    }

    // ── Shop ─────────────────────────────────────────────────
    [System.Serializable]
    public class ShopItemData
    {
        public string     ItemID;
        public string     DisplayName;
        public ShopCategory Category;
        public int        Cost;
        public bool       IsPurchased;
        public WeaponType WeaponType;   // for weapon items
        public int        AmmoAmount;   // for ammo items
        public float      HealAmount;   // for medkit items
    }

    public enum ShopCategory
    {
        Ammo,
        Weapon,
        Medkit,
        Armor,
        Upgrade
    }

    // ── Weapon Upgrade ─────────────────────────────────────── 
    [System.Serializable]
    public class WeaponUpgradeData
    {
        public WeaponType WeaponType;
        public int        DamageLevel  = 0;   // 0–3, each +15% damage
        public int        AmmoLevel    = 0;   // 0–3, each +25% magazine
        public int        ReloadLevel  = 0;   // 0–3, each -15% reload time

        public const int MaxUpgradeLevel = 3;
    }

    // ── Explosive ────────────────────────────────────────────
    [System.Serializable]
    public class ExplosiveData
    {
        public float Damage          = 75f;
        public float InnerRadius     = 2f;    // full damage
        public float OuterRadius     = 6f;    // falloff to 0
        public float Force           = 800f;  // rigidbody force
        public float ChainRadius     = 4f;    // triggers nearby explosives
    }

    // ── Player Armor ─────────────────────────────────────────
    [System.Serializable]
    public class ArmorData
    {
        public int   ArmorLevel      = 0;     // 0 = none, 1–3 = tiers
        public float DamageReduction = 0f;    // 0–0.30 (30% max)

        public const int MaxArmorLevel = 3;
        public const float ReductionPerLevel = 0.10f;

        public void SetLevel(int level)
        {
            ArmorLevel      = UnityEngine.Mathf.Clamp(level, 0, MaxArmorLevel);
            DamageReduction = ArmorLevel * ReductionPerLevel;
        }
    }

    // ── Grenade Stats ─────────────────────────────────────────
    [System.Serializable]
    public class GrenadeStats
    {
        public int           MaxCarry       = 3;
        public float         ThrowForce     = 15f;
        public float         FuseTime       = 2.5f;
        public ExplosiveData Explosion      = new ExplosiveData();
    }

    // ── Level14 Special Mission Config ────────────────────────
    [System.Serializable]
    public class SpecialMissionConfig
    {
        public float EscapeTimerSeconds   = 300f;  // 5 minutes
        public int   HazardDamage         = 15;
        public float HazardInterval       = 3f;
        public int   WaypointCount        = 4;
    }
}

// ============================================================
// PHASE 3 DATA STRUCTURES
// ============================================================

namespace ZombieApocalypse.Core
{
    // ── Survivor ─────────────────────────────────────────────
    [System.Serializable]
    public class SurvivorStats
    {
        public string  SurvivorName   = "Survivor";
        public SurvivorType Type      = SurvivorType.Civilian;
        public float   MaxHealth      = 60f;
        public float   MoveSpeed      = 3.5f;
        public float   FollowDistance = 2.5f;
        public float   StopDistance   = 1.5f;
        public string[] DialogueLines = new string[0]; // hook for dialogue system
    }

    public enum SurvivorType
    {
        Child    = 0,
        Civilian = 1,
        Doctor   = 2,
        Mechanic = 3
    }

    // ── Defense Objective ────────────────────────────────────
    [System.Serializable]
    public class DefenseObjectiveData
    {
        public string ObjectiveName   = "Safe House";
        public float  MaxHealth       = 500f;
        public float  RepairRate      = 10f;      // HP/s when repairing
        public float  RepairCost      = 5f;       // coins per second to repair
        public bool   IsDestroyed     => CurrentHealth <= 0f;
        public float  CurrentHealth;

        public DefenseObjectiveData() { CurrentHealth = MaxHealth; }
    }

    // ── Wave Config ──────────────────────────────────────────
    [System.Serializable]
    public class WaveConfig
    {
        public int     WaveNumber;
        public int     EnemyCount;
        public float   SpawnInterval = 2f;
        public float   DelayBeforeWave = 5f;
        public EnemySpawnWeights Weights = new EnemySpawnWeights();
    }

    [System.Serializable]
    public class EnemySpawnWeights
    {
        public float Walker  = 0.5f;
        public float Runner  = 0.2f;
        public float Poison  = 0.15f;
        public float Armored = 0.1f;
        public float Mutant  = 0.05f;
        public float Dog     = 0f;
    }

    // ── Boss Data ────────────────────────────────────────────
    [System.Serializable]
    public class BossData
    {
        public string BossName         = "The Ravager";
        public float  MaxHealth        = 2000f;
        public int    PhaseCount       = 4;
        public float  Phase2Threshold  = 0.75f;  // 75% HP
        public float  Phase3Threshold  = 0.40f;  // 40% HP
        public float  Phase4Threshold  = 0.15f;  // 15% HP
        public int    XPReward         = 500;
        public int    CoinReward       = 1000;
        public float  SummonInterval   = 15f;    // summon zombies every N seconds
        public int    SummonCount      = 4;
    }

    // ── Achievement ──────────────────────────────────────────
    [System.Serializable]
    public class AchievementData
    {
        public string  AchievementID;
        public string  Title;
        public string  Description;
        public bool    IsUnlocked;
        public string  UnlockedTimestamp;
    }

    // ── Campaign Statistics ───────────────────────────────────
    [System.Serializable]
    public class CampaignStats
    {
        public int   TotalKills          = 0;
        public int   TotalDeaths         = 0;
        public int   SurvivorsRescued    = 0;
        public int   ObjectivesDefended  = 0;
        public int   BossesDefeated      = 0;
        public int   GrenadesThrown      = 0;
        public float TotalTimePlayed     = 0f;  // seconds
        public int   TotalCoinsEarned    = 0;
        public int   TotalShotsFired     = 0;
        public float Accuracy            => TotalShotsFired > 0
            ? (float)TotalKills / TotalShotsFired : 0f;
    }

    // ── Mission Briefing ─────────────────────────────────────
    [System.Serializable]
    public class MissionBriefingData
    {
        public string          MissionTitle;
        public string          MissionDescription;
        public string[]        Objectives;
        public string          BackgroundImage;  // Resource path
        public LevelID         LevelId;
    }
}
