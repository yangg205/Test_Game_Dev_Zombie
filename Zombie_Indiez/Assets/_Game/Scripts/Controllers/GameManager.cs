using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.Controllers
{
    public enum CheDoFps
    {
        Fps30 = 30,
        Fps45 = 45,
        Fps60 = 60
    }

    /// <summary>
    /// Điều phối trung tâm vòng đời trận đấu.
    /// Quản lý vòng đời trận đấu (Menu -> Hướng dẫn -> Chuẩn bị 30s chọn súng -> Chiến đấu Sáng/Tối -> Kết thúc),
    /// kết nối GameModel <-> GameHUDView <-> SoldierController <-> ZombieSpawnerController <-> DayNightCycleController <-> ArmoryZoneController.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string KeyFpsPrefs = "ZW_TargetFps";

        public static GameManager Instance { get; private set; }

        [Header("Hiệu năng khung hình (30 / 45 / 60 FPS cho iOS & Android)")]
        [Tooltip("Mức khung hình mục tiêu mặc định: 60 FPS (có thể chỉnh 30 / 45 / 60 ở Menu & lúc Tạm dừng)")]
        [SerializeField] private CheDoFps mucFpsMacDinh = CheDoFps.Fps60;

        [Header("Dữ liệu trận đấu")]
        [Tooltip("Toàn bộ cấu hình màn chơi & trạng thái trận đấu")]
        [SerializeField] private GameModel gameModel = new GameModel();

        [Header("Liên kết trong Scene")]
        [Tooltip("Giao diện HUD & Menu chính (View)")]
        [SerializeField] private GameHUDView hudView;

        [Tooltip("Bộ điều khiển người lính (Controller)")]
        [SerializeField] private SoldierController soldierController;

        [Tooltip("Bộ điều khiển sinh zombie (Controller)")]
        [SerializeField] private ZombieSpawnerController spawnerController;

        [Tooltip("Camera quay 3D sống động khi ở màn hình Menu")]
        [SerializeField] private MenuOrbitCamera menuOrbitCamera;

        private int _giayHienThiCu = -1;
        private int _giayChuanBiCu = -1;
        private int _waveHienThiCu = -1;
        private float _deltaTimeMuot = 1f / 60f;
        private TrangThaiGame _trangThaiTruocTamDung = TrangThaiGame.DangChoi;
        private bool _dangTiepTucTuTamDung;
        private bool _dangChuyenScene;
        private float _thoiDiemCoiBaoDongCuoi = -20f;

        public GameModel Model => gameModel;
        public TrangThaiGame TrangThaiHienTai => gameModel.TrangThai;
        public CheDoFps CheDoFpsHienTai { get; private set; } = CheDoFps.Fps60;
        public float FpsHienTai => _deltaTimeMuot > 0.0001f ? (1f / _deltaTimeMuot) : (float)CheDoFpsHienTai;
        public bool DaYeuCauThoatGame { get; private set; }
        public bool ChanThoatKhiChayTest { get; set; }

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            CauHinhHieuNangMobile();
            gameModel.DatLaiTrangThaiBanDau();
        }

        private void CauHinhHieuNangMobile()
        {
            // Hỗ trợ chuẩn 3 mức 30 / 45 / 60 FPS giúp cân bằng độ mượt & pin trên iPhone/Android
            int daLuu = PlayerPrefs.GetInt(KeyFpsPrefs, (int)mucFpsMacDinh);
            CheDoFps cheDo = daLuu == (int)CheDoFps.Fps30 ? CheDoFps.Fps30
                           : (daLuu == (int)CheDoFps.Fps45 ? CheDoFps.Fps45 : CheDoFps.Fps60);
            DatMucFps(cheDo, false);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        /// <summary>
        /// Đặt trực tiếp mục tiêu khung hình 30 / 45 / 60 FPS (0 vSync) và cập nhật nhãn Menu + Tạm dừng.
        /// </summary>
        public void DatMucFps(CheDoFps cheDo, bool luuCauHinh = true)
        {
            CheDoFpsHienTai = cheDo;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = (int)cheDo;
            _deltaTimeMuot = 1f / (int)cheDo;

            if (luuCauHinh)
                PlayerPrefs.SetInt(KeyFpsPrefs, (int)cheDo);

            hudView?.CapNhatTrangThaiFps((int)cheDo);
        }

        public CheDoFps ChuyenDoiFps30_45_60()
        {
            CheDoFps moi = CheDoFpsHienTai == CheDoFps.Fps30 ? CheDoFps.Fps45
                         : (CheDoFpsHienTai == CheDoFps.Fps45 ? CheDoFps.Fps60 : CheDoFps.Fps30);
            SoundManager.Instance?.PhatClickUI();
            DatMucFps(moi, true);
            return moi;
        }

        private void Start()
        {
            if (hudView == null) hudView = FindAnyObjectByType<GameHUDView>();
            if (soldierController == null) soldierController = FindAnyObjectByType<SoldierController>();
            if (spawnerController == null) spawnerController = FindAnyObjectByType<ZombieSpawnerController>();
            if (menuOrbitCamera == null) menuOrbitCamera = FindAnyObjectByType<MenuOrbitCamera>();

            DangKySuKien();
            DongBoHienThiBanDau();

            if (gameModel.tuDongBatDau)
                BatDauTranDau();
        }

        private void OnDestroy()
        {
            HuyDangKySuKien();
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

            // Phím tắt Pause / Tiếp tục (Escape hoặc P trên PC, nút Back trên Android)
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
            {
                if (gameModel.TrangThai == TrangThaiGame.DangChoi || gameModel.TrangThai == TrangThaiGame.ChuanBi)
                    TamDung();
                else if (gameModel.TrangThai == TrangThaiGame.TamDung)
                    TiepTuc();
            }

            // Giai đoạn Chuẩn bị 30 giây chọn súng: đếm ngược và tự động bắt đầu chiến đấu khi hết giờ
            if (gameModel.TrangThai == TrangThaiGame.ChuanBi)
            {
                bool hetGioChuanBi = gameModel.CapNhatThoiGianChuanBi(Time.deltaTime);
                int giayChuanBi = Mathf.CeilToInt(gameModel.ThoiGianChuanBiConLai);
                if (hudView != null && giayChuanBi != _giayChuanBiCu)
                {
                    _giayChuanBiCu = giayChuanBi;
                    hudView.CapNhatDemNguocChuanBi(gameModel.ThoiGianChuanBiConLai);
                }
                if (hetGioChuanBi)
                    BatDauTranDau();
                return;
            }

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

        private void DangKySuKien()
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
                soldierController.OnCanhBaoVungBomThayDoi += XuLyCanhBaoVungBom;
                soldierController.OnKhoTrangBiThayDoi += XuLyKhoTrangBiThayDoi;
            }

            if (spawnerController != null)
                spawnerController.OnBossXuatHien += XuLyBossXuatHien;

            if (DayNightCycleController.Instance != null)
            {
                DayNightCycleController.Instance.OnBatDauBanDem += XuLyBatDauBanDem;
                DayNightCycleController.Instance.OnThoiDiemThayDoi += XuLyThoiDiemNgayDemThayDoi;
            }

            if (ArmoryZoneController.Instance != null)
                ArmoryZoneController.Instance.OnNguoiChoiVaoVungXanh += XuLyVaoVungXanhKhoSung;

            // View (nút bấm) -> Controller
            if (hudView != null)
            {
                hudView.OnBamBatDau += MoHuongDanTruocKhiChoi;
                hudView.OnBamDongHuongDan += DongHuongDanVaBatDauChuanBi;
                hudView.OnBamSanSangChienDau += BatDauTranDau;
                hudView.OnBamTuDongNgam += XuLyBamTuDongNgam;
                hudView.OnBamChinhFps += XuLyBamChinhFps;
                hudView.OnBamChonMan1 += ChonMan1;
                hudView.OnBamChonMan2 += ChonMan2;
                hudView.OnBamTamDung += ChuyenTamDung;
                hudView.OnBamTiepTuc += TiepTuc;
                hudView.OnBamChoiLai += ChoiLaiMan;
                hudView.OnBamManKeTiep += ChuyenManKeTiep;
                hudView.OnBamThoatGame += ThoatGame;
                hudView.OnBamBatTatAmThanh += BatTatAmThanh;
                hudView.OnBamBatTatNhacNen += BatTatNhacNen;
                hudView.OnBamDoiSung += XuLyBamDoiSung;
                hudView.OnBamNapDan += XuLyBamNapDan;
                hudView.OnBamNemBom += XuLyBamNemBom;
                hudView.OnDangKeoNgamBom += XuLyDangKeoNgamBom;
                hudView.OnThaNemBomTheoNgam += XuLyThaNemBomTheoNgam;
                hudView.OnHuyKeoNgamBom += XuLyHuyKeoNgamBom;

                if (hudView.InventoryView != null)
                {
                    hudView.InventoryView.OnChonTrangBiVuKhi += XuLyChonTrangBiVuKhi;
                    hudView.InventoryView.OnChonSlotNhanhHud += XuLyChonSlotNhanhHud;
                    hudView.InventoryView.OnBamDongKhoVuKhi += XuLyDongKhoVuKhiThuCong;
                }
            }
        }

        private void HuyDangKySuKien()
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
                soldierController.OnCanhBaoVungBomThayDoi -= XuLyCanhBaoVungBom;
                soldierController.OnKhoTrangBiThayDoi -= XuLyKhoTrangBiThayDoi;
            }

            if (spawnerController != null)
                spawnerController.OnBossXuatHien -= XuLyBossXuatHien;

            if (DayNightCycleController.Instance != null)
            {
                DayNightCycleController.Instance.OnBatDauBanDem -= XuLyBatDauBanDem;
                DayNightCycleController.Instance.OnThoiDiemThayDoi -= XuLyThoiDiemNgayDemThayDoi;
            }

            if (ArmoryZoneController.Instance != null)
                ArmoryZoneController.Instance.OnNguoiChoiVaoVungXanh -= XuLyVaoVungXanhKhoSung;

            if (hudView != null)
            {
                hudView.OnBamBatDau -= MoHuongDanTruocKhiChoi;
                hudView.OnBamDongHuongDan -= DongHuongDanVaBatDauChuanBi;
                hudView.OnBamSanSangChienDau -= BatDauTranDau;
                hudView.OnBamTuDongNgam -= XuLyBamTuDongNgam;
                hudView.OnBamChinhFps -= XuLyBamChinhFps;
                hudView.OnBamChonMan1 -= ChonMan1;
                hudView.OnBamChonMan2 -= ChonMan2;
                hudView.OnBamTamDung -= ChuyenTamDung;
                hudView.OnBamTiepTuc -= TiepTuc;
                hudView.OnBamChoiLai -= ChoiLaiMan;
                hudView.OnBamManKeTiep -= ChuyenManKeTiep;
                hudView.OnBamThoatGame -= ThoatGame;
                hudView.OnBamBatTatAmThanh -= BatTatAmThanh;
                hudView.OnBamBatTatNhacNen -= BatTatNhacNen;
                hudView.OnBamDoiSung -= XuLyBamDoiSung;
                hudView.OnBamNapDan -= XuLyBamNapDan;
                hudView.OnBamNemBom -= XuLyBamNemBom;
                hudView.OnDangKeoNgamBom -= XuLyDangKeoNgamBom;
                hudView.OnThaNemBomTheoNgam -= XuLyThaNemBomTheoNgam;
                hudView.OnHuyKeoNgamBom -= XuLyHuyKeoNgamBom;

                if (hudView.InventoryView != null)
                {
                    hudView.InventoryView.OnChonTrangBiVuKhi -= XuLyChonTrangBiVuKhi;
                    hudView.InventoryView.OnChonSlotNhanhHud -= XuLyChonSlotNhanhHud;
                    hudView.InventoryView.OnBamDongKhoVuKhi -= XuLyDongKhoVuKhiThuCong;
                }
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
                hudView.CapNhatTrangThaiFps((int)CheDoFpsHienTai);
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
                hudView.CapNhatTrangThaiTuNgam(soldierController.CheDoTuDongNgam);
                if (hudView.InventoryView != null)
                {
                    WeaponConfig[] tatCa = ArmoryZoneController.Instance != null ? ArmoryZoneController.Instance.KhoTatCaVuKhi : soldierController.DanhSachSungTrangBi;
                    hudView.InventoryView.KhoiTaoDuLieu(tatCa, soldierController.DanhSachSungTrangBi, soldierController.Model.ChiSoSungHienTai);
                }
            }

            if (menuOrbitCamera != null)
                menuOrbitCamera.DatCheDoMenu(gameModel.TrangThai == TrangThaiGame.SanSang);
        }

        // ==================== HÀNH ĐỘNG ĐIỀU PHỐI TRẬN ĐẤU ====================

        /// <summary>
        /// Khi nhấn BẮT ĐẦU CHƠI trên Menu chính: mở Popup Hướng Dẫn chơi (có nút X để đóng và vào trận).
        /// </summary>
        public void MoHuongDanTruocKhiChoi()
        {
            if (gameModel.TrangThai == TrangThaiGame.DangChoi)
                return;

            SoundManager.Instance?.PhatClickUI();
            if (hudView != null)
                hudView.HienThiHuongDan(true);
            else
                BatDauTranDau();
        }

        public void DongHuongDanVaBatDauChuanBi()
        {
            hudView?.HienThiHuongDan(false);
            BatDauChuanBi();
        }

        public void DongHuongDanVaBatDau() => DongHuongDanVaBatDauChuanBi();

        /// <summary>
        /// Mở giai đoạn Chuẩn bị 30 giây: người chơi tự do đi vào vùng xanh quanh Bàn Vũ Khí chọn súng,
        /// hoặc bấm nút CHIẾN ĐẤU NGAY để vào trận ngay lập tức.
        /// </summary>
        public void BatDauChuanBi()
        {
            if (gameModel.TrangThai == TrangThaiGame.DangChoi || gameModel.TrangThai == TrangThaiGame.ChuanBi)
                return;

            SoundManager.Instance?.PhatClickUI();
            hudView?.HienThiHuongDan(false);
            Time.timeScale = 1f;
            _giayChuanBiCu = -1;
            gameModel.DatLaiTrangThaiBanDau();
            gameModel.DatLaiDongHoChuanBi();
            gameModel.DatTrangThai(TrangThaiGame.ChuanBi);
        }

        public void BatDauTranDau()
        {
            if (gameModel.TrangThai == TrangThaiGame.DangChoi)
                return;

            SoundManager.Instance?.PhatClickUI();
            hudView?.HienThiHuongDan(false);
            hudView?.InventoryView?.HienThiKhoVuKhi(false);
            Time.timeScale = 1f;
            _giayHienThiCu = -1;
            _waveHienThiCu = -1;
            gameModel.DatLaiTrangThaiBanDau();
            gameModel.DatTrangThai(TrangThaiGame.DangChoi);
        }

        /// <summary>
        /// Tạm dừng trận đấu (đóng băng thời gian, nhả nút cảm ứng đang giữ, giảm nhạc nền và hiện bảng Tạm dừng).
        /// </summary>
        public void TamDung()
        {
            if (gameModel.TrangThai != TrangThaiGame.DangChoi && gameModel.TrangThai != TrangThaiGame.ChuanBi)
                return;

            SoundManager.Instance?.PhatClickUI();
            _trangThaiTruocTamDung = gameModel.TrangThai;
            _dangTiepTucTuTamDung = false;
            Time.timeScale = 0f;
            soldierController?.DatLaiDieuKhienCamUng();
            hudView?.DatLaiNutBomKhiTamDung();
            gameModel.DatTrangThai(TrangThaiGame.TamDung);
        }

        /// <summary>
        /// Ngưng tạm dừng và tiếp tục trận đấu đúng thời điểm trước khi Pause (không reset đồng hồ hay phát lại banner đầu trận).
        /// </summary>
        public void TiepTuc()
        {
            if (gameModel.TrangThai != TrangThaiGame.TamDung)
                return;

            SoundManager.Instance?.PhatClickUI();
            _dangTiepTucTuTamDung = true;
            Time.timeScale = 1f;
            gameModel.DatTrangThai(_trangThaiTruocTamDung);
        }

        public void ChuyenTamDung()
        {
            if (gameModel.TrangThai == TrangThaiGame.TamDung)
                TiepTuc();
            else
                TamDung();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && (gameModel.TrangThai == TrangThaiGame.DangChoi || gameModel.TrangThai == TrangThaiGame.ChuanBi))
                TamDung();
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
            TaiSceneTheoTen(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Thoát game an toàn từ Menu chính hoặc Màn hình Tạm dừng (khôi phục timeScale, lưu cấu hình PlayerPrefs).
        /// </summary>
        public void ThoatGame()
        {
            SoundManager.Instance?.PhatClickUI();
            Time.timeScale = 1f;
            PlayerPrefs.Save();
            DaYeuCauThoatGame = true;

            if (ChanThoatKhiChayTest)
                return;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ChuyenManKeTiep()
        {
            if (!string.IsNullOrEmpty(gameModel.tenSceneKeTiep))
                TaiSceneTheoTen(gameModel.tenSceneKeTiep);
            else
                ChoiLaiMan();
        }

        /// <summary>
        /// Chuyển màn chơi bất đồng bộ an toàn cho iOS/Android: dọn dẹp pool & xả RAM không dùng trước khi LoadSceneAsync
        /// để tránh tăng đột biến RAM (OOM crash) và chống treo khung hình khi chuyển sang Màn 2.
        /// </summary>
        public void TaiSceneTheoTen(string tenScene)
        {
            if (_dangChuyenScene || string.IsNullOrEmpty(tenScene))
                return;

            SoundManager.Instance?.PhatClickUI();
            StartCoroutine(ChuyenSceneAnToanCoroutine(tenScene));
        }

        private IEnumerator ChuyenSceneAnToanCoroutine(string tenScene)
        {
            _dangChuyenScene = true;
            Time.timeScale = 1f;

            soldierController?.DatLaiDieuKhienCamUng();
            hudView?.DatLaiNutBomKhiTamDung();
            hudView?.HienThiThongBao("ĐANG TẢI MÀN CHƠI...", ZombieWarPalette.AccentAmber);

            // Ngắt bộ sinh & dọn các danh sách tĩnh trước khi xả bộ nhớ
            if (spawnerController != null)
                spawnerController.enabled = false;
            ZombieController.ActiveZombies.Clear();
            BombController.ActiveBombs.Clear();

            yield return null;

            // Xả tài nguyên dư thừa trước khi cấp phát Scene kế tiếp (giảm đỉnh RAM trên iPhone/Android)
            var unloadOp = Resources.UnloadUnusedAssets();
            while (unloadOp != null && !unloadOp.isDone)
                yield return null;
            System.GC.Collect();

            var loadOp = SceneManager.LoadSceneAsync(tenScene, LoadSceneMode.Single);
            if (loadOp != null)
            {
                while (!loadOp.isDone)
                    yield return null;
            }
            _dangChuyenScene = false;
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
        private void XuLyDangKeoNgamBom(Vector2 huong, float luc) => soldierController?.CapNhatNgamNemBom(huong, luc);
        private void XuLyThaNemBomTheoNgam(Vector2 huong, float luc) => soldierController?.ThaNemBomTheoNgam(huong, luc);
        private void XuLyHuyKeoNgamBom() => soldierController?.HuyNgamNemBom();
        private void XuLyCanhBaoVungBom(bool nguyHiem, float conLai) => hudView?.CapNhatCanhBaoBomNo(nguyHiem, conLai);
        private void XuLyBamChinhFps() => ChuyenDoiFps30_45_60();

        private void XuLyBamTuDongNgam()
        {
            if (soldierController == null) return;
            SoundManager.Instance?.PhatClickUI();
            bool dangBat = soldierController.BatTatTuDongNgam();
            hudView?.CapNhatTrangThaiTuNgam(dangBat);
            hudView?.HienThiThongBao(
                dangBat ? "TỰ NGẮM ZOMBIE: BẬT — KHÓA 360° QUANH NGƯỜI" : "TỰ NGẮM ZOMBIE: TẮT — BẮN THEO HƯỚNG DI CHUYỂN",
                dangBat ? ZombieWarPalette.AccentAmber : ZombieWarPalette.TextPrimary);
        }

        private void XuLyVaoVungXanhKhoSung(bool trongVung)
        {
            hudView?.InventoryView?.HienThiKhoVuKhi(trongVung);
        }

        private void XuLyChonTrangBiVuKhi(int oInventory, WeaponConfig vuKhiMoi)
        {
            soldierController?.TrangBiVuKhiVaoO(oInventory, vuKhiMoi);
        }

        private void XuLyChonSlotNhanhHud(int oInventory)
        {
            soldierController?.ChonVuKhi(oInventory, true);
        }

        private void XuLyDongKhoVuKhiThuCong()
        {
            ArmoryZoneController.Instance?.DanhDauDaDongThuCong();
        }

        private void XuLyKhoTrangBiThayDoi(int oDangCam, WeaponConfig[] danhSachMoi)
        {
            hudView?.InventoryView?.CapNhatTrangBi(oDangCam, danhSachMoi);
        }

        /// <summary>
        /// Kích hoạt cảnh báo khẩn cấp + tiếng còi báo động trong 3 giây khi zombie vào giai đoạn tăng trưởng mạnh.
        /// </summary>
        public void KichHoatCanhBaoDotTangTruong(string thongBao)
        {
            if (Time.unscaledTime - _thoiDiemCoiBaoDongCuoi < 8f)
                return;
            _thoiDiemCoiBaoDongCuoi = Time.unscaledTime;
            SoundManager.Instance?.PhatCoiBaoDongDotTangTruong();
            hudView?.HienThiCanhBaoDotTangTruong(thongBao, 3.0f);
        }

        private void XuLyBatDauBanDem()
        {
            if (gameModel.TrangThai != TrangThaiGame.DangChoi) return;
            SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.DemCaoTrao);
            KichHoatCanhBaoDotTangTruong("CẢNH BÁO! ĐÊM XUỐNG — ZOMBIE TĂNG TRƯỞNG & TRÀN VÀO DỮ DỘI!");
        }

        private void XuLyThoiDiemNgayDemThayDoi(string nhanThoiDiem)
        {
            if (gameModel.TrangThai == TrangThaiGame.DangChoi)
                hudView?.CapNhatThoiDiemNgayDem(nhanThoiDiem, gameModel.WaveHienTai);
        }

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
            else if (trangThai == TrangThaiGame.ChuanBi)
            {
                bool tuTamDung = _dangTiepTucTuTamDung;
                _dangTiepTucTuTamDung = false;
                SoundManager.Instance?.DatGiamAmTamDung(false);
                SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.Menu);
                hudView?.CapNhatDemNguocChuanBi(gameModel.ThoiGianChuanBiConLai);
                if (tuTamDung)
                    hudView?.HienThiThongBao("TIẾP TỤC CHUẨN BỊ", ZombieWarPalette.AccentAmber);
            }
            else if (trangThai == TrangThaiGame.DangChoi)
            {
                bool tuTamDung = _dangTiepTucTuTamDung;
                _dangTiepTucTuTamDung = false;
                SoundManager.Instance?.DatGiamAmTamDung(false);
                bool dangDem = DayNightCycleController.Instance != null && DayNightCycleController.Instance.LaBanDem;
                bool dangCaoTrao = gameModel.WaveHienTai >= 5;
                SoundManager.Instance?.ChuyenCheDoNhac(
                    dangCaoTrao ? CheDoNhac.CaoTraoBoss : (dangDem ? CheDoNhac.DemCaoTrao : CheDoNhac.ChienDau));
                if (hudView != null && DayNightCycleController.Instance != null)
                    hudView.CapNhatThoiDiemNgayDem(DayNightCycleController.Instance.NhanThoiDiem, gameModel.WaveHienTai);
                if (tuTamDung)
                {
                    hudView?.HienThiThongBao("TIẾP TỤC CHIẾN ĐẤU", ZombieWarPalette.AccentAmber);
                }
                else
                {
                    hudView?.HienThiThongBao("CHIẾN ĐẤU! SINH TỒN 03:00!", ZombieWarPalette.AccentAmber);
                    SoundManager.Instance?.PhatAmThanhMocQuanTrong();
                }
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
            if (waveMoi >= 4)
            {
                if (waveMoi >= 5)
                    SoundManager.Instance?.ChuyenCheDoNhac(CheDoNhac.CaoTraoBoss);
                KichHoatCanhBaoDotTangTruong($"CẢNH BÁO! ĐỢT {waveMoi}/6 — ZOMBIE SINH TRƯỞNG MẠNH TỪ MỌI HƯỚNG!");
            }
            else
            {
                hudView?.HienThiThongBao($"ĐỢT {waveMoi}/6 — ZOMBIE NGÀY CÀNG ĐÔNG!", ZombieWarPalette.AccentAmber);
                SoundManager.Instance?.PhatAmThanhMocQuanTrong();
            }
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
            hudView?.InventoryView?.CapNhatTrangBi(chiSo, soldierController != null ? soldierController.DanhSachSungTrangBi : null);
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
