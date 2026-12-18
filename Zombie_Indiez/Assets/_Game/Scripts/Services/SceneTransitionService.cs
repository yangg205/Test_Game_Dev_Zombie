using System;
using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZombieWar.Controllers;
using ZombieWar.Views;

namespace ZombieWar.Services
{
    /// <summary>
    /// Điều phối chuyển màn chơi 2 giai đoạn an toàn tuyệt đối cho iOS & Android:
    /// 1) Dừng sạch Cinemachine, Audio streaming, Particle/VFX, Input & Camera của Scene cũ.
    /// 2) Chuyển qua Scene trống trung gian để xả hoàn toàn 100% tài nguyên Scene cũ trước khi cấp phát Scene mới,
    ///    tránh hoàn toàn xung đột RenderGraph/FMOD/Cinemachine và đỉnh RAM chồng lấp trên thiết bị thật.
    /// </summary>
    public class SceneTransitionService : MonoBehaviour
    {
        public static bool DangChuyenScene { get; private set; }

        private Image _thanhTienDoFill;
        private Canvas _canvasCheMan;
        private Camera _cameraCheMan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void DatLaiTrangThaiTinh()
        {
            DangChuyenScene = false;
        }

        public static void ChuyenSceneAnToan(string tenScene, TMP_FontAsset fontHienThi = null)
        {
            if (DangChuyenScene || string.IsNullOrEmpty(tenScene))
                return;

            DangChuyenScene = true;

            var runnerGo = new GameObject("__SceneTransitionRunner");
            DontDestroyOnLoad(runnerGo);
            var runner = runnerGo.AddComponent<SceneTransitionService>();
            runner.KhoiTaoManHinhTai(fontHienThi);
            runner.StartCoroutine(runner.ChayChuyenScene2GiaiDoan(tenScene));
        }

        private void KhoiTaoManHinhTai(TMP_FontAsset fontHienThi)
        {
            // Camera nền tối tối giản (không PostProcess, không HDR/MSAA, không AudioListener)
            // giữ URP có 1 camera sạch trong lúc Scene cũ được gỡ bỏ hoàn toàn.
            var camGo = new GameObject("TransitionCamera");
            camGo.transform.SetParent(transform, false);
            _cameraCheMan = camGo.AddComponent<Camera>();
            _cameraCheMan.clearFlags = CameraClearFlags.SolidColor;
            _cameraCheMan.backgroundColor = new Color(0.04f, 0.03f, 0.04f, 1f);
            _cameraCheMan.cullingMask = 0;
            _cameraCheMan.depth = 100f;
            _cameraCheMan.allowHDR = false;
            _cameraCheMan.allowMSAA = false;

            // Canvas phủ kín màn hình hiển thị tiến trình tải nhẹ (0 lỗi font)
            var canvasGo = new GameObject("TransitionCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvasCheMan = canvasGo.AddComponent<Canvas>();
            _canvasCheMan.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvasCheMan.sortingOrder = 32000;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var bgGo = new GameObject("NenDen");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.03f, 0.04f, 1f);
            bgImg.raycastTarget = true;
            var bgRt = bgImg.rectTransform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            // Khung thanh tiến trình tối giản màu Đen - Đỏ Bloodlines
            var barBgGo = new GameObject("ThanhTaiNen");
            barBgGo.transform.SetParent(bgGo.transform, false);
            var barBgImg = barBgGo.AddComponent<Image>();
            barBgImg.color = new Color(0.16f, 0.14f, 0.15f, 0.95f);
            barBgImg.raycastTarget = false;
            var barBgRt = barBgImg.rectTransform;
            barBgRt.anchorMin = new Vector2(0.5f, 0.5f);
            barBgRt.anchorMax = new Vector2(0.5f, 0.5f);
            barBgRt.anchoredPosition = new Vector2(0f, -26f);
            barBgRt.sizeDelta = new Vector2(460f, 12f);

            var barFillGo = new GameObject("ThanhTaiFill");
            barFillGo.transform.SetParent(barBgGo.transform, false);
            _thanhTienDoFill = barFillGo.AddComponent<Image>();
            _thanhTienDoFill.color = ZombieWarPalette.BloodHoverRed;
            _thanhTienDoFill.raycastTarget = false;
            var fillRt = _thanhTienDoFill.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0.12f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            if (fontHienThi != null)
            {
                var txtGo = new GameObject("ChuDangTai");
                txtGo.transform.SetParent(bgGo.transform, false);
                var tmp = txtGo.AddComponent<TextMeshProUGUI>();
                tmp.font = fontHienThi;
                tmp.text = "ĐANG TẢI MÀN CHƠI...";
                tmp.fontSize = 30f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = ZombieWarPalette.TextPrimary;
                tmp.raycastTarget = false;
                var txtRt = tmp.rectTransform;
                txtRt.anchorMin = new Vector2(0.5f, 0.5f);
                txtRt.anchorMax = new Vector2(0.5f, 0.5f);
                txtRt.anchoredPosition = new Vector2(0f, 22f);
                txtRt.sizeDelta = new Vector2(560f, 52f);
            }
        }

        private void CapNhatThanhTienDo(float tiLe01)
        {
            if (_thanhTienDoFill == null) return;
            var rt = _thanhTienDoFill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp(tiLe01, 0.05f, 1f), 1f);
        }

        private IEnumerator ChayChuyenScene2GiaiDoan(string tenScene)
        {
            Time.timeScale = 1f;
            CapNhatThanhTienDo(0.10f);

            // 1. Dọn dẹp và ngắt an toàn toàn bộ hệ thống con đang chạy trong Scene cũ
            NgatHeThongSceneCu();
            Scene sceneCu = SceneManager.GetActiveScene();

            // Chờ 1 frame sạch để Audio streaming, Cinemachine, Particle & UI hoàn tất chu kỳ cũ
            yield return null;
            CapNhatThanhTienDo(0.25f);

            // 2. Tạo Scene trống trung gian và gỡ bỏ hoàn toàn Scene cũ trước khi tải Scene mới
            Scene sceneTam = default;
            bool daTaoSceneTam = false;
            try
            {
                sceneTam = SceneManager.CreateScene("__TransitionBlank");
                SceneManager.SetActiveScene(sceneTam);
                daTaoSceneTam = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SceneTransitionService] Bỏ qua scene trung gian: {ex.Message}");
            }

            if (daTaoSceneTam && sceneCu.IsValid() && sceneCu.isLoaded && sceneCu != sceneTam)
            {
                AsyncOperation unloadSceneOp = SceneManager.UnloadSceneAsync(sceneCu);
                while (unloadSceneOp != null && !unloadSceneOp.isDone)
                {
                    CapNhatThanhTienDo(0.25f + 0.25f * unloadSceneOp.progress);
                    yield return null;
                }

                // Chờ 2 frame để RenderGraph/Terrain/NavMesh/FMOD giải phóng sạch bộ nhớ native của Scene cũ
                yield return null;
                yield return null;
            }

            CapNhatThanhTienDo(0.55f);

            // 3. Xả tài nguyên dư thừa lúc Scene cũ đã gỡ hoàn toàn (không bao giờ đụng độ với LoadSceneAsync!)
            AsyncOperation unloadAssetsOp = Resources.UnloadUnusedAssets();
            while (unloadAssetsOp != null && !unloadAssetsOp.isDone)
                yield return null;

            GC.Collect();
            yield return null;
            CapNhatThanhTienDo(0.68f);

            // 4. Tải Scene mục tiêu sạch sẽ trên nền bộ nhớ đã giải phóng
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(tenScene, LoadSceneMode.Single);
            if (loadOp == null)
            {
                Debug.LogError($"[SceneTransitionService] Không tìm thấy Scene '{tenScene}' trong Build Settings!");
                KetThucVaTuHuy();
                yield break;
            }

            while (!loadOp.isDone)
            {
                CapNhatThanhTienDo(0.68f + 0.30f * Mathf.Clamp01(loadOp.progress / 0.9f));
                yield return null;
            }

            CapNhatThanhTienDo(1.0f);

            // Chờ 2 frame cho Scene mới khởi tạo xong Camera, URP & UI rồi mới hạ màn che
            yield return null;
            yield return null;

            KetThucVaTuHuy();
        }

        private void NgatHeThongSceneCu()
        {
            try
            {
                CinemachineImpulseManager.Instance.Clear();
            }
            catch { }

            // Ngắt EventSystem của Scene cũ để tránh sự kiện chạm/click lặp trong lúc gỡ Scene
            foreach (var es in FindObjectsByType<EventSystem>(FindObjectsInactive.Include))
            {
                if (es != null) es.enabled = false;
            }

            // Ngắt CinemachineBrain & các Camera của Scene cũ (trừ TransitionCamera)
            foreach (var brain in FindObjectsByType<CinemachineBrain>(FindObjectsInactive.Include))
            {
                if (brain != null) brain.enabled = false;
            }
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (cam != null && cam != _cameraCheMan)
                    cam.enabled = false;
            }

            // Ngắt các bộ điều khiển đang cập nhật từng frame
            foreach (var orb in FindObjectsByType<MenuOrbitCamera>(FindObjectsInactive.Include))
                if (orb != null) orb.enabled = false;
            foreach (var sp in FindObjectsByType<ZombieSpawnerController>(FindObjectsInactive.Include))
                if (sp != null) sp.enabled = false;
            foreach (var ms in FindObjectsByType<MedkitSpawnerController>(FindObjectsInactive.Include))
                if (ms != null) ms.enabled = false;
            foreach (var arm in FindObjectsByType<ArmoryZoneController>(FindObjectsInactive.Include))
                if (arm != null) arm.enabled = false;
            foreach (var dn in FindObjectsByType<DayNightCycleController>(FindObjectsInactive.Include))
                if (dn != null) dn.enabled = false;
            foreach (var sol in FindObjectsByType<SoldierController>(FindObjectsInactive.Include))
            {
                if (sol != null)
                {
                    sol.DatLaiDieuKhienCamUng();
                    sol.enabled = false;
                }
            }
            foreach (var hud in FindObjectsByType<GameHUDView>(FindObjectsInactive.Include))
            {
                if (hud != null)
                {
                    hud.DatLaiNutBomKhiTamDung();
                    hud.StopAllCoroutines();
                }
            }

            // Dừng toàn bộ AudioSource (đặc biệt là nhạc BGM Streaming Vorbis) trước khi gỡ asset audio
            if (SoundManager.Instance != null)
                SoundManager.Instance.DungTatCaAmThanhTruocKhiChuyenScene();

            foreach (var src in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
            {
                if (src != null)
                {
                    src.Stop();
                    src.clip = null;
                }
            }

            // Dọn các pool VFX & bộ đệm tĩnh
            if (PooledVFXManager.Instance != null)
                PooledVFXManager.Instance.DonDepTruocKhiChuyenScene();

            ZombieController.ActiveZombies.Clear();
            BombController.ActiveBombs.Clear();
            SurfaceImpactClassifier.XoaCache();
        }

        private void KetThucVaTuHuy()
        {
            DangChuyenScene = false;
            if (_cameraCheMan != null)
                _cameraCheMan.enabled = false;
            if (_canvasCheMan != null)
                _canvasCheMan.enabled = false;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            DangChuyenScene = false;
        }
    }
}
