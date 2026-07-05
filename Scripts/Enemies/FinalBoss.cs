// ============================================================
// FinalBoss.cs — Multi-phase final boss for Level 25
// Phase 1: Heavy melee  Phase 2: Summons + ranged
// Phase 3: Enraged      Phase 4: Final Stand (faster, more damage)
// Extends ZombieBase for damage/death/event compatibility.
// ============================================================

using System.Collections;
using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Enemies
{
    public class FinalBoss : ZombieBase
    {
        [Header("Boss Config")]
        [SerializeField] private BossData _bossData = new BossData();

        [Header("Phase VFX")]
        [SerializeField] private GameObject _phase2FXPrefab;
        [SerializeField] private GameObject _phase3FXPrefab;
        [SerializeField] private GameObject _phase4FXPrefab;
        [SerializeField] private GameObject _deathFXPrefab;
        [SerializeField] private GameObject _introFXPrefab;

        [Header("Summon")]
        [SerializeField] private GameObject[] _summonPrefabs;
        [SerializeField] private Transform[]  _summonPoints;

        [Header("Special Attacks")]
        [SerializeField] private float _groundSlamRange  = 5f;
        [SerializeField] private float _groundSlamDamage = 50f;
        [SerializeField] private float _chargeSpeed      = 10f;

        // ── Boss State ────────────────────────────────────────
        private int   _currentPhase       = 0;
        private float _summonTimer        = 0f;
        private float _specialAttackTimer = 0f;
        private bool  _introComplete      = false;

        // ── Animator Hashes ───────────────────────────────────
        private static readonly int AnimGroundSlam  = Animator.StringToHash("GroundSlam");
        private static readonly int AnimCharge      = Animator.StringToHash("Charge");
        private static readonly int AnimSummon      = Animator.StringToHash("Summon");
        private static readonly int AnimRoar        = Animator.StringToHash("Roar");

        // ── Init ──────────────────────────────────────────────

        protected override void OnAwake()
        {
            _stats.EnemyName      = _bossData.BossName;
            _stats.Type           = EnemyType.FinalBoss;
            _stats.MaxHealth      = _bossData.MaxHealth;
            _stats.MovementSpeed  = 2.2f;
            _stats.AttackDamage   = 45f;
            _stats.AttackRange    = 3f;
            _stats.AttackRate     = 0.5f;
            _stats.DetectionRange = 30f;
            _stats.XPReward       = _bossData.XPReward;
            _stats.CoinReward     = _bossData.CoinReward;
            _currentHealth        = _stats.MaxHealth;
        }

        protected override void OnStart()
        {
            StartCoroutine(BossIntroRoutine());
        }

        // ── Boss Intro ────────────────────────────────────────

        private IEnumerator BossIntroRoutine()
        {
            GameManager.Instance.SetCinematic();
            GameEvents.PublishBossIntroStarted();
            GameEvents.PublishAudioEvent(AudioEventType.BossIntro, transform.position);

            if (_introFXPrefab != null)
                Instantiate(_introFXPrefab, transform.position, Quaternion.identity);

            _animator.SetTrigger(AnimRoar);
            yield return new WaitForSeconds(3f);

            _introComplete = true;
            GameManager.Instance.SetPlaying();
            EnterPhase(1);
        }

        // ── Phase Management ──────────────────────────────────

        private void EnterPhase(int phase)
        {
            if (phase == _currentPhase) return;
            _currentPhase = phase;

            GameEvents.PublishBossPhaseChanged(_currentPhase);
            GameEvents.PublishAudioEvent(AudioEventType.BossPhaseTransition, transform.position);
            GameEvents.PublishAudioEvent(AudioEventType.BossRoar, transform.position);

            _animator.SetTrigger(AnimRoar);

            switch (_currentPhase)
            {
                case 2:
                    SpawnPhaseVFX(_phase2FXPrefab);
                    _summonTimer = 0f;              // immediate first summon
                    break;
                case 3:
                    SpawnPhaseVFX(_phase3FXPrefab);
                    _stats.MovementSpeed *= 1.4f;
                    _stats.AttackDamage  *= 1.3f;
                    _agent.speed = _stats.MovementSpeed;
                    break;
                case 4:
                    SpawnPhaseVFX(_phase4FXPrefab);
                    _stats.MovementSpeed *= 1.5f;
                    _stats.AttackDamage  *= 1.5f;
                    _stats.AttackRate    *= 1.5f;
                    _agent.speed = _stats.MovementSpeed;
                    break;
            }
        }

        // ── Update Override ───────────────────────────────────

        protected override void OnUpdate()
        {
            if (!_introComplete) return;

            float hpPct = _currentHealth / _stats.MaxHealth;

            // Phase transitions
            if (_currentPhase < 2 && hpPct <= _bossData.Phase2Threshold) EnterPhase(2);
            if (_currentPhase < 3 && hpPct <= _bossData.Phase3Threshold) EnterPhase(3);
            if (_currentPhase < 4 && hpPct <= _bossData.Phase4Threshold) EnterPhase(4);

            // Summon zombies in Phase 2+
            if (_currentPhase >= 2)
            {
                _summonTimer -= Time.deltaTime;
                if (_summonTimer <= 0f)
                {
                    StartCoroutine(SummonZombies());
                    _summonTimer = _bossData.SummonInterval;
                }
            }

            // Special attacks
            _specialAttackTimer -= Time.deltaTime;
            if (_specialAttackTimer <= 0f)
            {
                StartCoroutine(SpecialAttackRoutine());
                _specialAttackTimer = 10f;
            }

            // Publish health for boss UI
            GameEvents.PublishBossHealthChanged(_currentHealth, _stats.MaxHealth);
        }

        // ── Special Attacks ───────────────────────────────────

        private IEnumerator SpecialAttackRoutine()
        {
            if (_player == null) yield break;
            float dist = Vector3.Distance(transform.position, _player.position);

            if (dist < _groundSlamRange)
                yield return StartCoroutine(GroundSlam());
            else if (_currentPhase >= 3)
                yield return StartCoroutine(ChargeAttack());
        }

        private IEnumerator GroundSlam()
        {
            _agent.isStopped = true;
            _animator.SetTrigger(AnimGroundSlam);
            GameEvents.PublishAudioEvent(AudioEventType.BossAttack, transform.position);

            yield return new WaitForSeconds(0.6f);

            var hits = Physics.OverlapSphere(transform.position, _groundSlamRange);
            foreach (var hit in hits)
            {
                if (!hit.CompareTag("Player")) continue;
                var target = hit.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    var info = new DamageInfo(_groundSlamDamage, DamageType.Melee,
                        hit.transform.position, Vector3.up, gameObject);
                    target.TakeDamage(_groundSlamDamage, info);
                }
            }

            yield return new WaitForSeconds(0.5f);
            _agent.isStopped = false;
        }

        private IEnumerator ChargeAttack()
        {
            if (_player == null) yield break;

            _agent.isStopped = true;
            _animator.SetTrigger(AnimCharge);
            GameEvents.PublishAudioEvent(AudioEventType.BossFootstep, transform.position);

            Vector3 targetPos = _player.position;
            float   elapsed   = 0f;

            while (elapsed < 1.0f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, targetPos, _chargeSpeed * Time.deltaTime);

                // Damage if player hit
                if (Vector3.Distance(transform.position, _player.position) < _stats.AttackRange)
                {
                    var target = _player.GetComponent<IDamageable>();
                    if (target != null && target.IsAlive)
                    {
                        float dmg  = _stats.AttackDamage * 1.5f;
                        var info   = new DamageInfo(dmg, DamageType.Melee,
                            _player.position, Vector3.up, gameObject);
                        target.TakeDamage(dmg, info);
                    }
                    break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            _agent.isStopped = false;
        }

        private IEnumerator SummonZombies()
        {
            if (_summonPrefabs == null || _summonPrefabs.Length == 0) yield break;
            if (_summonPoints  == null || _summonPoints.Length  == 0) yield break;

            _animator.SetTrigger(AnimSummon);
            yield return new WaitForSeconds(0.8f);

            for (int i = 0; i < _bossData.SummonCount; i++)
            {
                var point  = _summonPoints[Random.Range(0, _summonPoints.Length)];
                var prefab = _summonPrefabs[Random.Range(0, _summonPrefabs.Length)];
                if (prefab != null)
                    Instantiate(prefab, point.position, point.rotation);
                yield return new WaitForSeconds(0.3f);
            }
        }

        // ── Death ─────────────────────────────────────────────

        protected override void OnDeathEffects()
        {
            SpawnPhaseVFX(_deathFXPrefab);
            GameEvents.PublishAudioEvent(AudioEventType.BossDefeated, transform.position);
            GameEvents.PublishBossDefeated();
            SaveManager.Instance?.RecordBossDefeated(isFinalBoss: true);
            StartCoroutine(BossDefeatedSequence());
        }

        private IEnumerator BossDefeatedSequence()
        {
            GameManager.Instance.SetCinematic();
            yield return new WaitForSeconds(4f);
            GameEvents.PublishMissionComplete();
        }

        // ── Helpers ──────────────────────────────────────────

        private void SpawnPhaseVFX(GameObject prefab)
        {
            if (prefab == null) return;
            var vfx = Instantiate(prefab, transform.position, Quaternion.identity, transform);
            Destroy(vfx, 5f);
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(0.8f, 0f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, _groundSlamRange);
        }
    }
}
