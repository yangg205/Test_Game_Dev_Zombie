using UnityEngine;
using UnityEngine.SceneManagement;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.Controllers
{
    public enum CheDoFps
    {
        Fps60 = 60,
        Fps90 = 90
    }

    /// <summary>
    /// [MVC - CONTROLLER TRUNG TÂM] GameManager thay thế GameSystems/GameLoop.
    /// Quản lý vòng đời trận đấu, kết nối GameModel <-> GameHUDView <-> SoldierController <-> ZombieSpawnerController.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string KeyFpsPrefs = "ZW_TargetFps";

        public static GameManager Instance { get; private set; }

        [Header("Hiệu năng khung hình (60 / 90 FPS cho iOS & Android)")]
        [Tooltip("Mức khung hình mục tiêu mặc định: 90 FPS (tự rơi về 60 FPS êm trên màn 60Hz) hoặc 60 FPS tiết kiệm pin")]
        [SerializeField] private CheDoFps mucFpsMacDinh = CheDoFps.Fps90;

        [Header("Dữ liệu trận đấu (MVC - Model)")]
        [Tooltip("Toàn bộ cấu hình màn chơi & trạng thái trận đấu")]
        [SerializeField] private GameModel gameModel = new GameModel();

        [Header("Liên kết MVC trong Scene")]
        [Tooltip("Giao diện HUD & Menu chính (View)")]
        [SerializeField] private GameHUDView hudView;

        [Tooltip("Bộ điều khiển người lính (Controller)")]
        [SerializeField] private SoldierController soldierController;

        [Tooltip("Bộ điều khiển sinh zombie (Controller)")]
        [SerializeField] private ZombieSpawnerController spawnerController;

        [Tooltip("Camera quay 3D sống động khi ở màn hình Menu")]
        [SerializeField] private MenuOrbitCamera menuOrbitCamera;

        private int _giayHienThiCu = -1;
        private int _waveHienThiCu = -1;
        private float _deltaTimeMuot = 1f / 90f;

        public GameModel Model => gameModel;
        public TrangThaiGame TrangThaiHienTai => gameModel.TrangThai;
        public CheDoFps CheDoFpsHienTai { get; private set; } = CheDoFps.Fps90;
        public float FpsHienTai => _deltaTimeMuot > 0.0001f ? (1f / _deltaTimeMuot) : (float)CheDoFpsHienTai;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            CauHinhHieuNangMobile();
            gameModel.DatLaiTrangThaiBanDau();
        }

        private void CauHinhHieuNangMobile()
        {
            // Đẩy game lên 90 FPS (hoặc 60 FPS nếu người chơi đã chọn tiết kiệm pin),
            // mở khóa giới hạn 30 FPS mặc định trên iOS & Android và không đẩy lên 120 FPS gây nóng máy.
            int daLuu = PlayerPrefs.GetInt(KeyFpsPrefs, (int)mucFpsMacDinh);
            CheDoFps cheDo = daLuu == (int)CheDoFps.Fps60 ? CheDoFps.Fps60 : CheDoFps.Fps90;
            DatMucFps(cheDo, false);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        /// <summary>
        /// Chuyển đổi trực tiếp mục tiêu khung hình giữa 60 FPS và 90 FPS (0 vSync, mượt trên cả iOS & Android).
        /// </summary>
        public void DatMucFps(CheDoFps cheDo, bool luuCauHinh = true)
        {
            CheDoFpsHienTai = cheDo;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = (int)cheDo;
            _deltaTimeMuot = 1f / (int)cheDo;

            if (luuCauHinh)
                PlayerPrefs.SetInt(KeyFpsPrefs, (int)cheDo);
        }

        public CheDoFps ChuyenDoiFps60Va90()
        {
            CheDoFps moi = CheDoFpsHienTai == CheDoFps.Fps90 ? CheDoFps.Fps60 : CheDoFps.Fps90;
            DatMucFps(moi, true);
            return moi;
        }

        private void Start()
        {
            if (hudView == null) hudView = FindAnyObjectByType<GameHUDView>();
            if (soldierController == null) soldierController = FindAnyObjectByType<SoldierController>();
            if (spawnerController == null) spawnerController = FindAnyObjectByType<ZombieSpawnerController>();
            if (menuOrbitCamera == null) menuOrbitCamera = FindAnyObjectByType<MenuOrbitCamera>();

            DangKySuKienMVC();
            DongBoHienThiBanDau();

            if (gameModel.tuDongBatDau)
                BatDauTranDau();
        }

        private void OnDestroy()
        {
            HuyDangKySuKienMVC();
            if (Instance == this)
                Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            // Đo mượt FPS thực tế (không cấp phát rác GC)
            float dtUnscaled = Time.unscaledDeltaTime;
            if (dtUnscaled > 0.0005f && dtUnscaled < 0.5f)
                _deltaTimeMuot += (dtUnscaled - _deltaTimeMuot) * 0.1f;

            if (gameModel.TrangThai != TrangThaiGame.DangChoi)
                return;

            bool hetGioThang = gameModel.CapNhatThoiGian(Time.deltaTime);

            // Chỉ cập nhật text đồng hồ khi số giây nguyên hoặc đợt thay đổi (giảm 98% rác GC & rebuild Canvas!)
            int giayNguyen = Mathf.FloorToInt(gameModel.ThoiGianConLai);
            int waveHienTai = gameModel.WaveHienTai;
            if (hudView != null && (giayNguyen != _giayHienThiCu || waveHienTai != _waveHienThiCu))
            {
                _giayHienThiCu = giayNguyen;
                _waveHienThiCu = waveHienTai;
                hudView.CapNhatDongHoVaWave(gameModel.ThoiGianConLai, waveHienTai);
            }

            if (hetGioThang)
                KetThucThang();
        }

        public void CauHinhManChoi(int chiSo, string tenHienThi, float thoiLuong, string sceneKeTiep)
        {
            gameModel.CauHinhManChoi(chiSo, tenHienThi, thoiLuong, sceneKeTiep);
        }

        public void GanLienKetScene(
            GameHUDView view,
            SoldierController soldier,
            ZombieSpawnerController spawner,
            MenuOrbitCamera menuCam)
        {
            hudView = view;
            soldierController = soldier;
            spawnerController = spawner;
            menuOrbitCamera = menuCam;
        }

        private void DangKySuKienMVC()
        {
            // Model -> Controller -> View
            gameModel.OnTrangThaiThayDoi += XuLyTrangThaiThayDoi;
            gameModel.OnWaveThayDoi += XuLyWaveThayDoi;
            gameModel.OnKillVaDiemThayDoi += XuLyKillVaDiemThayDoi;

            if (soldierController != null)
            {
                soldierController.Model.OnHpThayDoi += XuLyHpThayDoi;
                soldierController.Model.OnBiThuong += XuLyNguoiLinhBiThuong;
                soldierController.Model.OnHoiMau += XuLyNguoiLinhHoiMau;
                soldierController.Model.OnDoiSung += XuLyDoiSung;
                soldierController.Model.OnDanThayDoi += XuLyDanThayDoi;
                soldierController.Model.OnTheLucThayDoi += XuLyTheLucThayDoi;
                soldierController.Model.OnHoiBomThayDoi += XuLyHoiBomThayDoi;
            }

            if (spawnerController != null)
                spawnerController.OnBossXuatHien += XuLyBossXuatHien;

            // View (nút bấm) -> Controller
            if (hudView != null)
            {
                hudView.OnBamBatDau += BatDauTranDau;
                hudView.OnBamChonMan1 += ChonMan1;
                hudView.OnBamChonMan2 += ChonMan2;
                hudView.OnBamTamDung += ChuyenTamDung;
                hudView.OnBamTiepTuc += ChuyenTamDung;
                hudView.OnBamChoiLai += ChoiLaiMan;
                hudView.OnBamManKeTiep += ChuyenManKeTiep;
                hudView.OnBamBatTatAmThanh += BatTatAmThanh;
                hudView.OnBamBatTatNhacNen += BatTatNhacNen;
                hudView.OnBamDoiSung += XuLyBamDoiSung;
                hudView.OnBamNapDan += XuLyBamNapDan;
                hudView.OnBamNemBom += XuLyBamNemBom;
            }
        }

        private void HuyDangKySuKienMVC()
        {
            gameModel.OnTrangThaiThayDoi -= XuLyTrangThaiThayDoi;
            gameModel.OnWaveThayDoi -= XuLyWaveThayDoi;
            gameModel.OnKillVaDiemThayDoi -= XuLyKillVaDiemThayDoi;

            if (soldierController != null)
            {
                soldierController.Model.OnHpThayDoi -= XuLyHpThayDoi;
                soldierController.Model.OnBiThuong -= XuLyNguoiLinhBiThuong;
                soldierController.Model.OnHoiMau -= XuLyNguoiLinhHoiMau;
                soldierController.Model.OnDoiSung -= XuLyDoiSung;
                soldierController.Model.OnDanThayDoi -= XuLyDanThayDoi;
                soldierController.Model.OnTheLucThayDoi -= XuLyTheLucThayDoi;
                soldierController.Model.OnHoiBomThayDoi -= XuLyHoiBomThayDoi;
            }

            if (spawnerController != null)
                spawnerController.OnBossXuatHien -= XuLyBossXuatHien;

            if (hudView != null)
            {
                hudView.OnBamBatDau -= BatDauTranDau;
                hudView.OnBamChonMan1 -= ChonMan1;
                hudView.OnBamChonMan2 -= ChonMan2;
                hudView.OnBamTamDung -= ChuyenTamDung;
                hudView.OnBamTiepTuc -= ChuyenTamDung;
                hudView.OnBamChoiLai -= ChoiLaiMan;
                hudView.OnBamManKeTiep -= ChuyenManKeTiep;
                hudView.OnBamBatTatAmThanh -= BatTatAmThanh;
                hudView.OnBamBatTatNhacNen -= BatTatNhacNen;
                hudView.OnBamDoiSung -= XuLyBamDoiSung;
                hudView.OnBamNapDan -= XuLyBamNapDan;
                hudView.OnBamNemBom -= XuLyBamNemBom;
            }
        }

        private void DongBoHienThiBanDau()
        {
            if (hudView != null)
            {
                hudView.HienThiTenManChoi(gameModel.tenManChoi);
                hudView.CapNhatDongHoVaWave(gameModel.ThoiGianConLai, gameModel.WaveHienTai);
                hudView.CapNhatKillVaDiem(0, 0);
                hudView.HienThiTrangThai(gameModel.TrangThai, gameModel);
                if (SoundManager.Instance != null)
                {
                    hudView.CapNhatTrangThaiAmThanh(SoundManager.Instance.DangTatTieng);
                    hudView.CapNhatTrangThaiNhacNen(SoundManager.Instance.DangTatNhac);
                }
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.DatGiamAmTamDung(false);
                SoundManager.Instance.ChuyenCheDoNhac(
                    gameModel.TrangThai == TrangThaiGame.DangChoi ? CheDoNhac.ChienDau : CheDoNhac.Menu,
                    true);
            }

            if (soldierController != null && hudView != null)
            {
                hudView.CapNhatHp(soldierController.Model.HpHienTai, soldierController.Model.maxHp, false);
                hudView.CapNhatTheLuc(soldierController.Model.TheLucHienTai, soldierController.Model.theLucToiDa, soldierController.Model.DangChayNhanh);
                hudView.CapNhatVuKhi(soldierController.Model.ChiSoSungHienTai, soldierController.SungDangCam);
                hudView.CapNhatDan(soldierController.Model.DanHienTai, soldierController.Model.BangDanToiDa, soldierController.Model.DangNapDan, soldierController.Model.TienDoNapDan01);
                hudView.CapNhatHoiBom(soldierController.Model.ThoiGianHoiBomConLai, soldierController.Model.thoiGianHoiBom);
            }

            if (menuOrbitCamera != null)
                menuOrbitCamera.DatCheDoMenu(gameModel.TrangThai == TrangThaiGame.SanSang);
        }

        // ==================== HÀNH ĐỘNG ĐIỀU PHỐI TRẬN ĐẤU ====================

        public void BatDauTranDau()
        {
            if (gameModel.TrangThai == TrangThaiGame.DangChoi)
                return;

            SoundManager.Instance?.PhatClickUI();
            Time.timeScale = 1f;
            gameModel.DatLaiTrangThaiBanDau();
            gameModel.DatTrangThai(TrangThaiGame.DangChoi);
        }

        public void ChuyenTamDung()
        {
            SoundManager.Instance?.PhatClickUI();
            if (gameModel.TrangThai == TrangThaiGame.DangChoi)
            {
                Time.timeScale = 0f;
                gameModel.DatTrangThai(TrangThaiGame.TamDung);
            }
            else if (gameModel.TrangThai == TrangThaiGame.TamDung)
            {
                Time.timeScale = 1f;
                gameModel.DatTrangThai(TrangThaiGame.DangChoi);
            }
        }

        public void GhiNhanHaGuc(int diemThuong)
        {
            gameModel.CongKillVaDiem(diemThuong);
        }

        public void KetThucThang()
        {
            if (gameModel.TrangThai != TrangThaiGame.DangChoi) return;
            gameModel.DatTrangThai(TrangThaiGame.ChienThang);
        }

        public void KetThucThua()
        {
            if (gameModel.TrangThai != TrangThaiGame.DangChoi) return;
            gameModel.DatTrangThai(TrangThaiGame.ThatBai);
        }

        public void ChoiLaiMan()
        {
            SoundManager.Instance?.PhatClickUI();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ChuyenManKeTiep()
        {
            SoundManager.Instance?.PhatClickUI();
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(gameModel.tenSceneKeTiep))
                SceneManager.LoadScene(gameModel.tenSceneKeTiep);
            else
                ChoiLaiMan();
        }

        public void TaiSceneTheoTen(string tenScene)
        {
            SoundManager.Instance?.PhatClickUI();
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(tenScene))
                SceneManager.LoadScene(tenScene);
        }

        private void ChonMan1() => TaiSceneTheoTen("Level1_MilitaryOutpost");
        private void ChonMan2() => TaiSceneTheoTen("Level2_HillFortress");

        private void BatTatAmThanh()
        {
            if (SoundManager.Instance == null) return;
            bool dangTat = SoundManager.Instance.BatTatAmThanh();
            hudView?.CapNhatTrangThaiAmThanh(dangTat);
        }

        private void BatTatNhacNen()
        {
            if (SoundManager.Instance == null) return;
            bool dangTatNhac = SoundManager.Instance.BatTatNhacNen();
            hudView?.CapNhatTrangThaiNhacNen(dangTatNhac);
        }

        private void XuLyBamDoiSung() => soldierController?.DoiVuKhi();
        private void XuLyBamNapDan() => soldierController?.NapDanThuCong();
        private void XuLyBamNemBom() => soldierController?.NemBom();

        // ==================== CẬP NHẬT SANG VIEW ====================

        private void XuLyTrangThaiThayDoi(TrangThaiGame trangThai)
        {
            hudView?.HienThiTrangThai(trangThai, gameModel);

            if (menuOrbitCamera != null)
                menuOrbitCamera.DatCheDoMenu(trangThai == TrangThaiGame.SanSang);

            if (trangThai == TrangThaiGame.SanSang)
            {
                SoundManager.Instance?.DatGiamAmTamDung(false);
                SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.Menu);
            }
            else if (trangThai == TrangThaiGame.DangChoi)
            {
                SoundManager.Instance?.DatGiamAmTamDung(false);
                bool dangCaoTrao = gameModel.WaveHienTai >= 5;
                SoundManager.Instance?.ChuyenCheDoNhac(dangCaoTrao ? CheDoNhac.CaoTraoBoss : CheDoNhac.ChienDau);
                hudView?.HienThiThongBao("SINH TỒN 03:00 — ZOMBIE ĐANG ẬP ĐẾN!", ZombieWarPalette.AccentAmber);
                SoundManager.Instance?.PhatAmThanhMocQuanTrong();
            }
            else if (trangThai == TrangThaiGame.TamDung)
            {
                SoundManager.Instance?.DatGiamAmTamDung(true);
            }
            else if (trangThai == TrangThaiGame.ChienThang)
            {
                SoundManager.Instance?.DatGiamAmTamDung(false);
                SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.ChienThang);
                SoundManager.Instance?.PhatAmThanhMocQuanTrong();
            }
            else if (trangThai == TrangThaiGame.ThatBai)
            {
                SoundManager.Instance?.DatGiamAmTamDung(false);
                SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.ThatBai);
            }
        }

        private void XuLyWaveThayDoi(int waveMoi)
        {
            hudView?.HienThiThongBao($"ĐỢT {waveMoi}/6 — ZOMBIE NGÀY CÀNG ĐÔNG!", ZombieWarPalette.AccentAmber);
            SoundManager.Instance?.PhatAmThanhMocQuanTrong();
            if (waveMoi >= 5)
                SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.CaoTraoBoss);
        }

        private void XuLyKillVaDiemThayDoi(int soKill, int score)
        {
            hudView?.CapNhatKillVaDiem(soKill, score);
        }

        private void XuLyHpThayDoi(float hpHienTai, float maxHp)
        {
            hudView?.CapNhatHp(hpHienTai, maxHp, true);
        }

        private void XuLyNguoiLinhBiThuong(float satThuong)
        {
            hudView?.HienThiVienDoBiThuong();
        }

        private void XuLyNguoiLinhHoiMau(float luongHoi)
        {
            hudView?.HienThiHoiMau(luongHoi);
        }

        private void XuLyDoiSung(int chiSo, WeaponConfig vuKhi)
        {
            hudView?.CapNhatVuKhi(chiSo, vuKhi);
        }

        private void XuLyDanThayDoi(int danHienTai, int bangDanToiDa, bool dangNap, float tienDoNap01)
        {
            hudView?.CapNhatDan(danHienTai, bangDanToiDa, dangNap, tienDoNap01);
        }

        private void XuLyTheLucThayDoi(float theLuc, float maxTheLuc, bool dangChay)
        {
            hudView?.CapNhatTheLuc(theLuc, maxTheLuc, dangChay);
        }

        private void XuLyHoiBomThayDoi(float conLai, float tongThoiGian)
        {
            hudView?.CapNhatHoiBom(conLai, tongThoiGian);
        }

        private void XuLyBossXuatHien(string thongBao)
        {
            hudView?.HienThiThongBao(thongBao, ZombieWarPalette.DangerRed);
            SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.CaoTraoBoss);
        }
    }
}
