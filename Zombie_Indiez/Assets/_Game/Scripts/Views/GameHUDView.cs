using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZombieWar.Models;
using ZombieWar.Services;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW] Giao diện HUD & Menu chính theo phong cách Stone UI + chữ cổ 13+.
    /// Thuần View: chỉ nhận dữ liệu hiển thị từ GameManager và phát sự kiện bấm nút ra ngoài (không xử lý logic trận đấu).
    /// </summary>
    public class GameHUDView : MonoBehaviour
    {
        [Header("HUD phía trên (Máu, Đồng hồ, Điểm)")]
        [SerializeField] private Image thanhMauFill;
        [SerializeField] private TextMeshProUGUI textMau;
        [SerializeField] private TextMeshProUGUI textDongHo;
        [SerializeField] private TextMeshProUGUI textWave;
        [SerializeField] private TextMeshProUGUI textKillVaDiem;
        [SerializeField] private TextMeshProUGUI textTenManChoi;
        [SerializeField] private Button nutTamDung;

        [Header("Cụm nút chiến đấu bên phải")]
        [SerializeField] private Button nutDoiSung;
        [SerializeField] private TextMeshProUGUI textTenSung;
        [SerializeField] private TextMeshProUGUI textMaSung;
        [SerializeField] private Button nutNemBom;
        [SerializeField] private Image anhHoiBomOverlay;
        [SerializeField] private TextMeshProUGUI textTrangThaiBom;

        [Header("Hiệu ứng phản hồi trên màn hình")]
        [SerializeField] private Image vienDoBiThuong;
        [SerializeField] private RectTransform khungThongBaoWave;
        [SerializeField] private TextMeshProUGUI textThongBaoWave;

        [Header("Các màn hình Menu / Tạm dừng / Kết thúc")]
        [SerializeField] private GameObject lopHudKhiChoi;
        [SerializeField] private GameObject panelMenuChinh;
        [SerializeField] private RectTransform tieuDeMenuRect;
        [SerializeField] private Button nutBatDauChoi;
        [SerializeField] private Button nutChonMan1;
        [SerializeField] private Button nutChonMan2;
        [SerializeField] private Button nutBatTatAmThanh;
        [SerializeField] private TextMeshProUGUI textNutAmThanh;
        [SerializeField] private Button nutBatTatNhacMenu;
        [SerializeField] private TextMeshProUGUI textNutNhacMenu;

        [SerializeField] private GameObject panelTamDung;
        [SerializeField] private Button nutTiepTuc;
        [SerializeField] private Button nutChoiLaiKhiTamDung;
        [SerializeField] private Button nutAmThanhKhiTamDung;
        [SerializeField] private TextMeshProUGUI textAmThanhKhiTamDung;
        [SerializeField] private Button nutNhacKhiTamDung;
        [SerializeField] private TextMeshProUGUI textNhacKhiTamDung;

        [SerializeField] private GameObject panelKetThuc;
        [SerializeField] private TextMeshProUGUI textTieuDeKetThuc;
        [SerializeField] private TextMeshProUGUI textThongKeKetThuc;
        [SerializeField] private Button nutChoiLaiKetThuc;
        [SerializeField] private Button nutManKeTiep;

        // Sự kiện phát ngược về Controller (GameManager / SoldierController)
        public event Action OnBamBatDau;
        public event Action OnBamChonMan1;
        public event Action OnBamChonMan2;
        public event Action OnBamTamDung;
        public event Action OnBamTiepTuc;
        public event Action OnBamChoiLai;
        public event Action OnBamManKeTiep;
        public event Action OnBamBatTatAmThanh;
        public event Action OnBamBatTatNhacNen;
        public event Action OnBamDoiSung;
        public event Action OnBamNemBom;

        private Coroutine _tweenHp;
        private Coroutine _tweenVienDo;
        private Coroutine _tweenThongBao;
        private float _tiLeHpHienThi = 1f;
        private Vector2 _viTriGocTieuDeMenu;
        private bool _daLuuViTriTieuDe;

        public void GanThamChieuUI(
            Image hpFill, TextMeshProUGUI hpTxt, TextMeshProUGUI dongHoTxt, TextMeshProUGUI waveTxt,
            TextMeshProUGUI killTxt, TextMeshProUGUI tenManTxt, Button tamDungBtn,
            Button doiSungBtn, TextMeshProUGUI tenSungTxt, TextMeshProUGUI maSungTxt,
            Button bomBtn, Image bomCdImg, TextMeshProUGUI bomTxt,
            Image vienDoImg, RectTransform bannerRect, TextMeshProUGUI bannerTxt,
            GameObject playLayer, GameObject menuPanel, RectTransform menuTitleRect,
            Button playBtn, Button lv1Btn, Button lv2Btn, Button audioBtn, TextMeshProUGUI audioTxt,
            GameObject pausePanel, Button resumeBtn, Button pauseRestartBtn, Button pauseAudioBtn, TextMeshProUGUI pauseAudioTxt,
            GameObject endPanel, TextMeshProUGUI endTitleTxt, TextMeshProUGUI endStatsTxt,
            Button endRestartBtn, Button endNextBtn)
        {
            thanhMauFill = hpFill;
            textMau = hpTxt;
            textDongHo = dongHoTxt;
            textWave = waveTxt;
            textKillVaDiem = killTxt;
            textTenManChoi = tenManTxt;
            nutTamDung = tamDungBtn;

            nutDoiSung = doiSungBtn;
            textTenSung = tenSungTxt;
            textMaSung = maSungTxt;
            nutNemBom = bomBtn;
            anhHoiBomOverlay = bomCdImg;
            textTrangThaiBom = bomTxt;

            vienDoBiThuong = vienDoImg;
            khungThongBaoWave = bannerRect;
            textThongBaoWave = bannerTxt;

            lopHudKhiChoi = playLayer;
            panelMenuChinh = menuPanel;
            tieuDeMenuRect = menuTitleRect;
            nutBatDauChoi = playBtn;
            nutChonMan1 = lv1Btn;
            nutChonMan2 = lv2Btn;
            nutBatTatAmThanh = audioBtn;
            textNutAmThanh = audioTxt;

            panelTamDung = pausePanel;
            nutTiepTuc = resumeBtn;
            nutChoiLaiKhiTamDung = pauseRestartBtn;
            nutAmThanhKhiTamDung = pauseAudioBtn;
            textAmThanhKhiTamDung = pauseAudioTxt;

            panelKetThuc = endPanel;
            textTieuDeKetThuc = endTitleTxt;
            textThongKeKetThuc = endStatsTxt;
            nutChoiLaiKetThuc = endRestartBtn;
            nutManKeTiep = endNextBtn;
        }

        public void GanThamChieuNutNhac(
            Button menuMusicBtn, TextMeshProUGUI menuMusicTxt,
            Button pauseMusicBtn, TextMeshProUGUI pauseMusicTxt)
        {
            nutBatTatNhacMenu = menuMusicBtn;
            textNutNhacMenu = menuMusicTxt;
            nutNhacKhiTamDung = pauseMusicBtn;
            textNhacKhiTamDung = pauseMusicTxt;
        }

        private void Awake()
        {
            if (tieuDeMenuRect != null)
            {
                _viTriGocTieuDeMenu = tieuDeMenuRect.anchoredPosition;
                _daLuuViTriTieuDe = true;
            }

            if (vienDoBiThuong != null)
            {
                Color c = ZombieWarPalette.DamageVignette;
                c.a = 0f;
                vienDoBiThuong.color = c;
            }

            if (khungThongBaoWave != null)
                khungThongBaoWave.gameObject.SetActive(false);

            GanSuKienNutBam();
        }

        private void Update()
        {
            // Hiệu ứng nhấp nhô & phóng nhẹ sống động cho tiêu đề Menu chính (phong cách 13+ ma mị vui)
            if (panelMenuChinh != null && panelMenuChinh.activeSelf && tieuDeMenuRect != null)
            {
                if (!_daLuuViTriTieuDe)
                {
                    _viTriGocTieuDeMenu = tieuDeMenuRect.anchoredPosition;
                    _daLuuViTriTieuDe = true;
                }
                float t = Time.unscaledTime;
                float noiNhe = Mathf.Sin(t * 2.4f) * 6f;
                float nhipTho = 1f + Mathf.Sin(t * 3.1f) * 0.025f;
                tieuDeMenuRect.anchoredPosition = _viTriGocTieuDeMenu + new Vector2(0f, noiNhe);
                tieuDeMenuRect.localScale = Vector3.one * nhipTho;
            }
        }

        private void GanSuKienNutBam()
        {
            if (nutDoiSung != null) nutDoiSung.onClick.AddListener(() => OnBamDoiSung?.Invoke());
            if (nutNemBom != null) nutNemBom.onClick.AddListener(() => OnBamNemBom?.Invoke());
            if (nutTamDung != null) nutTamDung.onClick.AddListener(() => OnBamTamDung?.Invoke());
            if (nutBatDauChoi != null) nutBatDauChoi.onClick.AddListener(() => OnBamBatDau?.Invoke());
            if (nutChonMan1 != null) nutChonMan1.onClick.AddListener(() => OnBamChonMan1?.Invoke());
            if (nutChonMan2 != null) nutChonMan2.onClick.AddListener(() => OnBamChonMan2?.Invoke());
            if (nutBatTatAmThanh != null) nutBatTatAmThanh.onClick.AddListener(() => OnBamBatTatAmThanh?.Invoke());
            if (nutBatTatNhacMenu != null) nutBatTatNhacMenu.onClick.AddListener(() => OnBamBatTatNhacNen?.Invoke());
            if (nutTiepTuc != null) nutTiepTuc.onClick.AddListener(() => OnBamTiepTuc?.Invoke());
            if (nutChoiLaiKhiTamDung != null) nutChoiLaiKhiTamDung.onClick.AddListener(() => OnBamChoiLai?.Invoke());
            if (nutAmThanhKhiTamDung != null) nutAmThanhKhiTamDung.onClick.AddListener(() => OnBamBatTatAmThanh?.Invoke());
            if (nutNhacKhiTamDung != null) nutNhacKhiTamDung.onClick.AddListener(() => OnBamBatTatNhacNen?.Invoke());
            if (nutChoiLaiKetThuc != null) nutChoiLaiKetThuc.onClick.AddListener(() => OnBamChoiLai?.Invoke());
            if (nutManKeTiep != null) nutManKeTiep.onClick.AddListener(() => OnBamManKeTiep?.Invoke());
        }

        public void HienThiTenManChoi(string tenMan)
        {
            if (textTenManChoi != null)
                textTenManChoi.text = tenMan;
        }

        public void HienThiTrangThai(TrangThaiGame trangThai, GameModel model)
        {
            if (lopHudKhiChoi != null)
                lopHudKhiChoi.SetActive(trangThai == TrangThaiGame.DangChoi || trangThai == TrangThaiGame.TamDung);
            if (panelMenuChinh != null)
                panelMenuChinh.SetActive(trangThai == TrangThaiGame.SanSang);
            if (panelTamDung != null)
                panelTamDung.SetActive(trangThai == TrangThaiGame.TamDung);

            bool daKetThuc = trangThai == TrangThaiGame.ChienThang || trangThai == TrangThaiGame.ThatBai;
            if (panelKetThuc != null)
                panelKetThuc.SetActive(daKetThuc);

            if (daKetThuc && model != null)
            {
                bool thang = trangThai == TrangThaiGame.ChienThang;
                if (textTieuDeKetThuc != null)
                {
                    textTieuDeKetThuc.text = thang ? "CHIẾN THẮNG RỰC RỠ!" : "CĂN CỨ THẤT THỦ!";
                    textTieuDeKetThuc.color = thang ? ZombieWarPalette.HealthGreen : ZombieWarPalette.DangerRed;
                }
                if (textThongKeKetThuc != null)
                {
                    int giaySong = Mathf.RoundToInt(model.ThoiGianDaChoi);
                    textThongKeKetThuc.text = $"SINH TỒN: {giaySong / 60:00}:{giaySong % 60:00}   •   HẠ GỤC: {model.SoKill}   •   ĐIỂM: {model.Score}";
                }
                bool hienNutKeTiep = thang && model.CoManKeTiep;
                if (nutManKeTiep != null)
                    nutManKeTiep.gameObject.SetActive(hienNutKeTiep);
                if (nutChoiLaiKetThuc != null)
                {
                    var rt = nutChoiLaiKetThuc.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        var pos = rt.anchoredPosition;
                        pos.x = hienNutKeTiep ? -185f : 0f;
                        rt.anchoredPosition = pos;
                    }
                }
            }
        }

        public void CapNhatDongHoVaWave(float thoiGianConLai, int waveHienTai)
        {
            int phut = Mathf.FloorToInt(thoiGianConLai / 60f);
            int giay = Mathf.FloorToInt(thoiGianConLai % 60f);
            if (textDongHo != null)
                textDongHo.text = $"{phut:00}:{giay:00}";
            if (textWave != null)
                textWave.text = $"ĐỢT {waveHienTai}/6";
        }

        public void CapNhatKillVaDiem(int soKill, int score)
        {
            if (textKillVaDiem != null)
                textKillVaDiem.text = $"HẠ GỤC: {soKill}  •  {score}";
        }

        public void CapNhatHp(float hpHienTai, float maxHp, bool muotMa)
        {
            float mucTieu = maxHp > 0f ? Mathf.Clamp01(hpHienTai / maxHp) : 0f;
            if (!muotMa)
            {
                _tiLeHpHienThi = mucTieu;
                ApDungHienThiHp(_tiLeHpHienThi, hpHienTai, maxHp);
                return;
            }

            float batDau = _tiLeHpHienThi;
            if (_tweenHp != null) StopCoroutine(_tweenHp);
            _tweenHp = StartCoroutine(Ease.Tween(0.28f, t =>
            {
                _tiLeHpHienThi = Mathf.Lerp(batDau, mucTieu, t);
                ApDungHienThiHp(_tiLeHpHienThi, hpHienTai, maxHp);
            }, Ease.OutCubic, true));
        }

        private void ApDungHienThiHp(float tiLe, float hpHienTai, float maxHp)
        {
            if (thanhMauFill != null)
            {
                thanhMauFill.fillAmount = tiLe;
                thanhMauFill.color = tiLe > 0.5f ? ZombieWarPalette.HealthGreen
                                   : (tiLe > 0.25f ? ZombieWarPalette.HealthWarn : ZombieWarPalette.DangerRed);
            }
            if (textMau != null)
                textMau.text = $"HP  {Mathf.CeilToInt(hpHienTai)} / {Mathf.CeilToInt(maxHp)}";
        }

        public void HienThiVienDoBiThuong()
        {
            if (vienDoBiThuong == null) return;
            if (_tweenVienDo != null) StopCoroutine(_tweenVienDo);
            _tweenVienDo = StartCoroutine(Ease.Tween(0.38f, t =>
            {
                Color c = ZombieWarPalette.DamageVignette;
                c.a = Mathf.Lerp(ZombieWarPalette.DamageVignette.a, 0f, t);
                vienDoBiThuong.color = c;
            }, Ease.OutCubic, true));
        }

        public void CapNhatVuKhi(int chiSo, WeaponConfig vuKhi)
        {
            if (vuKhi == null) return;
            if (textTenSung != null) textTenSung.text = vuKhi.tenVuKhi;
            if (textMaSung != null) textMaSung.text = $"[{chiSo + 1}/2] {vuKhi.maNgan} • ĐỔI";
        }

        public void CapNhatHoiBom(float conLai, float tongThoiGian)
        {
            float tiLe = tongThoiGian > 0.01f ? Mathf.Clamp01(conLai / tongThoiGian) : 0f;
            if (anhHoiBomOverlay != null)
                anhHoiBomOverlay.fillAmount = tiLe;
            if (textTrangThaiBom != null)
                textTrangThaiBom.text = conLai > 0.05f ? $"{conLai:F1}s" : "SẴN SÀNG";
            if (nutNemBom != null)
                nutNemBom.interactable = conLai <= 0.05f;
        }

        public void CapNhatTrangThaiAmThanh(bool dangTatTieng)
        {
            string nhan = dangTatTieng ? "ÂM THANH: TẮT" : "ÂM THANH: BẬT";
            if (textNutAmThanh != null) textNutAmThanh.text = nhan;
            if (textAmThanhKhiTamDung != null) textAmThanhKhiTamDung.text = nhan;
        }

        public void CapNhatTrangThaiNhacNen(bool dangTatNhac)
        {
            string nhan = dangTatNhac ? "NHẠC NỀN: TẮT" : "NHẠC NỀN: BẬT";
            if (textNutNhacMenu != null) textNutNhacMenu.text = nhan;
            if (textNhacKhiTamDung != null) textNhacKhiTamDung.text = nhan;
        }

        public void HienThiThongBao(string noiDung, Color mauNhan)
        {
            if (khungThongBaoWave == null || textThongBaoWave == null) return;
            textThongBaoWave.text = noiDung;
            textThongBaoWave.color = mauNhan;
            if (_tweenThongBao != null) StopCoroutine(_tweenThongBao);
            _tweenThongBao = StartCoroutine(ChayHieuUngThongBao());
        }

        private IEnumerator ChayHieuUngThongBao()
        {
            khungThongBaoWave.gameObject.SetActive(true);
            yield return Ease.Tween(0.32f, t => khungThongBaoWave.localScale = Vector3.one * t, Ease.OutBack, true);
            yield return new WaitForSecondsRealtime(1.65f);
            yield return Ease.Tween(0.22f, t => khungThongBaoWave.localScale = Vector3.one * (1f - t), Ease.OutCubic, true);
            khungThongBaoWave.gameObject.SetActive(false);
        }
    }
}
