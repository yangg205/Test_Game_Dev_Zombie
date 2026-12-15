using UnityEngine;

namespace ZombieWar
{
    [CreateAssetMenu(fileName = "WeaponConfig", menuName = "ZombieWar/Weapon Config")]
    public class WeaponConfig : ScriptableObject
    {
        public string weaponName = "M4-TACTICAL";
        public string shortCode = "AR-15";
        public int audioIndex = 0;
        public float damage = 28f;
        public float fireRate = 8.5f;
        public int pelletsPerShot = 1;
        public float spreadAngle = 2.5f;
        public float range = 34f;
        public float knockbackForce = 3.5f;
        public float recoilKickBack = 0.08f;
        public float recoilPitchDegrees = 4.5f;
        public float cameraShakeAmplitude = 0.16f;
        public float muzzleScale = 1.0f;
        public float tracerWidth = 0.055f;
        public bool explosiveRounds = false;
        public float explosiveRadius = 0f;
        public GameObject modelPrefab;
    }
}
