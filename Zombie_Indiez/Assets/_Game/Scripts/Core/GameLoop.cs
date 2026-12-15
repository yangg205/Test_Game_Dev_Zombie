using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZombieWar
{
    public enum RunState
    {
        Ready,
        Running,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of match state, 3-minute survival countdown, kills, and escalating wave intensity.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        [Header("Level Configuration")]
        [SerializeField] private int levelIndex = 1;
        [SerializeField] private string levelDisplayName = "LEVEL 1 - MILITARY OUTPOST";
        [SerializeField] private float levelDurationSeconds = 180f;
        [SerializeField] private string nextLevelSceneName = "Level2_HillFortress";
        [SerializeField] private bool autoStartOnPlay = false;

        public static GameLoop Instance { get; private set; }

        public RunState State { get; private set; } = RunState.Ready;
        public int LevelIndex => levelIndex;
        public string LevelDisplayName => levelDisplayName;
        public float LevelDuration => levelDurationSeconds;
        public float RemainingTime { get; private set; }
        public float ElapsedTime => Mathf.Max(0f, levelDurationSeconds - RemainingTime);
        public float Intensity01 => Mathf.Clamp01(ElapsedTime / Mathf.Max(1f, levelDurationSeconds));
        public int CurrentWave => Mathf.Clamp(1 + Mathf.FloorToInt(ElapsedTime / 30f), 1, 6);
        public int KillCount { get; private set; }
        public int Score { get; private set; }
        public bool HasNextLevel => !string.IsNullOrEmpty(nextLevelSceneName);

        public event Action<RunState> StateChanged;
        public event Action<int> WaveChanged;
        public event Action<int, int> KillScored;

        private int _lastWave = 1;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            RemainingTime = levelDurationSeconds;
            KillCount = 0;
            Score = 0;
            _lastWave = 1;
            State = RunState.Ready;
        }

        private void Start()
        {
            if (autoStartOnPlay)
                StartRun();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (State != RunState.Running)
                return;

            RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);

            int wave = CurrentWave;
            if (wave != _lastWave)
            {
                _lastWave = wave;
                WaveChanged?.Invoke(wave);
            }

            if (RemainingTime <= 0f)
                Win();
        }

        public void ConfigureLevel(int index, string displayName, float duration, string nextScene)
        {
            levelIndex = index;
            levelDisplayName = displayName;
            levelDurationSeconds = duration;
            nextLevelSceneName = nextScene;
            RemainingTime = duration;
        }

        public void StartRun()
        {
            if (State == RunState.Running)
                return;
            Time.timeScale = 1f;
            RemainingTime = levelDurationSeconds;
            KillCount = 0;
            Score = 0;
            _lastWave = 1;
            SetState(RunState.Running);
        }

        public void TogglePause()
        {
            if (State == RunState.Running)
            {
                Time.timeScale = 0f;
                SetState(RunState.Paused);
            }
            else if (State == RunState.Paused)
            {
                Time.timeScale = 1f;
                SetState(RunState.Running);
            }
        }

        public void RegisterKill(int points)
        {
            if (State != RunState.Running)
                return;
            KillCount++;
            Score += points;
            KillScored?.Invoke(KillCount, Score);
        }

        public void Win()
        {
            if (State != RunState.Running)
                return;
            Time.timeScale = 1f;
            SetState(RunState.Won);
        }

        public void Lose()
        {
            if (State != RunState.Running)
                return;
            Time.timeScale = 1f;
            SetState(RunState.Lost);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadNextLevel()
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(nextLevelSceneName))
                SceneManager.LoadScene(nextLevelSceneName);
            else
                RestartLevel();
        }

        public void LoadSceneByName(string sceneName)
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(sceneName))
                SceneManager.LoadScene(sceneName);
        }

        public void ForceRemainingTime(float seconds)
        {
            RemainingTime = Mathf.Max(0f, seconds);
        }

        private void SetState(RunState next)
        {
            if (State == next)
                return;
            State = next;
            StateChanged?.Invoke(next);
        }
    }
}
