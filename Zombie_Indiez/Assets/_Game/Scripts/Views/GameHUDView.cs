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
    /// Giao diện HUD & Menu theo phong cách Basic Tactical tối giản, đồng bộ 1 font chữ & màu sắc tinh gọn.
    /// Thuần View: chỉ nhận dữ liệu hiển thị từ GameManager và phát sự kiện bấm nút ra ngoài.
    /// </summary>
    public class GameHUDView : MonoBehaviour
    {
        [Header("HUD phía trên (Máu, Thể lực, Đồng hồ, Điểm)")]
        [SerializeField] private UnityEngine.UI.Image thanhMauFill;
        [SerializeField] private TextMeshProUGUI textMau;
        [SerializeField] private UnityEngine.UI.Image thanhTheLucFill;
        [SerializeField] private TextMeshProUGUI textDongHo;
        [SerializeField] private TextMeshProUGUI textWave;
        [SerializeField] private TextMeshProUGUI textKillVaDiem;
        [SerializeField] private TextMeshProUGUI textTenManChoi;
        [SerializeField] private UnityEngine.UI.Button nutTamDung;

        [Header("Khung Vũ khí & Đạn + Cụm nút chiến đấu")]
        [SerializeField] private UnityEngine.UI.Button nutDoiSung;
        [SerializeField] private UnityEngine.UI.Image iconSungHud;
        [SerializeField] private TextMeshProUGUI textTenSung;
        [SerializeField] private TextMeshProUGUI textMaSung;
        [SerializeField] private TextMeshProUGUI textDan;
        [SerializeField] private UnityEngine.UI.Image thanhNapDanFill;
        [SerializeField] private UnityEngine.UI.Button nutNapDan;
        [SerializeField] private UnityEngine.UI.Button nutNemBom;
        [SerializeField] private BombThrowButton nutNemBomKeo;
        [SerializeField] private UnityEngine.UI.Image anhHoiBomOverlay;
        [SerializeField] private TextMeshProUGUI textTrangThaiBom;

        [Header("Hiệu ứng phản hồi & Cảnh báo vùng bom nổ")]
        [SerializeField] private UnityEngine.UI.Image vienDoBiThuong;
        [SerializeField] private RectTransform khungThongBaoWave;
        [SerializeField] private TextMeshProUGUI textThongBaoWave;
        [SerializeField] private GameObject khungCanhBaoBom;
        [SerializeField] private TextMeshProUGUI textCanhBaoBom;

        [Header("Popup Hướng dẫn chơi & Giai đoạn Chuẩn bị 30s")]
        [SerializeField] private GameObject panelHuongDan;
        [SerializeField] private UnityEngine.UI.Button nutDongHuongDan;
        [SerializeField] private GameObject khungChuanBi;
        [SerializeField] private TextMeshProUGUI textChuanBi;
        [SerializeField] private UnityEngine.UI.Button nutSanSangChienDau;

        [Header("Nút chỉnh FPS (30 / 45 / 60) ở Menu & Tạm dừng")]
        [SerializeField] private UnityEngine.UI.Button nutChinhFpsMenu;
        [SerializeField] private TextMeshProUGUI textFpsMenu;
        [SerializeField] private UnityEngine.UI.Button nutChinhFpsTamDung;
        [SerializeField] private TextMeshProUGUI textFpsTamDung;

        [Header("Giao diện Kho Vũ Khí, Inventory & Nút Tự Ngắm Zombie")]
        [SerializeField] private WeaponInventoryUIView inventoryView;
        [SerializeField] private UnityEngine.UI.Button nutTuDongNgam;
        [SerializeField] private UnityEngine.UI.Image nenNutTuDongNgam;
        [SerializeField] private TextMeshProUGUI textTuDongNgam;

        [Header("Các màn hình Menu / Tạm dừng / Kết thúc")]
        [SerializeField] private GameObject lopHudKhiChoi;
        [SerializeField] private GameObject panelMenuChinh;
        [SerializeField] private RectTransform tieuDeMenuRect;
        [SerializeField] private UnityEngine.UI.Button nutBatDauChoi;
        [SerializeField] private UnityEngine.UI.Button nutChonMan1;
        [SerializeField] private UnityEngine.UI.Button nutChonMan2;
        [SerializeField] private UnityEngine.UI.Button nutBatTatAmThanh;
        [SerializeField] private TextMeshProUGUI textNutAmThanh;
        [SerializeField] private UnityEngine.UI.Button nutBatTatNhacMenu;
        [SerializeField] private TextMeshProUGUI textNutNhacMenu;
        [SerializeField] private UnityEngine.UI.Button nutThoatGameMenu;

        [SerializeField] private GameObject panelTamDung;
        [SerializeField] private UnityEngine.UI.Button nutTiepTuc;
        [SerializeField] private UnityEngine.UI.Button nutChoiLaiKhiTamDung;
        [SerializeField] private UnityEngine.UI.Button nutAmThanhKhiTamDung;
        [SerializeField] private TextMeshProUGUI textAmThanhKhiTamDung;
        [SerializeField] private UnityEngine.UI.Button nutNhacKhiTamDung;
        [SerializeField] private TextMeshProUGUI textNhacKhiTamDung;
        [SerializeField] private UnityEngine.UI.Button nutThoatGameTamDung;

        [SerializeField] private GameObject panelKetThuc;
        [SerializeField] private TextMeshProUGUI textTieuDeKetThuc;
        [SerializeField] private TextMeshProUGUI textThongKeKetThuc;
        [SerializeField] private UnityEngine.UI.Button nutChoiLaiKetThuc;
        [SerializeField] private UnityEngine.UI.Button nutManKeTiep;

        // Sự kiện phát ngược về Controller (GameManager / SoldierController)
        public event Action OnBamBatDau;
        public event Action OnBamChonMan1;
        public event Action OnBamChonMan2;
        public event Action OnBamTamDung;
        public event Action OnBamTiepTuc;
        public event Action OnBamChoiLai;
        public event Action OnBamManKeTiep;
        public event Action OnBamThoatGame;
        public event Action OnBamBatTatAmThanh;
        public event Action OnBamBatTatNhacNen;
        public event Action OnBamChinhFps;
        public event Action OnBamSanSangChienDau;
        public event Action OnBamTuDongNgam;
        public event Action OnBamDoiSung;
        public event Action OnBamNapDan;
        public event Action OnBamNemBom;
        public event Action<Vector2, float> OnDangKeoNgamBom;
        public event Action<Vector2, float> OnThaNemBomTheoNgam;
        public event Action OnHuyKeoNgamBom;
        public event Action OnBamDongHuongDan;

        private Coroutine _tweenHp;
        private Coroutine _tweenVienManHinh;
        private Coroutine _tweenThongBao;
        private float _tiLeHpHienThi = 1f;
        private string _nhanThoiDiemNgayDem = "BAN NGÀY";

        public WeaponInventoryUIView InventoryView => inventoryView;

        public TMP_FontAsset LayFontHienThiChinh()
        {
            if (textTenManChoi != null && textTenManChoi.font != null) return textTenManChoi.font;
            if (textWave != null && textWave.font != null) return textWave.font;
            if (textKillVaDiem != null && textKillVaDiem.font != null) return textKillVaDiem.font;
            return null;
        }

        public void GanThamChieuUI(
            UnityEngine.UI.Image hpFill, TextMeshProUGUI hpTxt, TextMeshProUGUI dongHoTxt, TextMeshProUGUI waveTxt,
            TextMeshProUGUI killTxt, TextMeshProUGUI tenManTxt, UnityEngine.UI.Button tamDungBtn,
            UnityEngine.UI.Button doiSungBtn, TextMeshProUGUI tenSungTxt, TextMeshProUGUI maSungTxt,
            UnityEngine.UI.Button bomBtn, UnityEngine.UI.Image bomCdImg, TextMeshProUGUI bomTxt,
            UnityEngine.UI.Image vienDoImg, RectTransform bannerRect, TextMeshProUGUI bannerTxt,
            GameObject playLayer, GameObject menuPanel, RectTransform menuTitleRect,
            UnityEngine.UI.Button playBtn, UnityEngine.UI.Button lv1Btn, UnityEngine.UI.Button lv2Btn,
            UnityEngine.UI.Button audioBtn, TextMeshProUGUI audioTxt,
            GameObject pausePanel, UnityEngine.UI.Button resumeBtn, UnityEngine.UI.Button pauseRestartBtn,
            UnityEngine.UI.Button pauseAudioBtn, TextMeshProUGUI pauseAudioTxt,
            GameObject endPanel, TextMeshProUGUI endTitleTxt, TextMeshProUGUI endStatsTxt,
            UnityEngine.UI.Button endRestartBtn, UnityEngine.UI.Button endNextBtn)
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
            UnityEngine.UI.Button menuMusicBtn, TextMeshProUGUI menuMusicTxt,
            UnityEngine.UI.Button pauseMusicBtn, TextMeshProUGUI pauseMusicTxt)
        {
            nutBatTatNhacMenu = menuMusicBtn;
            textNutNhacMenu = menuMusicTxt;
            nutNhacKhiTamDung = pauseMusicBtn;
            textNhacKhiTamDung = pauseMusicTxt;
        }

        public void GanThamChieuDanVaTheLuc(
            TextMeshProUGUI danTxt,
            UnityEngine.UI.Image napDanFill,
            UnityEngine.UI.Button napDanBtn,
            UnityEngine.UI.Image theLucFill)
        {
            textDan = danTxt;
            thanhNapDanFill = napDanFill;
            nutNapDan = napDanBtn;
            thanhTheLucFill = theLucFill;
        }

        public void GanThamChieuBomVaHuongDan(
            BombThrowButton bomKeoBtn,
            GameObject canhBaoBomGo,
            TextMeshProUGUI canhBaoBomTxt,
            GameObject huongDanPanel,
            UnityEngine.UI.Button dongHuongDanBtn)
        {
            nutNemBomKeo = bomKeoBtn;
            khungCanhBaoBom = canhBaoBomGo;
            textCanhBaoBom = canhBaoBomTxt;
            panelHuongDan = huongDanPanel;
            nutDongHuongDan = dongHuongDanBtn;
        }

        public void GanThamChieuFpsChuanBiVaInventory(
            UnityEngine.UI.Button fpsMenuBtn,
            TextMeshProUGUI fpsMenuTxt,
            UnityEngine.UI.Button fpsPauseBtn,
            TextMeshProUGUI fpsPauseTxt,
            GameObject chuanBiGo,
            TextMeshProUGUI chuanBiTxt,
            UnityEngine.UI.Button chienDauBtn,
            WeaponInventoryUIView invView)
        {
            nutChinhFpsMenu = fpsMenuBtn;
            textFpsMenu = fpsMenuTxt;
            nutChinhFpsTamDung = fpsPauseBtn;
            textFpsTamDung = fpsPauseTxt;
            khungChuanBi = chuanBiGo;
            textChuanBi = chuanBiTxt;
            nutSanSangChienDau = chienDauBtn;
            inventoryView = invView;
        }

        public void GanIconSungHud(UnityEngine.UI.Image iconSung)
        {
            iconSungHud = iconSung;
        }

        public void GanThamChieuTuNgam(UnityEngine.UI.Button btn, UnityEngine.UI.Image bg, TextMeshProUGUI txt)
        {
            nutTuDongNgam = btn;
            nenNutTuDongNgam = bg;
            textTuDongNgam = txt;
        }

        public void GanThamChieuNutThoat(UnityEngine.UI.Button thoatMenuBtn, UnityEngine.UI.Button thoatTamDungBtn)
        {
            nutThoatGameMenu = thoatMenuBtn;
            nutThoatGameTamDung = thoatTamDungBtn;
        }

        private void Awake()
        {
            if (vienDoBiThuong != null)
            {
                Color c = ZombieWarPalette.DamageVignette;
                c.a = 0f;
                vienDoBiThuong.color = c;
            }

            if (khungThongBaoWave != null)
                khungThongBaoWave.gameObject.SetActive(false);
            if (khungCanhBaoBom != null)
                khungCanhBaoBom.SetActive(false);
            if (panelHuongDan != null)
                panelHuongDan.SetActive(false);
            if (khungChuanBi != null)
                khungChuanBi.SetActive(false);

            GanSuKienNutBam();
        }

        private void GanSuKienNutBam()
        {
            if (nutDoiSung != null) nutDoiSung.onClick.AddListener(() => OnBamDoiSung?.Invoke());
            if (nutNapDan != null) nutNapDan.onClick.AddListener(() => OnBamNapDan?.Invoke());
            if (nutNemBomKeo != null)
            {
                nutNemBomKeo.OnBamNemNhanh += () => OnBamNemBom?.Invoke();
                nutNemBomKeo.OnDangKeoNgam += (h, l) => OnDangKeoNgamBom?.Invoke(h, l);
                nutNemBomKeo.OnThaNemTheoNgam += (h, l) => OnThaNemBomTheoNgam?.Invoke(h, l);
                nutNemBomKeo.OnHuyKeoNgam += () => OnHuyKeoNgamBom?.Invoke();
            }
            else if (nutNemBom != null)
            {
                nutNemBom.onClick.AddListener(() => OnBamNemBom?.Invoke());
            }
            if (nutDongHuongDan != null) nutDongHuongDan.onClick.AddListener(() => OnBamDongHuongDan?.Invoke());
            if (nutTamDung != null) nutTamDung.onClick.AddListener(() => OnBamTamDung?.Invoke());
            if (nutBatDauChoi != null) nutBatDauChoi.onClick.AddListener(() => OnBamBatDau?.Invoke());
            if (nutChonMan1 != null) nutChonMan1.onClick.AddListener(() => OnBamChonMan1?.Invoke());
            if (nutChonMan2 != null) nutChonMan2.onClick.AddListener(() => OnBamChonMan2?.Invoke());
            if (nutBatTatAmThanh != null) nutBatTatAmThanh.onClick.AddListener(() => OnBamBatTatAmThanh?.Invoke());
            if (nutBatTatNhacMenu != null) nutBatTatNhacMenu.onClick.AddListener(() => OnBamBatTatNhacNen?.Invoke());
            if (nutThoatGameMenu != null) nutThoatGameMenu.onClick.AddListener(() => OnBamThoatGame?.Invoke());
            if (nutThoatGameTamDung != null) nutThoatGameTamDung.onClick.AddListener(() => OnBamThoatGame?.Invoke());
            if (nutChinhFpsMenu != null) nutChinhFpsMenu.onClick.AddListener(() => OnBamChinhFps?.Invoke());
            if (nutChinhFpsTamDung != null) nutChinhFpsTamDung.onClick.AddListener(() => OnBamChinhFps?.Invoke());
            if (nutSanSangChienDau != null) nutSanSangChienDau.onClick.AddListener(() => OnBamSanSangChienDau?.Invoke());
            if (nutTuDongNgam != null) nutTuDongNgam.onClick.AddListener(() => OnBamTuDongNgam?.Invoke());
            if (nutTiepTuc != null) nutTiepTuc.onClick.AddListener(() => OnBamTiepTuc?.Invoke());
            if (nutChoiLaiKhiTamDung != null) nutChoiLaiKhiTamDung.onClick.AddListener(() => OnBamChoiLai?.Invoke());
            if (nutAmThanhKhiTamDung != null) nutAmThanhKhiTamDung.onClick.AddListener(() => OnBamBatTatAmThanh?.Invoke());
            if (nutNhacKhiTamDung != null) nutNhacKhiTamDung.onClick.AddListener(() => OnBamBatTatNhacNen?.Invoke());
            if (nutChoiLaiKetThuc != null) nutChoiLaiKetThuc.onClick.AddListener(() => OnBamChoiLai?.Invoke());
            if (nutManKeTiep != null) nutManKeTiep.onClick.AddListener(() => OnBamManKeTiep?.Invoke());
        }

        public void HienThiHuongDan(bool hien)
        {
            if (panelHuongDan != null)
                panelHuongDan.SetActive(hien);
            if (hien && panelMenuChinh != null)
                panelMenuChinh.SetActive(false);
        }

        public void CapNhatCanhBaoBomNo(bool trongVungNguyHiem, float thoiGianConLai)
        {
            if (khungCanhBaoBom != null)
                khungCanhBaoBom.SetActive(trongVungNguyHiem);
            if (trongVungNguyHiem && textCanhBaoBom != null)
            {
                textCanhBaoBom.text = $"NGUY HIỂM — CHẠY KHỎI VÙNG BOM NỔ! ({thoiGianConLai:F1}s)";
                float nhay = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 16f);
                textCanhBaoBom.color = Color.Lerp(ZombieWarPalette.BloodHoverRed, ZombieWarPalette.TextPrimary, nhay * 0.45f);
            }
        }

        public void HienThiTenManChoi(string tenMan)
        {
            if (textTenManChoi != null)
                textTenManChoi.text = tenMan;
        }

        public void DatLaiNutBomKhiTamDung()
        {
            nutNemBomKeo?.HuyThaoTac();
        }

        public void HienThiTrangThai(TrangThaiGame trangThai, GameModel model)
        {
            bool hienHud = trangThai == TrangThaiGame.DangChoi || trangThai == TrangThaiGame.ChuanBi || trangThai == TrangThaiGame.TamDung;
            if (lopHudKhiChoi != null)
                lopHudKhiChoi.SetActive(hienHud);
            if (panelMenuChinh != null)
                panelMenuChinh.SetActive(trangThai == TrangThaiGame.SanSang);
            if (panelTamDung != null)
            {
                bool dangTamDung = trangThai == TrangThaiGame.TamDung;
                panelTamDung.SetActive(dangTamDung);
                if (dangTamDung)
                    panelTamDung.transform.SetAsLastSibling();
            }
            if (khungChuanBi != null)
                khungChuanBi.SetActive(trangThai == TrangThaiGame.ChuanBi);
            if (trangThai != TrangThaiGame.SanSang && panelHuongDan != null)
                panelHuongDan.SetActive(false);
            if (trangThai != TrangThaiGame.DangChoi && khungCanhBaoBom != null)
                khungCanhBaoBom.SetActive(false);
            if (trangThai != TrangThaiGame.ChuanBi && inventoryView != null)
                inventoryView.HienThiKhoVuKhi(false);

            bool daKetThuc = trangThai == TrangThaiGame.ChienThang || trangThai == TrangThaiGame.ThatBai;
            if (panelKetThuc != null)
                panelKetThuc.SetActive(daKetThuc);

            if (daKetThuc && model != null)
            {
                bool thang = trangThai == TrangThaiGame.ChienThang;
                if (textTieuDeKetThuc != null)
                {
                    textTieuDeKetThuc.text = thang ? "CHIẾN THẮNG" : "THẤT BẠI";
                    textTieuDeKetThuc.color = thang ? ZombieWarPalette.HealthGreen : ZombieWarPalette.DangerRed;
                }
                if (textThongKeKetThuc != null)
                {
                    int giaySong = Mathf.RoundToInt(model.ThoiGianDaChoi);
                    textThongKeKetThuc.text = $"SINH TỒN {giaySong / 60:00}:{giaySong % 60:00}   |   HẠ GỤC {model.SoKill}   |   ĐIỂM {model.Score}";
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
                        pos.x = hienNutKeTiep ? -150f : 0f;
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
                textWave.text = $"ĐỢT {waveHienTai}/6 • {_nhanThoiDiemNgayDem}";
        }

        public void CapNhatThoiDiemNgayDem(string nhanThoiDiem, int waveHienTai)
        {
            _nhanThoiDiemNgayDem = nhanThoiDiem;
            if (textWave != null)
            {
                textWave.text = $"ĐỢT {waveHienTai}/6 • {_nhanThoiDiemNgayDem}";
                textWave.color = nhanThoiDiem == "BAN ĐÊM"
                    ? new Color(1.0f, 0.34f, 0.34f, 1f)
                    : ZombieWarPalette.AccentAmber;
            }
        }

        public void CapNhatDemNguocChuanBi(float giayConLai)
        {
            int g = Mathf.CeilToInt(Mathf.Max(0f, giayConLai));
            if (textDongHo != null)
                textDongHo.text = $"00:{g:00}";
            if (textWave != null)
            {
                textWave.text = "CHUẨN BỊ SÚNG";
                textWave.color = new Color(0.28f, 0.96f, 0.56f, 1f);
            }
            if (textChuanBi != null)
                textChuanBi.text = $"ĐI VÀO VÙNG XANH CHỌN SÚNG  •  TỰ CHIẾN ĐẤU SAU {g}s";
        }

        public void CapNhatTrangThaiFps(int fps)
        {
            string nhan = $"FPS: {fps}";
            if (textFpsMenu != null) textFpsMenu.text = nhan;
            if (textFpsTamDung != null) textFpsTamDung.text = nhan;
        }

        public void CapNhatTrangThaiTuNgam(bool dangBat)
        {
            if (textTuDongNgam != null)
            {
                textTuDongNgam.text = dangBat ? "TỰ NGẮM: BẬT" : "TỰ NGẮM: TẮT";
                textTuDongNgam.color = dangBat ? ZombieWarPalette.TextPrimary : ZombieWarPalette.TextSecondary;
            }
            if (nenNutTuDongNgam != null)
            {
                nenNutTuDongNgam.color = dangBat
                    ? new Color(1.0f, 0.42f, 0.42f, 0.96f)
                    : new Color(0.72f, 0.72f, 0.72f, 0.88f);
            }
        }

        public void CapNhatKillVaDiem(int soKill, int score)
        {
            if (textKillVaDiem != null)
                textKillVaDiem.text = $"HẠ GỤC {soKill}  |  {score}";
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
            _tweenHp = StartCoroutine(Ease.Tween(0.24f, t =>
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
                // Thanh máu Bloodlines đã có sẵn họa tiết đỏ máu rách (Progress_Bar_Rectangle_full_v2):
                // giữ nguyên Color.white để đỏ máu sắc nét, tránh nhân màu xanh lá làm xỉn bùn!
                bool laSpriteDoSan = thanhMauFill.sprite != null && thanhMauFill.sprite.name.Contains("Progress_Bar");
                if (laSpriteDoSan)
                {
                    thanhMauFill.color = tiLe > 0.5f ? Color.white
                                       : (tiLe > 0.25f ? new Color(1f, 0.78f, 0.55f, 1f) : new Color(1f, 0.42f, 0.42f, 1f));
                }
                else
                {
                    thanhMauFill.color = tiLe > 0.5f ? ZombieWarPalette.HealthGreen
                                       : (tiLe > 0.25f ? ZombieWarPalette.HealthWarn : ZombieWarPalette.DangerRed);
                }
            }
            if (textMau != null)
            {
                textMau.text = $"HP {Mathf.CeilToInt(hpHienTai)} / {Mathf.CeilToInt(maxHp)}";
                textMau.color = tiLe <= 0.25f ? ZombieWarPalette.BloodHoverRed : ZombieWarPalette.TextPrimary;
            }
        }

        public void CapNhatTheLuc(float theLucHienTai, float maxTheLuc, bool dangChay)
        {
            if (thanhTheLucFill == null) return;
            float tiLe = maxTheLuc > 0.01f ? Mathf.Clamp01(theLucHienTai / maxTheLuc) : 1f;
            thanhTheLucFill.fillAmount = tiLe;
            thanhTheLucFill.color = dangChay ? ZombieWarPalette.StaminaActive : ZombieWarPalette.StaminaFill;
        }

        public void HienThiVienDoBiThuong()
        {
            ChayVienManHinh(ZombieWarPalette.DamageVignette, 0.36f);
        }

        public void HienThiHoiMau(float luongHoi)
        {
            ChayVienManHinh(ZombieWarPalette.HealVignette, 0.42f);
            HienThiThongBao($"+{Mathf.RoundToInt(luongHoi)} HP  •  HỘP CẤP CỨU", ZombieWarPalette.HealthGreen);
        }

        private void ChayVienManHinh(Color mauBatDau, float thoiLuong)
        {
            if (vienDoBiThuong == null) return;
            if (_tweenVienManHinh != null) StopCoroutine(_tweenVienManHinh);
            _tweenVienManHinh = StartCoroutine(Ease.Tween(thoiLuong, t =>
            {
                Color c = mauBatDau;
                c.a = Mathf.Lerp(mauBatDau.a, 0f, t);
                vienDoBiThuong.color = c;
            }, Ease.OutCubic, true));
        }

        public void CapNhatVuKhi(int chiSo, WeaponConfig vuKhi)
        {
            if (vuKhi == null) return;
            if (textTenSung != null) textTenSung.text = vuKhi.tenVuKhi;
            if (textMaSung != null) textMaSung.text = $"{chiSo + 1}/2  •  {vuKhi.loaiSung}  •  {vuKhi.NhanKhoiLuong}";
            if (iconSungHud != null && vuKhi.iconVuKhi != null)
            {
                iconSungHud.sprite = vuKhi.iconVuKhi;
                iconSungHud.color = Color.white;
                iconSungHud.preserveAspect = true;
            }
        }

        public void CapNhatDan(int danHienTai, int bangDanToiDa, bool dangNap, float tienDoNap01)
        {
            if (textDan != null)
            {
                if (dangNap)
                {
                    textDan.fontSize = 20f;
                    textDan.text = "ĐANG NẠP...";
                    textDan.color = ZombieWarPalette.AccentAmber;
                }
                else
                {
                    textDan.fontSize = 33f;
                    textDan.text = $"{danHienTai} / \u221E";
                    float tiLe = bangDanToiDa > 0 ? (float)danHienTai / bangDanToiDa : 1f;
                    textDan.color = tiLe <= 0.25f ? ZombieWarPalette.DangerRed : ZombieWarPalette.TextPrimary;
                }
            }

            if (thanhNapDanFill != null)
            {
                if (dangNap)
                {
                    thanhNapDanFill.fillAmount = Mathf.Clamp01(tienDoNap01);
                    thanhNapDanFill.color = ZombieWarPalette.AccentAmber;
                }
                else
                {
                    float tiLe = bangDanToiDa > 0 ? Mathf.Clamp01((float)danHienTai / bangDanToiDa) : 1f;
                    thanhNapDanFill.fillAmount = tiLe;
                    thanhNapDanFill.color = tiLe <= 0.25f ? ZombieWarPalette.DangerRed : ZombieWarPalette.TextPrimary;
                }
            }

            if (nutNapDan != null)
                nutNapDan.interactable = !dangNap && danHienTai < bangDanToiDa;
        }

        public void CapNhatHoiBom(float conLai, float tongThoiGian)
        {
            float tiLe = tongThoiGian > 0.01f ? Mathf.Clamp01(conLai / tongThoiGian) : 0f;
            bool sanSang = conLai <= 0.05f;
            if (anhHoiBomOverlay != null)
                anhHoiBomOverlay.fillAmount = tiLe;
            if (textTrangThaiBom != null && (nutNemBomKeo == null || !nutNemBomKeo.DangKeoNgam))
                textTrangThaiBom.text = !sanSang ? $"{conLai:F1}s" : "BOM";
            if (nutNemBom != null)
                nutNemBom.interactable = sanSang;
            if (nutNemBomKeo != null)
                nutNemBomKeo.DatTrangThaiSanSang(sanSang);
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
            _tweenThongBao = StartCoroutine(ChayHieuUngThongBao(1.55f, false));
        }

        /// <summary>
        /// Hiển thị thanh cảnh báo nhấp nháy khẩn cấp kéo dài 3 giây khớp hoàn toàn với tiếng còi báo động zombie tăng trưởng.
        /// </summary>
        public void HienThiCanhBaoDotTangTruong(string noiDung, float thoiLuongGiay = 3.0f)
        {
            if (khungThongBaoWave == null || textThongBaoWave == null) return;
            textThongBaoWave.text = noiDung;
            textThongBaoWave.color = ZombieWarPalette.BloodHoverRed;
            if (_tweenThongBao != null) StopCoroutine(_tweenThongBao);
            _tweenThongBao = StartCoroutine(ChayHieuUngThongBao(thoiLuongGiay, true));
        }

        private IEnumerator ChayHieuUngThongBao(float thoiGianGiu, bool nhapNhayKhanCap)
        {
            khungThongBaoWave.gameObject.SetActive(true);
            yield return Ease.Tween(0.20f, t => khungThongBaoWave.localScale = Vector3.one * Mathf.Lerp(0.92f, 1.02f, t), Ease.OutCubic, true);

            if (nhapNhayKhanCap)
            {
                float daChay = 0f;
                float tongGiu = Mathf.Max(0.4f, thoiGianGiu - 0.38f);
                while (daChay < tongGiu)
                {
                    daChay += Time.unscaledDeltaTime;
                    float nhay = 0.5f + 0.5f * Mathf.Sin(daChay * 14f);
                    if (textThongBaoWave != null)
                        textThongBaoWave.color = Color.Lerp(ZombieWarPalette.BloodHoverRed, ZombieWarPalette.TextPrimary, nhay * 0.55f);
                    khungThongBaoWave.localScale = Vector3.one * (1.0f + 0.03f * nhay);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSecondsRealtime(thoiGianGiu);
            }

            yield return Ease.Tween(0.18f, t => khungThongBaoWave.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, t), Ease.OutCubic, true);
            khungThongBaoWave.gameObject.SetActive(false);
        }
    }
}
