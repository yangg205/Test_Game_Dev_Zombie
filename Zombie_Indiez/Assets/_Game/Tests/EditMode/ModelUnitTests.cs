using NUnit.Framework;
using UnityEngine;
using ZombieWar.Models;
using ZombieWar.Services;

namespace ZombieWar.Tests.EditMode
{
    /// <summary>
    /// BỘ UNIT TEST TẦNG MODEL & LOGIC THUẦN (EditMode — không phụ thuộc Scene/UI).
    /// Mỗi test ghi rõ: [Category] nhóm chức năng, [Description] vấn đề đang kiểm tra & rủi ro nếu lỗi,
    /// và cấu trúc 3 bước rõ ràng: 1. CHUẨN BỊ (Arrange) -> 2. THỰC THI (Act) -> 3. KIỂM CHỨNG (Assert).
    /// </summary>
    [TestFixture]
    public class ModelUnitTests
    {
        private WeaponConfig _arConfig;
        private WeaponConfig _sgConfig;

        [SetUp]
        public void SetUp()
        {
            _arConfig = ScriptableObject.CreateInstance<WeaponConfig>();
            _arConfig.tenVuKhi = "M4-TACTICAL";
            _arConfig.dungLuongBangDan = 30;
            _arConfig.thoiGianNapDan = 1.5f;
            _arConfig.tamBan = 34f;

            _sgConfig = ScriptableObject.CreateInstance<WeaponConfig>();
            _sgConfig.tenVuKhi = "JACKHAMMER";
            _sgConfig.dungLuongBangDan = 8;
            _sgConfig.thoiGianNapDan = 1.85f;
            _sgConfig.tamBan = 24f;
        }

        [TearDown]
        public void TearDown()
        {
            if (_arConfig != null) Object.DestroyImmediate(_arConfig);
            if (_sgConfig != null) Object.DestroyImmediate(_sgConfig);
        }

        // ==================== NHÓM 1: LOGIC NGƯỜI LÍNH (SOLDIER MODEL) ====================

        /// <summary>
        /// Vấn đề kiểm tra: Trạng thái khởi tạo đầu trận của nhân vật (HP, Thể lực, Đạn, Bom, Trọng lực).
        /// Rủi ro nếu lỗi: Vào game bị 0 máu chết ngay, băng đạn rỗng 0 viên, hoặc nhân vật rơi sai trọng lực.
        /// </summary>
        [Test, Category("01_NguoiLinh_Model")]
        [Description("Kiểm tra khởi tạo đầu trận: đủ 100 HP, 100 Thể lực, đầy băng đạn 30 viên, sẵn sàng ném bom & trọng lực chuẩn -9.81 m/s².")]
        public void TC01_SoldierModel_KhoiTao_ThietLapDayDuHpTheLucVaBangDan()
        {
            // 1. CHUẨN BỊ (Arrange)
            var model = new SoldierModel();

            // 2. THỰC THI (Act)
            model.KhoiTao(new[] { _arConfig, _sgConfig });

            // 3. KIỂM CHỨNG (Assert)
            Assert.AreEqual(model.maxHp, model.HpHienTai, 0.001f, "Máu đầu trận phải đầy 100% MaxHP");
            Assert.AreEqual(model.theLucToiDa, model.TheLucHienTai, 0.001f, "Thể lực chạy đầu trận phải đầy 100%");
            Assert.AreEqual(30, model.DanHienTai, "Băng đạn khẩu súng đầu tiên phải đầy 30 viên");
            Assert.AreEqual(30, model.BangDanToiDa);
            Assert.IsFalse(model.IsDead, "Nhân vật vừa sinh ra không được ở trạng thái chết");
            Assert.IsTrue(model.CoTheNemBom, "Bom phải sẵn sàng ném ngay đầu trận");
            Assert.AreEqual(-9.81f, model.trongLucRoi, 0.001f, "Trọng lực kéo nhân vật phải chuẩn Trái Đất -9.81 m/s²");
            Assert.LessOrEqual(model.banKinhTuNgam, 12f, "Bán kính tự ngắm cần ngắn <= 12m để giữ cảm giác chân thật");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Cơ chế nhận sát thương, miễn nhiễm tạm thời (i-frame 0.45s) và chặn HP âm.
        /// Rủi ro nếu lỗi: Bị đàn zombie chạm cùng 1 frame làm tụt 100 -> 0 HP tức thì (one-shot oan) hoặc hiện HP âm (-20/100).
        /// </summary>
        [Test, Category("01_NguoiLinh_Model")]
        [Description("Kiểm tra chống nhận sát thương liên hoàn trong 0.45s bất tử tạm thời và kẹp HP tối thiểu bằng 0 (không bao giờ âm).")]
        public void TC02_SoldierModel_NhanSatThuong_BatTuTamThoiVaChongAmMau()
        {
            // 1. CHUẨN BỊ (Arrange)
            var model = new SoldierModel { maxHp = 100f, thoiGianBatTu = 0.45f };
            model.KhoiTao();

            // 2. THỰC THI (Act)
            bool trungDon1 = model.NhanSatThuong(30f, 1.0f);       // Nhận 30 sát thương -> còn 70 HP
            bool biChanTrongIFrame = model.NhanSatThuong(30f, 1.2f); // Mới qua 0.2s < 0.45s -> phải bị chặn
            bool trungDonChiMang = model.NhanSatThuong(90f, 1.6f); // Qua 0.6s > 0.45s -> trừ quá 70 HP -> kẹp về 0

            // 3. KIỂM CHỨNG (Assert)
            Assert.IsTrue(trungDon1, "Đòn đánh đầu tiên phải gây sát thương hợp lệ");
            Assert.IsFalse(biChanTrongIFrame, "Đòn đánh trong cửa sổ bất tử 0.45s phải bị chặn");
            Assert.IsTrue(trungDonChiMang, "Đòn sau khi hết bất tử phải được tính bình thường");
            Assert.AreEqual(0f, model.HpHienTai, 0.001f, "Máu không bao giờ được phép giảm xuống số âm");
            Assert.IsTrue(model.IsDead, "Khi HP = 0 cờ IsDead phải bật true");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Nhặt Hộp Cấp Cứu hồi máu không vượt MaxHP, không tiêu tốn hộp khi đang đầy máu hoặc đã chết.
        /// Rủi ro nếu lỗi: Đang 100/100 HP vẫn ăn mất hộp cấp cứu lãng phí, hoặc máu vượt thành 115/100, hoặc hồi sinh sau khi chết.
        /// </summary>
        [Test, Category("01_NguoiLinh_Model")]
        [Description("Kiểm tra hồi máu Medkit: từ chối khi đầy máu/đã chết và kẹp trần đúng 100 MaxHP.")]
        public void TC03_SoldierModel_HoiMau_KhongVuotMaxHpVaTuChoiKhiDayHoacChet()
        {
            // 1. CHUẨN BỊ (Arrange)
            var model = new SoldierModel { maxHp = 100f };
            model.KhoiTao();

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            Assert.AreEqual(0f, model.HoiMau(35f), 0.001f, "Đang đầy 100 HP không được ăn hộp cấp cứu");

            model.NhanSatThuong(20f, 1f); // Còn 80 HP
            float luongHoiThucTe = model.HoiMau(35f); // Chỉ thiếu 20 HP -> chỉ hồi tối đa 20
            Assert.AreEqual(20f, luongHoiThucTe, 0.001f, "Hồi máu phải dừng tại trần MaxHP");
            Assert.AreEqual(100f, model.HpHienTai, 0.001f);

            model.NhanSatThuong(150f, 3f); // Tử vong
            Assert.AreEqual(0f, model.HoiMau(35f), 0.001f, "Nhân vật đã chết không được phép hồi máu");
            Assert.IsTrue(model.IsDead);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Cơ chế chạy nhanh (Sprint) tiêu hao thể lực, ngắt khi kiệt sức và chỉ chạy lại khi hồi đủ ngưỡng.
        /// Rủi ro nếu lỗi: Người chơi chạy nhanh vô hạn không tốn thể lực, hoặc bị nhấp nháy bật/tắt chạy liên tục ở mức 0.1 thể lực.
        /// </summary>
        [Test, Category("01_NguoiLinh_Model")]
        [Description("Kiểm tra thanh thể lực chạy: tiêu hao khi giữ Chạy, ngắt khi cạn kiệt và khóa chạy cho tới khi hồi đủ ngưỡng.")]
        public void TC04_SoldierModel_ChayNhanhVaTheLuc_TieuHaoKietSucVaHoiPhuc()
        {
            // 1. CHUẨN BỊ (Arrange)
            var model = new SoldierModel
            {
                theLucToiDa = 100f,
                tocDoTieuHaoTheLuc = 50f,
                tocDoHoiTheLuc = 25f,
                nguongHoiPhucChay = 15f
            };
            model.KhoiTao();

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            Assert.IsTrue(model.CapNhatChayVaTheLuc(true, true, 1f), "Giữ Chạy 1s phải đang chạy nhanh");
            Assert.AreEqual(50f, model.TheLucHienTai, 0.01f, "Sau 1s chạy phải giảm đúng 50 thể lực");

            Assert.IsFalse(model.CapNhatChayVaTheLuc(true, true, 1.1f), "Khi thể lực về 0 phải tự ngắt chạy (kiệt sức)");
            Assert.AreEqual(0f, model.TheLucHienTai, 0.01f);

            // Hồi 0.4s (+10 thể lực < ngưỡng 15) -> vẫn chưa được chạy lại để tránh giật
            Assert.IsFalse(model.CapNhatChayVaTheLuc(false, false, 0.4f));
            Assert.IsFalse(model.CapNhatChayVaTheLuc(true, true, 0.05f), "Chưa hồi đủ ngưỡng 15 thì chưa được bật chạy lại");

            // Hồi thêm 0.5s (+12.5 -> tổng > 15) -> được phép chạy lại
            model.CapNhatChayVaTheLuc(false, false, 0.5f);
            Assert.IsTrue(model.CapNhatChayVaTheLuc(true, true, 0.05f), "Khi đã vượt ngưỡng hồi phục phải chạy lại bình thường");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Trừ đạn từng viên, khóa bắn khi đang nạp đạn, hủy nạp giữa chừng khi đổi súng và nạp đầy sau đủ thời gian.
        /// Rủi ro nếu lỗi: Vừa nạp đạn vừa bắn được (hack tốc bắn), hoặc đổi súng làm kẹt trạng thái đang nạp vĩnh viễn.
        /// </summary>
        [Test, Category("01_NguoiLinh_Model")]
        [Description("Kiểm tra băng đạn độc lập từng súng: trừ đạn khi bắn, chặn bắn lúc nạp, hủy nạp khi đổi súng và hồi đầy sau khi nạp xong.")]
        public void TC05_SoldierModel_BangDanNapDan_VaHuyNapKhiDoiSung()
        {
            // 1. CHUẨN BỊ (Arrange)
            var model = new SoldierModel();
            model.KhoiTao(new[] { _arConfig, _sgConfig });

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            Assert.IsTrue(model.TieuThuMotVienDan());
            Assert.IsTrue(model.TieuThuMotVienDan());
            Assert.IsTrue(model.TieuThuMotVienDan());
            Assert.AreEqual(27, model.DanHienTai, "Bắn 3 viên M4 phải còn đúng 27/30");

            Assert.IsTrue(model.BatDauNapDan(_arConfig));
            Assert.IsTrue(model.DangNapDan);
            Assert.IsFalse(model.CoTheBanDan(), "Đang nạp đạn tuyệt đối không được phép bắn");

            // Đổi sang ô 1 (Shotgun) giữa chừng -> phải tự hủy nạp M4, Shotgun vẫn nguyên 8/8
            model.DatSungHienTai(1, _sgConfig);
            Assert.IsFalse(model.DangNapDan, "Đổi súng phải hủy sạch trạng thái nạp đạn đang dở");
            Assert.AreEqual(8, model.DanHienTai);
            Assert.AreEqual(8, model.BangDanToiDa);

            // Bắn 1 viên Shotgun rồi nạp hoàn tất (1.85s)
            Assert.IsTrue(model.TieuThuMotVienDan());
            Assert.AreEqual(7, model.DanHienTai);
            Assert.IsTrue(model.BatDauNapDan(_sgConfig));
            Assert.IsFalse(model.CapNhatNapDan(1.0f), "Chưa đủ 1.85s thì chưa xong nạp");
            Assert.IsTrue(model.CapNhatNapDan(1.0f), "Đủ 2.0s >= 1.85s phải hoàn tất nạp đầy");
            Assert.IsFalse(model.DangNapDan);
            Assert.AreEqual(8, model.DanHienTai);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Thời gian hồi chiêu ném bom (5 giây).
        /// Rủi ro nếu lỗi: Người chơi spam ném bom liên tục không hồi chiêu hoặc bị khóa bom mãi mãi không hồi lại được.
        /// </summary>
        [Test, Category("01_NguoiLinh_Model")]
        [Description("Kiểm tra bộ đếm hồi chiêu ném bom 5 giây: khóa khi đang hồi và tự mở lại đúng khi hết giờ.")]
        public void TC06_SoldierModel_HoiChieuBom_HoatDongChinhXac()
        {
            // 1. CHUẨN BỊ (Arrange)
            var model = new SoldierModel { thoiGianHoiBom = 5.0f };
            model.KhoiTao();

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            Assert.IsTrue(model.CoTheNemBom);
            model.BatDauHoiBom();
            Assert.IsFalse(model.CoTheNemBom, "Ngay sau khi ném phải khóa nút bom");

            model.CapNhatHoiBom(3.0f);
            Assert.AreEqual(2.0f, model.ThoiGianHoiBomConLai, 0.01f);
            Assert.IsFalse(model.CoTheNemBom);

            model.CapNhatHoiBom(2.5f);
            Assert.AreEqual(0f, model.ThoiGianHoiBomConLai, 0.001f);
            Assert.IsTrue(model.CoTheNemBom, "Hết 5 giây bom phải sẵn sàng trở lại");
        }

        // ==================== NHÓM 2: LOGIC VÒNG ĐỜI TRẬN ĐẤU (GAME MODEL) ====================

        /// <summary>
        /// Vấn đề kiểm tra: Đồng hồ sinh tồn 3 phút (180s), tăng đợt zombie từ Đợt 1 -> Đợt 6 và điều kiện chiến thắng khi hết giờ.
        /// Rủi ro nếu lỗi: Hết 3 phút nhưng game không xử thắng, hoặc mãi kẹt ở Đợt 1 không tăng độ khó.
        /// </summary>
        [Test, Category("02_TranDau_Model")]
        [Description("Kiểm tra đồng hồ sinh tồn 180s: tăng tuần tự Đợt 1 -> 6, phát sự kiện chuyển đợt và báo Chiến thắng khi về 00:00.")]
        public void TC07_GameModel_DemNguocSinhTon3Phut_TangDotVaThangKhiHetGio()
        {
            // 1. CHUẨN BỊ (Arrange)
            var gm = new GameModel { thoiGianManChoi = 180f };
            gm.DatLaiTrangThaiBanDau();
            gm.DatTrangThai(TrangThaiGame.DangChoi);

            int dotMoiNhat = 1;
            gm.OnWaveThayDoi += w => dotMoiNhat = w;

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            Assert.AreEqual(1, gm.WaveHienTai);
            Assert.IsFalse(gm.CapNhatThoiGian(35f)); // Đã qua 35s -> Đợt 2
            Assert.AreEqual(2, gm.WaveHienTai, "Sau 30 giây đầu phải chuyển lên Đợt 2");
            Assert.AreEqual(2, dotMoiNhat);

            Assert.IsFalse(gm.CapNhatThoiGian(120f)); // Đã qua 155s -> Đợt 6
            Assert.AreEqual(6, gm.WaveHienTai);

            Assert.IsTrue(gm.CapNhatThoiGian(30f), "Hết đủ 180 giây phải trả về true báo Chiến thắng");
            Assert.AreEqual(0f, gm.ThoiGianConLai, 0.001f);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Ghi nhận số Hạ gục và Điểm số chỉ được phép tính khi trạng thái là DangChoi.
        /// Rủi ro nếu lỗi: Zombie chết sót khi đã kết thúc trận hoặc đang tạm dừng vẫn tiếp tục cộng điểm sai lệch thống kê.
        /// </summary>
        [Test, Category("02_TranDau_Model")]
        [Description("Kiểm tra chống cộng điểm sai trạng thái: chỉ tính Kill & Score khi TrangThai == DangChoi.")]
        public void TC08_GameModel_CongKillVaDiem_ChiTinhKhiDangChoi()
        {
            // 1. CHUẨN BỊ (Arrange)
            var gm = new GameModel();
            gm.DatLaiTrangThaiBanDau();

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            gm.CongKillVaDiem(100);
            Assert.AreEqual(0, gm.SoKill, "Khi đang ở Menu (SanSang) không được cộng Kill");
            Assert.AreEqual(0, gm.Score, "Khi đang ở Menu (SanSang) không được cộng Điểm");

            gm.DatTrangThai(TrangThaiGame.DangChoi);
            int evtKills = 0, evtScore = 0;
            gm.OnKillVaDiemThayDoi += (k, s) => { evtKills = k; evtScore = s; };

            gm.CongKillVaDiem(150);
            gm.CongKillVaDiem(1000);
            Assert.AreEqual(2, gm.SoKill);
            Assert.AreEqual(1150, gm.Score);
            Assert.AreEqual(2, evtKills);
            Assert.AreEqual(1150, evtScore);
        }

        // ==================== NHÓM 3: LOGIC ZOMBIE (ZOMBIE MODEL) ====================

        /// <summary>
        /// Vấn đề kiểm tra: Trừ máu Zombie và đảm bảo cờ chết chỉ kích hoạt đúng 1 lần duy nhất.
        /// Rủi ro nếu lỗi: Shotgun bắn 6 viên ghém trúng cùng 1 zombie làm nó chết 6 lần và cộng 6 lần điểm/kill oan.
        /// </summary>
        [Test, Category("03_Zombie_Model")]
        [Description("Kiểm tra chống cộng đúp Kill khi Shotgun/Bom trúng nhiều tia vào cùng 1 zombie đã tử vong.")]
        public void TC09_ZombieModel_TruMauVaChet_ChiKichHoatChetMotLan()
        {
            // 1. CHUẨN BỊ (Arrange)
            var zm = new ZombieModel();
            zm.CauHinhChiSo(LoaiZombie.Thuong, 70f, 3.2f, 10f, 1.75f, 100, 68f, 0.65f, 1f);

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            Assert.IsFalse(zm.TruMau(30f), "Còn 40 HP thì chưa chết");
            Assert.AreEqual(40f, zm.HpHienTai, 0.001f);
            Assert.IsFalse(zm.IsDead);

            Assert.IsTrue(zm.TruMau(50f), "Phát kết liễu đầu tiên phải trả về true");
            Assert.IsTrue(zm.IsDead);
            Assert.AreEqual(0f, zm.HpHienTai, 0.001f);

            Assert.IsFalse(zm.TruMau(20f), "Zombie đã chết rồi bắn bồi thêm tuyệt đối không được báo chết lần 2");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Tăng tiến độ khó Zombie theo thời gian trận đấu (+45% HP, +25% tốc chạy lúc cuối trận).
        /// Rủi ro nếu lỗi: Cuối trận zombie quá yếu gây nhàm chán hoặc nhân sai hệ số khiến zombie bất tử/chạy quá tốc độ.
        /// </summary>
        [Test, Category("03_Zombie_Model")]
        [Description("Kiểm tra tăng tiến chỉ số Zombie cuối trận (cuongDo = 1.0): HP tăng đúng +45% (72.5) và tốc độ tăng +25% (5.0).")]
        public void TC10_ZombieModel_TangDoKhoTheoThoiGian_TangHpVaTocDoHopLy()
        {
            // 1. CHUẨN BỊ (Arrange)
            var zm = new ZombieModel();
            zm.CauHinhChiSo(LoaiZombie.ChayNhanh, 50f, 4.0f, 12f, 1.75f, 150, 48f, 0.45f, 1.15f);

            // 2. THỰC THI (Act)
            zm.TangDoKhoTheoThoiGian(1.0f);

            // 3. KIỂM CHỨNG (Assert)
            Assert.AreEqual(72.5f, zm.maxHp, 0.01f, "Cuối trận HP phải tăng đúng +45% (50 -> 72.5)");
            Assert.AreEqual(5.0f, zm.speed, 0.01f, "Cuối trận tốc độ phải tăng đúng +25% (4.0 -> 5.0)");
        }

        // ==================== NHÓM 4: CHUẨN BỊ 30s, KHỐI LƯỢNG SÚNG, INVENTORY & VẬT LIỆU ====================

        /// <summary>
        /// Vấn đề kiểm tra: Bộ đếm 30 giây giai đoạn Chuẩn bị chọn súng trước khi zombie tràn vào.
        /// Rủi ro nếu lỗi: Đồng hồ 30s tự chạy ngầm ngay từ Menu chính, hoặc hết 30s không tự động chuyển sang chiến đấu.
        /// </summary>
        [Test, Category("04_ChuanBi_VuKhi_VatLieu")]
        [Description("Kiểm tra đồng hồ chuẩn bị 30s: không đếm lùi ở Menu, đếm chính xác ở trạng thái ChuanBi và tự báo vào trận khi về 0s.")]
        public void TC35_GameModel_ChuKyChuanBi30s_DemNguocVaChuyenTrangThai()
        {
            // 1. CHUẨN BỊ (Arrange)
            var gm = new GameModel { thoiGianChuanBi = 30f };
            gm.DatLaiTrangThaiBanDau();

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            Assert.IsFalse(gm.CapNhatThoiGianChuanBi(10f), "Khi đang ở Menu (SanSang) không được đếm lùi 30s");
            Assert.AreEqual(30f, gm.ThoiGianChuanBiConLai, 0.001f);

            gm.DatTrangThai(TrangThaiGame.ChuanBi);
            Assert.IsFalse(gm.CapNhatThoiGianChuanBi(12.5f));
            Assert.AreEqual(17.5f, gm.ThoiGianChuanBiConLai, 0.01f);

            Assert.IsTrue(gm.CapNhatThoiGianChuanBi(18.0f), "Hết 30s chuẩn bị phải trả về true để tự vào chiến đấu");
            Assert.AreEqual(0f, gm.ThoiGianChuanBiConLai, 0.001f);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Tính chất vật lý khối lượng từng khẩu súng làm giảm tốc độ di chuyển nhân vật.
        /// Rủi ro nếu lỗi: Cầm Sniper nặng 12.5kg chạy nhanh y hệt SMG 2.4kg, mất tính cân bằng chiến thuật & vật lý.
        /// </summary>
        [Test, Category("04_ChuanBi_VuKhi_VatLieu")]
        [Description("Kiểm tra công thức vật lý khối lượng súng: SMG 2.4kg giữ 100% tốc chạy, Shotgun 5.8kg giảm vừa, Sniper 12.5kg giảm còn 72% (-28%).")]
        public void TC36_WeaponConfig_VatLyKhoiLuongVaHeSoTocDoChay()
        {
            // 1. CHUẨN BỊ (Arrange)
            var sungNhe = ScriptableObject.CreateInstance<WeaponConfig>();
            sungNhe.khoiLuongKg = 2.4f;
            var sungVua = ScriptableObject.CreateInstance<WeaponConfig>();
            sungVua.khoiLuongKg = 5.8f;
            var sungNang = ScriptableObject.CreateInstance<WeaponConfig>();
            sungNang.khoiLuongKg = 12.5f;

            // 2 & 3. KIỂM CHỨNG (Assert)
            Assert.AreEqual(1.00f, sungNhe.HeSoTocDoDiChuyen, 0.001f, "Súng nhẹ <= 2.6kg phải giữ nguyên 100% tốc chạy");
            Assert.Greater(sungNhe.HeSoTocDoDiChuyen, sungVua.HeSoTocDoDiChuyen);
            Assert.Greater(sungVua.HeSoTocDoDiChuyen, sungNang.HeSoTocDoDiChuyen);
            Assert.AreEqual(0.72f, sungNang.HeSoTocDoDiChuyen, 0.01f, "Sniper 12.5kg phải hãm tốc chạy về 72% (-28%)");
            Assert.IsTrue(sungNang.NhanKhoiLuong.Contains("12.5kg"), "Nhãn chú thích phải hiển thị rõ khối lượng kg");
            Assert.IsTrue(sungNhe.NhanKhoiLuong.Contains("100%"), "Súng nhẹ phải hiển thị chú thích 100% tốc độ");

            Object.DestroyImmediate(sungNhe);
            Object.DestroyImmediate(sungVua);
            Object.DestroyImmediate(sungNang);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Thay nóng súng mới vào ô Inventory đang cầm trong lúc đang nạp đạn dở.
        /// Rủi ro nếu lỗi: Đổi khẩu BARRETT-50 vào ô đang nạp dở M4 bị giữ nguyên băng đạn cũ 30 viên hoặc bị kẹt nạp đạn.
        /// </summary>
        [Test, Category("04_ChuanBi_VuKhi_VatLieu")]
        [Description("Kiểm tra thay nóng súng tại ô Inventory đang cầm: tự hủy nạp dở và cấp đầy đúng băng đạn của khẩu mới.")]
        public void TC37_SoldierModel_CapNhatSungTaiO_NapDayBangDanVaHuyNapDo()
        {
            // 1. CHUẨN BỊ (Arrange)
            var model = new SoldierModel();
            model.KhoiTao(new[] { _arConfig, _sgConfig });
            model.TieuThuMotVienDan();
            model.BatDauNapDan(_arConfig);
            Assert.IsTrue(model.DangNapDan);

            var sniper = ScriptableObject.CreateInstance<WeaponConfig>();
            sniper.tenVuKhi = "BARRETT-50";
            sniper.dungLuongBangDan = 5;

            // 2. THỰC THI (Act)
            model.CapNhatSungTaiO(0, sniper);

            // 3. KIỂM CHỨNG (Assert)
            Assert.IsFalse(model.DangNapDan, "Thay súng mới vào ô đang nạp phải hủy nạp dở ngay");
            Assert.AreEqual(5, model.DanHienTai, "Khẩu súng mới trang bị phải đầy băng 5/5");
            Assert.AreEqual(5, model.BangDanToiDa);

            Object.DestroyImmediate(sniper);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Bộ phân loại chất liệu đồ vật để phát âm thanh va chạm đạn đúng vật thể (Kim loại / Gỗ / Bê tông / Đất).
        /// Rủi ro nếu lỗi: Bắn vào xe tăng/thùng phuy không ra tiếng kim loại, bắn vào hòm gỗ không ra tiếng gỗ, hoặc crash khi gặp vật lạ.
        /// </summary>
        [Test, Category("04_ChuanBi_VuKhi_VatLieu")]
        [Description("Kiểm tra phân loại 14 mẫu tên đồ vật vào đúng 4 nhóm chất liệu va chạm (Kim loại, Gỗ, Bê tông/Đá, Đất/Cát) và xử lý an toàn chuỗi lạ.")]
        public void TC38_SurfaceImpactClassifier_PhanLoaiDayDu4ChatLieuVaKhongXacDinh()
        {
            // Kim loại: trực thăng, thùng phuy, xe Hummer
            Assert.AreEqual(LoaiBeMatVaCham.KimLoai, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("helicopter_001"));
            Assert.AreEqual(LoaiBeMatVaCham.KimLoai, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("barrel_005"));
            Assert.AreEqual(LoaiBeMatVaCham.KimLoai, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("hummer_003"));

            // Gỗ: bàn gỗ, chòi canh gỗ, cây thông
            Assert.AreEqual(LoaiBeMatVaCham.Go, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("table_002"));
            Assert.AreEqual(LoaiBeMatVaCham.Go, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("tower_003"));
            Assert.AreEqual(LoaiBeMatVaCham.Go, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("pine_01"));

            // Bê tông / Đá: rào đường, tảng đá, vách núi
            Assert.AreEqual(LoaiBeMatVaCham.BeTongDa, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("road_barrier_01"));
            Assert.AreEqual(LoaiBeMatVaCham.BeTongDa, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("rockbigc"));
            Assert.AreEqual(LoaiBeMatVaCham.BeTongDa, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("sm_cliffs_01"));

            // Đất / Cát / Vải bạt / Lốp: lều, lốp xe, bao cát
            Assert.AreEqual(LoaiBeMatVaCham.DatCat, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("tent_002"));
            Assert.AreEqual(LoaiBeMatVaCham.DatCat, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("tires_001"));
            Assert.AreEqual(LoaiBeMatVaCham.DatCat, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("sandbag"));

            // Vật thể không xác định -> trả về KhongXacDinh an toàn (không phát tiếng sai)
            Assert.AreEqual(LoaiBeMatVaCham.KhongXacDinh, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa(""));
            Assert.AreEqual(LoaiBeMatVaCham.KhongXacDinh, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("unknown_xyz_999"));
        }
    }
}
