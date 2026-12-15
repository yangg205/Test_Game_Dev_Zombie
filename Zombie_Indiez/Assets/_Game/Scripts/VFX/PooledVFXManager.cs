using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace ZombieWar
{
    /// <summary>
    /// Object-pooled URP particle & tracer manager (zero Instantiate/Destroy during combat).
    /// </summary>
    public class PooledVFXManager : MonoBehaviour
    {
        public static PooledVFXManager Instance { get; private set; }

        [Header("Particle Prefabs")]
        [SerializeField] private ParticleSystem muzzleFlashPrefab;
        [SerializeField] private ParticleSystem bulletImpactPrefab;
        [SerializeField] private ParticleSystem zombieBloodPrefab;
        [SerializeField] private ParticleSystem bombExplosionPrefab;
        [SerializeField] private Material tracerMaterial;

        private ObjectPool<ParticleSystem> _muzzlePool;
        private ObjectPool<ParticleSystem> _impactPool;
        private ObjectPool<ParticleSystem> _bloodPool;
        private ObjectPool<ParticleSystem> _explosionPool;
        private ObjectPool<LineRenderer> _tracerPool;

        public int ActiveParticleInstances { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializePools();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void AssignPrefabs(
            ParticleSystem muzzle,
            ParticleSystem impact,
            ParticleSystem blood,
            ParticleSystem explosion,
            Material tracerMat)
        {
            muzzleFlashPrefab = muzzle;
            bulletImpactPrefab = impact;
            zombieBloodPrefab = blood;
            bombExplosionPrefab = explosion;
            tracerMaterial = tracerMat;
        }

        private void InitializePools()
        {
            _muzzlePool    = CreateParticlePool(muzzleFlashPrefab, 8, 24);
            _impactPool    = CreateParticlePool(bulletImpactPrefab, 12, 32);
            _bloodPool     = CreateParticlePool(zombieBloodPrefab, 12, 32);
            _explosionPool = CreateParticlePool(bombExplosionPrefab, 3, 8);

            _tracerPool = new ObjectPool<LineRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("PooledTracer");
                    go.transform.SetParent(transform, false);
                    var lr = go.AddComponent<LineRenderer>();
                    lr.positionCount = 2;
                    lr.startWidth = 0.055f;
                    lr.endWidth = 0.015f;
                    lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    lr.receiveShadows = false;
                    lr.sharedMaterial = tracerMaterial != null ? tracerMaterial : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    lr.startColor = ZombieWarPalette.TracerGoldHDR;
                    lr.endColor = new Color(1f, 0.55f, 0.1f, 0f);
                    go.SetActive(false);
                    return lr;
                },
                actionOnGet: lr => lr.gameObject.SetActive(true),
                actionOnRelease: lr => lr.gameObject.SetActive(false),
                actionOnDestroy: lr => { if (lr != null) Destroy(lr.gameObject); },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 32);
        }

        private ObjectPool<ParticleSystem> CreateParticlePool(ParticleSystem prefab, int defaultCap, int maxSize)
        {
            if (prefab == null) return null;
            return new ObjectPool<ParticleSystem>(
                createFunc: () =>
                {
                    var ps = Instantiate(prefab, transform);
                    ps.gameObject.SetActive(false);
                    ActiveParticleInstances++;
                    return ps;
                },
                actionOnGet: ps =>
                {
                    ps.gameObject.SetActive(true);
                    ps.Clear(true);
                },
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: defaultCap,
                maxSize: maxSize);
        }

        public void SpawnMuzzleFlash(Vector3 pos, Quaternion rot, float scale = 1f)
        {
            SpawnFromPool(_muzzlePool, pos, rot, scale, 0.35f);
        }

        public void SpawnBulletImpact(Vector3 pos, Vector3 normal)
        {
            Quaternion rot = normal.sqrMagnitude > 0.001f ? Quaternion.LookRotation(normal) : Quaternion.identity;
            SpawnFromPool(_impactPool, pos, rot, 1f, 0.55f);
        }

        public void SpawnZombieBlood(Vector3 pos, Vector3 normal)
        {
            Quaternion rot = normal.sqrMagnitude > 0.001f ? Quaternion.LookRotation(normal) : Quaternion.identity;
            SpawnFromPool(_bloodPool, pos, rot, 1f, 0.65f);
        }

        public void SpawnBombExplosion(Vector3 pos, float scale = 1f)
        {
            SpawnFromPool(_explosionPool, pos, Quaternion.identity, scale, 1.8f);
        }

        public void SpawnTracer(Vector3 start, Vector3 end, float width = 0.055f)
        {
            if (_tracerPool == null) return;
            var lr = _tracerPool.Get();
            lr.startWidth = width;
            lr.endWidth = width * 0.25f;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            StartCoroutine(ReleaseTracerAfter(lr, 0.055f));
        }

        private void SpawnFromPool(ObjectPool<ParticleSystem> pool, Vector3 pos, Quaternion rot, float scale, float duration)
        {
            if (pool == null) return;
            var ps = pool.Get();
            ps.transform.SetPositionAndRotation(pos, rot);
            ps.transform.localScale = Vector3.one * scale;
            ps.Play(true);
            StartCoroutine(ReleaseAfter(pool, ps, duration));
        }

        private IEnumerator ReleaseAfter(ObjectPool<ParticleSystem> pool, ParticleSystem ps, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null && pool != null)
                pool.Release(ps);
        }

        private IEnumerator ReleaseTracerAfter(LineRenderer lr, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (lr != null && _tracerPool != null)
                _tracerPool.Release(lr);
        }
    }
}
