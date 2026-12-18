using System;
using UnityEngine;
using ZombieWar.Models;
using ZombieWar.Views;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// Hiển thị bàn trưng bày toàn bộ súng trong dự án cùng vùng vòng tròn xanh lá phát sáng.
    /// Khi người chơi đi vào vùng xanh (đặc biệt trong 30 giây chuẩn bị), UI Kho Vũ Khí / Inventory tự bật lên để chọn súng.
    /// </summary>
    public class ArmoryZoneController : MonoBehaviour
    {
        public static ArmoryZoneController Instance { get; private set; }

        [Header("Cấu hình vùng xanh tương tác")]
        [SerializeField] private float banKinhVungXanh = 4.2f;
        [SerializeField] private WeaponConfig[] khoTatCaVuKhi;

        [Header("Hiển thị 3D trên bàn súng")]
        [SerializeField] private Transform gocTrungBaySung;
        [SerializeField] private float doCaoTrungBay = 1.25f;

        public event Action<bool> OnNguoiChoiVaoVungXanh;

        public WeaponConfig[] KhoTatCaVuKhi => khoTatCaVuKhi;
        public bool DangTrongVungXanh { get; private set; }
        public float BanKinhVungXanh => banKinhVungXanh;

        private Transform _player;
        private LineRenderer _vongXanhNgoai;
        private LineRenderer _vongXanhTrong;
        private Light _denVungXanh;
        private Material _vatLieuXanh;
        private Transform[] _moHinhTrungBay;
        private float[] _doCaoGocSung;
        private bool _choPhepTuDongMo = true;
        private Vector3[] _diemGocNgoai;
        private Vector3[] _diemGocTrong;
        private Vector3[] _diemBuffer;
        private Terrain _terrain;

        private static readonly Color MauXanhChinh = new Color(0.14f, 0.96f, 0.48f, 0.92f);
        private static readonly Color MauXanhSang  = new Color(0.45f, 1.00f, 0.68f, 0.96f);

        public void CauHinh(WeaponConfig[] tatCaSung, float banKinh = 4.2f, Transform gocTrungBay = null)
        {
            khoTatCaVuKhi = tatCaSung;
            banKinhVungXanh = banKinh;
            gocTrungBaySung = gocTrungBay;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            var soldier = FindAnyObjectByType<SoldierController>();
            if (soldier != null) _player = soldier.transform;

            DungVungXanhPhatSang();
            DungMoHinhSungTrenBan();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_vatLieuXanh != null) Destroy(_vatLieuXanh);
        }

        private void DungVungXanhPhatSang()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Sprites/Default");
            if (unlit != null)
            {
                _vatLieuXanh = new Material(unlit);
                _vatLieuXanh.color = MauXanhChinh;
                if (_vatLieuXanh.HasProperty("_BaseColor")) _vatLieuXanh.SetColor("_BaseColor", MauXanhChinh);
                if (_vatLieuXanh.HasProperty("_Surface")) _vatLieuXanh.SetFloat("_Surface", 1f);
                if (_vatLieuXanh.HasProperty("_Blend")) _vatLieuXanh.SetFloat("_Blend", 2f);
                if (_vatLieuXanh.HasProperty("_SrcBlend")) _vatLieuXanh.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_vatLieuXanh.HasProperty("_DstBlend")) _vatLieuXanh.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (_vatLieuXanh.HasProperty("_ZWrite")) _vatLieuXanh.SetFloat("_ZWrite", 0f);
                _vatLieuXanh.renderQueue = 3004;
                _vatLieuXanh.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _vatLieuXanh.EnableKeyword("_BLENDMODE_ADD");
            }

            _terrain = FindAnyObjectByType<Terrain>();
            _vongXanhNgoai = TaoVongTron("VungXanh_VongNgoai", banKinhVungXanh, 0.22f, MauXanhChinh, 0.14f, out _diemGocNgoai);
            _vongXanhTrong = TaoVongTron("VungXanh_VongTrong", banKinhVungXanh * 0.72f, 0.11f, MauXanhSang, 0.16f, out _diemGocTrong);
            _diemBuffer = new Vector3[_diemGocNgoai.Length];

            // Đèn ánh xanh nhẹ chiếu sáng bàn súng giúp nhận diện tức thì trên Mobile
            var lGo = new GameObject("DenVungXanhKhoSung");
            lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            _denVungXanh = lGo.AddComponent<Light>();
            _denVungXanh.type = LightType.Point;
            _denVungXanh.color = new Color(0.28f, 1.0f, 0.56f);
            _denVungXanh.range = banKinhVungXanh * 2.1f;
            _denVungXanh.intensity = 4.2f;
            _denVungXanh.shadows = LightShadows.None;
        }

        private LineRenderer TaoVongTron(string ten, float r, float width, Color col, float yOff, out Vector3[] diemGoc)
        {
            var go = new GameObject(ten);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sharedMaterial = _vatLieuXanh;
            lr.startColor = col;
            lr.endColor = col;

            const int segs = 44;
            lr.positionCount = segs;
            diemGoc = new Vector3[segs];
            Vector3 tam = transform.position;
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                float x = tam.x + Mathf.Cos(ang) * r;
                float z = tam.z + Mathf.Sin(ang) * r;
                float y = _terrain != null
                    ? Mathf.Max(tam.y, _terrain.SampleHeight(new Vector3(x, 0f, z)) + _terrain.transform.position.y)
                    : tam.y;
                Vector3 pt = new Vector3(x, y + yOff, z);
                diemGoc[i] = pt;
                lr.SetPosition(i, pt);
            }
            return lr;
        }

        private void CapNhatCoDanVongXanh(LineRenderer lr, Vector3[] diemGoc, float heSoCoDan)
        {
            if (lr == null || diemGoc == null || _diemBuffer == null) return;
            Vector3 tam = transform.position;
            for (int i = 0; i < diemGoc.Length; i++)
            {
                Vector3 g = diemGoc[i];
                _diemBuffer[i] = new Vector3(
                    tam.x + (g.x - tam.x) * heSoCoDan,
                    g.y,
                    tam.z + (g.z - tam.z) * heSoCoDan);
            }
            lr.SetPositions(_diemBuffer);
        }

        private void DungMoHinhSungTrenBan()
        {
            if (khoTatCaVuKhi == null || khoTatCaVuKhi.Length == 0) return;

            Transform parent = gocTrungBaySung != null ? gocTrungBaySung : transform;
            int n = khoTatCaVuKhi.Length;
            _moHinhTrungBay = new Transform[n];
            _doCaoGocSung = new float[n];

            for (int i = 0; i < n; i++)
            {
                var cfg = khoTatCaVuKhi[i];
                if (cfg == null || cfg.modelPrefab == null) continue;

                // Xếp ngang 5 khẩu súng gọn gàng nổi phía trên mặt bàn vũ khí
                float t = n > 1 ? (i / (float)(n - 1)) - 0.5f : 0f;
                var slot = new GameObject($"SungTrungBay_{i + 1}_{cfg.tenVuKhi}");
                slot.transform.SetParent(parent, false);
                slot.transform.localPosition = new Vector3(t * 2.45f, doCaoTrungBay, (i % 2 == 0) ? -0.18f : 0.18f);
                slot.transform.localRotation = Quaternion.Euler(0f, 35f + i * 18f, 0f);

                var model = Instantiate(cfg.modelPrefab, slot.transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                // Xóa mọi collider thừa trên súng trưng bày
                foreach (var c in model.GetComponentsInChildren<Collider>(true))
                    Destroy(c);

                // Tự động chuẩn hóa kích thước trưng bày ~0.82m cho mọi khẩu súng (kể cả sniper 8.8m!)
                Bounds b = SoldierView.TinhKhungBaoCucBo(model);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.001f)
                {
                    float s = 0.82f / maxDim;
                    model.transform.localScale *= s;
                    Bounds b2 = SoldierView.TinhKhungBaoCucBo(model);
                    model.transform.localPosition -= b2.center;
                }

                _moHinhTrungBay[i] = slot.transform;
                _doCaoGocSung[i] = slot.transform.localPosition.y;
            }
        }

        private void Update()
        {
            float time = Time.time;

            // Xoay nhẹ & nhấp nhô các khẩu súng trưng bày trên bàn
            if (_moHinhTrungBay != null)
            {
                for (int i = 0; i < _moHinhTrungBay.Length; i++)
                {
                    var tr = _moHinhTrungBay[i];
                    if (tr == null) continue;
                    tr.Rotate(Vector3.up, 34f * Time.deltaTime, Space.World);
                    Vector3 lp = tr.localPosition;
                    lp.y = _doCaoGocSung[i] + Mathf.Sin(time * 2.2f + i * 1.1f) * 0.07f;
                    tr.localPosition = lp;
                }
            }

            // Vùng xanh CHỈ xuất hiện khi chuẩn bị chọn súng (to ra thu vào nhịp nhàng); khi chiến đấu tắt hoàn toàn VFX!
            TrangThaiGame st = GameManager.Instance != null ? GameManager.Instance.TrangThaiHienTai : TrangThaiGame.DangChoi;
            bool dangChuanBi = st == TrangThaiGame.ChuanBi;
            bool choPhepTuongTac = dangChuanBi;

            float waveNgoai = Mathf.Sin(time * 2.6f);
            float waveTrong = Mathf.Sin(time * 2.6f - 0.9f);
            float scaleNgoai = 0.97f + 0.11f * waveNgoai; // 0.86x <-> 1.08x to ra thu vào rõ rệt
            float scaleTrong = 0.94f + 0.14f * waveTrong; // 0.80x <-> 1.08x sóng nhịp bên trong
            float pulse = 0.78f + 0.22f * waveNgoai;

            if (_vongXanhNgoai != null)
            {
                _vongXanhNgoai.enabled = dangChuanBi;
                if (dangChuanBi)
                {
                    CapNhatCoDanVongXanh(_vongXanhNgoai, _diemGocNgoai, scaleNgoai);
                    Color c = MauXanhChinh;
                    c.a = 0.92f * pulse;
                    _vongXanhNgoai.startColor = c;
                    _vongXanhNgoai.endColor = c;
                }
            }
            if (_vongXanhTrong != null)
            {
                _vongXanhTrong.enabled = dangChuanBi;
                if (dangChuanBi)
                {
                    CapNhatCoDanVongXanh(_vongXanhTrong, _diemGocTrong, scaleTrong);
                    Color c = MauXanhSang;
                    c.a = 0.78f * (0.78f + 0.22f * waveTrong);
                    _vongXanhTrong.startColor = c;
                    _vongXanhTrong.endColor = c;
                }
            }
            if (_denVungXanh != null)
            {
                _denVungXanh.enabled = dangChuanBi;
                if (dangChuanBi)
                    _denVungXanh.intensity = 3.8f * pulse;
            }

            if (!choPhepTuongTac)
            {
                if (DangTrongVungXanh)
                {
                    DangTrongVungXanh = false;
                    OnNguoiChoiVaoVungXanh?.Invoke(false);
                }
                return;
            }

            if (_player == null)
            {
                var s = FindAnyObjectByType<SoldierController>();
                if (s != null) _player = s.transform;
                if (_player == null) return;
            }

            Vector3 diff = _player.position - transform.position;
            diff.y = 0f;
            float dist = diff.magnitude;

            if (!DangTrongVungXanh && dist <= banKinhVungXanh)
            {
                DangTrongVungXanh = true;
                if (_choPhepTuDongMo)
                    OnNguoiChoiVaoVungXanh?.Invoke(true);
            }
            else if (DangTrongVungXanh && dist > banKinhVungXanh + 0.55f)
            {
                DangTrongVungXanh = false;
                _choPhepTuDongMo = true;
                OnNguoiChoiVaoVungXanh?.Invoke(false);
            }
        }

        public void DanhDauDaDongThuCong()
        {
            // Nếu người chơi bấm X đóng bảng khi vẫn đang đứng trong vùng xanh, không ép bật lại cho đến khi bước ra rồi bước vào lại
            _choPhepTuDongMo = false;
        }
    }
}
