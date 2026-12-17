using UnityEngine;
using UnityEngine.Serialization;

namespace ZombieWar.Models
{
    /// <summary>
    /// [MVC - MODEL] Dữ liệu cấu hình cho từng khẩu súng (ScriptableObject).
    /// Cho phép tinh chỉnh toàn bộ thông số vũ khí trực tiếp trong Inspector mà không cần sửa code.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponConfig", menuName = "ZombieWar/Cấu Hình Vũ Khí (WeaponConfig)")]
    public class WeaponConfig : ScriptableObject
    {
        [Header("Thông tin cơ bản")]
        [Tooltip("Tên hiển thị của súng trên giao diện HUD")]
        public string tenVuKhi = "M4-TACTICAL";

        [FormerlySerializedAs("maNgan")]
        [Tooltip("Mã phân loại ngắn hiển thị phía trên tên súng")]
        public string loaiSung = "SÚNG TRƯỜNG";

        [Tooltip("Chỉ số nhóm âm thanh trong SoundManager (0 = Súng trường, 1 = Shotgun, 2 = Shotgun nặng, 3 = SMG, 4 = Sniper)")]
        public int chiSoAmThanh = 0;

        [Tooltip("Mô tả ngắn gọn ưu điểm khẩu súng hiển thị trong UI Kho Vũ Khí / Inventory")]
        public string moTaNgan = "Cân bằng sát thương, tốc độ bắn và độ chính xác.";

        [Tooltip("Hình ảnh xem trước (Sprite) của khẩu súng hiển thị trên UI Kho Vũ Khí & HUD")]
        public Sprite iconVuKhi;

        [Header("Vật lý khối lượng súng (hảm tốc độ chạy khi cầm súng nặng)")]
        [Tooltip("Khối lượng thực tế khẩu súng (kg): súng càng nặng sẽ giảm tốc độ di chuyển của nhân vật")]
        [Range(1.5f, 16f)]
        public float khoiLuongKg = 3.4f;

        /// <summary>
        /// Hệ số tốc độ di chuyển (0.72 -> 1.00) tính theo khối lượng thực tế khẩu súng:
        /// <= 2.6kg (SMG nhẹ) = 100%, tăng dần độ nặng tới >= 12.5kg (Sniper Barrett-50) = 72% (-28% tốc chạy).
        /// </summary>
        public float HeSoTocDoDiChuyen
        {
            get
            {
                float t = Mathf.InverseLerp(2.6f, 12.5f, khoiLuongKg);
                return Mathf.Lerp(1.00f, 0.72f, t);
            }
        }

        public int PhanTramGiamToc => Mathf.RoundToInt((1f - HeSoTocDoDiChuyen) * 100f);

        public string NhanKhoiLuong => PhanTramGiamToc <= 1
            ? $"{khoiLuongKg:F1}kg (Nhẹ • 100% TĐ)"
            : $"{khoiLuongKg:F1}kg (-{PhanTramGiamToc}% tốc chạy)";

        [Header("Âm thanh riêng theo từng khẩu súng (tùy chọn)")]
        [Tooltip("Danh sách tiếng bắn riêng cho khẩu súng này (ưu tiên phát trước nhóm mặc định)")]
        public AudioClip[] amThanhBanRieng;

        [Tooltip("Âm thanh nạp đạn / lên đạn riêng cho khẩu súng này")]
        public AudioClip amThanhNapDanRieng;

        [Tooltip("Cao độ âm thanh bắn (pitch cơ bản: SMG ~1.12, Shotgun nặng ~0.84, Sniper ~0.95)")]
        [Range(0.6f, 1.4f)]
        public float pitchAmThanh = 1.0f;

        [Tooltip("Âm lượng bắn tương đối của khẩu súng này")]
        [Range(0.3f, 1.0f)]
        public float amLuongBan = 0.65f;

        [Header("Thông số chiến đấu")]
        [Tooltip("Sát thương mỗi viên đạn trúng zombie")]
        public float damage = 28f;

        [Tooltip("Tốc độ bắn (số phát mỗi giây)")]
        public float tocDoBan = 8.5f;

        [Tooltip("Số tia đạn bắn ra trong 1 phát (Shotgun bắn nhiều viên tỏa)")]
        public int soVienDanToa = 1;

        [Tooltip("Góc tản đạn ngẫu nhiên theo độ")]
        public float gocTanDan = 2.2f;

        [Tooltip("Tầm bắn tối đa (mét)")]
        public float tamBan = 34f;

        [Header("Băng đạn & Nạp đạn")]
        [Tooltip("Số viên đạn tối đa trong 1 băng đạn")]
        public int dungLuongBangDan = 30;

        [Tooltip("Thời gian nạp đầy băng đạn mới (giây)")]
        public float thoiGianNapDan = 1.55f;

        [Header("Vật lý giật súng & Đẩy lùi")]
        [Tooltip("Lực đẩy lùi tác động lên zombie khi trúng đạn")]
        public float lucDayLui = 3.5f;

        [Tooltip("Độ giật lùi của thân súng mỗi phát bắn (mét)")]
        public float doGiatLui = 0.07f;

        [Tooltip("Góc ngẩng nòng súng khi giật (độ)")]
        public float gocNangNong = 4.2f;

        [Tooltip("Biên độ rung camera Cinemachine mỗi phát bắn")]
        public float doRungCamera = 0.13f;

        [Header("Hiệu ứng & Đạn nổ lan")]
        [Tooltip("Tỷ lệ kích thước tia lửa đầu nòng")]
        public float tiLeTiaLua = 1.0f;

        [Tooltip("Độ dày tia đường đạn (Bullet Tracer)")]
        public float doRongTiaDan = 0.055f;

        [Tooltip("Bật nếu đạn gây nổ lan diện rộng tại điểm trúng")]
        public bool coDanNoLan = false;

        [Tooltip("Bán kính nổ lan của đạn (mét)")]
        public float banKinhNoLan = 0f;

        [Tooltip("Số mục tiêu tối đa 1 viên đạn có thể xuyên thấu (Sniper = 2)")]
        public int soXuyenThau = 1;

        [Header("Model 3D & Tự động khớp tỷ lệ tay nhân vật")]
        [Tooltip("Prefab 3D của khẩu súng gắn vào tay người lính")]
        public GameObject modelPrefab;

        [Tooltip("Tự động cưỡng ép tỷ lệ scale khẩu súng khớp chính xác với bàn tay nhân vật khi lắp prefab mới")]
        public bool tuDongScaleTheoTay = true;

        [Tooltip("Chiều dài mục tiêu (mét) sau khi cân tỷ lệ; để 0 sẽ tự tính theo chiều dài cánh tay nhân vật & loại súng")]
        public float chieuDaiMucTieuMet = 0f;
    }
}
