using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieWar
{
    public enum ZombieArchetype
    {
        Normal,
        Runner,
        GiantBoss
    }

    /// <summary>
    /// NavMesh-driven zombie AI with hit-flash, physical bomb knockback, attack animation, and URP dissolve death shader.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class ZombieAI : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] private ZombieArchetype archetype = ZombieArchetype.Normal;
        [SerializeField] private float maxHealth = 75f;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float attackDamage = 10f;
        [SerializeField] private float attackRange = 1.75f;
        [SerializeField] private float attackCooldown = 1.15f;
        [SerializeField] private int scoreValue = 100;
        [SerializeField] private float dissolveDuration = 1.15f;

        private NavMeshAgent _agent;
        private Rigidbody _rb;
        private CapsuleCollider _collider;
        private Animator _animator;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private Transform _target;
        private SoldierController _targetSoldier;
        private float _currentHealth;
        private float _lastAttackTime;
        private float _repathTimer;
        private float _growlTimer;
        private float _hitFlashValue;
        private bool _isDead;
        private bool _isKnockedBack;
        private float _knockbackEndTime;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
        private static readonly int DissolveId = Shader.PropertyToID("_DissolveAmount");

        public bool IsDead => _isDead;
        public ZombieArchetype Archetype => archetype;
        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _rb = GetComponent<Rigidbody>();
            _collider = GetComponent<CapsuleCollider>();
            _animator = GetComponentInChildren<Animator>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            // NavMeshAgent + Rigidbody rule: Rigidbody MUST stay kinematic while NavMeshAgent drives movement
            // Keep interpolation None while kinematic so NavMeshAgent.Warp never gets snapped back by Physics!
            _rb.isKinematic = true;
            _rb.useGravity = true;
            _rb.interpolation = RigidbodyInterpolation.None;

            _currentHealth = maxHealth;
            _agent.speed = moveSpeed;
            _agent.stoppingDistance = Mathf.Max(0.8f, attackRange * 0.72f);
            _growlTimer = Random.Range(2.5f, 7f);

            ApplyShaderProperties(0f, 0f);
        }

        private void Start()
        {
            AcquirePlayerTarget();
        }

        public void ConfigureStats(ZombieArchetype type, float hp, float speed, float damage, float range, int score)
        {
            archetype = type;
            maxHealth = hp;
            _currentHealth = hp;
            moveSpeed = speed;
            attackDamage = damage;
            attackRange = range;
            scoreValue = score;
            if (_agent != null)
            {
                _agent.speed = speed;
                _agent.stoppingDistance = Mathf.Max(0.8f, range * 0.72f);
            }
        }

        public void ScaleDifficulty(float multiplier)
        {
            float hpScale = 1f + multiplier * 0.45f;
            float spdScale = 1f + multiplier * 0.25f;
            maxHealth *= hpScale;
            _currentHealth = maxHealth;
            moveSpeed *= spdScale;
            if (_agent != null)
                _agent.speed = moveSpeed;
        }

        private void Update()
        {
            if (_hitFlashValue > 0f)
            {
                _hitFlashValue = Mathf.Max(0f, _hitFlashValue - Time.deltaTime * 7.5f);
                if (!_isDead)
                    ApplyShaderProperties(_hitFlashValue, 0f);
            }

            if (_isDead)
                return;

            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running)
            {
                if (_agent.enabled && _agent.isOnNavMesh)
                    _agent.isStopped = true;
                UpdateAnimator(0f);
                return;
            }

            if (_isKnockedBack)
            {
                if (Time.time >= _knockbackEndTime)
                    RecoverFromKnockback();
                return;
            }

            if (_target == null)
            {
                AcquirePlayerTarget();
                if (_target == null) return;
            }

            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _repathTimer -= Time.deltaTime;
                if (_repathTimer <= 0f)
                {
                    _repathTimer = 0.2f;
                    _agent.SetDestination(_target.position);
                }

                float speedNorm = moveSpeed > 0.01f ? Mathf.Clamp01(_agent.velocity.magnitude / moveSpeed) : 0f;
                UpdateAnimator(speedNorm);

                float distToPlayer = Vector3.Distance(transform.position, _target.position);
                if (distToPlayer <= attackRange)
                {
                    FaceTarget();
                    if (Time.time - _lastAttackTime >= attackCooldown)
                        PerformAttack();
                }
            }

            _growlTimer -= Time.deltaTime;
            if (_growlTimer <= 0f)
            {
                _growlTimer = Random.Range(4.5f, 10f);
                if (SoundManager.Instance != null && _target != null && Vector3.Distance(transform.position, _target.position) < 16f)
                    SoundManager.Instance.PlayZombieGrowl();
            }
        }

        private void AcquirePlayerTarget()
        {
            _targetSoldier = FindAnyObjectByType<SoldierController>();
            if (_targetSoldier != null)
                _target = _targetSoldier.transform;
        }

        private void FaceTarget()
        {
            if (_target == null) return;
            Vector3 dir = _target.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
        }

        private void PerformAttack()
        {
            _lastAttackTime = Time.time;
            if (_animator != null)
                _animator.SetTrigger(AttackHash);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayZombieAttack();

            if (_targetSoldier != null && Vector3.Distance(transform.position, _targetSoldier.transform.position) <= attackRange + 0.55f)
                _targetSoldier.TakeDamage(attackDamage, transform.position);
        }

        public void TakeBulletDamage(float damage, Vector3 hitPoint, Vector3 hitNormal, Vector3 pushDir, float knockback)
        {
            if (_isDead) return;

            _currentHealth -= damage;
            _hitFlashValue = 1f;
            ApplyShaderProperties(_hitFlashValue, 0f);

            if (PooledVFXManager.Instance != null)
                PooledVFXManager.Instance.SpawnZombieBlood(hitPoint, hitNormal);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayZombieHit();

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                float resist = archetype == ZombieArchetype.GiantBoss ? 0.2f : 1f;
                _agent.velocity += pushDir.normalized * (knockback * resist);
            }

            if (_currentHealth <= 0f)
                Die(false);
        }

        public void ApplyExplosionDamage(float damage, Vector3 explosionOrigin, float force, float radius, float upMod)
        {
            if (_isDead) return;

            _currentHealth -= damage;
            _hitFlashValue = 1f;
            ApplyShaderProperties(_hitFlashValue, 0f);

            if (PooledVFXManager.Instance != null)
                PooledVFXManager.Instance.SpawnZombieBlood(transform.position + Vector3.up * 1.0f, (transform.position - explosionOrigin).normalized);

            // Switch temporarily from NavMeshAgent to dynamic Rigidbody for true physics blast launch
            float resist = archetype == ZombieArchetype.GiantBoss ? 0.35f : 1f;
            if (_agent != null && _agent.enabled)
                _agent.enabled = false;

            _rb.isKinematic = false;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.AddExplosionForce(force * resist, explosionOrigin, radius, upMod, ForceMode.Impulse);

            if (_currentHealth <= 0f)
            {
                Die(true);
            }
            else
            {
                _isKnockedBack = true;
                _knockbackEndTime = Time.time + 0.55f;
            }
        }

        private void RecoverFromKnockback()
        {
            _isKnockedBack = false;
            if (_isDead) return;

            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.isKinematic = true;

            if (_agent != null)
            {
                _agent.enabled = true;
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    _rb.position = hit.position;
                    _agent.Warp(hit.position);
                }
            }
        }

        private void Die(bool launchedByBomb)
        {
            if (_isDead) return;
            _isDead = true;

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayZombieDeath();

            if (GameLoop.Instance != null)
                GameLoop.Instance.RegisterKill(scoreValue);

            if (!launchedByBomb)
            {
                if (_agent != null && _agent.enabled)
                    _agent.enabled = false;
                if (_collider != null)
                    _collider.enabled = false;
                _rb.isKinematic = true;
            }

            StartCoroutine(DissolveAndDestroyRoutine(launchedByBomb));
        }

        private IEnumerator DissolveAndDestroyRoutine(bool launchedByBomb)
        {
            if (launchedByBomb)
            {
                yield return new WaitForSeconds(0.32f);
                if (_collider != null)
                    _collider.enabled = false;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
            }

            if (_animator != null)
                _animator.speed = 0.25f;

            float elapsed = 0f;
            while (elapsed < dissolveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dissolveDuration);
                float flash = Mathf.Max(0f, 1f - t * 3f);
                ApplyShaderProperties(flash, Ease.InOutQuad(t));
                yield return null;
            }

            ApplyShaderProperties(0f, 1f);
            Destroy(gameObject);
        }

        private void UpdateAnimator(float speedNorm)
        {
            if (_animator == null) return;
            _animator.SetFloat(SpeedHash, speedNorm, 0.12f, Time.deltaTime);
        }

        private void ApplyShaderProperties(float hitFlash, float dissolve)
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(HitFlashId, hitFlash);
                _mpb.SetFloat(DissolveId, dissolve);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
