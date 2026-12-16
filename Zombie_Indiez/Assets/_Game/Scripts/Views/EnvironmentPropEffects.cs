using UnityEngine;

namespace ZombieWar.Views
{
    /// <summary>
    /// [VIEW - MÔI TRƯỜNG] Tạo chuyển động nhấp nháy lửa trại / thùng dầu cháy,
    /// giúp chiến trường hoàng hôn có chiều sâu ánh sáng sống động (không cấp phát bộ nhớ mỗi frame).
    /// </summary>
    public class FlickeringFlameLight : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private float baseIntensity = 14f;
        [SerializeField] private float flickerAmount = 3.2f;
        [SerializeField] private float flickerSpeed = 6.5f;
        [SerializeField] private float positionJitter = 0.06f;

        private Vector3 _originLocalPos;
        private float _seed;

        public void CauHinh(Light lightComp, float cuongDoGoc, float bienDoNhay = 3.2f, float tocDo = 6.5f)
        {
            targetLight = lightComp;
            baseIntensity = cuongDoGoc;
            flickerAmount = bienDoNhay;
            flickerSpeed = tocDo;
        }

        private void Awake()
        {
            if (targetLight == null)
                targetLight = GetComponent<Light>();
            _originLocalPos = transform.localPosition;
            _seed = (transform.position.x * 13.7f + transform.position.z * 29.3f) % 100f;
        }

        private void Update()
        {
            if (targetLight == null) return;
            float t = Time.time * flickerSpeed + _seed;
            float n1 = Mathf.PerlinNoise(t, _seed * 0.37f) * 2f - 1f;
            float n2 = Mathf.Sin(t * 2.13f) * 0.35f;
            targetLight.intensity = Mathf.Max(0.5f, baseIntensity + (n1 + n2) * flickerAmount);

            if (positionJitter > 0.001f)
            {
                float ox = (Mathf.PerlinNoise(t * 0.8f, 1.7f) - 0.5f) * positionJitter;
                float oy = (Mathf.PerlinNoise(3.1f, t * 1.1f) - 0.5f) * positionJitter;
                float oz = (Mathf.PerlinNoise(t * 0.9f, 5.3f) - 0.5f) * positionJitter;
                transform.localPosition = _originLocalPos + new Vector3(ox, oy, oz);
            }
        }
    }

    /// <summary>
    /// [VIEW - MÔI TRƯỜNG] Đèn pha / đèn cảnh báo xoay chậm trên tháp canh hoặc trạm chỉ huy.
    /// </summary>
    public class RotatingBeaconLight : MonoBehaviour
    {
        [SerializeField] private float tocDoXoayDoGiay = 55f;
        [SerializeField] private Light pulseLight;
        [SerializeField] private float minIntensity = 6f;
        [SerializeField] private float maxIntensity = 18f;
        [SerializeField] private float pulseSpeed = 2.6f;

        private float _phase;

        public void CauHinh(float tocDoXoay, Light lightComp = null, float minInt = 6f, float maxInt = 18f)
        {
            tocDoXoayDoGiay = tocDoXoay;
            pulseLight = lightComp;
            minIntensity = minInt;
            maxIntensity = maxInt;
        }

        private void Awake()
        {
            _phase = (transform.position.x + transform.position.z) * 0.25f;
        }

        private void Update()
        {
            if (Mathf.Abs(tocDoXoayDoGiay) > 0.01f)
                transform.Rotate(0f, tocDoXoayDoGiay * Time.deltaTime, 0f, Space.Self);

            if (pulseLight != null)
            {
                float s = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed + _phase);
                pulseLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, s);
            }
        }
    }
}
