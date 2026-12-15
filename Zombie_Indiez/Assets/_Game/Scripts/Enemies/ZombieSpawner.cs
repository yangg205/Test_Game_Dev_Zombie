using System;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieWar
{
    /// <summary>
    /// Spawns escalating zombie waves from all 4 cardinal directions on the baked NavMesh.
    /// Supports Giant Boss Zombie spawns in Level 2 (and late climax waves).
    /// </summary>
    public class ZombieSpawner : MonoBehaviour
    {
        [Header("Zombie Prefabs")]
        [SerializeField] private ZombieAI normalZombiePrefab;
        [SerializeField] private ZombieAI runnerZombiePrefab;
        [SerializeField] private ZombieAI giantBossPrefab;

        [Header("4-Direction Spawn Points (N, S, E, W)")]
        [SerializeField] private Transform[] spawnPoints;

        [Header("Pacing Curve (3-Minute Escalation)")]
        [SerializeField] private float initialSpawnInterval = 2.2f;
        [SerializeField] private float climaxSpawnInterval = 0.72f;
        [SerializeField] private int initialMaxAlive = 12;
        [SerializeField] private int climaxMaxAlive = 34;
        [SerializeField] private bool enableGiantBoss = false;
        [SerializeField] private float bossSpawnIntervalSeconds = 50f;

        public event Action<string> BossSpawned;

        private float _spawnTimer;
        private float _bossTimer;
        private bool _initialBurstSpawned;

        public void Configure(
            ZombieAI normal,
            ZombieAI runner,
            ZombieAI boss,
            Transform[] points,
            bool allowBoss)
        {
            normalZombiePrefab = normal;
            runnerZombiePrefab = runner;
            giantBossPrefab = boss;
            spawnPoints = points;
            enableGiantBoss = allowBoss;
        }

        private void Start()
        {
            _bossTimer = 30f;
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Running && !_initialBurstSpawned)
            {
                _initialBurstSpawned = true;
                // Spawn an initial wave from all 4 sides immediately so action starts frame 1
                if (spawnPoints != null)
                {
                    for (int i = 0; i < spawnPoints.Length; i++)
                        SpawnAtPoint(spawnPoints[i], i % 3 == 0 && runnerZombiePrefab != null ? runnerZombiePrefab : normalZombiePrefab, 0f);
                }
            }
        }

        private void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;

            float intensity = GameLoop.Instance.Intensity01;
            int maxAlive = Mathf.RoundToInt(Mathf.Lerp(initialMaxAlive, climaxMaxAlive, intensity));
            float currentInterval = Mathf.Lerp(initialSpawnInterval, climaxSpawnInterval, intensity);

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = currentInterval;
                int aliveCount = CountAliveZombies();
                if (aliveCount < maxAlive)
                {
                    int batch = intensity > 0.65f ? 2 : 1;
                    for (int b = 0; b < batch && aliveCount + b < maxAlive; b++)
                        SpawnRegular(intensity);
                }
            }

            if (enableGiantBoss && giantBossPrefab != null)
            {
                _bossTimer -= Time.deltaTime;
                if (_bossTimer <= 0f)
                {
                    _bossTimer = bossSpawnIntervalSeconds;
                    SpawnBoss(intensity);
                }
            }
        }

        private void SpawnRegular(float intensity)
        {
            if (spawnPoints == null || spawnPoints.Length == 0) return;
            Transform pt = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
            float runnerChance = Mathf.Lerp(0.22f, 0.55f, intensity);
            ZombieAI prefab = (runnerZombiePrefab != null && UnityEngine.Random.value < runnerChance)
                ? runnerZombiePrefab
                : normalZombiePrefab;
            SpawnAtPoint(pt, prefab, intensity);
        }

        public ZombieAI SpawnBoss(float intensity)
        {
            if (giantBossPrefab == null || spawnPoints == null || spawnPoints.Length == 0) return null;
            Transform pt = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
            ZombieAI boss = SpawnAtPoint(pt, giantBossPrefab, intensity);
            if (boss != null)
            {
                BossSpawned?.Invoke("GIANT ZOMBIE APPROACHING!");
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlayZombieAttack();
            }
            return boss;
        }

        private ZombieAI SpawnAtPoint(Transform point, ZombieAI prefab, float intensity)
        {
            if (point == null || prefab == null) return null;

            Vector3 jitter = new Vector3(UnityEngine.Random.Range(-2.5f, 2.5f), 0f, UnityEngine.Random.Range(-2.5f, 2.5f));
            Vector3 desired = point.position + jitter;

            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                desired = hit.position;

            ZombieAI instance = Instantiate(prefab, desired, Quaternion.identity);
            var rb = instance.GetComponent<Rigidbody>();
            if (rb != null) rb.position = desired;
            var agent = instance.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
                agent.Warp(desired);

            instance.ScaleDifficulty(intensity);
            return instance;
        }

        private static int CountAliveZombies()
        {
            var all = FindObjectsByType<ZombieAI>();
            int alive = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !all[i].IsDead)
                    alive++;
            }
            return alive;
        }
    }
}
