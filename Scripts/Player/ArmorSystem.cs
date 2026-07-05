// ============================================================
// ArmorSystem.cs — Player damage reduction via purchased armor
// Sits alongside PlayerHealth on the Player GameObject.
// Intercepts TakeDamage via a middleware pattern.
// Reads/writes armor level via SaveManager.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Player
{
    public class ArmorSystem : MonoBehaviour
    {
        private ArmorData _armorData = new ArmorData();
        public  ArmorData ArmorData  => _armorData;

        public float DamageReduction => _armorData.DamageReduction;

        // ── Lifecycle ─────────────────────────────────────────

        private void Start()
        {
            LoadFromSave();
        }

        // ── Public API ────────────────────────────────────────

        /// <summary>
        /// Calculates reduced damage. PlayerHealth calls this before applying damage.
        /// </summary>
        public float ApplyArmor(float rawDamage, DamageType type)
        {
            // Armor doesn't reduce environmental damage (e.g. poison)
            if (type == DamageType.Environmental) return rawDamage;
            return rawDamage * (1f - _armorData.DamageReduction);
        }

        public void SetArmorLevel(int level)
        {
            _armorData.SetLevel(level);
            SaveManager.Instance?.SetArmorLevel(level);
            GameEvents.PublishArmorChanged(_armorData.DamageReduction);
        }

        // ── Helpers ──────────────────────────────────────────

        private void LoadFromSave()
        {
            int savedLevel = SaveManager.Instance?.GetArmorLevel() ?? 0;
            _armorData.SetLevel(savedLevel);
            GameEvents.PublishArmorChanged(_armorData.DamageReduction);
        }
    }
}
