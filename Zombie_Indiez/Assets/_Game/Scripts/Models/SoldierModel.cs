using System;
using UnityEngine;

namespace ZombieWar.Models
{
    /// <summary>
    /// [MVC - MODEL] Dữ liệu thuần của Người Lính: máu, đi bộ/chạy nhanh & thể lực,
    /// bán kính tự ngắm chân thật, băng đạn & nạp đạn, hồi chiêu bom và trạng thái vũ khí.
    /// </summary>
    [Serializable]
    public class SoldierModel
    {
        [Header("Di chuyển: Đi bộ & Chạy nhanh")]
        [Tooltip("Tốc độ đi bộ cơ bản của người lính (m/s)")]
        public float tocDoDiBo = 4.2f;

        [Tooltip("Tốc độ chạy nhanh (Sprint) tối đa của người lính (m/s)")]
        public float speed = 7.4f;

        [Tooltip("Hệ số tốc độ khi vừa di chuyển vừa bắn (chạy bắn)")]
        [Range(0.5f, 1.0f)]
        public float heSoTocDoKhiBan = 0.85f;

        [Tooltip("Tốc độ xoay hướng mặt về phía mục tiêu hoặc hướng di chuyển")]
        public float tocDoXoay = 14f;

        [Tooltip("Trọng lực kéo nhân vật bám sát mặt đất & mặt dốc (m/s² — chuẩn thực tế Trái Đất -9.81)")]
        public float trongLucRoi = -9.81f;

        [Header("Thể lực chạy (Sprint)")]
        [Tooltip("Thể lực tối đa dùng để chạy nhanh")]
        public float theLucToiDa = 100f;

        [Tooltip("Lượng thể lực tiêu hao mỗi giây khi chạy nhanh")]
        public float tocDoTieuHaoTheLuc = 20f;

        [Tooltip("Lượng thể lực hồi lại mỗi giây khi đi bộ hoặc đứng yên")]
        public float tocDoHoiTheLuc = 26f;

        [Tooltip("Ngưỡng thể lực tối thiểu để bắt đầu chạy lại sau khi cạn kiệt")]
        public float nguongHoiPhucChay = 14f;

        [Header("Tự động ngắm mục tiêu (Auto-Aim)")]
        [Tooltip("Bán kính tự động ngắm zombie (mét) — thu ngắn để có cảm giác chiến đấu chân thật")]
        public float banKinhTuNgam = 11.5f;

        [Header("Máu & Bất tử tạm thời")]
        [Tooltip("Lượng máu tối đa của người lính")]
        public float maxHp = 100f;

        [Tooltip("Khoảng thời gian miễn nhiễm sát thương sau mỗi lần bị đánh (giây)")]
        public float thoiGianBatTu = 0.45f;

        [Header("Thông số ném Bom")]
        [Tooltip("Thời gian hồi chiêu giữa 2 lần ném bom (giây)")]
        public float thoiGianHoiBom = 5.0f;

        [Tooltip("Khoảng cách ném mặc định khi Bấm nhanh nút Bom (mét)")]
        public float khoangCachNemBomMacDinh = 1.5f;

        [Tooltip("Tầm ném bom tối đa khi Giữ & Kéo ngắm quỹ đạo (mét)")]
        public float tamNemBom = 13.5f;

        [Tooltip("Độ cao đỉnh vòng cung parabol của quả bom (mét)")]
        public float doCaoQuyDaoBom = 2.0f;

        // Trạng thái runtime
        public float HpHienTai { get; private set; }
        public float TiLeHp => maxHp > 0f ? Mathf.Clamp01(HpHienTai / maxHp) : 0f;
        public bool IsDead => HpHienTai <= 0f;
        public int ChiSoSungHienTai { get; private set; }
        public float ThoiGianHoiBomConLai { get; private set; }
        public bool CoTheNemBom => ThoiGianHoiBomConLai <= 0.01f;

        // Thể lực & chạy nhanh
        public float TheLucHienTai { get; private set; }
        public float TiLeTheLuc => theLucToiDa > 0f ? Mathf.Clamp01(TheLucHienTai / theLucToiDa) : 1f;
        public bool DangChayNhanh { get; private set; }
        private bool _biKietTheLuc;

        // Đạn & Nạp đạn theo từng khẩu súng
        private int[] _danHienTaiTheoSung;
        private int[] _bangDanToiDaTheoSung;
        public bool DangNapDan { get; private set; }
        public float ThoiGianNapConLai { get; private set; }
        private float _tongThoiGianNap;
        public float TienDoNapDan01 => (_tongThoiGianNap > 0.01f && DangNapDan)
            ? Mathf.Clamp01(1f - ThoiGianNapConLai / _tongThoiGianNap)
            : 1f;

        public int DanHienTai => (_danHienTaiTheoSung != null && ChiSoSungHienTai >= 0 && ChiSoSungHienTai < _danHienTaiTheoSung.Length)
            ? _danHienTaiTheoSung[ChiSoSungHienTai]
            : 0;

        public int BangDanToiDa => (_bangDanToiDaTheoSung != null && ChiSoSungHienTai >= 0 && ChiSoSungHienTai < _bangDanToiDaTheoSung.Length)
            ? _bangDanToiDaTheoSung[ChiSoSungHienTai]
            : 0;

        // Sự kiện Observer
        public event Action<float, float> OnHpThayDoi;
        public event Action<float> OnBiThuong;
        public event Action<float> OnHoiMau;
        public event Action<int, WeaponConfig> OnDoiSung;
        public event Action<int, int, bool, float> OnDanThayDoi;
        public event Action<float, float, bool> OnTheLucThayDoi;
        public event Action<float, float> OnHoiBomThayDoi;

        private float _thoiDiemBiDanhCuoi = -10f;

        public void KhoiTao(WeaponConfig[] danhSachSung = null)
        {
            HpHienTai = maxHp;
            TheLucHienTai = theLucToiDa;
            DangChayNhanh = false;
            _biKietTheLuc = false;
            ChiSoSungHienTai = 0;
            ThoiGianHoiBomConLai = 0f;
            DangNapDan = false;
            ThoiGianNapConLai = 0f;
            _tongThoiGianNap = 0f;
            _thoiDiemBiDanhCuoi = -10f;

            KhoiTaoBangDan(danhSachSung);
        }

        public void KhoiTaoBangDan(WeaponConfig[] danhSachSung)
        {
            if (danhSachSung == null || danhSachSung.Length == 0)
            {
                _danHienTaiTheoSung = null;
                _bangDanToiDaTheoSung = null;
                return;
            }

            _danHienTaiTheoSung = new int[danhSachSung.Length];
            _bangDanToiDaTheoSung = new int[danhSachSung.Length];
            for (int i = 0; i < danhSachSung.Length; i++)
            {
                int maxMag = danhSachSung[i] != null ? Mathf.Max(1, danhSachSung[i].dungLuongBangDan) : 30;
                _bangDanToiDaTheoSung[i] = maxMag;
                _danHienTaiTheoSung[i] = maxMag;
            }
        }

        public void PhatTrangThaiBanDau(WeaponConfig sungHienTai)
        {
            OnHpThayDoi?.Invoke(HpHienTai, maxHp);
            OnTheLucThayDoi?.Invoke(TheLucHienTai, theLucToiDa, DangChayNhanh);
            OnHoiBomThayDoi?.Invoke(ThoiGianHoiBomConLai, thoiGianHoiBom);
            if (sungHienTai != null)
                OnDoiSung?.Invoke(ChiSoSungHienTai, sungHienTai);
            PhatSuKienDan();
        }

        public bool CapNhatChayVaTheLuc(bool muonChay, bool dangDiChuyen, float deltaTime)
        {
            bool truocDoChay = DangChayNhanh;
            float theLucCu = TheLucHienTai;

            if (_biKietTheLuc && TheLucHienTai >= nguongHoiPhucChay)
                _biKietTheLuc = false;

            bool duDieuKienChay = muonChay && dangDiChuyen && !_biKietTheLuc && TheLucHienTai > 0.5f;
            DangChayNhanh = duDieuKienChay;

            if (DangChayNhanh)
            {
                TheLucHienTai = Mathf.Max(0f, TheLucHienTai - tocDoTieuHaoTheLuc * deltaTime);
                if (TheLucHienTai <= 0.1f)
                {
                    _biKietTheLuc = true;
                    DangChayNhanh = false;
                }
            }
            else
            {
                TheLucHienTai = Mathf.Min(theLucToiDa, TheLucHienTai + tocDoHoiTheLuc * deltaTime);
            }

            if (truocDoChay != DangChayNhanh || Mathf.Abs(TheLucHienTai - theLucCu) > 0.05f)
                OnTheLucThayDoi?.Invoke(TheLucHienTai, theLucToiDa, DangChayNhanh);

            return DangChayNhanh;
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
            // Đổi súng hủy quá trình nạp đang dở
            if (DangNapDan)
            {
                DangNapDan = false;
                ThoiGianNapConLai = 0f;
                _tongThoiGianNap = 0f;
            }
            OnDoiSung?.Invoke(chiSo, cauHinhSung);
            PhatSuKienDan();
        }

        /// <summary>
        /// Thay khẩu súng mới vào 1 ô trong Inventory (Ô 0 hoặc Ô 1) và nạp đầy băng đạn mới.
        /// </summary>
        public void CapNhatSungTaiO(int oInventory, WeaponConfig vuKhiMoi)
        {
            if (vuKhiMoi == null) return;
            if (_danHienTaiTheoSung == null || _bangDanToiDaTheoSung == null || oInventory < 0 || oInventory >= _danHienTaiTheoSung.Length)
                return;

            int maxMag = Mathf.Max(1, vuKhiMoi.dungLuongBangDan);
            _bangDanToiDaTheoSung[oInventory] = maxMag;
            _danHienTaiTheoSung[oInventory] = maxMag;

            if (oInventory == ChiSoSungHienTai)
            {
                DangNapDan = false;
                ThoiGianNapConLai = 0f;
                _tongThoiGianNap = 0f;
                OnDoiSung?.Invoke(oInventory, vuKhiMoi);
                PhatSuKienDan();
            }
        }

        public bool CoTheBanDan()
        {
            if (DangNapDan) return false;
            if (_danHienTaiTheoSung == null || ChiSoSungHienTai < 0 || ChiSoSungHienTai >= _danHienTaiTheoSung.Length)
                return true;
            return _danHienTaiTheoSung[ChiSoSungHienTai] > 0;
        }

        public bool TieuThuMotVienDan()
        {
            if (!CoTheBanDan())
                return false;

            if (_danHienTaiTheoSung != null && ChiSoSungHienTai >= 0 && ChiSoSungHienTai < _danHienTaiTheoSung.Length)
            {
                _danHienTaiTheoSung[ChiSoSungHienTai] = Mathf.Max(0, _danHienTaiTheoSung[ChiSoSungHienTai] - 1);
                PhatSuKienDan();
            }
            return true;
        }

        public bool BatDauNapDan(WeaponConfig cauHinhSung)
        {
            if (DangNapDan || cauHinhSung == null) return false;
            if (_danHienTaiTheoSung == null || ChiSoSungHienTai < 0 || ChiSoSungHienTai >= _danHienTaiTheoSung.Length)
                return false;
            if (_danHienTaiTheoSung[ChiSoSungHienTai] >= _bangDanToiDaTheoSung[ChiSoSungHienTai])
                return false;

            DangNapDan = true;
            _tongThoiGianNap = Mathf.Max(0.25f, cauHinhSung.thoiGianNapDan);
            ThoiGianNapConLai = _tongThoiGianNap;
            PhatSuKienDan();
            return true;
        }

        /// <summary>
        /// Cập nhật tiến độ nạp đạn; trả về true ở frame vừa nạp xong.
        /// </summary>
        public bool CapNhatNapDan(float deltaTime)
        {
            if (!DangNapDan) return false;

            ThoiGianNapConLai = Mathf.Max(0f, ThoiGianNapConLai - deltaTime);
            if (ThoiGianNapConLai <= 0f)
            {
                DangNapDan = false;
                if (_danHienTaiTheoSung != null && ChiSoSungHienTai >= 0 && ChiSoSungHienTai < _danHienTaiTheoSung.Length)
                    _danHienTaiTheoSung[ChiSoSungHienTai] = _bangDanToiDaTheoSung[ChiSoSungHienTai];
                PhatSuKienDan();
                return true;
            }

            PhatSuKienDan();
            return false;
        }

        private void PhatSuKienDan()
        {
            OnDanThayDoi?.Invoke(DanHienTai, BangDanToiDa, DangNapDan, TienDoNapDan01);
        }

        /// <summary>
        /// Hồi máu khi nhặt hộp cấp cứu; trả về lượng HP thực tế được hồi.
        /// </summary>
        public float HoiMau(float luongHoi)
        {
            if (IsDead || luongHoi <= 0f || HpHienTai >= maxHp - 0.01f)
                return 0f;

            float truoc = HpHienTai;
            HpHienTai = Mathf.Min(maxHp, HpHienTai + luongHoi);
            float thucTe = HpHienTai - truoc;
            if (thucTe > 0.01f)
            {
                OnHpThayDoi?.Invoke(HpHienTai, maxHp);
                OnHoiMau?.Invoke(thucTe);
            }
            return thucTe;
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
