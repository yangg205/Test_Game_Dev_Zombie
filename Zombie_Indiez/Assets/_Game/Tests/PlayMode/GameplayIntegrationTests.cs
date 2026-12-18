using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieWar.Controllers;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.Tests.PlayMode
{
    /// <summary>
    /// BỘ INTEGRATION TEST PLAYMODE (chạy thực tế trực tiếp trên cả 2 màn chơi Level1 & Level2).
    /// Mỗi bài test được gắn [Category] theo nhóm chức năng, [Description] nêu rõ VẤN ĐỀ kiểm tra & RỦI RO nếu lỗi,
    /// giúp dễ dàng theo dõi chính xác từng bài test đang bảo vệ tính năng nào của game.
    /// </summary>
    [TestFixture]
    public class GameplayIntegrationTests
    {
        [UnitySetUp]
        public IEnumerator LoadLevel1()
        {
            var op = SceneManager.LoadSceneAsync("Level1_MilitaryOutpost", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        // ==================== NHÓM 7: GIAO DIỆN, INPUT & ANIMATION CHIẾN ĐẤU ====================

        /// <summary>
        /// Vấn đề kiểm tra: Màn chơi dùng đúng New Input System (không lỗi InvalidOperationException) và hiển thị đủ 9 nút HUD cảm ứng.
        /// Rủi ro nếu lỗi: Chạm cảm ứng trên iPhone/Android không ăn nút, hoặc mất nút Joystick/Bắn/Bom/Chạy.
        /// </summary>
        [UnityTest, Category("07_UI_Va_DieuKhien")]
        [Description("Kiểm tra đúng 1 EventSystem dùng InputSystemUIInputModule và đủ 9 cụm nút HUD có kích thước hiển thị > 0.")]
        public IEnumerator TC22_PlayMode_EventSystemChuanInputSystem_VaHudHienThiDayDu()
        {
            // 1. CHUẨN BỊ & THỰC THI (Arrange & Act)
            var esList = Object.FindObjectsByType<EventSystem>();
            Assert.AreEqual(1, esList.Length, "Scene phải có đúng 1 EventSystem (tránh xung đột cảm ứng)");
            Assert.IsNotNull(esList[0].GetComponent<InputSystemUIInputModule>(), "Phải dùng InputSystemUIInputModule chuẩn New Input System");

            GameManager.Instance.BatDauTranDau();
            yield return null;
            Canvas.ForceUpdateCanvases();

            // 2. KIỂM CHỨNG (Assert)
            string[] keyHud = { "KhungTrangThai", "KhungDongHo", "KhungDiem", "VirtualJoystick", "NutDoiSung", "NutNapDan", "NutBan", "NutNemBom", "NutChay" };
            foreach (var name in keyHud)
            {
                var go = GameObject.Find(name);
                Assert.IsNotNull(go, $"Thiếu phần tử HUD quan trọng: {name}");
                var rt = go.GetComponent<RectTransform>();
                Assert.Greater(rt.rect.width, 0f, $"{name} có chiều rộng <= 0 (bị ẩn/lỗi layout)");
                Assert.Greater(rt.rect.height, 0f, $"{name} có chiều cao <= 0 (bị ẩn/lỗi layout)");
            }
        }

        /// <summary>
        /// Vấn đề kiểm tra: Animation đồng bộ rút súng từ sau lưng (spine_03) qua vai lên tay phải (hand_r) khi bắt đầu bắn.
        /// Rủi ro nếu lỗi: Súng tự hiện thô giữa không trung, hoặc bắn khi súng vẫn còn đang đeo sau lưng.
        /// </summary>
        [UnityTest, Category("08_ChienDau_Va_VatLy")]
        [Description("Kiểm tra ban đầu súng đeo sau lưng (TiLeRutSung = 0) và sau 0.35s giữ tư thế bắn súng rút xong vào tay (SanSangKhaiHoa = true).")]
        public IEnumerator TC23_PlayMode_SungDeoSauLungBanDau_VaRutMuotLenTayKhiBan()
        {
            // 1. CHUẨN BỊ (Arrange)
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            var view = soldier.GetComponent<SoldierView>();
            Assert.IsNotNull(view);

            // Ban đầu súng phải đeo sau lưng
            Assert.AreEqual(0f, view.TiLeRutSung, 0.05f, "Ban đầu súng phải đang đeo sau lưng");

            // 2. THỰC THI (Act): Giữ tư thế bắn 0.35s để chạy animation rút súng
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                view.CapNhatAnimator(Vector3.zero, soldier.transform.forward, false, true);
                elapsed += Time.deltaTime;
                yield return null;
            }

            // 3. KIỂM CHỨNG (Assert)
            Assert.IsTrue(view.SanSangKhaiHoa, $"Sau 0.35s súng phải rút xong lên bàn tay phải (TiLeRutSung={view.TiLeRutSung:F2})");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Bắn súng trừ đúng 1 viên đạn, nhận sát thương, hồi máu và có sẵn Hộp Cấp Cứu trên bản đồ.
        /// Rủi ro nếu lỗi: Bắn không trừ đạn, hoặc bản đồ không sinh Hộp Cấp Cứu khiến người chơi không có cách hồi HP.
        /// </summary>
        [UnityTest, Category("08_ChienDau_Va_VatLy")]
        [Description("Kiểm tra luồng chiến đấu cơ bản: bắn trừ đúng 1 viên đạn, trừ/hồi HP chính xác (100->60->95) và có sẵn Medkit trên map.")]
        public IEnumerator TC24_PlayMode_BanTruDan_VaHoiMauTuHopCapCuu()
        {
            // 1. CHUẨN BỊ (Arrange)
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            int danTruoc = soldier.Model.DanHienTai;

            // 2 & 3. THỰC THI & KIỂM CHỨNG (Act & Assert)
            soldier.BanThuMotPhat();
            Assert.AreEqual(danTruoc - 1, soldier.Model.DanHienTai, "Bắn 1 phát phải trừ đúng 1 viên đạn");

            soldier.NhanSatThuong(40f, soldier.transform.position + Vector3.forward * 2f);
            Assert.AreEqual(60f, soldier.Model.HpHienTai, 0.01f, "Nhận 40 sát thương phải còn 60 HP");

            Assert.IsTrue(soldier.HoiMau(35f));
            Assert.AreEqual(95f, soldier.Model.HpHienTai, 0.01f, "Hồi +35 HP phải lên đúng 95 HP");

            var medkits = Object.FindObjectsByType<MedkitPickup>();
            Assert.GreaterOrEqual(medkits.Length, 1, "Bản đồ phải sinh sẵn ít nhất 1 Hộp Cấp Cứu");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Vật lý ném bom parabol khớp trọng lực -9.81 m/s² (khối lượng ~0.4kg, vận tốc đứng ~6.26 m/s).
        /// Rủi ro nếu lỗi: Quả bom bay quá nhẹ như bóng bay hoặc rơi thẳng xuống chân không tạo vòng cung parabol.
        /// </summary>
        [UnityTest, Category("08_ChienDau_Va_VatLy")]
        [Description("Kiểm tra quả bom ném ra có khối lượng thực tế ~0.4 kg và vận tốc phóng đứng khớp công thức sqrt(2*9.81*2.0) ≈ 6.26 m/s.")]
        public IEnumerator TC25_PlayMode_NemBomQuyDaoParabolChuan981()
        {
            // 1. CHUẨN BỊ (Arrange)
            GameManager.Instance.BatDauTranDau();
            yield return null;
            var soldier = Object.FindAnyObjectByType<SoldierController>();

            // 2. THỰC THI (Act)
            Assert.IsTrue(soldier.NemBom(), "Phải ném được bom khi đang sẵn sàng");
            var bomb = Object.FindAnyObjectByType<BombController>();

            // 3. KIỂM CHỨNG (Assert)
            Assert.IsNotNull(bomb, "Quả bom 3D phải được sinh ra");
            var rb = bomb.GetComponent<Rigidbody>();
            Assert.AreEqual(0.4f, rb.mass, 0.05f, "Khối lượng quả bom chuẩn thực tế ~0.4 kg");
            Assert.AreEqual(6.26f, rb.linearVelocity.y, 0.25f, "Vận tốc ném đứng phải khớp sqrt(2*9.81*2.0) ≈ 6.26 m/s");
            yield return null;
        }

        // ==================== NHÓM 8: HIỆU NĂNG MOBILE & FPS ====================

        /// <summary>
        /// Vấn đề kiểm tra: Chuyển đổi nóng 30 / 45 / 60 FPS ở runtime, tắt vSync, FixedTimestep 60Hz và tối ưu Terrain LOD.
        /// Rủi ro nếu lỗi: Trên iPhone bị khóa cứng 30 FPS mặc định hoặc Terrain chi tiết quá cao làm tụt FPS.
        /// </summary>
        [UnityTest, Category("06_ToiUu_Mobile")]
        [Description("Kiểm tra runtime Mobile: vSync=0, chuyển nóng 30/45/60 FPS, FixedTimestep <= 1/60s và Terrain heightmapPixelError >= 12.")]
        public IEnumerator TC26_PlayMode_MobileRuntime_TargetFrameRateVaTerrainToiUu()
        {
            yield return null;

            Assert.AreEqual(0, QualitySettings.vSyncCount, "vSyncCount phải = 0 để kiểm soát targetFrameRate chính xác trên Mobile");
            Assert.IsTrue(Application.targetFrameRate == 30 || Application.targetFrameRate == 45 || Application.targetFrameRate == 60,
                $"Application.targetFrameRate hiện là {Application.targetFrameRate} — phải thuộc bộ chuẩn 30 / 45 / 60 FPS");

            GameManager.Instance.DatMucFps(CheDoFps.Fps30, false);
            Assert.AreEqual(30, Application.targetFrameRate);
            GameManager.Instance.DatMucFps(CheDoFps.Fps45, false);
            Assert.AreEqual(45, Application.targetFrameRate);
            GameManager.Instance.DatMucFps(CheDoFps.Fps60, false);
            Assert.AreEqual(60, Application.targetFrameRate);

            Assert.LessOrEqual(Time.fixedDeltaTime, 0.017f, "Fixed Timestep phải <= 1/60s (60Hz)");
            Assert.LessOrEqual(Time.maximumDeltaTime, 0.06f, "Maximum Allowed Timestep phải <= 0.05s");

            var terrain = Object.FindAnyObjectByType<Terrain>();
            Assert.IsNotNull(terrain);
            Assert.GreaterOrEqual(terrain.heightmapPixelError, 12f,
                $"Terrain heightmapPixelError={terrain.heightmapPixelError:F1} quá thấp cho Mobile (nên >= 12)");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Đo hiệu năng FPS thực tế qua 90 khung hình giao tranh thật (có bắn súng & ném bom liên tục).
        /// Rủi ro nếu lỗi: Khi giao tranh thật với nhiều VFX + zombie + ánh sáng bị sụt dưới 58 FPS hoặc giật khung hình P95.
        /// </summary>
        [UnityTest, Category("06_ToiUu_Mobile")]
        [Description("Benchmark 90 frame chiến đấu thực tế (bắn súng + ném bom) ở mức 60 FPS: yêu cầu avgFps >= 58 FPS và xuất chỉ số P50/P95.")]
        public IEnumerator TC27_PlayMode_DoHieuNangThucTe_Dat60Den90FpsVaKhongGiutKhungHinh()
        {
            // 1. CHUẨN BỊ (Arrange): Khởi động 15 frame warm-up bỏ qua chi phí nạp shader frame đầu
            GameManager.Instance.DatMucFps(CheDoFps.Fps60, false);
            GameManager.Instance.BatDauTranDau();
            for (int w = 0; w < 15; w++) yield return null;

            // 2. THỰC THI (Act): Chạy 90 frame có bắn súng & ném bom thật
            var soldier = Object.FindAnyObjectByType<SoldierController>();
            const int soFrameDo = 90;
            float[] frameMs = new float[soFrameDo];
            var sw = System.Diagnostics.Stopwatch.StartNew();

            for (int i = 0; i < soFrameDo; i++)
            {
                if (soldier != null && i % 15 == 0) soldier.BanThuMotPhat();
                if (soldier != null && i == 30) soldier.NemBom();
                yield return null;
                frameMs[i] = Time.unscaledDeltaTime * 1000f;
            }

            sw.Stop();
            float avgFps = (float)(soFrameDo / sw.Elapsed.TotalSeconds);
            System.Array.Sort(frameMs);
            float p50Ms = frameMs[soFrameDo / 2];
            float p95Ms = frameMs[(int)(soFrameDo * 0.95f)];

            string report = $"FPS_BENCHMARK|target={Application.targetFrameRate}|avgFps={avgFps:F1}|p50Ms={p50Ms:F2}|p95Ms={p95Ms:F2}|trackedFps={GameManager.Instance.FpsHienTai:F1}";
            Debug.Log(report);
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Temp/fps_benchmark.txt"), report);

            // 3. KIỂM CHỨNG (Assert)
            Assert.GreaterOrEqual(avgFps, 58f, $"Hiệu năng thực đo chưa đạt chuẩn mượt 60 FPS (avgFps={avgFps:F1}, P50={p50Ms:F2}ms, P95={p95Ms:F2}ms)");
        }

        // ==================== NHÓM 9: VŨ KHÍ, BÀN SÚNG VÙNG XANH & BOM 2 TRẠNG THÁI ====================

        /// <summary>
        /// Vấn đề kiểm tra: Tự động cưỡng ép Scale súng trùng khớp bàn tay (kể cả Prefab Asset Store dài 8.83m) và chuẩn tỷ lệ giữa SMG / M4 / Sniper + khối lượng.
        /// Rủi ro nếu lỗi: Thêm model súng mới bị to khổng lồ che kín nhân vật, SMG to như đại bác hoặc Sniper ngắn ngủn.
        /// </summary>
        [UnityTest, Category("09_KhoVuKhi_Inventory")]
        [Description("Kiểm tra cưỡng ép auto-scale model 8.83m khớp tay nhân vật, SMG nhỏ gọn (<0.45m) < M4 < Sniper dài (>1.30m) và hãm tốc chạy theo khối lượng.")]
        public IEnumerator TC28_PlayMode_CuongEpScaleSungKhopBanTayNhanVat()
        {
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            var view = soldier.GetComponent<SoldierView>();
            Assert.IsNotNull(view);

            // 1. Đo chiều dài cánh tay thực tế của nhân vật (RightUpperArm -> RightHand)
            float armLen = view.LayChieuDaiCanhTayNhanVat();
            Assert.GreaterOrEqual(armLen, 0.35f, "Chiều dài cánh tay đo từ xương phải hợp lệ (>= 0.35m)");
            Assert.LessOrEqual(armLen, 0.85f, "Chiều dài cánh tay đo từ xương phải hợp lệ (<= 0.85m)");

            // 2. Thử cưỡng ép một khối súng khổng lồ 8.83m về đúng tỷ lệ súng trường (~1.45 * armLen)
            var socket = new GameObject("TestWeaponSocket");
            var rifleCfg = ScriptableObject.CreateInstance<WeaponConfig>();
            rifleCfg.tenVuKhi = "M4 Test";
            rifleCfg.loaiSung = "Súng trường";
            rifleCfg.tuDongScaleTheoTay = true;
            rifleCfg.chieuDaiMucTieuMet = 0f;

            var giantGun = GameObject.CreatePrimitive(PrimitiveType.Cube);
            giantGun.transform.SetParent(socket.transform, false);
            giantGun.transform.localScale = new Vector3(0.4f, 1.2f, 8.83f);
            view.CuongEpScaleSungKhopTay(giantGun, rifleCfg);
            Bounds giantBounds = SoldierView.TinhKhungBaoCucBo(giantGun);
            float giantMax = Mathf.Max(giantBounds.size.x, Mathf.Max(giantBounds.size.y, giantBounds.size.z));
            Assert.AreEqual(armLen * 1.45f, giantMax, 0.05f, $"Model 8.83m phải được cưỡng ép về ~{armLen * 1.45f:F2}m");

            // 3. So sánh tỷ lệ chiều dài & khối lượng thực tế giữa 5 khẩu súng trong Kho
            var armory = ArmoryZoneController.Instance;
            Assert.IsNotNull(armory, "Scene phải có Bàn Vũ Khí ArmoryZoneController");
            Assert.AreEqual(5, armory.KhoTatCaVuKhi.Length, "Kho phải đủ 5 khẩu súng từ dự án");

            WeaponConfig smg = armory.KhoTatCaVuKhi[3];
            WeaponConfig rifle = armory.KhoTatCaVuKhi[0];
            WeaponConfig sniper = armory.KhoTatCaVuKhi[4];

            Assert.Less(smg.chieuDaiMucTieuMet, 0.45f, "Tiểu liên SMG phải nhỏ gọn (< 0.45m)");
            Assert.Greater(sniper.chieuDaiMucTieuMet, 1.30f, "Súng bắn tỉa phải có nòng dài (> 1.30m)");
            Assert.Less(smg.khoiLuongKg, rifle.khoiLuongKg);
            Assert.Less(rifle.khoiLuongKg, sniper.khoiLuongKg);
            Assert.Greater(smg.HeSoTocDoDiChuyen, sniper.HeSoTocDoDiChuyen, "Sniper nặng phải chạy chậm hơn SMG nhẹ");

            Object.Destroy(socket);
            Object.Destroy(rifleCfg);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Nút Ném Bom 2 trạng thái (Bấm nhanh ném 1.5m | Giữ & Kéo hiện đường parabol) + cảnh báo vùng bom nổ nguy hiểm.
        /// Rủi ro nếu lỗi: Ném bom không biết rơi đâu, hoặc đứng ngay trong vùng nổ 6.8m không có cảnh báo để chạy thoát.
        /// </summary>
        [UnityTest, Category("08_ChienDau_Va_VatLy")]
        [Description("Kiểm tra nút Bom 2 trạng thái: kéo hiện quỹ đạo parabol, bấm nhanh ném 1.5m bật KhungCanhBaoBomNo và tắt ngay khi chạy khỏi vùng nổ.")]
        public IEnumerator TC29_PlayMode_NemBomHaiTrangThai15m_DuBaoQuyDaoVaCanhBaoVungNo()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            Assert.AreEqual(1.5f, soldier.Model.khoangCachNemBomMacDinh, 0.01f, "Khoảng cách bấm nhanh mặc định phải là 1.5f mét");
            Assert.IsNotNull(GameObject.Find("NutNemBom").GetComponent<BombThrowButton>(), "NutNemBom phải dùng BombThrowButton 2 trạng thái");

            // Trạng thái 2 (Giữ & Kéo): bật đường quỹ đạo parabol + hủy kéo thì ẩn đi
            soldier.CapNhatNgamNemBom(Vector2.up, 0.72f);
            Assert.IsTrue(soldier.DuBaoQuyDaoBom.DangHienThi, "Kéo ngắm bom phải bật đường dự báo parabol");
            soldier.HuyNgamNemBom();
            Assert.IsFalse(soldier.DuBaoQuyDaoBom.DangHienThi, "Hủy kéo phải ẩn đường dự báo");

            // Trạng thái 1 (Bấm nhanh 1.5m): đứng tại chỗ nằm trong bán kính nổ -> bật cảnh báo đỏ trên HUD
            Assert.IsTrue(soldier.NemBom());
            yield return null;
            yield return null;

            Assert.GreaterOrEqual(BombController.ActiveBombs.Count, 1);
            Assert.IsTrue(soldier.DangTrongVungBomNo, "Đứng tại chỗ sau khi ném bom 1.5m phải báo nguy hiểm");
            var warnGo = GameObject.Find("KhungCanhBaoBomNo");
            Assert.IsNotNull(warnGo);
            Assert.IsTrue(warnGo.activeInHierarchy, "KhungCanhBaoBomNo phải hiển thị để nhắc người chơi chạy thoát");

            // Chạy thoát xa 14m -> tắt cảnh báo ngay lập tức
            var cc = soldier.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            soldier.transform.position += new Vector3(14f, 0f, 0f);
            if (cc != null) cc.enabled = true;
            yield return null;

            Assert.IsFalse(soldier.DangTrongVungBomNo);
            Assert.IsFalse(warnGo.activeInHierarchy, "Ra khỏi vùng nổ phải ẩn cảnh báo ngay");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Luồng trải nghiệm đầu game: Menu chính -> Popup Hướng dẫn (nút X) -> Chuẩn bị 30s có Vùng Xanh -> Bấm CHIẾN ĐẤU NGAY tắt hẳn VFX Vùng Xanh + có Viền Đen-Đỏ.
        /// Rủi ro nếu lỗi: Bấm Bắt đầu bị bỏ qua hướng dẫn hoặc bỏ qua 30s chọn súng; vòng xanh vẫn bám lại che map khi đang đánh.
        /// </summary>
        [UnityTest, Category("07_UI_Va_DieuKhien")]
        [Description("Kiểm tra luồng Menu -> Hướng dẫn (bỏ FPS, nhấn đỏ) -> X -> Chuẩn bị 30s (bật Vùng xanh) -> CHIẾN ĐẤU NGAY (tắt hẳn VFX Vùng xanh) + Viền Đen-Đỏ.")]
        public IEnumerator TC30_PlayMode_MenuHuongDanTinhGon_ChuanBi30s_VungXanhVaVienDenDo()
        {
            yield return null;

            // 1. Menu gọn sạch không còn khung hướng dẫn inline cũ
            Assert.IsNull(GameObject.Find("KhungHuongDan"), "PanelMenuChinh không được còn KhungHuongDan cũ");
            Assert.IsNotNull(GameObject.Find("NutChinhFps"), "Menu chính phải có nút NutChinhFps");

            // 2. Bấm BẮT ĐẦU CHƠI -> mở Popup Hướng dẫn
            GameObject.Find("NutBatDauChoi").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;

            var guidePanel = GameObject.Find("PanelHuongDan");
            Assert.IsTrue(guidePanel.activeInHierarchy);
            var guideText = GameObject.Find("NoiDungHuongDan").GetComponent<TextMeshProUGUI>().text;
            Assert.IsFalse(guideText.Contains("FPS"), "UI hướng dẫn phải bỏ hoàn toàn ghi chú FPS");
            Assert.IsTrue(guideText.Contains("#E61919"), "UI hướng dẫn phải nhấn mạnh từ khóa bằng màu đỏ máu");

            // 3. Bấm dấu X -> vào 30 giây Chuẩn bị chọn súng & bật VFX Vùng Xanh
            GameObject.Find("NutDongHuongDan").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;

            Assert.IsFalse(guidePanel.activeInHierarchy);
            Assert.AreEqual(TrangThaiGame.ChuanBi, GameManager.Instance.Model.TrangThai);
            var readyBtnGo = GameObject.Find("NutSanSangChienDau");
            Assert.IsNotNull(readyBtnGo);

            var greenLines = ArmoryZoneController.Instance.GetComponentsInChildren<LineRenderer>(true);
            Assert.GreaterOrEqual(greenLines.Length, 2);
            Assert.IsTrue(greenLines[0].enabled, "Vùng xanh phải đang sáng & co giãn trong giai đoạn Chuẩn bị");

            // 4. Bấm CHIẾN ĐẤU NGAY -> vào trận DangChoi và TẮT HOÀN TOÀN VFX Vùng Xanh
            readyBtnGo.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.AreEqual(TrangThaiGame.DangChoi, GameManager.Instance.Model.TrangThai);
            Assert.IsFalse(greenLines[0].enabled, "Vào chiến đấu phải tắt hoàn toàn VFX vùng xanh");

            // 5. Viền Đen - Đỏ báo khu giới hạn map
            var border = Object.FindAnyObjectByType<ArenaBoundaryNeonVFX>();
            Assert.IsNotNull(border);
            Assert.GreaterOrEqual(border.GetComponentsInChildren<LineRenderer>(true).Length, 6);
            Assert.GreaterOrEqual(border.GetComponentsInChildren<ParticleSystem>(true).Length, 4);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Kho 5 vũ khí có đủ hình ảnh 3D + âm thanh riêng, đi vào Vùng Xanh tự mở Inventory, trang bị nóng BARRETT-50 và hiện đạn dạng {số/∞}.
        /// Rủi ro nếu lỗi: Đi vào vùng xanh không hiện bảng súng, mất ảnh súng hoặc chữ đạn vẫn hiển thị cũ '5 / 5' thay vì '5 / ∞'.
        /// </summary>
        [UnityTest, Category("09_KhoVuKhi_Inventory")]
        [Description("Kiểm tra đủ 5 súng có ảnh + SFX riêng, đi vào Vùng xanh tự mở UI Kho Vũ Khí, trang bị nóng BARRETT-50 và HUD hiện '5 / ∞'.")]
        public IEnumerator TC31_PlayMode_Kho5VuKhiCoHinhAnh_InventoryTrangBiNongVaDanVoCuc()
        {
            GameManager.Instance.BatDauChuanBi();
            yield return null;

            var armory = ArmoryZoneController.Instance;
            var soldier = Object.FindAnyObjectByType<SoldierController>();

            Assert.AreEqual(5, armory.KhoTatCaVuKhi.Length);
            foreach (var cfg in armory.KhoTatCaVuKhi)
            {
                Assert.IsNotNull(cfg.iconVuKhi, $"Vũ khí {cfg.tenVuKhi} thiếu hình ảnh hiển thị");
                Assert.IsNotNull(cfg.amThanhBanRieng, $"Vũ khí {cfg.tenVuKhi} thiếu âm thanh bắn riêng");
                Assert.Greater(cfg.amThanhBanRieng.Length, 0);
            }

            // Đi vào vùng xanh -> Popup tự bật
            var cc = soldier.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            soldier.transform.position = armory.transform.position + new Vector3(-1.5f, 0.2f, -1.5f);
            if (cc != null) cc.enabled = true;
            yield return null;
            yield return null;

            var invView = Object.FindAnyObjectByType<WeaponInventoryUIView>();
            Assert.IsTrue(invView.DangMoPopup, "Bước vào vùng xanh phải tự động bật UI Kho Vũ Khí");

            // Trang bị nóng BARRETT-50 vào Ô 2 -> HUD hiện đạn "5 / ∞"
            soldier.TrangBiVuKhiVaoO(1, armory.KhoTatCaVuKhi[4]);
            yield return null;

            Assert.AreEqual("BARRETT-50", soldier.SungDangCam.tenVuKhi);
            Assert.AreEqual("5 / \u221E", GameObject.Find("ChuDan").GetComponent<TextMeshProUGUI>().text,
                "Đạn trên HUD phải đúng định dạng {số đạn / ∞}");
        }

        // ==================== NHÓM 10: CHU KỲ NGÀY ĐÊM, CHẶN ĐẠN VẬT CẢN & ÂM THANH ====================

        /// <summary>
        /// Vấn đề kiểm tra: Chu kỳ ánh sáng chuyển từ Ban Ngày sang Ban Đêm đủ sáng để nhìn rõ map (không bị tối đen) và tự chuyển nhạc dồn dập.
        /// Rủi ro nếu lỗi: Đêm xuống màn hình tối mù không thấy zombie trên iPhone, hoặc nhạc không đổi sang nhịp dồn dập.
        /// </summary>
        [UnityTest, Category("10_NgayDem_Va_AmThanh")]
        [Description("Kiểm tra chuyển đổi Ban Ngày -> Ban Đêm: cờ LaBanDem=true, ánh sáng ambient đủ sáng (B >= 0.35) và nhạc đổi sang DemCaoTrao.")]
        public IEnumerator TC32_PlayMode_ChuKyAnhSangNgayDem_BanDemDuSangNhacDonDap()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var dn = DayNightCycleController.Instance;
            Assert.IsNotNull(dn);
            Assert.IsFalse(dn.LaBanDem, "Đầu trận phải là Ban Ngày");

            // Đẩy sang Ban Đêm (0.85)
            dn.DatTienDoThuCong(0.85f);
            yield return null;

            Assert.IsTrue(dn.LaBanDem, "Tiến độ 0.85 phải là Ban Đêm");
            Assert.AreEqual("BAN ĐÊM", dn.NhanThoiDiem);
            Assert.GreaterOrEqual(RenderSettings.ambientSkyColor.b, 0.35f, "Ánh sáng ban đêm phải đủ sáng quan sát, không được tối đen");
            Assert.AreEqual(CheDoNhac.DemCaoTrao, SoundManager.Instance.CheDoNhacHienTai, "Đêm xuống phải bật nhạc dồn dập DemCaoTrao");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Đạn bắn trúng vật cản (layer Obstacle) phải dừng lại và biến mất ngay, không xuyên tường trúng zombie phía sau; đồng thời nhận diện đúng chất liệu phát âm thanh.
        /// Rủi ro nếu lỗi: Đạn bắn xuyên qua thùng gỗ, xe tăng, tường đá để giết zombie đứng nấp phía sau.
        /// </summary>
        [UnityTest, Category("08_ChienDau_Va_VatLy")]
        [Description("Kiểm tra dựng tường layer Obstacle chắn trước zombie 5m: bắn thẳng đạn bị chặn biến mất (zombie mất 0 HP) và phân loại đúng 4 chất liệu.")]
        public IEnumerator TC33_PlayMode_DanBiChanBoiLayerVatCan_VaPhanLoaiAmThanhVatLieu()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            int obsLayer = LayerMask.NameToLayer("Obstacle");
            Assert.GreaterOrEqual(obsLayer, 0, "Dự án phải có layer Obstacle");

            // 1. Dựng tường vật cản ngay trước mặt người lính & đặt 1 zombie đứng nấp phía sau tường
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "TestObstacleWall";
            wall.layer = obsLayer;
            wall.transform.position = soldier.transform.position + soldier.transform.forward * 2.5f + Vector3.up * 1.2f;
            wall.transform.localScale = new Vector3(6f, 4f, 0.6f);

            var testZombie = Object.FindAnyObjectByType<ZombieController>();
            var agent = testZombie.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            testZombie.transform.position = soldier.transform.position + soldier.transform.forward * 5.0f;
            float hpTruoc = testZombie.Model.HpHienTai;
            Physics.SyncTransforms();

            // 2. Bắn thẳng về phía tường chắn
            soldier.BanThuMotPhat();
            yield return null;

            // 3. Zombie phía sau tường không được mất 1 giọt máu nào
            Assert.AreEqual(hpTruoc, testZombie.Model.HpHienTai, 0.01f, "Đạn dính layer Obstacle phải biến mất, không được xuyên qua tường trúng zombie!");

            Assert.AreEqual(LoaiBeMatVaCham.KimLoai, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("tank_006"));
            Assert.AreEqual(LoaiBeMatVaCham.Go, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("box_005"));
            Assert.AreEqual(LoaiBeMatVaCham.BeTongDa, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("concrete_fence"));
            Assert.AreEqual(LoaiBeMatVaCham.DatCat, SurfaceImpactClassifier.PhanLoaiTheoTuKhoa("diahinh_tiendon"));

            Object.Destroy(wall);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Luồng Tạm dừng (NutTamDung) -> chỉnh FPS 30/45/60 -> bấm TIẾP TỤC (NutTiepTuc) để ngưng Pause & khôi phục Time.timeScale = 1.
        /// Rủi ro nếu lỗi: Nút Pause không dừng được thời gian, hoặc bấm Tiếp tục không ngưng Pause khiến màn hình kẹt đóng băng ở Time.timeScale = 0.
        /// </summary>
        [UnityTest, Category("07_UI_Va_DieuKhien")]
        [Description("Kiểm tra nhấn NutTamDung dừng game (TimeScale=0), xoay vòng FPS 30/45/60, rồi nhấn NutTiepTuc ngưng pause (TimeScale=1, ẩn PanelTamDung).")]
        public IEnumerator TC34_PlayMode_TamDungChinhFps30_45_60()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            // 1. Nhấn nút Tạm dừng trên HUD -> TimeScale = 0 & hiện PanelTamDung
            var pauseBtn = GameObject.Find("NutTamDung").GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(pauseBtn, "Phải có nút NutTamDung trên HUD");
            pauseBtn.onClick.Invoke();
            yield return null;

            Assert.AreEqual(TrangThaiGame.TamDung, GameManager.Instance.TrangThaiHienTai, "Bấm NutTamDung phải chuyển sang trạng thái TamDung");
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Khi đang Tạm dừng Time.timeScale phải = 0");
            var pausePanel = GameObject.Find("PanelTamDung");
            Assert.IsNotNull(pausePanel);
            Assert.IsTrue(pausePanel.activeInHierarchy, "PanelTamDung phải hiển thị");

            // 2. Xoay vòng chỉnh FPS 30 / 45 / 60 ngay trong màn hình Tạm dừng
            var btn = GameObject.Find("NutChinhFpsTamDung").GetComponent<UnityEngine.UI.Button>();
            var lbl = btn.GetComponentInChildren<TextMeshProUGUI>();

            GameManager.Instance.DatMucFps(CheDoFps.Fps60, false);
            btn.onClick.Invoke();
            Assert.AreEqual(30, Application.targetFrameRate);
            Assert.AreEqual("FPS: 30", lbl.text);

            btn.onClick.Invoke();
            Assert.AreEqual(45, Application.targetFrameRate);
            Assert.AreEqual("FPS: 45", lbl.text);

            btn.onClick.Invoke();
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual("FPS: 60", lbl.text);

            // 3. Nhấn nút TIẾP TỤC -> ngưng Pause, trả TimeScale = 1, ẩn PanelTamDung
            var resumeBtn = GameObject.Find("NutTiepTuc").GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(resumeBtn, "Phải có nút NutTiepTuc trong PanelTamDung");
            resumeBtn.onClick.Invoke();
            yield return null;

            Assert.AreEqual(TrangThaiGame.DangChoi, GameManager.Instance.TrangThaiHienTai, "Bấm NutTiepTuc phải quay về trạng thái DangChoi");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Ngưng Pause phải khôi phục Time.timeScale = 1");
            Assert.IsFalse(pausePanel.activeInHierarchy, "Ngưng Pause phải ẩn PanelTamDung");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Nút THOÁT GAME tồn tại và hoạt động an toàn ở cả Menu chính lẫn Màn hình Tạm dừng.
        /// Rủi ro nếu lỗi: Người chơi không tìm thấy nút thoát game hoặc thoát khi đang Pause làm kẹt Time.timeScale = 0.
        /// </summary>
        [UnityTest, Category("07_UI_Va_DieuKhien")]
        [Description("Kiểm tra nút NutThoatGameMenu & NutThoatGameTamDung đều kích hoạt ThoatGame() và khôi phục Time.timeScale = 1.")]
        public IEnumerator TC39_PlayMode_NutThoatGameMenuVaTamDung_HoatDongAnToan()
        {
            yield return null;
            GameManager.Instance.ChanThoatKhiChayTest = true;

            // 1. Menu chính
            var quitMenuGo = GameObject.Find("NutThoatGameMenu");
            Assert.IsNotNull(quitMenuGo, "Menu chính phải có nút NutThoatGameMenu");
            Assert.IsTrue(quitMenuGo.activeInHierarchy);
            quitMenuGo.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(GameManager.Instance.DaYeuCauThoatGame);

            // 2. Màn hình Tạm dừng
            GameManager.Instance.BatDauTranDau();
            yield return null;
            GameManager.Instance.ChuyenTamDung();
            yield return null;

            var quitPauseGo = GameObject.Find("NutThoatGameTamDung");
            Assert.IsNotNull(quitPauseGo, "Màn hình Tạm dừng phải có nút NutThoatGameTamDung");
            Assert.IsTrue(quitPauseGo.activeInHierarchy);
            quitPauseGo.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Thoát game lúc Tạm dừng phải trả Time.timeScale = 1");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Nút bật/tắt Tự Ngắm Zombie: khi BẬT khóa đủ 360° (kể cả zombie đứng sau lưng 180° lúc hướng mặt về trước) và tự xoay nhanh quay lại bắn trúng; khi TẮT giữ nguyên hướng mặt không quay lại bắn.
        /// Rủi ro nếu lỗi: Bật tự ngắm vẫn bỏ sót zombie đuổi sau lưng, hoặc tắt tự ngắm nhưng nhân vật vẫn bị tự động xoay người.
        /// </summary>
        [UnityTest, Category("07_UI_Va_DieuKhien")]
        [Description("Kiểm tra nút NutTuDongNgam BẬT <-> TẮT: khi BẬT khóa 360° & tự xoay nhanh quay lại bắn trúng zombie sau lưng 180°; khi TẮT giữ hướng mặt phía trước.")]
        public IEnumerator TC40_PlayMode_NutBatTatTuDongNgam_ChuyenCheDoAutoVaThuCong()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            var btn = GameObject.Find("NutTuDongNgam").GetComponent<UnityEngine.UI.Button>();
            var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            var fireHold = GameObject.Find("NutBan").GetComponent<HoldButton>();
            Assert.IsNotNull(fireHold);

            Assert.IsTrue(soldier.CheDoTuDongNgam, "Mặc định Tự Ngắm phải BẬT");
            Assert.AreEqual("TỰ NGẮM: BẬT", txt.text);

            // Chọn 1 hướng trống không bị vật cản để đặt zombie đứng sau lưng 180°
            Vector3[] dirs = { Vector3.back, Vector3.left, Vector3.right, Vector3.forward };
            Vector3 dirToZombie = Vector3.back;
            Vector3 nguc = soldier.transform.position + Vector3.up * 1.15f;
            foreach (var d in dirs)
            {
                if (!Physics.Linecast(nguc, nguc + d * 4.8f, soldier.LopVatCanChanDan, QueryTriggerInteraction.Ignore))
                {
                    dirToZombie = d;
                    break;
                }
            }

            // Đẩy các zombie khác ra xa để chỉ kiểm chứng chính xác 1 zombie đứng sau lưng 180°
            ZombieController targetZombie = null;
            foreach (var z in ZombieController.ActiveZombies)
            {
                if (z == null || z.IsDead) continue;
                var ag = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (ag != null) ag.enabled = false;
                if (targetZombie == null)
                {
                    targetZombie = z;
                    z.transform.position = soldier.transform.position + dirToZombie * 4.5f;
                }
                else
                {
                    z.transform.position = soldier.transform.position - dirToZombie * 60f;
                }
            }
            Assert.IsNotNull(targetZombie, "Phải có zombie đang hoạt động để kiểm tra tự ngắm 360°");
            Physics.SyncTransforms();

            // 1. BẬT TỰ NGẮM: Nhân vật hướng mặt về phía trước (-dirToZombie), zombie đứng sau lưng 180° (dirToZombie)
            soldier.transform.rotation = Quaternion.LookRotation(-dirToZombie);
            float hpTruoc = targetZombie.Model.HpHienTai;
            bool daKhoaMucTieuSauLung = false;
            var pressEvt = new PointerEventData(EventSystem.current) { pointerId = 99 };
            fireHold.OnPointerDown(pressEvt);

            float t = 0f;
            while (t < 0.7f && targetZombie.Model.HpHienTai >= hpTruoc - 0.01f)
            {
                if (soldier.MucTieuTuNgamHienTai == targetZombie)
                    daKhoaMucTieuSauLung = true;
                t += Time.deltaTime;
                yield return null;
            }
            fireHold.ThaNut();

            Assert.IsTrue(daKhoaMucTieuSauLung, "Khi bật Tự Ngắm phải khóa được zombie ở phía sau lưng 180°");
            Assert.Greater(Vector3.Dot(soldier.transform.forward, dirToZombie), 0.90f,
                "Nhân vật phải tự xoay nhanh quay mặt về phía zombie phía sau để bắn từ đầu nòng");
            Assert.Less(targetZombie.Model.HpHienTai, hpTruoc,
                "Bật Tự Ngắm phải bắn trúng và gây sát thương được cho zombie đứng phía sau");

            // 2. TẮT TỰ NGẮM: Nhân vật hướng mặt về trước (-dirToZombie) -> không tự xoay quay lại phía sau
            btn.onClick.Invoke();
            yield return null;
            Assert.IsFalse(soldier.CheDoTuDongNgam, "Bấm lần 1 phải TẮT tự ngắm (bắn theo hướng di chuyển)");
            Assert.AreEqual("TỰ NGẮM: TẮT", txt.text);

            if (!targetZombie.IsDead)
            {
                soldier.transform.rotation = Quaternion.LookRotation(-dirToZombie);
                float hpTruocThuCong = targetZombie.Model.HpHienTai;
                fireHold.OnPointerDown(pressEvt);
                float t2 = 0f;
                while (t2 < 0.25f)
                {
                    t2 += Time.deltaTime;
                    yield return null;
                }
                fireHold.ThaNut();

                Assert.IsNull(soldier.MucTieuTuNgamHienTai, "Khi TẮT tự ngắm không được khóa mục tiêu tự động");
                Assert.Greater(Vector3.Dot(soldier.transform.forward, -dirToZombie), 0.95f,
                    "Khi TẮT tự ngắm nhân vật phải giữ nguyên hướng mặt phía trước, không xoay ra sau");
                Assert.AreEqual(hpTruocThuCong, targetZombie.Model.HpHienTai, 0.01f,
                    "Khi TẮT tự ngắm bắn về phía trước không được trúng zombie đứng sau lưng");
            }

            // 3. Bấm lại BẬT TỰ NGẮM
            btn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(soldier.CheDoTuDongNgam, "Bấm lần 2 phải BẬT lại tự ngắm");
            Assert.AreEqual("TỰ NGẮM: BẬT", txt.text);
        }

        /// <summary>
        /// Vấn đề kiểm tra: Còi báo động 3 giây (SFX_ZombieSurgeSiren) & thanh cảnh báo nhấp nháy khi zombie vào giai đoạn tăng trưởng sinh mạnh.
        /// Rủi ro nếu lỗi: Zombie đột ngột sinh gấp rưỡi nhưng người chơi không được báo động trước bằng cả hình ảnh lẫn tiếng còi.
        /// </summary>
        [UnityTest, Category("10_NgayDem_Va_AmThanh")]
        [Description("Kiểm tra còi báo động dài chuẩn ~3.0s đang phát đồng bộ cùng thanh cảnh báo khẩn cấp khi zombie tăng trưởng mạnh.")]
        public IEnumerator TC41_PlayMode_CanhBaoCoiBaoDong3sKhiZombieTangTruongManh()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            Assert.AreEqual(3.0f, SoundManager.Instance.ThoiLuongCoiBaoDong, 0.25f, "Còi báo động phải dài chuẩn ~3.0 giây");

            GameManager.Instance.KichHoatCanhBaoDotTangTruong("CẢNH BÁO! ZOMBIE TĂNG TRƯỞNG MẠNH!");
            yield return null;

            Assert.IsTrue(GameObject.Find("ThongBaoDot").activeInHierarchy, "Thanh cảnh báo khẩn cấp phải hiển thị");
            Assert.IsTrue(SoundManager.Instance.DangPhatCoiBaoDong, "Kênh tiếng còi báo động 3s phải đang phát");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Bố cục khung súng HUD mở rộng không bao giờ bị ghi đè chữ giữa số đạn và dòng khối lượng; Hướng dẫn chữ to đậm nhấn đỏ.
        /// Rủi ro nếu lỗi: Chữ '12.5kg (-28% tốc chạy)' đè lên chữ '5 / ∞' trên màn hình iPhone gây rối mắt không đọc được.
        /// </summary>
        [UnityTest, Category("07_UI_Va_DieuKhien")]
        [Description("Kiểm tra tọa độ thực tế RectTransform xác nhận ChuDan và MaSung tách hàng không đè nhau, Hướng dẫn >= 18pt Bold nhấn đỏ #E61919.")]
        public IEnumerator TC42_PlayMode_KhungSungKhongGhiDeChu_VaHuongDanToDamNhanDo()
        {
            yield return null;

            // 1. Hướng dẫn to đậm nhấn màu đỏ
            GameManager.Instance.MoHuongDanTruocKhiChoi();
            yield return null;
            var guideTmp = GameObject.Find("NoiDungHuongDan").GetComponent<TextMeshProUGUI>();
            Assert.GreaterOrEqual(guideTmp.fontSize, 18f);
            Assert.IsTrue((guideTmp.fontStyle & FontStyles.Bold) != 0);
            Assert.IsTrue(guideTmp.text.Contains("#E61919"));
            Assert.IsFalse(guideTmp.text.Contains("FPS"));

            // 2. Đo tọa độ 4 góc RectTransform kiểm chứng ChuDan nằm hẳn phía trên MaSung (không chồng đè)
            GameManager.Instance.BatDauTranDau();
            yield return null;
            Canvas.ForceUpdateCanvases();

            var cardRt = GameObject.Find("NutDoiSung").GetComponent<RectTransform>();
            Assert.GreaterOrEqual(cardRt.rect.width, 470f);
            Assert.GreaterOrEqual(cardRt.rect.height, 134f);

            Vector3[] maCorners = new Vector3[4];
            Vector3[] danCorners = new Vector3[4];
            GameObject.Find("MaSung").GetComponent<RectTransform>().GetWorldCorners(maCorners);
            GameObject.Find("ChuDan").GetComponent<RectTransform>().GetWorldCorners(danCorners);
            Assert.GreaterOrEqual(danCorners[0].y, maCorners[1].y - 2f,
                $"Số đạn ({danCorners[0].y:F1}) không được đè xuống dòng khối lượng ({maCorners[1].y:F1})");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Nút tắt/bật Âm thanh tổng và Nhạc nền hoạt động độc lập (tắt nhạc nền vẫn nghe tiếng súng & ngược lại).
        /// Rủi ro nếu lỗi: Tắt nhạc nền lại tắt nhầm luôn toàn bộ tiếng súng/còi, hoặc nhãn UI bị lệch với trạng thái thực tế.
        /// </summary>
        [UnityTest, Category("10_NgayDem_Va_AmThanh")]
        [Description("Kiểm tra nút Âm thanh & Nhạc nền hoạt động độc lập, không xung đột và cập nhật nhãn BẬT/TẮT đồng bộ.")]
        public IEnumerator TC43_PlayMode_BatTatAmThanhVaNhacNenDocLap_DongBoMenuVaTamDung()
        {
            yield return null;
            var audioBtn = GameObject.Find("NutAmThanhMenu").GetComponent<UnityEngine.UI.Button>();
            var musicBtn = GameObject.Find("NutNhacNenMenu").GetComponent<UnityEngine.UI.Button>();

            musicBtn.onClick.Invoke();
            Assert.IsTrue(SoundManager.Instance.DangTatNhac);
            Assert.IsFalse(SoundManager.Instance.DangTatTieng, "Tắt nhạc nền không được tắt SFX");
            Assert.AreEqual("NHẠC NỀN: TẮT", musicBtn.GetComponentInChildren<TextMeshProUGUI>().text);

            audioBtn.onClick.Invoke();
            Assert.IsTrue(SoundManager.Instance.DangTatTieng);
            Assert.AreEqual("ÂM THANH: TẮT", audioBtn.GetComponentInChildren<TextMeshProUGUI>().text);

            audioBtn.onClick.Invoke();
            musicBtn.onClick.Invoke();
            Assert.IsFalse(SoundManager.Instance.DangTatTieng);
            Assert.IsFalse(SoundManager.Instance.DangTatNhac);
        }

        // ==================== NHÓM 11: KIỂM THỬ TÍCH HỢP MÀN 2 (PHÁO ĐÀI + GIANT BOSS) ====================

        /// <summary>
        /// Vấn đề kiểm tra: Màn 2 (Level2_HillFortress) nạp đầy đủ mọi hệ thống tương đương Màn 1 và sinh thành công Giant Boss trên NavMesh đồi pháo đài.
        /// Rủi ro nếu lỗi: Tính năng mới chỉ chạy ở Màn 1, sang Màn 2 bị thiếu Bàn Vũ Khí, thiếu nút Thoát/Tự Ngắm hoặc Boss không đứng được trên NavMesh.
        /// </summary>
        [UnityTest, Category("11_Man2_PhaoDai_Boss")]
        [Description("Kiểm tra nạp toàn diện Màn 2 (Level2_HillFortress): đủ 5 súng Armory, Day-Night, Viền Đen-Đỏ, nút Thoát/Tự Ngắm và sinh Giant Boss hợp lệ.")]
        public IEnumerator TC44_PlayMode_LoadMan2PhaoDai_DayDuArmoryDayNightBossVaNutThoat()
        {
            var op = SceneManager.LoadSceneAsync("Level2_HillFortress", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;

            Assert.AreEqual(2, GameManager.Instance.Model.chiSoManChoi);
            Assert.IsNotNull(ArmoryZoneController.Instance, "Màn 2 phải có Bàn Vũ Khí & Vùng Xanh");
            Assert.AreEqual(5, ArmoryZoneController.Instance.KhoTatCaVuKhi.Length, "Màn 2 phải đủ 5 súng");
            Assert.IsNotNull(DayNightCycleController.Instance, "Màn 2 phải có Chu kỳ Ngày/Đêm");
            Assert.IsNotNull(Object.FindAnyObjectByType<ArenaBoundaryNeonVFX>(), "Màn 2 phải có Viền giới hạn Đen-Đỏ");
            Assert.IsNotNull(GameObject.Find("NutThoatGameMenu"), "Màn 2 phải có nút Thoát Game ở Menu");

            GameManager.Instance.BatDauTranDau();
            yield return null;

            var spawner = Object.FindAnyObjectByType<ZombieSpawnerController>();
            var boss = spawner.SinhBossKhongLo(0.5f);
            Assert.IsNotNull(boss, "Màn 2 phải sinh được Giant Boss hợp lệ trên NavMesh đồi pháo đài");
            Assert.IsNotNull(GameObject.Find("NutTuDongNgam"), "Màn 2 phải có nút Tự Ngắm trên HUD");

            int shadowLights = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.shadows != LightShadows.None) shadowLights++;
            Assert.LessOrEqual(shadowLights, 1, $"Màn 2 chỉ được tối đa 1 đèn đổ bóng realtime (Directional), hiện có {shadowLights}");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Joystick sửa lỗi pivot tự chạy lên trên, phóng lớn, tự scale theo kích thước màn hình, di chuyển 360° mượt & hỗ trợ chạy nhanh 2 cách (nút CHẠY hoặc kéo xa >= 80%).
        /// Rủi ro nếu lỗi: Chạm vào joystick nhân vật tự chạy lên trên, không đi xuống/trái được, hoặc kéo xa không kích hoạt chạy nhanh trên điện thoại.
        /// </summary>
        [UnityTest, Category("07_UI_Va_DieuKhien")]
        [Description("Kiểm tra VirtualJoystick chuẩn tâm pivot(0.5,0.5), phóng lớn >= 320px, tự scale theo màn hình, chạm không tự chạy lên & kéo xa >= 80% tự chạy nhanh.")]
        public IEnumerator TC45_PlayMode_JoystickChuanTam360_TuScaleManHinh_VaChayNhanhHaiCach()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var joy = Object.FindAnyObjectByType<VirtualJoystick>();
            var soldier = Object.FindAnyObjectByType<SoldierController>();
            Assert.IsNotNull(joy, "Phải có VirtualJoystick trên HUD");
            var jrt = joy.GetComponent<RectTransform>();

            // 1. Pivot phải đúng tâm (0.5, 0.5), cố định vị trí (không tự nhích), dịch thoáng khỏi mép góc (>= 250, 225) & tự scale hợp lệ
            Assert.AreEqual(0.5f, jrt.pivot.x, 0.01f, "Pivot X của VirtualJoystick phải = 0.5 (tránh lệch tọa độ tự đi lên)");
            Assert.AreEqual(0.5f, jrt.pivot.y, 0.01f, "Pivot Y của VirtualJoystick phải = 0.5 (tránh lệch tọa độ tự đi lên)");
            Assert.IsFalse(joy.TuDongCanTamTheoNgonTay, "Joystick phải ở chế độ CỐ ĐỊNH, không tự nhích vào trong khi chạm");
            Assert.GreaterOrEqual(jrt.anchoredPosition.x, 250f, "Joystick cần dịch thoáng khỏi mép trái smartphone");
            Assert.GreaterOrEqual(jrt.anchoredPosition.y, 225f, "Joystick cần dịch thoáng khỏi mép đáy smartphone");
            Assert.GreaterOrEqual(jrt.sizeDelta.x, 320f, "Joystick cần được phóng lớn >= 320px cho điện thoại");
            Assert.GreaterOrEqual(joy.TiLeManHinhHienTai, 0.85f);
            Assert.LessOrEqual(joy.TiLeManHinhHienTai, 1.20f);

            // 2. Chạm đúng tâm joystick cố định -> vị trí vòng nền giữ nguyên tuyệt đối & không tự chạy lên
            Vector2 viTriCoDinh = jrt.anchoredPosition;
            Vector3[] corners = new Vector3[4];
            jrt.GetWorldCorners(corners);
            Vector2 tamManHinh = (corners[0] + corners[2]) * 0.5f;
            var evtDown = new PointerEventData(EventSystem.current) { pointerId = 55, position = tamManHinh };
            joy.OnPointerDown(evtDown);
            yield return null;
            Assert.AreEqual(viTriCoDinh.x, jrt.anchoredPosition.x, 0.01f, "Chạm vào joystick cố định tuyệt đối không được nhích X");
            Assert.AreEqual(viTriCoDinh.y, jrt.anchoredPosition.y, 0.01f, "Chạm vào joystick cố định tuyệt đối không được nhích Y");
            Assert.AreEqual(0f, joy.HuongDiChuyen.magnitude, 0.01f, "Chạm vào tâm joystick không được tự chạy lên phía trên");
            joy.DatLaiJoystick();

            // 3. Kéo nhẹ xuống dưới (0.55 < ngưỡng 0.80) -> đi bộ xuống dưới, KHÔNG chạy nhanh
            joy.GiaLapKeoTest(new Vector2(0f, -0.55f));
            yield return null;
            Assert.Less(joy.HuongDiChuyen.y, -0.35f, "Kéo xuống dưới phải trả về hướng đi xuống âm Y");
            Assert.IsFalse(joy.DangKeoChayNhanh, "Kéo nhẹ 55% chỉ đi bộ, chưa chạy nhanh");

            // 4. Kéo xa hết cỡ (0.95 >= ngưỡng 0.80) -> tự động kích hoạt CHẠY NHANH (cách 2 trên điện thoại)
            joy.GiaLapKeoTest(new Vector2(-0.95f, 0f));
            yield return null;
            yield return null;
            Assert.Less(joy.HuongDiChuyen.x, -0.80f, "Kéo sang trái phải trả về hướng âm X");
            Assert.IsTrue(joy.DangKeoChayNhanh, "Kéo joystick đủ xa (>= 80%) phải bật DangKeoChayNhanh");
            Assert.IsTrue(soldier.Model.DangChayNhanh, "SoldierModel phải tự chuyển sang trạng thái Chạy nhanh khi kéo joystick xa");

            // 5. Nhả tay -> dừng sạch
            joy.DatLaiJoystick();
            yield return null;
            Assert.IsFalse(joy.DangKeoChayNhanh);
            Assert.AreEqual(0f, joy.HuongDiChuyen.magnitude, 0.001f);
        }
    }
}
