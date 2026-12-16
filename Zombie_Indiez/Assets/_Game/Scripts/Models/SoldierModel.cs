using System;
using UnityEngine;

namespace ZombieWar.Models
{
    /// <summary>
    /// [MVC - MODEL] Dữ liệu thuần của Người Lính: máu, di chuyển, hồi chiêu bom và trạng thái vũ khí.
    /// </summary>
    [Serializable]
    public class SoldierModel
    {
        [Header("Di chuyển & Vật lý nhân vật")]
        [Tooltip("Tốc độ chạy tối đa của người lính (m/s)")]
        public float speed = 6.2f;

        [Tooltip("Tốc độ xoay hướng mặt về phía mục tiêu hoặc hướng di chuyển")]
        public float tocDoXoay = 14f;

        [Tooltip("Trọng lực kéo nhân vật bám sát mặt đất & mặt dốc (m/s²)")]
        public float trongLucRoi = -24f;

        [Header("Máu & Bất tử tạm thời")]
        [Tooltip("Lượng máu tối đa của người lính")]
        public float maxHp = 100f;

        [Tooltip("Khoảng thời gian miễn nhiễm sát thương sau mỗi lần bị đánh (giây)")]
        public float thoiGianBatTu = 0.45f;

        [Header("Thông số ném Bom")]
        [Tooltip("Thời gian hồi chiêu giữa 2 lần ném bom (giây)")]
        public float thoiGianHoiBom = 5.0f;

        [Tooltip("Tầm ném bom mặc định khi không có zombie phía trước (mét)")]
        public float tamNemBom = 8.5f;

        [Tooltip("Độ cao đỉnh vòng cung parabol của quả bom (mét)")]
        public float doCaoQuyDaoBom = 3.2f;

        // Trạng thái runtime
        public float HpHienTai { get; private set; }
        public float TiLeHp => maxHp > 0f ? Mathf.Clamp01(HpHienTai / maxHp) : 0f;
        public bool IsDead => HpHienTai <= 0f;
        public int ChiSoSungHienTai { get; private set; }
        public float ThoiGianHoiBomConLai { get; private set; }
        public bool CoTheNemBom => ThoiGianHoiBomConLai <= 0.01f;

        // Sự kiện Observer
        public event Action<float, float> OnHpThayDoi;
        public event Action<float> OnBiThuong;
        public event Action<int, WeaponConfig> OnDoiSung;
        public event Action<float, float> OnHoiBomThayDoi;

        private float _thoiDiemBiDanhCuoi = -10f;

        public void KhoiTao()
        {
            HpHienTai = maxHp;
            ChiSoSungHienTai = 0;
            ThoiGianHoiBomConLai = 0f;
            _thoiDiemBiDanhCuoi = -10f;
        }

        public void PhatTrangThaiBanDau(WeaponConfig sungHienTai)
        {
            OnHpThayDoi?.Invoke(HpHienTai, maxHp);
            OnHoiBomThayDoi?.Invoke(ThoiGianHoiBomConLai, thoiGianHoiBom);
            if (sungHienTai != null)
                OnDoiSung?.Invoke(ChiSoSungHienTai, sungHienTai);
        }

        public void CapNhatHoiBom(float deltaTime)
        {
            if (ThoiGianHoiBomConLai <= 0f)
                return;

            ThoiGianHoiBomConLai = Mathf.Max(0f, ThoiGianHoiBomConLai - deltaTime);
            OnHoiBomThayDoi?.Invoke(ThoiGianHoiBomConLai, thoiGianHoiBom);
        }

        public void BatDauHoiBom()
        {
            ThoiGianHoiBomConLai = thoiGianHoiBom;
            OnHoiBomThayDoi?.Invoke(ThoiGianHoiBomConLai, thoiGianHoiBom);
        }

        public void DatSungHienTai(int chiSo, WeaponConfig cauHinhSung)
        {
            ChiSoSungHienTai = chiSo;
            OnDoiSung?.Invoke(chiSo, cauHinhSung);
        }

        /// <summary>
        /// Trừ máu nếu không đang bất tử; trả về true nếu nhận sát thương thành công.
        /// </summary>
        public bool NhanSatThuong(float satThuong, float thoiGianHienTai)
        {
            if (IsDead)
                return false;
            if (thoiGianHienTai - _thoiDiemBiDanhCuoi < thoiGianBatTu)
                return false;

            _thoiDiemBiDanhCuoi = thoiGianHienTai;
            HpHienTai = Mathf.Max(0f, HpHienTai - satThuong);

            OnHpThayDoi?.Invoke(HpHienTai, maxHp);
            OnBiThuong?.Invoke(satThuong);
            return true;
        }
    }
}
