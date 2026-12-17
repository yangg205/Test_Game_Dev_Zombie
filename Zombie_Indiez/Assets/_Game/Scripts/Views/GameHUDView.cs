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
    /// [MVC - VIEW] Giao diện HUD & Menu theo phong cách Basic Tactical tối giản, đồng bộ 1 font chữ & màu sắc tinh gọn.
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
        [SerializeField] private TextMeshProUGUI textTenSung;
        [SerializeField] private TextMeshProUGUI textMaSung;
        [SerializeField] private TextMeshProUGUI textDan;
        [SerializeField] private UnityEngine.UI.Image thanhNapDanFill;
        [SerializeField] private UnityEngine.UI.Button nutNapDan;
        [SerializeField] private UnityEngine.UI.Button nutNemBom;
        [SerializeField] private UnityEngine.UI.Image anhHoiBomOverlay;
        [SerializeField] private TextMeshProUGUI textTrangThaiBom;

        [Header("Hiệu ứng phản hồi trên màn hình")]
        [SerializeField] private UnityEngine.UI.Image vienDoBiThuong;
        [SerializeField] private RectTransform khungThongBaoWave;
        [SerializeField] private TextMeshProUGUI textThongBaoWave;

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

        [SerializeField] private GameObject panelTamDung;
        [SerializeField] private UnityEngine.UI.Button nutTiepTuc;
        [SerializeField] private UnityEngine.UI.Button nutChoiLaiKhiTamDung;
        [SerializeField] private UnityEngine.UI.Button nutAmThanhKhiTamDung;
        [SerializeField] private TextMeshProUGUI textAmThanhKhiTamDung;
        [SerializeField] private UnityEngine.UI.Button nutNhacKhiTamDung;
        [SerializeField] private TextMeshProUGUI textNhacKhiTamDung;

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
        public event Action OnBamBatTatAmThanh;
        public event Action OnBamBatTatNhacNen;
        public event Action OnBamDoiSung;
        public event Action OnBamNapDan;
        public event Action OnBamNemBom;

        private Coroutine _tweenHp;
        private Coroutine _tweenVienManHinh;
        private Coroutine _tweenThongBao;
        private float _tiLeHpHienThi = 1f;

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

            GanSuKienNutBam();
        }

        private void GanSuKienNutBam()
        {
            if (nutDoiSung != null) nutDoiSung.onClick.AddListener(() => OnBamDoiSung?.Invoke());
            if (nutNapDan != null) nutNapDan.onClick.AddListener(() => OnBamNapDan?.Invoke());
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
                textWave.text = $"ĐỢT {waveHienTai} / 6";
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
                thanhMauFill.color = tiLe > 0.5f ? ZombieWarPalette.HealthGreen
                                   : (tiLe > 0.25f ? ZombieWarPalette.HealthWarn : ZombieWarPalette.DangerRed);
            }
            if (textMau != null)
                textMau.text = $"HP {Mathf.CeilToInt(hpHienTai)} / {Mathf.CeilToInt(maxHp)}";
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
            if (textMaSung != null) textMaSung.text = $"{chiSo + 1}/2  •  {vuKhi.loaiSung}";
        }

        public void CapNhatDan(int danHienTai, int bangDanToiDa, bool dangNap, float tienDoNap01)
        {
            if (textDan != null)
            {
                if (dangNap)
                {
                    textDan.fontSize = 17f;
                    textDan.text = "ĐANG NẠP...";
                    textDan.color = ZombieWarPalette.AccentAmber;
                }
                else
                {
                    textDan.fontSize = 25f;
                    textDan.text = $"{danHienTai} / {bangDanToiDa}";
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
            if (anhHoiBomOverlay != null)
                anhHoiBomOverlay.fillAmount = tiLe;
            if (textTrangThaiBom != null)
                textTrangThaiBom.text = conLai > 0.05f ? $"{conLai:F1}s" : "BOM";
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
            yield return Ease.Tween(0.22f, t => khungThongBaoWave.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, t), Ease.OutCubic, true);
            yield return new WaitForSecondsRealtime(1.55f);
            yield return Ease.Tween(0.18f, t => khungThongBaoWave.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, t), Ease.OutCubic, true);
            khungThongBaoWave.gameObject.SetActive(false);
        }
    }
}
