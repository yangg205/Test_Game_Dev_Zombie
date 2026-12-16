using UnityEngine;
using UnityEngine.SceneManagement;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER TRUNG TÂM] GameManager thay thế GameSystems/GameLoop.
    /// Quản lý vòng đời trận đấu, kết nối GameModel <-> GameHUDView <-> SoldierController <-> ZombieSpawnerController.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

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

        public GameModel Model => gameModel;
        public TrangThaiGame TrangThaiHienTai => gameModel.TrangThai;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            gameModel.DatLaiTrangThaiBanDau();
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
            if (gameModel.TrangThai != TrangThaiGame.DangChoi)
                return;

            bool hetGioThang = gameModel.CapNhatThoiGian(Time.deltaTime);

            if (hudView != null)
                hudView.CapNhatDongHoVaWave(gameModel.ThoiGianConLai, gameModel.WaveHienTai);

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
                soldierController.Model.OnDoiSung += XuLyDoiSung;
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
                soldierController.Model.OnDoiSung -= XuLyDoiSung;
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
                hudView.CapNhatVuKhi(soldierController.Model.ChiSoSungHienTai, soldierController.SungDangCam);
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

        private void XuLyDoiSung(int chiSo, WeaponConfig vuKhi)
        {
            hudView?.CapNhatVuKhi(chiSo, vuKhi);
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
