using System;
using UnityEngine;

namespace ZombieWar.Models
{
    /// <summary>
    /// Phân loại các chủng Zombie trong game.
    /// </summary>
    public enum LoaiZombie
    {
        Thuong,
        ChayNhanh,
        BossKhongLo
    }

    /// <summary>
    /// [MVC - MODEL] Dữ liệu chỉ số chiến đấu và thông số vật lý thực tế của từng Zombie.
    /// </summary>
    [Serializable]
    public class ZombieModel
    {
        [Header("Chỉ số cơ bản")]
        [Tooltip("Chủng loại zombie (Thường / Chạy Nhanh / Boss Khổng Lồ)")]
        public LoaiZombie loaiZombie = LoaiZombie.Thuong;

        [Tooltip("Lượng máu tối đa ban đầu")]
        public float maxHp = 75f;

        [Tooltip("Tốc độ di chuyển trên NavMesh (m/s)")]
        public float speed = 3.2f;

        [Tooltip("Sát thương mỗi cú vồ trúng người lính")]
        public float damage = 10f;

        [Tooltip("Khoảng cách bắt đầu ra đòn tấn công (mét)")]
        public float khoangCachTanCong = 1.75f;

        [Tooltip("Thời gian nghỉ giữa 2 đòn đánh (giây)")]
        public float thoiGianHoiTanCong = 1.15f;

        [Tooltip("Điểm thưởng khi hạ gục")]
        public int scoreKhiHaGuc = 100;

        [Header("Thông số Vật lý & Hiệu ứng chết")]
        [Tooltip("Khối lượng thật của zombie (kg) — ảnh hưởng độ bay khi trúng bom")]
        public float khoiLuong = 68f;

        [Tooltip("Lực cản không khí khi bị hất văng")]
        public float lucCanKhongKhi = 0.65f;

        [Tooltip("Lực cản xoay khi bị hất văng")]
        public float lucCanXoay = 2.5f;

        [Tooltip("Hệ số chịu lực nổ (Boss thấp để khó bị hất bay, Runner cao để văng xa hơn)")]
        [Range(0.1f, 1.5f)]
        public float heSoChiuLucNo = 1.0f;

        [Tooltip("Thời gian hồi phục về NavMesh sau khi bị hất văng (giây — phù hợp g = 9.81 m/s²)")]
        public float thoiGianBiHatVang = 0.85f;

        [Tooltip("Thời gian chạy hiệu ứng Shader tan biến khi chết (giây)")]
        public float thoiGianTanBien = 1.15f;

        // Trạng thái runtime
        public float HpHienTai { get; private set; }
        public float TiLeHp => maxHp > 0f ? Mathf.Clamp01(HpHienTai / maxHp) : 0f;
        public bool IsDead { get; private set; }
        public bool DangBiHatVang { get; set; }
        public float ThoiDiemHetHatVang { get; set; }

        public void KhoiTao()
        {
            HpHienTai = maxHp;
            IsDead = false;
            DangBiHatVang = false;
        }

        public void CauHinhChiSo(
            LoaiZombie loai,
            float hp,
            float tocDo,
            float satThuong,
            float tamDanh,
            int diem,
            float mass,
            float canKhongKhi,
            float chiuLucNo)
        {
            loaiZombie = loai;
            maxHp = hp;
            HpHienTai = hp;
            speed = tocDo;
            damage = satThuong;
            khoangCachTanCong = tamDanh;
            scoreKhiHaGuc = diem;
            khoiLuong = mass;
            lucCanKhongKhi = canKhongKhi;
            heSoChiuLucNo = chiuLucNo;
        }

        public void TangDoKhoTheoThoiGian(float cuongDo01)
        {
            float heSoHp = 1f + cuongDo01 * 0.45f;
            float heSoTocDo = 1f + cuongDo01 * 0.25f;
            maxHp *= heSoHp;
            HpHienTai = maxHp;
            speed *= heSoTocDo;
        }

        /// <summary>
        /// Trừ máu; trả về true nếu zombie vừa bị hạ gục.
        /// </summary>
        public bool TruMau(float satThuong)
        {
            if (IsDead)
                return false;

            HpHienTai = Mathf.Max(0f, HpHienTai - satThuong);
            if (HpHienTai <= 0f)
            {
                IsDead = true;
                return true;
            }
            return false;
        }
    }
}
