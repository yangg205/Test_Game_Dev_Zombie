using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

namespace ZombieWar
{
    /// <summary>
    /// Top-down soldier controller: VirtualJoystick + Keyboard, Blend Tree locomotion,
    /// separate UpperBody shooting animation layer, 2 switchable guns with recoil, bomb throw, and health/damage feel.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class SoldierController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6.2f;
        [SerializeField] private float rotationSpeed = 14f;
        [SerializeField] private float gravity = -22f;

        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float invulnerabilityDuration = 0.4f;

        [Header("Weapons (2 Switchable Guns)")]
        [SerializeField] private WeaponConfig[] weapons;
        [SerializeField] private Transform weaponMount;
        [SerializeField] private LayerMask shootMask = ~0;

        [Header("Bomb")]
        [SerializeField] private BombProjectile bombPrefab;
        [SerializeField] private float bombCooldown = 5.0f;
        [SerializeField] private float bombThrowDistance = 8.5f;
        [SerializeField] private float bombArcHeight = 3.2f;

        [Header("References")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private HoldButton fireButton;
        [SerializeField] private Animator animator;

        private CharacterController _cc;
        private CinemachineImpulseSource _impulse;
        private Renderer[] _bodyRenderers;
        private MaterialPropertyBlock _mpb;

        private GameObject[] _weaponInstances;
        private Transform[] _muzzlePoints;
        private int _activeWeaponIndex;
        private float _nextFireTime;
        private float _bombCooldownRemaining;
        private float _currentHealth;
        private float _lastDamageTime = -10f;
        private float _verticalVelocity;
        private float _shootVisualHold;
        private Vector3 _recoilOffset;
        private float _recoilPitch;
        private Vector3 _weaponMountRestPos;
        private Quaternion _weaponMountRestRot;
        private float _hurtFlash;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int IsShootingHash = Animator.StringToHash("IsShooting");
        private static readonly int FireTriggerHash = Animator.StringToHash("Fire");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;
        public int ActiveWeaponIndex => _activeWeaponIndex;
        public WeaponConfig ActiveWeapon => (weapons != null && weapons.Length > 0) ? weapons[_activeWeaponIndex] : null;
        public float BombCooldownRemaining => _bombCooldownRemaining;
        public float BombCooldownTotal => bombCooldown;
        public bool CanThrowBomb => _bombCooldownRemaining <= 0.01f;

        public event Action<float, float> HealthChanged;
        public event Action<float> Damaged;
        public event Action<int, WeaponConfig> WeaponSwitched;
        public event Action<float, float> BombCooldownChanged;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _impulse = GetComponent<CinemachineImpulseSource>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            _bodyRenderers = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            _currentHealth = maxHealth;
            if (weaponMount != null)
            {
                _weaponMountRestPos = weaponMount.localPosition;
                _weaponMountRestRot = weaponMount.localRotation;
            }
            SpawnWeaponModels();
        }

        private void Start()
        {
            SelectWeapon(0, false);
            HealthChanged?.Invoke(_currentHealth, maxHealth);
            BombCooldownChanged?.Invoke(0f, bombCooldown);
        }

        public void ConfigureRuntime(
            VirtualJoystick joy,
            HoldButton fireBtn,
            WeaponConfig[] weaponConfigs,
            Transform mount,
            BombProjectile bomb,
            Animator anim)
        {
            joystick = joy;
            fireButton = fireBtn;
            weapons = weaponConfigs;
            weaponMount = mount;
            bombPrefab = bomb;
            animator = anim;
        }

        private void SpawnWeaponModels()
        {
            if (weapons == null || weapons.Length == 0 || weaponMount == null)
                return;

            _weaponInstances = new GameObject[weapons.Length];
            _muzzlePoints = new Transform[weapons.Length];

            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] == null || weapons[i].modelPrefab == null) continue;
                var inst = Instantiate(weapons[i].modelPrefab, weaponMount);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.SetActive(i == 0);
                _weaponInstances[i] = inst;
                Transform muzzle = inst.transform.Find("MuzzlePoint");
                _muzzlePoints[i] = muzzle != null ? muzzle : inst.transform;
            }
        }

        private void Update()
        {
            UpdateRecoilAndFlash();

            if (_bombCooldownRemaining > 0f)
            {
                _bombCooldownRemaining = Mathf.Max(0f, _bombCooldownRemaining - Time.deltaTime);
                BombCooldownChanged?.Invoke(_bombCooldownRemaining, bombCooldown);
            }

            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running)
            {
                UpdateAnimator(Vector3.zero, false);
                return;
            }

            // 1. Read Movement Input (Virtual Joystick + New Input System Keyboard fallback for desktop testing)
            Vector2 moveInput = joystick != null ? joystick.Direction : Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 keyVec = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) keyVec.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) keyVec.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keyVec.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keyVec.x -= 1f;
                if (keyVec.sqrMagnitude > 0.01f)
                    moveInput = Vector2.ClampMagnitude(keyVec, 1f);

                if (kb.qKey.wasPressedThisFrame) SwitchWeapon();
                if (kb.digit1Key.wasPressedThisFrame) SelectWeapon(0, true);
                if (kb.digit2Key.wasPressedThisFrame) SelectWeapon(1, true);
                if (kb.eKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame) ThrowBomb();
            }

            Vector3 worldMove = new Vector3(moveInput.x, 0f, moveInput.y);
            if (worldMove.magnitude > 1f)
                worldMove.Normalize();

            // 2. CharacterController Move + Gravity (supports both flat ground & Level 2 slopes!)
            if (_cc.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2.5f;
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = worldMove * moveSpeed + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            // 3. Fire Input (Mobile HoldButton or Keyboard Space)
            bool wantsFire = (fireButton != null && fireButton.IsHeld)
                          || (kb != null && kb.spaceKey.isPressed);

            // 4. Target Acquisition & Facing
            ZombieAI nearestTarget = FindNearestZombie(ActiveWeapon != null ? ActiveWeapon.range : 28f);
            Vector3 desiredForward = transform.forward;

            if (nearestTarget != null && (wantsFire || worldMove.sqrMagnitude < 0.04f))
            {
                Vector3 toTarget = nearestTarget.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.001f)
                    desiredForward = toTarget.normalized;
            }
            else if (worldMove.sqrMagnitude > 0.02f)
            {
                desiredForward = worldMove.normalized;
            }

            if (desiredForward.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredForward);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }

            // 5. Shoot if holding Fire
            if (wantsFire)
            {
                _shootVisualHold = 0.22f;
                TryFire(nearestTarget);
            }
            else if (_shootVisualHold > 0f)
            {
                _shootVisualHold -= Time.deltaTime;
            }

            // 6. Update Animator Blend Tree (Base Layer) & UpperBody Shooting Layer (Layer 1)
            UpdateAnimator(worldMove, _shootVisualHold > 0f);
        }

        private void UpdateAnimator(Vector3 worldMove, bool isShooting)
        {
            if (animator == null) return;

            float speed01 = Mathf.Clamp01(worldMove.magnitude);
            float forwardDot = Vector3.Dot(transform.forward, worldMove);

            animator.SetFloat(SpeedHash, speed01, 0.08f, Time.deltaTime);
            animator.SetFloat(MoveZHash, forwardDot, 0.08f, Time.deltaTime);
            animator.SetBool(IsShootingHash, isShooting);

            // Smoothly blend UpperBody shooting animation layer (Layer 1)
            if (animator.layerCount > 1)
            {
                float targetWeight = isShooting ? 1f : 0.35f;
                float currentWeight = animator.GetLayerWeight(1);
                animator.SetLayerWeight(1, Mathf.MoveTowards(currentWeight, targetWeight, Time.deltaTime * 8f));
            }
        }

        private void UpdateRecoilAndFlash()
        {
            if (weaponMount != null)
            {
                _recoilOffset = Vector3.Lerp(_recoilOffset, Vector3.zero, Time.deltaTime * 16f);
                _recoilPitch = Mathf.Lerp(_recoilPitch, 0f, Time.deltaTime * 16f);
                weaponMount.localPosition = _weaponMountRestPos + _recoilOffset;
                weaponMount.localRotation = _weaponMountRestRot * Quaternion.Euler(-_recoilPitch, 0f, 0f);
            }

            if (_hurtFlash > 0f)
            {
                _hurtFlash = Mathf.Max(0f, _hurtFlash - Time.deltaTime * 5f);
                ApplyHurtTint(_hurtFlash);
            }
        }

        public void SwitchWeapon()
        {
            if (weapons == null || weapons.Length < 2) return;
            int next = (_activeWeaponIndex + 1) % weapons.Length;
            SelectWeapon(next, true);
        }

        public void SelectWeapon(int index, bool playSound)
        {
            if (weapons == null || weapons.Length == 0) return;
            _activeWeaponIndex = Mathf.Clamp(index, 0, weapons.Length - 1);

            if (_weaponInstances != null)
            {
                for (int i = 0; i < _weaponInstances.Length; i++)
                {
                    if (_weaponInstances[i] != null)
                        _weaponInstances[i].SetActive(i == _activeWeaponIndex);
                }
            }

            if (playSound && SoundManager.Instance != null)
                SoundManager.Instance.PlaySwitchGun();

            WeaponSwitched?.Invoke(_activeWeaponIndex, weapons[_activeWeaponIndex]);
        }

        public void FireOnceForTest()
        {
            _shootVisualHold = 0.25f;
            _nextFireTime = 0f;
            TryFire(FindNearestZombie(35f));
        }

        private void TryFire(ZombieAI target)
        {
            var weapon = ActiveWeapon;
            if (weapon == null || Time.time < _nextFireTime)
                return;

            _nextFireTime = Time.time + (1f / Mathf.Max(0.2f, weapon.fireRate));

            Transform muzzle = (_muzzlePoints != null && _activeWeaponIndex < _muzzlePoints.Length && _muzzlePoints[_activeWeaponIndex] != null)
                ? _muzzlePoints[_activeWeaponIndex]
                : (weaponMount != null ? weaponMount : transform);

            Vector3 origin = muzzle.position;
            Vector3 baseDir = transform.forward;
            if (target != null)
            {
                Vector3 aimPos = target.transform.position + Vector3.up * 1.15f;
                Vector3 toAim = aimPos - origin;
                toAim.y = Mathf.Clamp(toAim.y, -2.5f, 2.5f);
                if (toAim.sqrMagnitude > 0.01f)
                    baseDir = toAim.normalized;
            }

            int pellets = Mathf.Max(1, weapon.pelletsPerShot);
            for (int p = 0; p < pellets; p++)
            {
                float yaw = UnityEngine.Random.Range(-weapon.spreadAngle, weapon.spreadAngle);
                float pitch = UnityEngine.Random.Range(-weapon.spreadAngle * 0.25f, weapon.spreadAngle * 0.25f);
                Vector3 shotDir = Quaternion.Euler(pitch, yaw, 0f) * baseDir;

                Vector3 endPos = origin + shotDir * weapon.range;
                if (Physics.Raycast(origin, shotDir, out RaycastHit hit, weapon.range, shootMask, QueryTriggerInteraction.Ignore))
                {
                    endPos = hit.point;
                    var zombie = hit.collider.GetComponentInParent<ZombieAI>();
                    if (zombie != null)
                    {
                        zombie.TakeBulletDamage(weapon.damage, hit.point, hit.normal, shotDir, weapon.knockbackForce);
                        if (weapon.explosiveRounds && weapon.explosiveRadius > 0.1f)
                            ApplyMiniBlast(hit.point, weapon.explosiveRadius, weapon.damage * 0.65f);
                    }
                    else if (PooledVFXManager.Instance != null)
                    {
                        PooledVFXManager.Instance.SpawnBulletImpact(hit.point, hit.normal);
                    }
                }

                if (PooledVFXManager.Instance != null)
                    PooledVFXManager.Instance.SpawnTracer(origin, endPos, weapon.tracerWidth);
            }

            if (PooledVFXManager.Instance != null)
                PooledVFXManager.Instance.SpawnMuzzleFlash(origin, Quaternion.LookRotation(baseDir), weapon.muzzleScale);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayGunShot(weapon.audioIndex);

            // Weapon recoil kick & Cinemachine Impulse shake
            _recoilOffset = new Vector3(0f, 0f, -weapon.recoilKickBack);
            _recoilPitch = Mathf.Min(18f, _recoilPitch + weapon.recoilPitchDegrees);

            if (_impulse != null)
                _impulse.GenerateImpulseWithForce(weapon.cameraShakeAmplitude);

            if (animator != null)
                animator.SetTrigger(FireTriggerHash);
        }

        private void ApplyMiniBlast(Vector3 center, float radius, float splashDamage)
        {
            if (PooledVFXManager.Instance != null)
                PooledVFXManager.Instance.SpawnBulletImpact(center, Vector3.up);

            Collider[] hits = Physics.OverlapSphere(center, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                var z = hits[i].GetComponentInParent<ZombieAI>();
                if (z != null && !z.IsDead)
                {
                    Vector3 push = (z.transform.position - center).normalized;
                    z.TakeBulletDamage(splashDamage, z.transform.position + Vector3.up, Vector3.up, push, 4.5f);
                }
            }
        }

        public bool ThrowBomb()
        {
            if (bombPrefab == null || !CanThrowBomb)
                return false;
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running)
                return false;

            _bombCooldownRemaining = bombCooldown;
            BombCooldownChanged?.Invoke(_bombCooldownRemaining, bombCooldown);

            Vector3 spawnPos = transform.position + Vector3.up * 1.45f + transform.forward * 0.7f;
            Vector3 targetPos = transform.position + transform.forward * bombThrowDistance;

            ZombieAI target = FindNearestZombie(bombThrowDistance + 6f);
            if (target != null)
                targetPos = target.transform.position;

            var bomb = Instantiate(bombPrefab, spawnPos, Quaternion.identity);
            Vector3 launchVel = ComputeBallisticVelocity(spawnPos, targetPos, bombArcHeight);
            bomb.Launch(launchVel);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayBombThrow();

            return true;
        }

        private static Vector3 ComputeBallisticVelocity(Vector3 start, Vector3 end, float arcHeight)
        {
            float g = Mathf.Abs(Physics.gravity.y);
            float peakY = Mathf.Max(start.y, end.y) + arcHeight;
            float upTime = Mathf.Sqrt(2f * Mathf.Max(0.2f, peakY - start.y) / g);
            float downTime = Mathf.Sqrt(2f * Mathf.Max(0.2f, peakY - end.y) / g);
            float totalTime = Mathf.Max(0.35f, upTime + downTime);

            Vector3 planar = new Vector3(end.x - start.x, 0f, end.z - start.z);
            Vector3 velXZ = planar / totalTime;
            float velY = Mathf.Sqrt(2f * g * Mathf.Max(0.2f, peakY - start.y));
            return velXZ + Vector3.up * velY;
        }

        public void TakeDamage(float amount, Vector3 attackerPos)
        {
            if (_currentHealth <= 0f) return;
            if (Time.time - _lastDamageTime < invulnerabilityDuration) return;
            if (GameLoop.Instance != null && GameLoop.Instance.State != RunState.Running) return;

            _lastDamageTime = Time.time;
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _hurtFlash = 1f;

            if (PooledVFXManager.Instance != null)
                PooledVFXManager.Instance.SpawnZombieBlood(transform.position + Vector3.up * 1.1f, (transform.position - attackerPos).normalized);

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayPlayerHit();

            if (_impulse != null)
                _impulse.GenerateImpulseWithForce(0.45f);

            HealthChanged?.Invoke(_currentHealth, maxHealth);
            Damaged?.Invoke(amount);

            if (_currentHealth <= 0f && GameLoop.Instance != null)
                GameLoop.Instance.Lose();
        }

        private void ApplyHurtTint(float flash01)
        {
            if (_bodyRenderers == null || _mpb == null) return;
            Color tint = Color.Lerp(Color.white, ZombieWarPalette.DangerRed, flash01 * 0.75f);
            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                var r = _bodyRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, tint);
                _mpb.SetColor(ColorId, tint);
                r.SetPropertyBlock(_mpb);
            }
        }

        private ZombieAI FindNearestZombie(float maxRange)
        {
            var zombies = FindObjectsByType<ZombieAI>();
            ZombieAI best = null;
            float bestDistSq = maxRange * maxRange;
            Vector3 myPos = transform.position;

            for (int i = 0; i < zombies.Length; i++)
            {
                var z = zombies[i];
                if (z == null || z.IsDead) continue;
                float dSq = (z.transform.position - myPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = z;
                }
            }
            return best;
        }
    }
}
