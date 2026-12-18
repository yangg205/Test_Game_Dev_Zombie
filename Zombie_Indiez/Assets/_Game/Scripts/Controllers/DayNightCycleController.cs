using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieWar.Models;
using ZombieWar.Services;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// Điều khiển ánh sáng Ban Ngày -> Hoàng Hôn -> Ban Đêm theo tiến độ trận đấu 3 phút.
    /// Khi đêm xuống: trời tối dần sang ánh trăng lạnh, sương mù dày hơn, lửa trại & đèn pin chiến thuật sáng lên,
    /// kích hoạt nhạc nền dồn dập (157 BPM) và báo cho ZombieSpawner tăng mật độ zombie tràn vào.
    /// </summary>
    public class DayNightCycleController : MonoBehaviour
    {
        public static DayNightCycleController Instance { get; private set; }

        [Header("Nguồn sáng chính (Directional Light)")]
        [SerializeField] private Light denMatTroi;
        [SerializeField] private float gocYMatTroi = -38f;

        [Header("Ngưỡng chuyển sang Ban Đêm (0 -> 1 tiến độ trận 3 phút)")]
        [Range(0.2f, 0.8f)]
        [SerializeField] private float nguongBatDauDem = 0.48f;

        // Trạng thái công khai cho Spawner, SoundManager & HUD
        public float TienDoNgayDem01 { get; private set; }
        public float HeSoCuongDoDem { get; private set; }
        public bool LaBanDem { get; private set; }
        public string NhanThoiDiem { get; private set; } = "BAN NGÀY";

        public event Action OnBatDauBanDem;
        public event Action<string> OnThoiDiemThayDoi;

        // Bảng màu Ban Ngày -> Hoàng Hôn -> Ban Đêm (trời tối rõ khí đêm nhưng vẫn nhìn rõ địa hình & zombie trên iPhone)
        private static readonly Color DaySunColor      = new Color(1.00f, 0.95f, 0.85f);
        private static readonly Color DuskSunColor     = new Color(1.00f, 0.56f, 0.28f);
        private static readonly Color NightMoonColor   = new Color(0.56f, 0.70f, 0.96f);

        private static readonly Color DayAmbSky        = new Color(0.58f, 0.70f, 0.82f);
        private static readonly Color DuskAmbSky       = new Color(0.48f, 0.32f, 0.28f);
        private static readonly Color NightAmbSky      = new Color(0.25f, 0.32f, 0.46f);

        private static readonly Color DayAmbEq         = new Color(0.50f, 0.48f, 0.44f);
        private static readonly Color DuskAmbEq        = new Color(0.40f, 0.28f, 0.22f);
        private static readonly Color NightAmbEq       = new Color(0.19f, 0.24f, 0.35f);

        private static readonly Color DayAmbGround     = new Color(0.26f, 0.23f, 0.20f);
        private static readonly Color DuskAmbGround    = new Color(0.18f, 0.14f, 0.12f);
        private static readonly Color NightAmbGround   = new Color(0.12f, 0.14f, 0.20f);

        private static readonly Color DayFogColor      = new Color(0.58f, 0.64f, 0.70f);
        private static readonly Color DuskFogColor     = new Color(0.38f, 0.25f, 0.20f);
        private static readonly Color NightFogColor    = new Color(0.12f, 0.16f, 0.26f);

        private readonly List<Light> _denMoiTruong = new List<Light>(16);
        private readonly List<float> _cuongDoGocDen = new List<float>(16);
        private Light _denPinNguoiChoi;
        private Material _skyboxGoc;
        private Material _runtimeSkybox;
        private bool _daBaoDem;
        private bool _ghiDeThuCong;
        private float _tienDoThuCong;

        public void CauHinh(Light matTroi, float yawMatTroi)
        {
            denMatTroi = matTroi;
            gocYMatTroi = yawMatTroi;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (denMatTroi == null)
            {
                foreach (var l in FindObjectsByType<Light>())
                {
                    if (l.type == LightType.Directional)
                    {
                        denMatTroi = l;
                        break;
                    }
                }
            }

            // Lưu các đèn lửa trại / đèn pha trong màn để tăng độ rực rỡ khi màn đêm buông xuống
            foreach (var l in FindObjectsByType<Light>())
            {
                if (l.type == LightType.Point && l.gameObject.name != "DenPinDemNguoiChoi")
                {
                    _denMoiTruong.Add(l);
                    _cuongDoGocDen.Add(l.intensity);
                }
            }

            // Tạo đèn pin / vầng sáng chiến thuật đi theo nhân vật (tự bật khi trời tối để nhìn rõ zombie trên iPhone)
            var soldier = FindAnyObjectByType<SoldierController>();
            if (soldier != null)
            {
                var lightGo = new GameObject("DenPinDemNguoiChoi");
                lightGo.transform.SetParent(soldier.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 3.2f, 1.4f);
                _denPinNguoiChoi = lightGo.AddComponent<Light>();
                _denPinNguoiChoi.type = LightType.Point;
                _denPinNguoiChoi.color = new Color(0.95f, 0.92f, 0.84f);
                _denPinNguoiChoi.range = 20.0f;
                _denPinNguoiChoi.intensity = 0f;
                _denPinNguoiChoi.shadows = LightShadows.None;
            }

            // Clone skybox ở runtime để thay đổi màu trời không làm bẩn file .mat gốc
            if (RenderSettings.skybox != null)
            {
                _skyboxGoc = RenderSettings.skybox;
                _runtimeSkybox = new Material(_skyboxGoc);
                RenderSettings.skybox = _runtimeSkybox;
            }

            // Ban đầu (Menu & 30s Chuẩn bị) giữ ánh sáng ban ngày sáng rõ dễ nhìn bàn vũ khí
            ApDungAnhSang(0.06f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_runtimeSkybox != null)
            {
                if (RenderSettings.skybox == _runtimeSkybox)
                    RenderSettings.skybox = _skyboxGoc;
                Destroy(_runtimeSkybox);
                _runtimeSkybox = null;
            }
        }

        public void DatTienDoThuCong(float t01)
        {
            _ghiDeThuCong = true;
            _tienDoThuCong = Mathf.Clamp01(t01);
            ApDungAnhSang(_tienDoThuCong);
        }

        public void DatLaiBanNgay()
        {
            _ghiDeThuCong = false;
            _daBaoDem = false;
            LaBanDem = false;
            HeSoCuongDoDem = 0f;
            ApDungAnhSang(0.06f);
        }

        private void Update()
        {
            if (_ghiDeThuCong)
                return;

            var gm = GameManager.Instance;
            if (gm == null) return;

            TrangThaiGame st = gm.TrangThaiHienTai;
            if (st == TrangThaiGame.SanSang || st == TrangThaiGame.ChuanBi)
            {
                // Ban ngày sáng sủa trong Menu & giai đoạn chuẩn bị 30s
                if (Mathf.Abs(TienDoNgayDem01 - 0.06f) > 0.01f)
                    ApDungAnhSang(0.06f);
                return;
            }

            if (st == TrangThaiGame.DangChoi)
            {
                float progress = gm.Model.CuongDo01;
                ApDungAnhSang(progress);
            }
        }

        private void ApDungAnhSang(float t)
        {
            TienDoNgayDem01 = Mathf.Clamp01(t);

            // 0.00 -> 0.34: Ban ngày -> Chiều tà
            // 0.34 -> 0.58: Hoàng hôn đỏ -> Chạng vạng
            // 0.58 -> 1.00: Đêm sâu ánh trăng lạnh
            Color sunCol, ambSky, ambEq, ambGnd, fogCol;
            float sunPitch, sunIntensity, shadowStr, fogStart, fogEnd, skyExp;

            if (t < 0.36f)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / 0.36f);
                sunCol = Color.Lerp(DaySunColor, DuskSunColor, u);
                ambSky = Color.Lerp(DayAmbSky, DuskAmbSky, u);
                ambEq  = Color.Lerp(DayAmbEq, DuskAmbEq, u);
                ambGnd = Color.Lerp(DayAmbGround, DuskAmbGround, u);
                fogCol = Color.Lerp(DayFogColor, DuskFogColor, u);
                sunPitch = Mathf.Lerp(54f, 20f, u);
                sunIntensity = Mathf.Lerp(1.88f, 1.15f, u);
                shadowStr = Mathf.Lerp(0.68f, 0.60f, u);
                fogStart = Mathf.Lerp(42f, 30f, u);
                fogEnd = Mathf.Lerp(155f, 120f, u);
                skyExp = Mathf.Lerp(1.25f, 0.82f, u);
            }
            else
            {
                float u = Mathf.SmoothStep(0f, 1f, (t - 0.36f) / 0.32f);
                sunCol = Color.Lerp(DuskSunColor, NightMoonColor, u);
                ambSky = Color.Lerp(DuskAmbSky, NightAmbSky, u);
                ambEq  = Color.Lerp(DuskAmbEq, NightAmbEq, u);
                ambGnd = Color.Lerp(DuskAmbGround, NightAmbGround, u);
                fogCol = Color.Lerp(DuskFogColor, NightFogColor, u);
                sunPitch = Mathf.Lerp(20f, 38f, u);
                sunIntensity = Mathf.Lerp(1.15f, 0.88f, u);
                shadowStr = Mathf.Lerp(0.60f, 0.45f, u);
                fogStart = Mathf.Lerp(34f, 32f, u);
                fogEnd = Mathf.Lerp(128f, 118f, u);
                skyExp = Mathf.Lerp(0.82f, 0.50f, u);
            }

            if (denMatTroi != null)
            {
                denMatTroi.transform.rotation = Quaternion.Euler(sunPitch, gocYMatTroi + t * 26f, 0f);
                denMatTroi.color = sunCol;
                denMatTroi.intensity = sunIntensity;
                denMatTroi.shadowStrength = shadowStr;
            }

            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGnd;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;

            if (_runtimeSkybox != null)
            {
                if (_runtimeSkybox.HasProperty("_SkyTint")) _runtimeSkybox.SetColor("_SkyTint", ambSky);
                if (_runtimeSkybox.HasProperty("_GroundColor")) _runtimeSkybox.SetColor("_GroundColor", fogCol);
                if (_runtimeSkybox.HasProperty("_Exposure")) _runtimeSkybox.SetFloat("_Exposure", skyExp);
            }

            // Hệ số màn đêm 0 -> 1 bắt đầu từ ngưỡng hoàng hôn sang đêm
            float demMoi = Mathf.Clamp01((t - nguongBatDauDem) / 0.22f);
            HeSoCuongDoDem = demMoi;

            // Tăng độ sáng lửa trại / đèn pha khi đêm xuống
            float heSoDen = Mathf.Lerp(0.75f, 1.55f, demMoi);
            for (int i = 0; i < _denMoiTruong.Count; i++)
            {
                if (_denMoiTruong[i] != null)
                    _denMoiTruong[i].intensity = _cuongDoGocDen[i] * heSoDen;
            }

            // Đèn chiến thuật quanh nhân vật bật êm khi đêm buông xuống (đủ sáng rõ địa hình & zombie)
            if (_denPinNguoiChoi != null)
                _denPinNguoiChoi.intensity = Mathf.Lerp(0f, 6.2f, demMoi);

            SoundManager.Instance?.DatCuongDoNhacDem(demMoi);

            // Cập nhật nhãn thời điểm (BAN NGÀY / HOÀNG HÔN / BAN ĐÊM)
            string nhanMoi = t < 0.28f ? "BAN NGÀY" : (t < nguongBatDauDem ? "HOÀNG HÔN" : "BAN ĐÊM");
            if (nhanMoi != NhanThoiDiem)
            {
                NhanThoiDiem = nhanMoi;
                OnThoiDiemThayDoi?.Invoke(NhanThoiDiem);
            }

            LaBanDem = demMoi >= 0.35f;
            if (LaBanDem && !_daBaoDem)
            {
                _daBaoDem = true;
                OnBatDauBanDem?.Invoke();
            }
        }
    }
}
