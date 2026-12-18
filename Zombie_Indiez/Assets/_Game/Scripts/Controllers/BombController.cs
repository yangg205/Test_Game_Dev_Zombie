using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using ZombieWar.Services;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// Quả lựu đạn vật lý thật (bay parabol, nảy/lăn có trọng lượng, kíp nháy đỏ)
    /// và kích hoạt vụ nổ diện rộng hất văng zombie bằng AddExplosionForce.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public class BombController : MonoBehaviour
    {
        [Header("Thông số vụ nổ & Vật lý")]
        [Tooltip("Thời gian cháy kíp trước khi phát nổ (giây — khớp quỹ đạo rơi thực tế g = 9.81 m/s²)")]
        [SerializeField] private float thoiGianChoNo = 2.0f;

        [Tooltip("Bán kính sát thương & hất văng của vụ nổ (mét)")]
        [SerializeField] private float banKinhNo = 6.8f;

        [Tooltip("Sát thương tối đa ngay tại tâm nổ")]
        [SerializeField] private float damageTamNo = 245f;

        [Tooltip("Sát thương tối thiểu ở rìa vòng nổ")]
        [SerializeField] private float damageRiaNo = 95f;

        [Tooltip("Xung lực nổ (N·s) tác động lên khối lượng thật của zombie (68kg / 48kg / 290kg) dưới g = 9.81")]
        [SerializeField] private float lucHatVang = 560f;

        [Tooltip("Hệ số đẩy hướng lên trời giúp zombie bay vòng cung tự nhiên")]
        [SerializeField] private float lucNangBom = 1.1f;

        [Tooltip("Độ rung camera khi bom phát nổ")]
        [SerializeField] private float doRungCameraNo = 0.88f;

        [Tooltip("Sát thương tự chịu nếu người chơi không kịp chạy khỏi vùng cảnh báo bom nổ")]
        [SerializeField] private float satThuongTuBom = 22f;

        public static readonly List<BombController> ActiveBombs = new List<BombController>(8);

        private Rigidbody _rb;
        private CinemachineImpulseSource _nguonRung;
        private Renderer _rendererVongKip;
        private MaterialPropertyBlock _mpb;
        private float _thoiDiemNem;
        private bool _daNo;

        // Vùng cảnh báo bom nổ trên mặt đất (vòng ngoài banKinhNo + vòng lan dần theo thời gian cháy kíp)
        private const int SoDiemVongCanhBao = 40;
        private LineRenderer _vongCanhBaoNgoai;
        private LineRenderer _vongLanNoTrong;
        private Material _vatLieuCanhBao;
        private int _lopMatDat;

        public float BanKinhNo => banKinhNo;
        public bool DaNo => _daNo;
        public float ThoiGianConLai => _daNo ? 0f : Mathf.Max(0f, thoiGianChoNo - (Time.time - _thoiDiemNem));

        private static readonly Collider[] BufferNo = new Collider[48];
        private static readonly HashSet<ZombieController> ZombieDaTinhBuffer = new HashSet<ZombieController>();
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _nguonRung = GetComponent<CinemachineImpulseSource>();
            _mpb = new MaterialPropertyBlock();

            int lopPlayer = LayerMask.NameToLayer("Player");
            int lopBom = LayerMask.NameToLayer("Bomb");
            _lopMatDat = ~0;
            if (lopPlayer >= 0) _lopMatDat &= ~(1 << lopPlayer);
            if (lopBom >= 0) _lopMatDat &= ~(1 << lopBom);

            Transform vongKip = transform.Find("FuseRing");
            if (vongKip != null)
                _rendererVongKip = vongKip.GetComponent<Renderer>();

            TaoVongCanhBaoVungNo();
        }

        private void OnEnable()
        {
            if (!ActiveBombs.Contains(this))
                ActiveBombs.Add(this);
        }

        private void OnDisable()
        {
            ActiveBombs.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveBombs.Remove(this);
            if (_vatLieuCanhBao != null) Destroy(_vatLieuCanhBao);
        }

        public bool CoNguoiChoiTrongVungNo(Vector3 viTriPlayer)
        {
            if (_daNo) return false;
            Vector3 d = viTriPlayer - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= banKinhNo * banKinhNo;
        }

        private void TaoVongCanhBaoVungNo()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Sprites/Default");
            if (unlit == null) return;

            _vatLieuCanhBao = new Material(unlit);
            _vatLieuCanhBao.color = Color.white;
            if (_vatLieuCanhBao.HasProperty("_BaseColor")) _vatLieuCanhBao.SetColor("_BaseColor", Color.white);
            if (_vatLieuCanhBao.HasProperty("_Surface")) _vatLieuCanhBao.SetFloat("_Surface", 1f);
            if (_vatLieuCanhBao.HasProperty("_Blend")) _vatLieuCanhBao.SetFloat("_Blend", 2f);
            if (_vatLieuCanhBao.HasProperty("_SrcBlend")) _vatLieuCanhBao.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_vatLieuCanhBao.HasProperty("_DstBlend")) _vatLieuCanhBao.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (_vatLieuCanhBao.HasProperty("_ZWrite")) _vatLieuCanhBao.SetFloat("_ZWrite", 0f);
            _vatLieuCanhBao.renderQueue = 3015;
            _vatLieuCanhBao.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _vatLieuCanhBao.EnableKeyword("_BLENDMODE_ADD");

            var ngoaiGo = new GameObject("VongCanhBaoBom_Ngoai");
            ngoaiGo.transform.SetParent(transform, false);
            _vongCanhBaoNgoai = TaoLineVong(ngoaiGo, 0.16f);

            var trongGo = new GameObject("VongCanhBaoBom_LanNo");
            trongGo.transform.SetParent(transform, false);
            _vongLanNoTrong = TaoLineVong(trongGo, 0.11f);
        }

        private LineRenderer TaoLineVong(GameObject go, float width)
        {
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = SoDiemVongCanhBao;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = _vatLieuCanhBao;
            return lr;
        }

        private void CapNhatVongCanhBao(float tienDo01)
        {
            if (_vongCanhBaoNgoai == null || _vongLanNoTrong == null) return;

            Vector3 tam = transform.position;
            float matDatY = tam.y;
            if (Physics.Raycast(tam + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 18f, _lopMatDat, QueryTriggerInteraction.Ignore))
                matDatY = hit.point.y + 0.09f;
            else
                matDatY = Mathf.Max(0.09f, tam.y);

            Vector3 tamDat = new Vector3(tam.x, matDatY, tam.z);
            float nhay = 0.55f + 0.45f * Mathf.Sin(Time.time * Mathf.Lerp(10f, 28f, tienDo01));
            Color mauNgoai = new Color(1.0f, 0.14f, 0.10f, Mathf.Lerp(0.58f, 0.98f, nhay));
            Color mauTrong = new Color(1.0f, 0.48f, 0.14f, Mathf.Lerp(0.35f, 0.85f, tienDo01));

            _vongCanhBaoNgoai.startColor = mauNgoai;
            _vongCanhBaoNgoai.endColor = mauNgoai;
            _vongLanNoTrong.startColor = mauTrong;
            _vongLanNoTrong.endColor = mauTrong;

            float rTrong = Mathf.Lerp(0.45f, banKinhNo, tienDo01);
            for (int i = 0; i < SoDiemVongCanhBao; i++)
            {
                float goc = (i / (float)SoDiemVongCanhBao) * Mathf.PI * 2f;
                float c = Mathf.Cos(goc);
                float s = Mathf.Sin(goc);
                _vongCanhBaoNgoai.SetPosition(i, new Vector3(tamDat.x + c * banKinhNo, tamDat.y, tamDat.z + s * banKinhNo));
                _vongLanNoTrong.SetPosition(i, new Vector3(tamDat.x + c * rTrong, tamDat.y + 0.02f, tamDat.z + s * rTrong));
            }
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
            float tienDo01 = Mathf.Clamp01(daTroiQua / Mathf.Max(0.1f, thoiGianChoNo));

            CapNhatVongCanhBao(tienDo01);

            // Nhấp nháy vòng kíp đỏ cảnh báo nhanh dần trước lúc nổ
            if (_rendererVongKip != null)
            {
                float tanSoNhay = Mathf.Lerp(18f, 42f, tienDo01);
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
            int soTrung = Physics.OverlapSphereNonAlloc(tamNo, banKinhNo, BufferNo, ~0, QueryTriggerInteraction.Ignore);
            ZombieDaTinhBuffer.Clear();

            for (int i = 0; i < soTrung; i++)
            {
                var zombie = BufferNo[i].GetComponentInParent<ZombieController>();
                if (zombie == null || zombie.IsDead || !ZombieDaTinhBuffer.Add(zombie))
                    continue;

                float khoangCach = Vector3.Distance(tamNo, zombie.transform.position);
                float heSoGan = 1f - Mathf.Clamp01(khoangCach / banKinhNo);
                float satThuong = Mathf.Lerp(damageRiaNo, damageTamNo, heSoGan);

                zombie.NhanSatThuongBomNo(satThuong, tamNo, lucHatVang, banKinhNo, lucNangBom);
            }

            // Đẩy cả các vật thể vật lý động xung quanh nếu có
            for (int i = 0; i < soTrung; i++)
            {
                if (BufferNo[i].GetComponentInParent<ZombieController>() != null) continue;
                var rbVatThe = BufferNo[i].attachedRigidbody;
                if (rbVatThe != null && !rbVatThe.isKinematic)
                {
                    rbVatThe.WakeUp();
                    rbVatThe.AddExplosionForce(lucHatVang * 0.4f, tamNo, banKinhNo, lucNangBom, ForceMode.Impulse);
                }
            }

            // Nếu người chơi vẫn đứng trong vùng cảnh báo bom nổ lúc phát nổ -> nhận sát thương tự nổ & cảnh báo rung
            if (satThuongTuBom > 0.1f)
            {
                var soldier = FindAnyObjectByType<SoldierController>();
                if (soldier != null && !soldier.Model.IsDead)
                {
                    float kcPlayer = Vector3.Distance(tamNo, soldier.transform.position);
                    if (kcPlayer <= banKinhNo)
                    {
                        float heSo = 1f - Mathf.Clamp01(kcPlayer / banKinhNo) * 0.55f;
                        soldier.NhanSatThuong(satThuongTuBom * heSo, tamNo);
                    }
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
