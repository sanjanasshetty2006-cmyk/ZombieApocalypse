// ============================================================
// SkillSystem.cs — Player skill point and upgrade manager
// Sits alongside PlayerStatsManager on the Player GameObject.
// Reads/writes SkillData via SaveManager.
// Applies multipliers to PlayerHealth, PlayerController, WeaponManager.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;
using ZombieApocalypse.Weapons;

namespace ZombieApocalypse.Player
{
    public class SkillSystem : MonoBehaviour
    {
        private SkillData _skillData = new SkillData();
        public  SkillData SkillData  => _skillData;

        // Cached component refs
        private PlayerHealth  _playerHealth;
        private WeaponManager _weaponManager;

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            _playerHealth  = GetComponent<PlayerHealth>();
            _weaponManager = GetComponent<WeaponManager>();

            LoadFromSave();
            ApplyAllSkills();

            // Gain 1 skill point whenever player levels up
            GameEvents.OnPlayerLevelUp += HandleLevelUp;
        }

        private void OnDestroy()
        {
            GameEvents.OnPlayerLevelUp -= HandleLevelUp;
        }

        // ── Public API ────────────────────────────────────────

        public bool CanUpgrade(string skillName)
        {
            if (_skillData.SkillPoints <= 0) return false;
            return skillName switch
            {
                "Damage"  => _skillData.DamageLevel      < SkillData.MaxSkillLevel,
                "Health"  => _skillData.HealthLevel      < SkillData.MaxSkillLevel,
                "Sprint"  => _skillData.SprintLevel      < SkillData.MaxSkillLevel,
                "Reload"  => _skillData.ReloadSpeedLevel < SkillData.MaxSkillLevel,
                _         => false
            };
        }

        public bool TryUpgrade(string skillName)
        {
            if (!CanUpgrade(skillName)) return false;

            _skillData.SkillPoints--;

            switch (skillName)
            {
                case "Damage": _skillData.DamageLevel++;      break;
                case "Health": _skillData.HealthLevel++;      break;
                case "Sprint": _skillData.SprintLevel++;      break;
                case "Reload": _skillData.ReloadSpeedLevel++; break;
                default: return false;
            }

            ApplyAllSkills();
            SaveSkills();
            GameEvents.PublishSkillDataChanged(_skillData);
            GameEvents.PublishSkillPointsChanged(_skillData.SkillPoints);
            GameEvents.PublishAudioEvent(AudioEventType.SkillUnlocked, transform.position);
            return true;
        }

        // ── Private ──────────────────────────────────────────

        private void HandleLevelUp(int newLevel)
        {
            _skillData.SkillPoints++;
            SaveSkills();
            GameEvents.PublishSkillPointsChanged(_skillData.SkillPoints);
        }

        private void ApplyAllSkills()
        {
            ApplyHealthSkill();
            ApplySprintSkill();
            ApplyWeaponSkills();
        }

        private void ApplyHealthSkill()
        {
            if (_playerHealth == null) return;
            float bonusHealth = _skillData.BonusMaxHealth;
            _playerHealth.SetMaxHealthBonus(bonusHealth);
        }

        private void ApplySprintSkill()
        {
            var controller = GetComponent<PlayerController>();
            if (controller == null) return;
            controller.SetSprintBonus(_skillData.SprintBonus);
        }

        private void ApplyWeaponSkills()
        {
            if (_weaponManager == null) return;
            _weaponManager.ApplySkillMultipliers(_skillData);
        }

        private void LoadFromSave()
        {
            var data = SaveManager.Instance?.GetSkillData();
            if (data != null) _skillData = data;

            GameEvents.PublishSkillDataChanged(_skillData);
            GameEvents.PublishSkillPointsChanged(_skillData.SkillPoints);
        }

        private void SaveSkills()
        {
            SaveManager.Instance?.SaveSkillData(_skillData);
        }
    }
}
