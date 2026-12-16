using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using ZombieWar.Services;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER BOM] Quả lựu đạn vật lý thật (bay parabol, nảy/lăn có trọng lượng, kíp nháy đỏ)
    /// và kích hoạt vụ nổ diện rộng hất văng zombie bằng AddExplosionForce.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public class BombController : MonoBehaviour
    {
        [Header("Thông số vụ nổ & Vật lý")]
        [Tooltip("Thời gian cháy kíp trước khi phát nổ (giây)")]
        [SerializeField] private float thoiGianChoNo = 1.15f;

        [Tooltip("Bán kính sát thương & hất văng của vụ nổ (mét)")]
        [SerializeField] private float banKinhNo = 6.8f;

        [Tooltip("Sát thương tối đa ngay tại tâm nổ")]
        [SerializeField] private float damageTamNo = 245f;

        [Tooltip("Sát thương tối thiểu ở rìa vòng nổ")]
        [SerializeField] private float damageRiaNo = 95f;

        [Tooltip("Xung lực nổ (N·s) tác động lên khối lượng thật của zombie (68kg / 48kg / 290kg)")]
        [SerializeField] private float lucHatVang = 860f;

        [Tooltip("Hệ số đẩy hướng lên trời giúp zombie bay vòng cung tự nhiên")]
        [SerializeField] private float lucNangBom = 1.75f;

        [Tooltip("Độ rung camera khi bom phát nổ")]
        [SerializeField] private float doRungCameraNo = 0.88f;

        private Rigidbody _rb;
        private CinemachineImpulseSource _nguonRung;
        private Renderer _rendererVongKip;
        private MaterialPropertyBlock _mpb;
        private float _thoiDiemNem;
        private bool _daNo;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _nguonRung = GetComponent<CinemachineImpulseSource>();
            _mpb = new MaterialPropertyBlock();

            Transform vongKip = transform.Find("FuseRing");
            if (vongKip != null)
                _rendererVongKip = vongKip.GetComponent<Renderer>();
        }

        public void PhongBom(Vector3 vanTocDau)
        {
            _thoiDiemNem = Time.time;
            _daNo = false;
            if (_rb != null)
            {
                _rb.WakeUp();
                _rb.linearVelocity = vanTocDau;
                _rb.angularVelocity = Random.insideUnitSphere * 11f;
            }
        }

        private void Update()
        {
            if (_daNo) return;

            float daTroiQua = Time.time - _thoiDiemNem;

            // Nhấp nháy vòng kíp đỏ cảnh báo nhanh dần trước lúc nổ
            if (_rendererVongKip != null)
            {
                float tanSoNhay = Mathf.Lerp(18f, 42f, Mathf.Clamp01(daTroiQua / Mathf.Max(0.1f, thoiGianChoNo)));
                float nhip = 0.5f + 0.5f * Mathf.Sin(daTroiQua * tanSoNhay);
                _rendererVongKip.GetPropertyBlock(_mpb);
                Color mauSang = Color.Lerp(ZombieWarPalette.DangerRed, ZombieWarPalette.GrenadeRingHDR, nhip);
                _mpb.SetColor(BaseColorId, mauSang);
                _mpb.SetColor(EmissionColorId, mauSang * 2.1f);
                _rendererVongKip.SetPropertyBlock(_mpb);
            }

            if (daTroiQua >= thoiGianChoNo)
                PhatNo();
        }

        private void OnCollisionEnter(Collision vaCham)
        {
            if (_daNo) return;
            if (Time.time - _thoiDiemNem < 0.12f) return;

            // Trúng trực tiếp vào người zombie sẽ kích nổ ngay cho cảm giác đã tay
            if (vaCham.collider.GetComponentInParent<ZombieController>() != null)
                PhatNo();
        }

        public void PhatNo()
        {
            if (_daNo) return;
            _daNo = true;

            Vector3 tamNo = transform.position;
            Collider[] danhSachTrung = Physics.OverlapSphere(tamNo, banKinhNo, ~0, QueryTriggerInteraction.Ignore);
            var zombieDaTinh = new HashSet<ZombieController>();

            for (int i = 0; i < danhSachTrung.Length; i++)
            {
                var zombie = danhSachTrung[i].GetComponentInParent<ZombieController>();
                if (zombie == null || zombie.IsDead || !zombieDaTinh.Add(zombie))
                    continue;

                float khoangCach = Vector3.Distance(tamNo, zombie.transform.position);
                float heSoGan = 1f - Mathf.Clamp01(khoangCach / banKinhNo);
                float satThuong = Mathf.Lerp(damageRiaNo, damageTamNo, heSoGan);

                zombie.NhanSatThuongBomNo(satThuong, tamNo, lucHatVang, banKinhNo, lucNangBom);
            }

            // Đẩy cả các vật thể vật lý động xung quanh nếu có
            for (int i = 0; i < danhSachTrung.Length; i++)
            {
                if (danhSachTrung[i].GetComponentInParent<ZombieController>() != null) continue;
                var rbVatThe = danhSachTrung[i].attachedRigidbody;
                if (rbVatThe != null && !rbVatThe.isKinematic)
                {
                    rbVatThe.WakeUp();
                    rbVatThe.AddExplosionForce(lucHatVang * 0.4f, tamNo, banKinhNo, lucNangBom, ForceMode.Impulse);
                }
            }

            PooledVFXManager.Instance?.HienThiVuNoBom(tamNo, 1.35f);
            SoundManager.Instance?.PhatTiengNoBom(tamNo);

            if (_nguonRung != null)
                _nguonRung.GenerateImpulseWithForce(doRungCameraNo);

            Destroy(gameObject);
        }
    }
}
