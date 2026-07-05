// ============================================================
// Interfaces.cs — Core contracts for the Zombie Apocalypse game
// All systems implement these for loose coupling and future expansion
// ============================================================

namespace ZombieApocalypse.Core
{
    /// <summary>Any entity that can receive damage.</summary>
    public interface IDamageable
    {
        float CurrentHealth { get; }
        float MaxHealth    { get; }
        bool  IsAlive      { get; }

        void TakeDamage(float amount, DamageInfo info);
        void Heal(float amount);
        void Die();
    }

    /// <summary>Any entity that can deal damage.</summary>
    public interface IAttacker
    {
        float AttackDamage { get; }
        float AttackRange  { get; }
        float AttackRate   { get; }   // attacks per second

        void PerformAttack();
    }

    /// <summary>Weapons that can be fired.</summary>
    public interface IWeapon
    {
        string WeaponName   { get; }
        int    CurrentAmmo  { get; }
        int    ReserveAmmo  { get; }
        bool   CanFire      { get; }
        bool   IsReloading  { get; }

        void Fire();
        void Reload();
        void AddAmmo(int amount);
    }

    /// <summary>Enemies with AI state machines.</summary>
    public interface IEnemy
    {
        EnemyState CurrentState { get; }
        float DetectionRange   { get; }
        int   XPReward         { get; }
        int   CoinReward       { get; }

        void OnPlayerDetected();
        void OnPlayerLost();
        void OnDeath();
    }

    /// <summary>UI panels that can be shown/hidden.</summary>
    public interface IUIPanel
    {
        bool IsVisible { get; }
        void Show();
        void Hide();
        void Refresh();
    }

    /// <summary>Objects that participate in the save system.</summary>
    public interface ISaveable
    {
        string SaveKey { get; }
        object GetSaveData();
        void   LoadSaveData(object data);
    }

    /// <summary>Level objectives that can be tracked.</summary>
    public interface IObjective
    {
        string ObjectiveDescription { get; }
        bool   IsComplete           { get; }
        float  Progress             { get; }   // 0–1

        void OnProgress(int amount);
        void OnComplete();
    }

    /// <summary>Audio events that can be triggered on GameObjects.</summary>
    public interface IAudioEmitter
    {
        void PlaySound(AudioEventType eventType);
        void StopSound(AudioEventType eventType);
    }
}
