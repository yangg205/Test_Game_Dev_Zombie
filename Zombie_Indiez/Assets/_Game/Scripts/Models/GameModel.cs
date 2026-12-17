using System;
using UnityEngine;

namespace ZombieWar.Models
{
    /// <summary>
    /// Các trạng thái vòng đời của một trận đấu Zombie War.
    /// </summary>
    public enum TrangThaiGame
    {
        SanSang,
        ChuanBi,
        DangChoi,
        TamDung,
        ChienThang,
        ThatBai
    }

    /// <summary>
    /// [MVC - MODEL] Lưu trữ thuần dữ liệu & trạng thái của trận đấu (không chứa logic UI hay Scene).
    /// Mọi thay đổi đều phát event để GameManager (Controller) cập nhật sang GameHUDView (View).
    /// </summary>
    [Serializable]
    public class GameModel
    {
        [Header("Cấu hình màn chơi")]
        [Tooltip("Số thứ tự màn chơi (1 hoặc 2)")]
        public int chiSoManChoi = 1;

        [Tooltip("Tên hiển thị của màn chơi trên HUD & Menu")]
        public string tenManChoi = "MÀN 1: TIỀN ĐỒN BỊ ĐỘT KÍCH";

        [Tooltip("Thời lượng chuẩn bị chọn súng trước khi zombie tràn vào (giây)")]
        public float thoiGianChuanBi = 30f;

        [Tooltip("Thời lượng sinh tồn để chiến thắng màn chơi (giây)")]
        public float thoiGianManChoi = 180f;

        [Tooltip("Tên scene kế tiếp khi chiến thắng (để trống nếu là màn cuối)")]
        public string tenSceneKeTiep = "Level2_HillFortress";

        [Tooltip("Tự động vào trận ngay khi nhấn Play trong Editor (bỏ qua Menu)")]
        public bool tuDongBatDau = false;

        // Trạng thái runtime
        public TrangThaiGame TrangThai { get; private set; } = TrangThaiGame.SanSang;
        public float ThoiGianChuanBiConLai { get; private set; }
        public float ThoiGianConLai { get; private set; }
        public float ThoiGianDaChoi => Mathf.Max(0f, thoiGianManChoi - ThoiGianConLai);
        public float CuongDo01 => Mathf.Clamp01(ThoiGianDaChoi / Mathf.Max(1f, thoiGianManChoi));
        public int WaveHienTai => Mathf.Clamp(1 + Mathf.FloorToInt(ThoiGianDaChoi / 30f), 1, 6);
        public int SoKill { get; private set; }
        public int Score { get; private set; }
        public bool CoManKeTiep => !string.IsNullOrEmpty(tenSceneKeTiep);

        // Sự kiện Observer cho Controller & View
        public event Action<TrangThaiGame> OnTrangThaiThayDoi;
        public event Action<int> OnWaveThayDoi;
        public event Action<int, int> OnKillVaDiemThayDoi;

        private int _waveTruocDo = 1;

        public void DatLaiTrangThaiBanDau()
        {
            ThoiGianChuanBiConLai = thoiGianChuanBi;
            ThoiGianConLai = thoiGianManChoi;
            SoKill = 0;
            Score = 0;
            _waveTruocDo = 1;
            TrangThai = TrangThaiGame.SanSang;
        }

        public void DatLaiDongHoChuanBi()
        {
            ThoiGianChuanBiConLai = Mathf.Max(1f, thoiGianChuanBi);
        }

        /// <summary>
        /// Đếm ngược 30 giây chọn súng; trả về true khi hết giờ chuẩn bị để tự động bắt đầu chiến đấu.
        /// </summary>
        public bool CapNhatThoiGianChuanBi(float deltaTime)
        {
            if (TrangThai != TrangThaiGame.ChuanBi)
                return false;
            ThoiGianChuanBiConLai = Mathf.Max(0f, ThoiGianChuanBiConLai - deltaTime);
            return ThoiGianChuanBiConLai <= 0f;
        }

        public void CauHinhManChoi(int chiSo, string tenHienThi, float thoiLuong, string sceneTiepTheo)
        {
            chiSoManChoi = chiSo;
            tenManChoi = tenHienThi;
            thoiGianManChoi = thoiLuong;
            tenSceneKeTiep = sceneTiepTheo;
            ThoiGianConLai = thoiLuong;
        }

        public void DatTrangThai(TrangThaiGame trangThaiMoi)
        {
            if (TrangThai == trangThaiMoi)
                return;
            TrangThai = trangThaiMoi;
            OnTrangThaiThayDoi?.Invoke(TrangThai);
        }

        /// <summary>
        /// Cập nhật đồng hồ đếm ngược; trả về true nếu đã hết giờ và thắng màn.
        /// </summary>
        public bool CapNhatThoiGian(float deltaTime)
        {
            if (TrangThai != TrangThaiGame.DangChoi)
                return false;

            ThoiGianConLai = Mathf.Max(0f, ThoiGianConLai - deltaTime);

            int waveMoi = WaveHienTai;
            if (waveMoi != _waveTruocDo)
            {
                _waveTruocDo = waveMoi;
                OnWaveThayDoi?.Invoke(waveMoi);
            }

            return ThoiGianConLai <= 0f;
        }

        public void CongKillVaDiem(int diemCong)
        {
            if (TrangThai != TrangThaiGame.DangChoi)
                return;

            SoKill++;
            Score += Mathf.Max(0, diemCong);
            OnKillVaDiemThayDoi?.Invoke(SoKill, Score);
        }
    }
}
