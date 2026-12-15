using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ZombieWar
{
    /// <summary>
    /// Multi-resolution tactical HUD & shell controller: HP bar tween, 3-minute countdown, wave banner,
    /// damage vignette, switch gun / bomb cooldown / pause / start / win / lose screens.
    /// </summary>
    public class GameHUDController : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private SoldierController soldier;
        [SerializeField] private ZombieSpawner spawner;

        [Header("Top HUD")]
        [SerializeField] private UnityEngine.UI.Image healthFillImage;
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI killsText;
        [SerializeField] private TextMeshProUGUI levelLabelText;
        [SerializeField] private UnityEngine.UI.Button pauseButton;

        [Header("Combat Controls")]
        [SerializeField] private UnityEngine.UI.Button switchGunButton;
        [SerializeField] private TextMeshProUGUI gunNameText;
        [SerializeField] private TextMeshProUGUI gunCodeText;
        [SerializeField] private UnityEngine.UI.Button bombButton;
        [SerializeField] private UnityEngine.UI.Image bombCooldownOverlay;
        [SerializeField] private TextMeshProUGUI bombCooldownText;

        [Header("Feedback Overlays")]
        [SerializeField] private UnityEngine.UI.Image damageVignetteImage;
        [SerializeField] private RectTransform bannerRoot;
        [SerializeField] private TextMeshProUGUI bannerText;

        [Header("Screen Panels")]
        [SerializeField] private GameObject hudPlayLayer;
        [SerializeField] private GameObject startPanel;
        [SerializeField] private UnityEngine.UI.Button startPlayButton;
        [SerializeField] private UnityEngine.UI.Button startLevel1Button;
        [SerializeField] private UnityEngine.UI.Button startLevel2Button;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private GameObject endPanel;
        [SerializeField] private TextMeshProUGUI endTitleText;
        [SerializeField] private TextMeshProUGUI endStatsText;
        [SerializeField] private UnityEngine.UI.Button endRestartButton;
        [SerializeField] private UnityEngine.UI.Button endNextLevelButton;

        private Coroutine _hpTween;
        private Coroutine _damageTween;
        private Coroutine _bannerTween;
        private float _displayedHpFill = 1f;

        public void AssignReferences(
            SoldierController s,
            ZombieSpawner sp,
            UnityEngine.UI.Image hpFill,
            TextMeshProUGUI hpTxt,
            TextMeshProUGUI tmTxt,
            TextMeshProUGUI wvTxt,
            TextMeshProUGUI klTxt,
            TextMeshProUGUI lvTxt,
            UnityEngine.UI.Button pauseBtn,
            UnityEngine.UI.Button switchBtn,
            TextMeshProUGUI gunNm,
            TextMeshProUGUI gunCd,
            UnityEngine.UI.Button bmbBtn,
            UnityEngine.UI.Image bmbOverlay,
            TextMeshProUGUI bmbTxt,
            UnityEngine.UI.Image dmgVig,
            RectTransform banRoot,
            TextMeshProUGUI banTxt,
            GameObject playLayer,
            GameObject startPnl,
            UnityEngine.UI.Button startPlayBtn,
            UnityEngine.UI.Button startLv1Btn,
            UnityEngine.UI.Button startLv2Btn,
            GameObject pausePnl,
            UnityEngine.UI.Button resBtn,
            UnityEngine.UI.Button pauseRestBtn,
            GameObject endPnl,
            TextMeshProUGUI endTitle,
            TextMeshProUGUI endStats,
            UnityEngine.UI.Button endRestBtn,
            UnityEngine.UI.Button endNextBtn)
        {
            soldier = s;
            spawner = sp;
            healthFillImage = hpFill;
            healthText = hpTxt;
            timerText = tmTxt;
            waveText = wvTxt;
            killsText = klTxt;
            levelLabelText = lvTxt;
            pauseButton = pauseBtn;
            switchGunButton = switchBtn;
            gunNameText = gunNm;
            gunCodeText = gunCd;
            bombButton = bmbBtn;
            bombCooldownOverlay = bmbOverlay;
            bombCooldownText = bmbTxt;
            damageVignetteImage = dmgVig;
            bannerRoot = banRoot;
            bannerText = banTxt;
            hudPlayLayer = playLayer;
            startPanel = startPnl;
            startPlayButton = startPlayBtn;
            startLevel1Button = startLv1Btn;
            startLevel2Button = startLv2Btn;
            pausePanel = pausePnl;
            resumeButton = resBtn;
            pauseRestartButton = pauseRestBtn;
            endPanel = endPnl;
            endTitleText = endTitle;
            endStatsText = endStats;
            endRestartButton = endRestBtn;
            endNextLevelButton = endNextBtn;
        }

        private void Start()
        {
            if (soldier == null) soldier = FindAnyObjectByType<SoldierController>();
            if (spawner == null) spawner = FindAnyObjectByType<ZombieSpawner>();

            WireButtons();
            SubscribeEvents();

            if (damageVignetteImage != null)
            {
                Color c = ZombieWarPalette.DamageVignette;
                c.a = 0f;
                damageVignetteImage.color = c;
            }
            if (bannerRoot != null)
                bannerRoot.gameObject.SetActive(false);

            if (GameLoop.Instance != null)
            {
                if (levelLabelText != null)
                    levelLabelText.text = GameLoop.Instance.LevelDisplayName;
                RefreshStatePanels(GameLoop.Instance.State);
            }

            if (soldier != null)
            {
                OnWeaponSwitched(soldier.ActiveWeaponIndex, soldier.ActiveWeapon);
                SetHealthImmediate(soldier.CurrentHealth, soldier.MaxHealth);
            }
            UpdateKills(0, 0);
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
                GameLoop.Instance.WaveChanged -= OnWaveChanged;
                GameLoop.Instance.KillScored -= UpdateKills;
            }
            if (soldier != null)
            {
                soldier.HealthChanged -= OnHealthChanged;
                soldier.Damaged -= OnPlayerDamaged;
                soldier.WeaponSwitched -= OnWeaponSwitched;
                soldier.BombCooldownChanged -= OnBombCooldownChanged;
            }
            if (spawner != null)
                spawner.BossSpawned -= OnBossSpawned;
        }

        private void WireButtons()
        {
            if (switchGunButton != null)
                switchGunButton.onClick.AddListener(() => { soldier?.SwitchWeapon(); });

            if (bombButton != null)
                bombButton.onClick.AddListener(() => { soldier?.ThrowBomb(); });

            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.TogglePause(); });

            if (startPlayButton != null)
                startPlayButton.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.StartRun(); });

            if (startLevel1Button != null)
                startLevel1Button.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.LoadSceneByName("Level1_MilitaryOutpost"); });

            if (startLevel2Button != null)
                startLevel2Button.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.LoadSceneByName("Level2_HillFortress"); });

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.TogglePause(); });

            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.RestartLevel(); });

            if (endRestartButton != null)
                endRestartButton.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.RestartLevel(); });

            if (endNextLevelButton != null)
                endNextLevelButton.onClick.AddListener(() => { PlayClick(); GameLoop.Instance?.LoadNextLevel(); });
        }

        private void SubscribeEvents()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.WaveChanged += OnWaveChanged;
                GameLoop.Instance.KillScored += UpdateKills;
            }
            if (soldier != null)
            {
                soldier.HealthChanged += OnHealthChanged;
                soldier.Damaged += OnPlayerDamaged;
                soldier.WeaponSwitched += OnWeaponSwitched;
                soldier.BombCooldownChanged += OnBombCooldownChanged;
            }
            if (spawner != null)
                spawner.BossSpawned += OnBossSpawned;
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            float rem = GameLoop.Instance.RemainingTime;
            int mins = Mathf.FloorToInt(rem / 60f);
            int secs = Mathf.FloorToInt(rem % 60f);
            if (timerText != null)
                timerText.text = $"{mins:00}:{secs:00}";

            if (waveText != null)
                waveText.text = $"WAVE {GameLoop.Instance.CurrentWave}/6";
        }

        private void OnStateChanged(RunState state)
        {
            RefreshStatePanels(state);
            if (state == RunState.Running)
            {
                ShowBanner("SURVIVE THE HORDE — 03:00", ZombieWarPalette.AccentAmber);
                SoundManager.Instance?.PlayMilestone();
            }
            else if (state == RunState.Won)
            {
                SoundManager.Instance?.PlayMilestone();
            }
        }

        private void RefreshStatePanels(RunState state)
        {
            if (hudPlayLayer != null) hudPlayLayer.SetActive(state == RunState.Running || state == RunState.Paused);
            if (startPanel != null) startPanel.SetActive(state == RunState.Ready);
            if (pausePanel != null) pausePanel.SetActive(state == RunState.Paused);

            bool isEnd = state == RunState.Won || state == RunState.Lost;
            if (endPanel != null) endPanel.SetActive(isEnd);

            if (isEnd && GameLoop.Instance != null)
            {
                bool won = state == RunState.Won;
                if (endTitleText != null)
                {
                    endTitleText.text = won ? "SECTOR CLEARED!" : "OVERRUN!";
                    endTitleText.color = won ? ZombieWarPalette.HealthGreen : ZombieWarPalette.DangerRed;
                }
                if (endStatsText != null)
                {
                    int survived = Mathf.RoundToInt(GameLoop.Instance.ElapsedTime);
                    endStatsText.text = $"SURVIVED: {survived / 60:00}:{survived % 60:00}   |   KILLS: {GameLoop.Instance.KillCount}   |   SCORE: {GameLoop.Instance.Score}";
                }
                if (endNextLevelButton != null)
                    endNextLevelButton.gameObject.SetActive(won && GameLoop.Instance.HasNextLevel);
            }
        }

        private void OnWaveChanged(int wave)
        {
            ShowBanner($"WAVE {wave} — INTENSITY RISING!", ZombieWarPalette.AccentAmber);
            SoundManager.Instance?.PlayMilestone();
        }

        private void OnBossSpawned(string msg)
        {
            ShowBanner(msg, ZombieWarPalette.DangerRed);
        }

        private void SetHealthImmediate(float current, float max)
        {
            _displayedHpFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            ApplyHealthVisual(_displayedHpFill, current, max);
        }

        private void OnHealthChanged(float current, float max)
        {
            float target = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            float start = _displayedHpFill;
            if (_hpTween != null) StopCoroutine(_hpTween);
            _hpTween = StartCoroutine(Ease.Tween(0.28f, t =>
            {
                _displayedHpFill = Mathf.Lerp(start, target, t);
                ApplyHealthVisual(_displayedHpFill, current, max);
            }, Ease.OutCubic, true));
        }

        private void ApplyHealthVisual(float fill, float current, float max)
        {
            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = fill;
                healthFillImage.color = fill > 0.5f ? ZombieWarPalette.HealthGreen
                                      : (fill > 0.25f ? ZombieWarPalette.HealthWarn : ZombieWarPalette.DangerRed);
            }
            if (healthText != null)
                healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void OnPlayerDamaged(float dmg)
        {
            if (damageVignetteImage == null) return;
            if (_damageTween != null) StopCoroutine(_damageTween);
            _damageTween = StartCoroutine(Ease.Tween(0.38f, t =>
            {
                Color c = ZombieWarPalette.DamageVignette;
                c.a = Mathf.Lerp(ZombieWarPalette.DamageVignette.a, 0f, t);
                damageVignetteImage.color = c;
            }, Ease.OutCubic, true));
        }

        private void OnWeaponSwitched(int index, WeaponConfig cfg)
        {
            if (cfg == null) return;
            if (gunNameText != null) gunNameText.text = cfg.weaponName;
            if (gunCodeText != null) gunCodeText.text = $"[{index + 1}/2] {cfg.shortCode}";
        }

        private void OnBombCooldownChanged(float remaining, float total)
        {
            float frac = total > 0.01f ? Mathf.Clamp01(remaining / total) : 0f;
            if (bombCooldownOverlay != null)
                bombCooldownOverlay.fillAmount = frac;
            if (bombCooldownText != null)
                bombCooldownText.text = remaining > 0.05f ? $"{remaining:F1}s" : "READY";
            if (bombButton != null)
                bombButton.interactable = remaining <= 0.05f;
        }

        private void UpdateKills(int kills, int score)
        {
            if (killsText != null)
                killsText.text = $"KILLS {kills}  •  {score}";
        }

        public void ShowBanner(string message, Color accentColor)
        {
            if (bannerRoot == null || bannerText == null) return;
            bannerText.text = message;
            bannerText.color = accentColor;
            if (_bannerTween != null) StopCoroutine(_bannerTween);
            _bannerTween = StartCoroutine(BannerRoutine());
        }

        private IEnumerator BannerRoutine()
        {
            bannerRoot.gameObject.SetActive(true);
            yield return Ease.Tween(0.32f, t => bannerRoot.localScale = Vector3.one * t, Ease.OutBack, true);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Ease.Tween(0.22f, t => bannerRoot.localScale = Vector3.one * (1f - t), Ease.OutCubic, true);
            bannerRoot.gameObject.SetActive(false);
        }

        private static void PlayClick()
        {
            SoundManager.Instance?.PlayUIClick();
        }
    }
}
