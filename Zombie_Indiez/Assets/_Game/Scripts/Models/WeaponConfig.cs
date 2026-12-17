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

        [Tooltip("Chỉ số nhóm âm thanh trong SoundManager (0 = Súng trường, 1 = Shotgun)")]
        public int chiSoAmThanh = 0;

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

        [Header("Model 3D")]
        [Tooltip("Prefab 3D của khẩu súng gắn vào tay người lính")]
        public GameObject modelPrefab;
    }
}
