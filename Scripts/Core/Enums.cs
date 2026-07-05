// ============================================================
// Enums.cs — All shared enumerations for the game
// Central location prevents circular dependencies
// ============================================================

namespace ZombieApocalypse.Core
{
    // ── Enemy ────────────────────────────────────────────────
    public enum EnemyState
    {
        Idle,
        Patrol,
        Alert,
        Chase,
        Attack,
        TakingDamage,
        Dead
    }

    public enum EnemyType
    {
        Walker  = 0,    // Phase 1
        Runner  = 1,    // Phase 2 — fast rush attacker
        Poison  = 2,    // Phase 2 — damage over time aura
        Armored    = 3,  // Phase 2 — damage resistance
        // Phase 3
        Mutant     = 4,  // leap attack + rage mode
        ZombieDog  = 5,  // fast, pack behaviour
        MiniBoss   = 6,  // area attacks, high health
        FinalBoss  = 7   // multi-phase encounter
    }

    // ── Weapon ───────────────────────────────────────────────
    public enum WeaponType
    {
        Pistol       = 0,   // Phase 1
        Shotgun      = 1,   // Phase 2 — spread pellets
        AssaultRifle = 2,   // Phase 2 — automatic fire
        Grenade      = 3    // Phase 2 — thrown explosive
    }

    public enum WeaponSlot
    {
        Primary,
        Secondary,
        Melee       // reserved for Phase 2+
    }

    // ── Player ───────────────────────────────────────────────
    public enum PlayerState
    {
        Idle,
        Walking,
        Sprinting,
        Jumping,
        Dead
    }

    // ── Damage ───────────────────────────────────────────────
    public enum DamageType
    {
        Bullet,
        Melee,
        Explosion,  // reserved Phase 2+
        Environmental
    }

    // ── Audio ────────────────────────────────────────────────
    public enum AudioEventType
    {
        // Player / movement
        FootstepConcrete,
        FootstepGrass,
        FootstepMetal,
        PlayerHurt,
        PlayerDeath,

        // Weapons
        PistolFire,
        PistolEmpty,
        PistolReloadStart,
        PistolReloadEnd,

        // Enemies
        ZombieIdle,
        ZombieAlert,
        ZombieAttack,
        ZombieHurt,
        ZombieDeath,

        // UI / Menu
        UIButtonClick,
        UIButtonHover,
        UIMenuOpen,
        UIMenuClose,

        // Ambient
        AmbientHorror,
        AmbientWind,

        // Impact
        BulletImpactFlesh,
        BulletImpactConcrete,
        BulletImpactMetal,

        // Phase 2 — Weapons
        ShotgunFire,
        ShotgunEmpty,
        ShotgunReloadStart,
        ShotgunReloadEnd,
        AssaultRifleFire,
        AssaultRifleEmpty,
        AssaultRifleReloadStart,
        AssaultRifleReloadEnd,
        GrenadeThrow,
        GrenadePin,
        ExplosionSmall,
        ExplosionLarge,

        // Phase 2 — Enemies
        RunnerZombieDetect,
        RunnerZombieAttack,
        PoisonZombieIdle,
        PoisonZombieAttack,
        ArmoredZombieFootstep,
        ArmoredZombieAttack,

        // Phase 2 — Environment
        BarrelExplosion,
        FuelTankExplosion,
        ChainExplosion,

        // Phase 2 — Shop / UI
        ShopPurchase,
        ShopError,
        SkillUnlocked,
        WeaponSwitched,

        // Phase 3 — Survivors
        SurvivorCallOut,
        SurvivorFollowing,
        SurvivorHurt,
        SurvivorDead,
        SurvivorRescued,

        // Phase 3 — Defense
        DefenseAlertWave,
        DefenseObjectiveDamaged,
        DefenseObjectiveDestroyed,
        DefenseRepaired,

        // Phase 3 — Boss
        BossIntro,
        BossRoar,
        BossAttack,
        BossHurt,
        BossPhaseTransition,
        BossDefeated,
        BossFootstep,

        // Phase 3 — Enemies
        MutantLeap,
        MutantRage,
        DogBark,
        DogAttack,
        MiniBossAttack,
        MiniBossRoar,

        // Phase 3 — Music
        MusicBossIntro,
        MusicBossLoop,
        MusicFinalBattle,
        MusicVictory,
        MusicCredits,
        MusicEnding,

        // Phase 3 — Achievements
        AchievementUnlocked,
        MissionBriefingChime
    }

    // ── Level / Mission ──────────────────────────────────────
    public enum LevelID
    {
        MainMenu          = 0,
        Level01_Street    = 1,
        Level02_Parking   = 2,
        Level03_Market    = 3,
        Level04_Warehouse = 4,
        Level05_Police    = 5,
        // Phase 2 levels
        Level06_Hospital  = 6,
        Level07_School    = 7,
        Level08_Subway    = 8,
        Level09_Factory   = 9,
        Level10_CityHall  = 10,
        Level11_Industrial= 11,
        Level12_WarehouseDist = 12,
        Level13_PowerPlant= 13,
        Level14_Special      = 14,
        // Phase 3 — Survivor Missions
        Level15_SaveDoctor   = 15,
        Level16_EscortChild  = 16,
        Level17_RescueFamily = 17,
        Level18_Mechanic     = 18,
        // Phase 3 — Defense Missions
        Level19_SafeHouse    = 19,
        Level20_RadioTower   = 20,
        Level21_Bridge       = 21,
        Level22_EvacBus      = 22,
        // Phase 3 — Elite
        Level23_MutantFacility = 23,
        Level24_MilitaryComplex= 24,
        // Phase 3 — Final
        Level25_FinalExtraction= 25
    }

    public enum MissionState
    {
        NotStarted,
        InProgress,
        Complete,
        Failed
    }

    public enum ObjectiveType
    {
        KillCount,      // Phase 1
        Survival,       // Phase 1
        Reach,          // Phase 2 — reach extraction point
        Timed,          // Phase 2
        // Phase 3
        Escort,         // keep survivor alive to extraction
        Defend,         // protect an objective from waves
        BossKill        // defeat the final boss
    }

    // ── UI ───────────────────────────────────────────────────
    public enum UIScreen
    {
        None,
        HUD,
        PauseMenu,
        GameOver,
        MissionComplete,
        Settings,
        MainMenu,
        LoadingScreen,  // Phase 2
        Shop,           // Phase 2
        SkillTree,      // Phase 2
        WeaponSelect,   // Phase 2
        // Phase 3
        BossHealth,
        SurvivorStatus,
        DefenseObjective,
        MissionBriefing,
        FinalStats,
        Credits
    }

    // ── Game State ───────────────────────────────────────────
    public enum GameState
    {
        MainMenu,
        Loading,
        Playing,
        Paused,
        GameOver,
        MissionComplete,
        // Phase 3
        Cinematic,
        Credits,
        GameComplete
    }
}
