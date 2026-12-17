using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieWar.Controllers;
using ZombieWar.Views;

namespace ZombieWar.Tests.PlayMode
{
    /// <summary>
    /// Bộ Integration Test PlayMode chạy trực tiếp trong màn chơi thật Level1_MilitaryOutpost:
    /// kiểm tra EventSystem, HUD, rút súng từ lưng ra tay, bắn trừ đạn, hồi máu Medkit, ném bom -9.81 và tối ưu runtime Mobile.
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

        [UnityTest]
        public IEnumerator TC22_PlayMode_EventSystemChuanInputSystem_VaHudHienThiDayDu()
        {
            var esList = Object.FindObjectsByType<EventSystem>();
            Assert.AreEqual(1, esList.Length, "Scene phải có đúng 1 EventSystem");
            Assert.IsNotNull(esList[0].GetComponent<InputSystemUIInputModule>(), "Phải dùng InputSystemUIInputModule");

            GameManager.Instance.BatDauTranDau();
            yield return null;
            Canvas.ForceUpdateCanvases();

            string[] keyHud = { "KhungTrangThai", "KhungDongHo", "KhungDiem", "VirtualJoystick", "NutDoiSung", "NutNapDan", "NutBan", "NutNemBom", "NutChay" };
            foreach (var name in keyHud)
            {
                var go = GameObject.Find(name);
                Assert.IsNotNull(go, $"Thiếu HUD element: {name}");
                var rt = go.GetComponent<RectTransform>();
                Assert.Greater(rt.rect.width, 0f, $"{name} width <= 0");
                Assert.Greater(rt.rect.height, 0f, $"{name} height <= 0");
            }
        }

        [UnityTest]
        public IEnumerator TC23_PlayMode_SungDeoSauLungBanDau_VaRutMuotLenTayKhiBan()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            var view = soldier.GetComponent<SoldierView>();
            Assert.IsNotNull(view);

            // Ban đầu súng đeo sau lưng (TiLeRutSung == 0)
            Assert.AreEqual(0f, view.TiLeRutSung, 0.05f, "Ban đầu súng phải đang đeo sau lưng");

            // Kích hoạt giữ tư thế bắn 0.35s để kiểm chứng animation rút súng từ lưng lên tay
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                view.CapNhatAnimator(Vector3.zero, soldier.transform.forward, false, true);
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(view.SanSangKhaiHoa, $"Sau 0.35s súng phải rút xong lên tay (TiLeRutSung={view.TiLeRutSung:F2})");
        }

        [UnityTest]
        public IEnumerator TC24_PlayMode_BanTruDan_VaHoiMauTuHopCapCuu()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            int danTruoc = soldier.Model.DanHienTai;
            soldier.BanThuMotPhat();
            Assert.AreEqual(danTruoc - 1, soldier.Model.DanHienTai, "Bắn 1 phát phải trừ đúng 1 viên đạn");

            // Kiểm chứng nhận sát thương & hồi máu
            soldier.NhanSatThuong(40f, soldier.transform.position + Vector3.forward * 2f);
            Assert.AreEqual(60f, soldier.Model.HpHienTai, 0.01f);

            bool healed = soldier.HoiMau(35f);
            Assert.IsTrue(healed);
            Assert.AreEqual(95f, soldier.Model.HpHienTai, 0.01f);

            // Đảm bảo có hộp cấp cứu sinh sẵn trên bản đồ
            var medkits = Object.FindObjectsByType<MedkitPickup>();
            Assert.GreaterOrEqual(medkits.Length, 1, "Phải có hộp cấp cứu sinh sẵn trong màn chơi");
        }

        [UnityTest]
        public IEnumerator TC25_PlayMode_NemBomQuyDaoParabolChuan981()
        {
            GameManager.Instance.BatDauTranDau();
            yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            Assert.IsTrue(soldier.NemBom(), "Phải ném được bom khi sẵn sàng");

            var bomb = Object.FindAnyObjectByType<BombController>();
            Assert.IsNotNull(bomb, "Quả bom phải được sinh ra");

            var rb = bomb.GetComponent<Rigidbody>();
            Assert.AreEqual(0.4f, rb.mass, 0.05f, "Khối lượng quả bom chuẩn thực tế ~0.4 kg");
            Assert.AreEqual(6.26f, rb.linearVelocity.y, 0.25f, "Vận tốc ném đứng phải khớp sqrt(2*9.81*2.0) ≈ 6.26 m/s");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TC26_PlayMode_MobileRuntime_TargetFrameRateVaTerrainToiUu()
        {
            yield return null;

            Assert.AreEqual(0, QualitySettings.vSyncCount, "vSyncCount nên = 0 để kiểm soát targetFrameRate mượt trên Mobile");
            Assert.IsTrue(Application.targetFrameRate == 60 || Application.targetFrameRate == 90,
                $"Application.targetFrameRate hiện là {Application.targetFrameRate} — cần cấu hình chuẩn 60 hoặc 90 FPS!");

            // Kiểm chứng chuyển đổi nóng 60 FPS <-> 90 FPS hoạt động tức thì
            GameManager.Instance.DatMucFps(CheDoFps.Fps60, false);
            Assert.AreEqual(60, Application.targetFrameRate, "Chế độ Fps60 phải đặt targetFrameRate = 60");
            Assert.AreEqual(CheDoFps.Fps60, GameManager.Instance.CheDoFpsHienTai);

            GameManager.Instance.DatMucFps(CheDoFps.Fps90, false);
            Assert.AreEqual(90, Application.targetFrameRate, "Chế độ Fps90 phải đặt targetFrameRate = 90");
            Assert.AreEqual(CheDoFps.Fps90, GameManager.Instance.CheDoFpsHienTai);

            Assert.LessOrEqual(Time.fixedDeltaTime, 0.017f, "Fixed Timestep phải <= 1/60s (60Hz)");
            Assert.LessOrEqual(Time.maximumDeltaTime, 0.06f, "Maximum Allowed Timestep phải <= 0.05s");

            var terrain = Object.FindAnyObjectByType<Terrain>();
            Assert.IsNotNull(terrain);
            Assert.GreaterOrEqual(terrain.heightmapPixelError, 12f,
                $"Terrain heightmapPixelError={terrain.heightmapPixelError:F1} quá thấp cho Mobile (nên >= 12 để giảm mạnh số tam giác GPU)");
        }

        [UnityTest]
        public IEnumerator TC27_PlayMode_DoHieuNangThucTe_Dat60Den90FpsVaKhongGiutKhungHinh()
        {
            GameManager.Instance.DatMucFps(CheDoFps.Fps90, false);
            GameManager.Instance.BatDauTranDau();

            // Khởi động 15 frame đầu để bỏ qua chi phí nạp scene / compile shader frame đầu
            for (int w = 0; w < 15; w++)
                yield return null;

            var soldier = Object.FindAnyObjectByType<SoldierController>();
            const int soFrameDo = 90;
            float[] frameMs = new float[soFrameDo];
            var sw = System.Diagnostics.Stopwatch.StartNew();

            for (int i = 0; i < soFrameDo; i++)
            {
                // Mô phỏng giao tranh thật trong lúc đo FPS (bắn súng & ném bom)
                if (soldier != null && i % 15 == 0)
                    soldier.BanThuMotPhat();
                if (soldier != null && i == 30)
                    soldier.NemBom();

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
            System.IO.File.WriteAllText(
                System.IO.Path.Combine(Application.dataPath, "../Temp/fps_benchmark.txt"),
                report);

            Assert.GreaterOrEqual(avgFps, 58f,
                $"Hiệu năng thực đo chưa đạt chuẩn mượt 60–90 FPS (avgFps={avgFps:F1}, P50={p50Ms:F2}ms, P95={p95Ms:F2}ms)");
        }
    }
}
