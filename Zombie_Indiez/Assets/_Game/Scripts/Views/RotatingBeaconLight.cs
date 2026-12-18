using UnityEngine;

namespace ZombieWar.Views
{
    /// <summary>
    /// Đèn pha / đèn cảnh báo xoay chậm trên tháp canh hoặc trạm chỉ huy.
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
