using UnityEngine;
using Unity.Cinemachine;

namespace ZombieWar
{
    /// <summary>
    /// Physics-driven grenade that arcs onto the battlefield and blasts zombies with AddExplosionForce + AOE damage.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public class BombProjectile : MonoBehaviour
    {
        [Header("Blast Settings")]
        [SerializeField] private float fuseTime = 1.15f;
        [SerializeField] private float explosionRadius = 6.5f;
        [SerializeField] private float maxDamage = 240f;
        [SerializeField] private float minDamage = 95f;
        [SerializeField] private float explosionForce = 18f;
        [SerializeField] private float upwardsModifier = 1.6f;

        private Rigidbody _rb;
        private float _spawnTime;
        private bool _exploded;
        private CinemachineImpulseSource _impulse;
        private Renderer _ringRenderer;
        private MaterialPropertyBlock _mpb;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _impulse = GetComponent<CinemachineImpulseSource>();
            _mpb = new MaterialPropertyBlock();
            var ring = transform.Find("FuseRing");
            if (ring != null)
                _ringRenderer = ring.GetComponent<Renderer>();
        }

        public void Launch(Vector3 velocity)
        {
            _spawnTime = Time.time;
            _exploded = false;
            if (_rb != null)
            {
                _rb.linearVelocity = velocity;
                _rb.angularVelocity = Random.insideUnitSphere * 9f;
            }
        }

        private void Update()
        {
            if (_exploded) return;

            float elapsed = Time.time - _spawnTime;

            // Blinking warning fuse light
            if (_ringRenderer != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 28f);
                _ringRenderer.GetPropertyBlock(_mpb);
                Color glow = Color.Lerp(ZombieWarPalette.DangerRed, ZombieWarPalette.GrenadeRingHDR, pulse);
                _mpb.SetColor(BaseColorId, glow);
                _mpb.SetColor(EmissionColorId, glow * 2f);
                _ringRenderer.SetPropertyBlock(_mpb);
            }

            if (elapsed >= fuseTime)
                Explode();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_exploded) return;
            if (Time.time - _spawnTime < 0.12f) return;

            // Detonate immediately on direct zombie impact for responsive combat feel
            if (collision.collider.GetComponentInParent<ZombieAI>() != null)
                Explode();
        }

        public void Explode()
        {
            if (_exploded) return;
            _exploded = true;

            Vector3 pos = transform.position;

            // Apply physical blast force & damage to all zombies in radius
            Collider[] hits = Physics.OverlapSphere(pos, explosionRadius);
            var damaged = new System.Collections.Generic.HashSet<ZombieAI>();

            for (int i = 0; i < hits.Length; i++)
            {
                var zombie = hits[i].GetComponentInParent<ZombieAI>();
                if (zombie == null || zombie.IsDead || !damaged.Add(zombie))
                    continue;

                float dist = Vector3.Distance(pos, zombie.transform.position);
                float falloff = 1f - Mathf.Clamp01(dist / explosionRadius);
                float dmg = Mathf.Lerp(minDamage, maxDamage, falloff);

                zombie.ApplyExplosionDamage(dmg, pos, explosionForce, explosionRadius, upwardsModifier);
            }

            // Also nudge any dynamic physics props in radius
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].GetComponentInParent<ZombieAI>() != null) continue;
                var rb = hits[i].attachedRigidbody;
                if (rb != null && !rb.isKinematic)
                    rb.AddExplosionForce(explosionForce * 22f, pos, explosionRadius, upwardsModifier, ForceMode.Impulse);
            }

            if (PooledVFXManager.Instance != null)
                PooledVFXManager.Instance.SpawnBombExplosion(pos, 1.35f);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayBombExplosion(pos);

            if (_impulse != null)
                _impulse.GenerateImpulseWithForce(0.85f);

            Destroy(gameObject);
        }
    }
}
