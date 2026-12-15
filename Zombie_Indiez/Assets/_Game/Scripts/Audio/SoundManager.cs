using UnityEngine;

namespace ZombieWar
{
    /// <summary>
    /// Centralized audio controller using imported gun & zombie WAVs plus synthesized ambient/UI/impact audio.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Header("Weapon Clips")]
        [SerializeField] private AudioClip[] rifleClips;
        [SerializeField] private AudioClip[] shotgunClips;
        [SerializeField] private AudioClip switchGunClip;
        [SerializeField] private AudioClip bombExplodeClip;
        [SerializeField] private AudioClip bombExplodeLayerClip;

        [Header("Zombie Clips")]
        [SerializeField] private AudioClip[] zombieGrowlClips;
        [SerializeField] private AudioClip[] zombieAttackClips;
        [SerializeField] private AudioClip[] zombieDeathClips;
        [SerializeField] private AudioClip[] zombieHitClips;

        [Header("Volume Controls")]
        [Range(0f, 1f)] public float sfxVolume = 0.85f;
        [Range(0f, 1f)] public float ambientVolume = 0.25f;

        private AudioSource _sfx2D;
        private AudioSource _ambientSource;
        private AudioClip _uiClickClip;
        private AudioClip _playerHitClip;
        private AudioClip _milestoneClip;
        private AudioClip _ambientBedClip;
        private float _lastZombieGrowlTime;
        private float _lastZombieHitTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfx2D = gameObject.AddComponent<AudioSource>();
            _sfx2D.playOnAwake = false;
            _sfx2D.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;

            BuildSynthesizedClips();
        }

        private void Start()
        {
            if (_ambientBedClip != null)
            {
                _ambientSource.clip = _ambientBedClip;
                _ambientSource.volume = ambientVolume;
                _ambientSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void AssignClips(
            AudioClip[] rifle,
            AudioClip[] shotgun,
            AudioClip switchGun,
            AudioClip bombMain,
            AudioClip bombSub,
            AudioClip[] growls,
            AudioClip[] attacks,
            AudioClip[] deaths,
            AudioClip[] hits)
        {
            rifleClips = rifle;
            shotgunClips = shotgun;
            switchGunClip = switchGun;
            bombExplodeClip = bombMain;
            bombExplodeLayerClip = bombSub;
            zombieGrowlClips = growls;
            zombieAttackClips = attacks;
            zombieDeathClips = deaths;
            zombieHitClips = hits;
        }

        public void PlayGunShot(int weaponIndex)
        {
            AudioClip[] pool = weaponIndex == 0 ? rifleClips : shotgunClips;
            AudioClip clip = PickRandom(pool);
            if (clip == null) return;
            _sfx2D.pitch = Random.Range(0.94f, 1.06f);
            _sfx2D.PlayOneShot(clip, (weaponIndex == 0 ? 0.58f : 0.78f) * sfxVolume);
        }

        public void PlaySwitchGun()
        {
            if (switchGunClip == null) return;
            _sfx2D.pitch = Random.Range(0.96f, 1.05f);
            _sfx2D.PlayOneShot(switchGunClip, 0.7f * sfxVolume);
        }

        public void PlayBombThrow()
        {
            if (_uiClickClip == null) return;
            _sfx2D.pitch = 0.72f;
            _sfx2D.PlayOneShot(_uiClickClip, 0.75f * sfxVolume);
        }

        public void PlayBombExplosion(Vector3 position)
        {
            if (bombExplodeClip != null)
            {
                _sfx2D.pitch = Random.Range(0.75f, 0.88f);
                _sfx2D.PlayOneShot(bombExplodeClip, 0.95f * sfxVolume);
            }
            if (bombExplodeLayerClip != null)
            {
                _sfx2D.pitch = 0.65f;
                _sfx2D.PlayOneShot(bombExplodeLayerClip, 0.65f * sfxVolume);
            }
        }

        public void PlayZombieHit()
        {
            if (Time.time - _lastZombieHitTime < 0.06f) return;
            _lastZombieHitTime = Time.time;
            AudioClip clip = PickRandom(zombieHitClips);
            if (clip == null) return;
            _sfx2D.pitch = Random.Range(0.9f, 1.15f);
            _sfx2D.PlayOneShot(clip, 0.35f * sfxVolume);
        }

        public void PlayZombieGrowl()
        {
            if (Time.time - _lastZombieGrowlTime < 1.2f) return;
            _lastZombieGrowlTime = Time.time;
            AudioClip clip = PickRandom(zombieGrowlClips);
            if (clip == null) return;
            _sfx2D.pitch = Random.Range(0.88f, 1.08f);
            _sfx2D.PlayOneShot(clip, 0.38f * sfxVolume);
        }

        public void PlayZombieAttack()
        {
            AudioClip clip = PickRandom(zombieAttackClips);
            if (clip == null) return;
            _sfx2D.pitch = Random.Range(0.9f, 1.1f);
            _sfx2D.PlayOneShot(clip, 0.55f * sfxVolume);
        }

        public void PlayZombieDeath()
        {
            AudioClip clip = PickRandom(zombieDeathClips);
            if (clip == null) return;
            _sfx2D.pitch = Random.Range(0.85f, 1.08f);
            _sfx2D.PlayOneShot(clip, 0.52f * sfxVolume);
        }

        public void PlayPlayerHit()
        {
            if (_playerHitClip == null) return;
            _sfx2D.pitch = Random.Range(0.92f, 1.06f);
            _sfx2D.PlayOneShot(_playerHitClip, 0.85f * sfxVolume);
        }

        public void PlayUIClick()
        {
            if (_uiClickClip == null) return;
            _sfx2D.pitch = Random.Range(0.95f, 1.05f);
            _sfx2D.PlayOneShot(_uiClickClip, 0.5f * sfxVolume);
        }

        public void PlayMilestone()
        {
            if (_milestoneClip == null) return;
            _sfx2D.pitch = 1f;
            _sfx2D.PlayOneShot(_milestoneClip, 0.68f * sfxVolume);
        }

        private static AudioClip PickRandom(AudioClip[] arr)
        {
            if (arr == null || arr.Length == 0) return null;
            return arr[Random.Range(0, arr.Length)];
        }

        private void BuildSynthesizedClips()
        {
            const int sr = 22050;

            // 1. UI Click (25 ms crisp filtered click)
            int clickLen = Mathf.RoundToInt(sr * 0.025f);
            float[] clickData = new float[clickLen];
            for (int i = 0; i < clickLen; i++)
            {
                float t = i / (float)clickLen;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 5f)) * (1f - t);
                clickData[i] = Mathf.Sin(2f * Mathf.PI * (900f + 500f * (1f - t)) * (i / (float)sr)) * env * 0.6f;
            }
            _uiClickClip = AudioClip.Create("Synth_UIClick", clickLen, 1, sr, false);
            _uiClickClip.SetData(clickData, 0);

            // 2. Player Hit Thud (160 ms low-frequency punch)
            int hitLen = Mathf.RoundToInt(sr * 0.16f);
            float[] hitData = new float[hitLen];
            for (int i = 0; i < hitLen; i++)
            {
                float t = i / (float)hitLen;
                float freq = Mathf.Lerp(145f, 45f, t);
                float fadeIn = Mathf.Clamp01(i / (sr * 0.005f));
                float env = fadeIn * Mathf.Pow(1f - t, 1.8f);
                hitData[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sr)) * env * 0.85f;
            }
            _playerHitClip = AudioClip.Create("Synth_PlayerHit", hitLen, 1, sr, false);
            _playerHitClip.SetData(hitData, 0);

            // 3. Milestone / Wave Clear / Win Sting (3-note ascending brassy triad)
            int msLen = Mathf.RoundToInt(sr * 0.45f);
            float[] msData = new float[msLen];
            float[] freqs = { 440f, 554.37f, 659.25f };
            for (int n = 0; n < freqs.Length; n++)
            {
                int start = Mathf.RoundToInt(n * sr * 0.11f);
                int noteLen = Mathf.RoundToInt(sr * 0.22f);
                for (int i = 0; i < noteLen && start + i < msLen; i++)
                {
                    float t = i / (float)noteLen;
                    float fadeIn = Mathf.Clamp01(i / (sr * 0.006f));
                    float env = fadeIn * (1f - t);
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[n] * (i / (float)sr));
                    msData[start + i] += s * env * 0.35f;
                }
            }
            _milestoneClip = AudioClip.Create("Synth_Milestone", msLen, 1, sr, false);
            _milestoneClip.SetData(msData, 0);

            // 4. Low Dusk Warzone Ambient Bed (4s seamless brownian wind/rumble loop)
            int ambLen = sr * 4;
            float[] ambData = new float[ambLen];
            float brown = 0f;
            System.Random rng = new System.Random(1337);
            for (int i = 0; i < ambLen; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.03f, -0.6f, 0.6f);
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * (i / (float)sr)) * 0.12f;
                float crossFade = 1f;
                int edge = sr / 4;
                if (i < edge) crossFade = i / (float)edge;
                else if (i > ambLen - edge) crossFade = (ambLen - i) / (float)edge;
                ambData[i] = (brown * 0.55f + drone) * crossFade;
            }
            _ambientBedClip = AudioClip.Create("Synth_WarzoneAmbient", ambLen, 1, sr, false);
            _ambientBedClip.SetData(ambData, 0);
        }
    }
}
