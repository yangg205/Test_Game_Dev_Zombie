using NUnit.Framework;
using UnityEngine;
using ZombieWar.Models;

namespace ZombieWar.Tests.EditMode
{
    /// <summary>
    /// Bộ Unit Test EditMode kiểm tra toàn bộ tầng Model (MVC):
    /// SoldierModel, GameModel, ZombieModel — hoàn toàn độc lập với Scene/UI.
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

        // ==================== SOLDIER MODEL TESTS ====================

        [Test]
        public void TC01_SoldierModel_KhoiTao_ThietLapDayDuHpTheLucVaBangDan()
        {
            var m = new SoldierModel();
            m.KhoiTao(new[] { _arConfig, _sgConfig });

            Assert.AreEqual(m.maxHp, m.HpHienTai, 0.001f);
            Assert.AreEqual(m.theLucToiDa, m.TheLucHienTai, 0.001f);
            Assert.AreEqual(30, m.DanHienTai);
            Assert.AreEqual(30, m.BangDanToiDa);
            Assert.IsFalse(m.IsDead);
            Assert.IsTrue(m.CoTheNemBom);
            Assert.AreEqual(-9.81f, m.trongLucRoi, 0.001f);
            Assert.LessOrEqual(m.banKinhTuNgam, 12f, "Bán kính tự ngắm cần ngắn để chân thật");
        }

        [Test]
        public void TC02_SoldierModel_NhanSatThuong_BatTuTamThoiVaChongAmMau()
        {
            var m = new SoldierModel { maxHp = 100f, thoiGianBatTu = 0.45f };
            m.KhoiTao();

            bool hit1 = m.NhanSatThuong(30f, 1.0f);
            bool hitBlocked = m.NhanSatThuong(30f, 1.2f); // Trong thời gian bất tử 0.45s
            bool hit2 = m.NhanSatThuong(90f, 1.6f);       // Hết bất tử -> hạ về 0, không âm

            Assert.IsTrue(hit1);
            Assert.IsFalse(hitBlocked);
            Assert.IsTrue(hit2);
            Assert.AreEqual(0f, m.HpHienTai, 0.001f);
            Assert.IsTrue(m.IsDead);
        }

        [Test]
        public void TC03_SoldierModel_HoiMau_KhongVuotMaxHpVaTuChoiKhiDayHoacChet()
        {
            var m = new SoldierModel { maxHp = 100f };
            m.KhoiTao();

            // Đầy máu -> không nhặt medkit
            Assert.AreEqual(0f, m.HoiMau(35f), 0.001f);

            // Bị mất 20 HP -> hồi 35 chỉ được cộng 20 (kẹp ở 100)
            m.NhanSatThuong(20f, 1f);
            float healed = m.HoiMau(35f);
            Assert.AreEqual(20f, healed, 0.001f);
            Assert.AreEqual(100f, m.HpHienTai, 0.001f);

            // Đã chết -> không hồi máu được nữa
            m.NhanSatThuong(150f, 3f);
            Assert.AreEqual(0f, m.HoiMau(35f), 0.001f);
            Assert.IsTrue(m.IsDead);
        }

        [Test]
        public void TC04_SoldierModel_ChayNhanhVaTheLuc_TieuHaoKietSucVaHoiPhuc()
        {
            var m = new SoldierModel
            {
                theLucToiDa = 100f,
                tocDoTieuHaoTheLuc = 50f,
                tocDoHoiTheLuc = 25f,
                nguongHoiPhucChay = 15f
            };
            m.KhoiTao();

            // Đang chạy 1s -> mất 50 thể lực
            bool sprinting = m.CapNhatChayVaTheLuc(true, true, 1f);
            Assert.IsTrue(sprinting);
            Assert.AreEqual(50f, m.TheLucHienTai, 0.01f);

            // Chạy tiếp 1.1s -> cạn kiệt, tự ngắt chạy
            bool exhausted = m.CapNhatChayVaTheLuc(true, true, 1.1f);
            Assert.IsFalse(exhausted);
            Assert.AreEqual(0f, m.TheLucHienTai, 0.01f);

            // Hồi 0.4s (+10 < ngưỡng 15) -> vẫn chưa được chạy lại
            Assert.IsFalse(m.CapNhatChayVaTheLuc(false, false, 0.4f));
            Assert.IsFalse(m.CapNhatChayVaTheLuc(true, true, 0.05f));

            // Hồi thêm 0.5s (+12.5 -> tổng > 15) -> được phép chạy lại
            m.CapNhatChayVaTheLuc(false, false, 0.5f);
            Assert.IsTrue(m.CapNhatChayVaTheLuc(true, true, 0.05f));
        }

        [Test]
        public void TC05_SoldierModel_BangDanNapDan_VaHuyNapKhiDoiSung()
        {
            var m = new SoldierModel();
            m.KhoiTao(new[] { _arConfig, _sgConfig });

            // Bắn 3 viên M4 -> còn 27/30
            Assert.IsTrue(m.TieuThuMotVienDan());
            Assert.IsTrue(m.TieuThuMotVienDan());
            Assert.IsTrue(m.TieuThuMotVienDan());
            Assert.AreEqual(27, m.DanHienTai);

            // Bắt đầu nạp đạn -> đang nạp không thể bắn
            Assert.IsTrue(m.BatDauNapDan(_arConfig));
            Assert.IsTrue(m.DangNapDan);
            Assert.IsFalse(m.CoTheBanDan());

            // Đổi sang Shotgun giữa chừng -> hủy nạp, đạn Shotgun còn nguyên 8/8
            m.DatSungHienTai(1, _sgConfig);
            Assert.IsFalse(m.DangNapDan);
            Assert.AreEqual(8, m.DanHienTai);
            Assert.AreEqual(8, m.BangDanToiDa);

            // Bắn 1 viên Shotgun rồi nạp đầy hoàn tất
            Assert.IsTrue(m.TieuThuMotVienDan());
            Assert.AreEqual(7, m.DanHienTai);
            Assert.IsTrue(m.BatDauNapDan(_sgConfig));
            Assert.IsFalse(m.CapNhatNapDan(1.0f));
            Assert.IsTrue(m.CapNhatNapDan(1.0f)); // Xong nạp
            Assert.IsFalse(m.DangNapDan);
            Assert.AreEqual(8, m.DanHienTai);
        }

        [Test]
        public void TC06_SoldierModel_HoiChieuBom_HoatDongChinhXac()
        {
            var m = new SoldierModel { thoiGianHoiBom = 5.0f };
            m.KhoiTao();

            Assert.IsTrue(m.CoTheNemBom);
            m.BatDauHoiBom();
            Assert.IsFalse(m.CoTheNemBom);

            m.CapNhatHoiBom(3.0f);
            Assert.AreEqual(2.0f, m.ThoiGianHoiBomConLai, 0.01f);
            Assert.IsFalse(m.CoTheNemBom);

            m.CapNhatHoiBom(2.5f);
            Assert.AreEqual(0f, m.ThoiGianHoiBomConLai, 0.001f);
            Assert.IsTrue(m.CoTheNemBom);
        }

        // ==================== GAME MODEL TESTS ====================

        [Test]
        public void TC07_GameModel_DemNguocSinhTon3Phut_TangDotVaThangKhiHetGio()
        {
            var gm = new GameModel { thoiGianManChoi = 180f };
            gm.DatLaiTrangThaiBanDau();
            gm.DatTrangThai(TrangThaiGame.DangChoi);

            int lastWaveEvent = 1;
            gm.OnWaveThayDoi += w => lastWaveEvent = w;

            Assert.AreEqual(1, gm.WaveHienTai);
            Assert.IsFalse(gm.CapNhatThoiGian(35f)); // 35s -> Đợt 2
            Assert.AreEqual(2, gm.WaveHienTai);
            Assert.AreEqual(2, lastWaveEvent);

            Assert.IsFalse(gm.CapNhatThoiGian(120f)); // 155s -> Đợt 6
            Assert.AreEqual(6, gm.WaveHienTai);

            Assert.IsTrue(gm.CapNhatThoiGian(30f)); // Hết 180s -> Thắng!
            Assert.AreEqual(0f, gm.ThoiGianConLai, 0.001f);
        }

        [Test]
        public void TC08_GameModel_CongKillVaDiem_ChiTinhKhiDangChoi()
        {
            var gm = new GameModel();
            gm.DatLaiTrangThaiBanDau();

            // Đang SanSang -> không cộng điểm
            gm.CongKillVaDiem(100);
            Assert.AreEqual(0, gm.SoKill);
            Assert.AreEqual(0, gm.Score);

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

        // ==================== ZOMBIE MODEL TESTS ====================

        [Test]
        public void TC09_ZombieModel_TruMauVaChet_ChiKichHoatChetMotLan()
        {
            var zm = new ZombieModel();
            zm.CauHinhChiSo(LoaiZombie.Thuong, 70f, 3.2f, 10f, 1.75f, 100, 68f, 0.65f, 1f);

            Assert.IsFalse(zm.TruMau(30f));
            Assert.AreEqual(40f, zm.HpHienTai, 0.001f);
            Assert.IsFalse(zm.IsDead);

            Assert.IsTrue(zm.TruMau(50f)); // Chết lần đầu -> true
            Assert.IsTrue(zm.IsDead);
            Assert.AreEqual(0f, zm.HpHienTai, 0.001f);

            Assert.IsFalse(zm.TruMau(20f)); // Đã chết -> không kích hoạt lại
        }

        [Test]
        public void TC10_ZombieModel_TangDoKhoTheoThoiGian_TangHpVaTocDoHopLy()
        {
            var zm = new ZombieModel();
            zm.CauHinhChiSo(LoaiZombie.ChayNhanh, 50f, 4.0f, 12f, 1.75f, 150, 48f, 0.45f, 1.15f);

            zm.TangDoKhoTheoThoiGian(1.0f); // Cuối trận (+45% HP, +25% speed)
            Assert.AreEqual(72.5f, zm.maxHp, 0.01f);
            Assert.AreEqual(5.0f, zm.speed, 0.01f);
        }
    }
}
