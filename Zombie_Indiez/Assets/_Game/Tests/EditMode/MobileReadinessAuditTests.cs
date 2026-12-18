using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using ZombieWar.Controllers;
using ZombieWar.Models;
using ZombieWar.Views;

namespace ZombieWar.Tests.EditMode
{
    /// <summary>
    /// BỘ KIỂM TOÁN ASSET, VẬT LÝ & CHUẨN TỐI ƯU MOBILE (EditMode Audit Tests).
    /// Tự động phát hiện sớm lỗi cấu hình dự án trước khi build iOS/Android: thiếu Prefab, sai trọng lực,
    /// texture chưa nén ASTC, âm thanh tốn RAM, URP nặng GPU hoặc code cấp phát rác GC trong Update().
    /// </summary>
    [TestFixture]
    public class MobileReadinessAuditTests
    {
        // ==================== PHẦN A: TOÀN VẸN ASSET, PHYSICS & PREFAB ====================

        /// <summary>
        /// Vấn đề kiểm tra: Cấu hình trọng lực toàn cục (-9.81 m/s²) và ma trận va chạm giữa Player với Bom.
        /// Rủi ro nếu lỗi: Bom ném ra đập ngay vào người chơi bật ngược lại mặt, hoặc bay lơ lửng sai vật lý thực tế.
        /// </summary>
        [Test, Category("05_KiemToan_Asset_VatLy")]
        [Description("Kiểm tra ProjectSettings Physics: trọng lực Y = -9.81 m/s² và bỏ qua va chạm giữa layer Player với Bomb.")]
        public void TC11_Physics_TrongLucToanCucChuanThucTe981()
        {
            Assert.AreEqual(-9.81f, Physics.gravity.y, 0.01f, "ProjectSettings Physics Gravity Y phải là -9.81 m/s²");
            int playerLayer = LayerMask.NameToLayer("Player");
            int bombLayer = LayerMask.NameToLayer("Bomb");
            Assert.GreaterOrEqual(playerLayer, 0, "Thiếu Layer Player");
            Assert.GreaterOrEqual(bombLayer, 0, "Thiếu Layer Bomb");
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(playerLayer, bombLayer), "Player và Bomb phải bỏ qua va chạm nhau để ném bom không bật ngược");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Prefab Người lính gắn đủ 2 socket xương (lưng spine_03 và tay phải hand_r).
        /// Rủi ro nếu lỗi: Súng bị bay lơ lửng giữa không trung hoặc không chạy được animation rút súng từ sau lưng ra bàn tay.
        /// </summary>
        [Test, Category("05_KiemToan_Asset_VatLy")]
        [Description("Kiểm tra Soldier_Player.prefab có đủ socket WeaponBackHolster (spine_03) & WeaponHandSocket (hand_r) để đồng bộ animation rút súng.")]
        public void TC12_SoldierPrefab_CoDuSocketXuongLungVaTayPhai()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Soldier_Player.prefab");
            Assert.IsNotNull(prefab, "Không tìm thấy Soldier_Player.prefab");

            var view = prefab.GetComponent<SoldierView>();
            Assert.IsNotNull(view);

            var so = new SerializedObject(view);
            var backHolster = so.FindProperty("diemDeoSauLung")?.objectReferenceValue as Transform;
            var handSocket = so.FindProperty("diemCamTrenTay")?.objectReferenceValue as Transform;

            Assert.IsNotNull(backHolster, "Thiếu socket WeaponBackHolster gắn trên xương lưng");
            Assert.IsNotNull(handSocket, "Thiếu socket WeaponHandSocket gắn trên xương hand_r");
            Assert.AreEqual("spine_03", backHolster.parent.name, "Socket sau lưng phải nằm trên xương spine_03");
            Assert.AreEqual("hand_r", handSocket.parent.name, "Socket cầm súng phải nằm trên xương hand_r");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Toàn bộ 5 tài sản WeaponConfig có đủ Prefab 3D, ảnh xem trước, băng đạn, khối lượng & thời gian nạp hợp lệ.
        /// Rủi ro nếu lỗi: Chọn súng trên Bàn Vũ Khí gây NullReferenceException, súng tàng hình hoặc ô ảnh bị trắng xóa.
        /// </summary>
        [Test, Category("05_KiemToan_Asset_VatLy")]
        [Description("Kiểm tra đủ 5 tài sản WeaponConfig (M4, JackHammer, Breacher-12, Vector-SMG, Barrett-50) có đủ modelPrefab, iconVuKhi, khối lượng & băng đạn.")]
        public void TC13_WeaponConfigs_DayDuPrefabVaBangDanHopLe()
        {
            string[] paths =
            {
                "Assets/_Game/Data/Weapons/Weapon_M4Tactical.asset",
                "Assets/_Game/Data/Weapons/Weapon_JackHammer.asset",
                "Assets/_Game/Data/Weapons/Weapon_HeavyShotgun.asset",
                "Assets/_Game/Data/Weapons/Weapon_VectorSMG.asset",
                "Assets/_Game/Data/Weapons/Weapon_AntiMatSniper.asset"
            };

            foreach (var p in paths)
            {
                var cfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>(p);
                Assert.IsNotNull(cfg, $"Không tìm thấy {p}");
                Assert.IsNotNull(cfg.modelPrefab, $"{cfg.name} bị thiếu modelPrefab 3D");
                Assert.IsNotNull(cfg.iconVuKhi, $"{cfg.name} bị thiếu hình ảnh xem trước iconVuKhi");
                Assert.Greater(cfg.dungLuongBangDan, 0, $"{cfg.name} dungLuongBangDan phải > 0");
                Assert.Greater(cfg.thoiGianNapDan, 0.2f, $"{cfg.name} thoiGianNapDan không hợp lệ");
                Assert.GreaterOrEqual(cfg.khoiLuongKg, 1.5f, $"{cfg.name} phải có khối lượng vật lý hợp lệ (>= 1.5kg)");
            }
        }

        /// <summary>
        /// Vấn đề kiểm tra: Các Prefab cốt lõi (Medkit, VFX máu/hồi máu) tồn tại và khối lượng 3 chủng Zombie phân tầng hợp lý.
        /// Rủi ro nếu lỗi: Nhặt hộp cấp cứu / bắn zombie bị thiếu VFX, hoặc Boss Khổng Lồ bị đạn đẩy bay xa hơn cả zombie nhỏ.
        /// </summary>
        [Test, Category("05_KiemToan_Asset_VatLy")]
        [Description("Kiểm tra đủ Prefab Medkit/VFX và phân tầng khối lượng vật lý hợp lý: Runner < Zombie Thường < Boss Khổng Lồ.")]
        public void TC14_CorePrefabs_MedkitVfxVaPhanTangKhoiLuongZombie()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pickups/Pickup_Medkit.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/VFX/VFX_ZombieBlood.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/VFX/VFX_MedkitHeal.prefab"));

            var zRunner = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Zombie_Runner.prefab").GetComponent<ZombieController>();
            var zNormal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Zombie_Normal.prefab").GetComponent<ZombieController>();
            var zBoss = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Zombie_GiantBoss.prefab").GetComponent<ZombieController>();

            Assert.Less(zRunner.Model.khoiLuong, zNormal.Model.khoiLuong, "Zombie Runner phải nhẹ hơn Zombie Thường");
            Assert.Less(zNormal.Model.khoiLuong, zBoss.Model.khoiLuong, "Zombie Thường phải nhẹ hơn Boss Khổng Lồ");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Danh sách Build Settings chỉ đóng gói đúng 2 màn chơi chính, không lọt Demo Scene thừa của Asset Store.
        /// Rủi ro nếu lỗi: Bản build IPA/APK bị phình dung lượng hàng trăm MB bởi các scene demo rác không dùng tới.
        /// </summary>
        [Test, Category("05_KiemToan_Asset_VatLy")]
        [Description("Kiểm tra Build Settings chỉ chứa đúng Level1_MilitaryOutpost & Level2_HillFortress, loại bỏ hoàn toàn Demo Scene thừa.")]
        public void TC15_BuildScenes_KhongChuaDemoSceneThuaCuaAssetStore()
        {
            var enabledScenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.AreEqual(2, enabledScenes.Length, "Chỉ nên đưa đúng 2 màn chơi chính vào Build Settings");
            Assert.IsTrue(enabledScenes.Contains("Assets/_Game/Scenes/Level1_MilitaryOutpost.unity"));
            Assert.IsTrue(enabledScenes.Contains("Assets/_Game/Scenes/Level2_HillFortress.unity"));
            Assert.IsFalse(enabledScenes.Any(s => s.Contains("Low Poly Guns")), "Không kéo Demo Scene của Asset Store vào bản build");
        }

        // ==================== PHẦN B: KIỂM TOÁN TỐI ƯU MOBILE (iOS & ANDROID) ====================

        /// <summary>
        /// Vấn đề kiểm tra: Prefab Zombie tắt skinning ngoài màn hình (AnimatorCulling + UpdateWhenOffscreen = false).
        /// Rủi ro nếu lỗi: Khi đàn 30+ zombie spawn ngoài tầm camera vẫn ngốn CPU tính toán xương, gây tụt FPS trên iPhone/Android.
        /// </summary>
        [Test, Category("06_ToiUu_Mobile")]
        [Description("Kiểm tra 3 Prefab Zombie bật Animator Culling & tắt UpdateWhenOffscreen để không tốn CPU skinning ngoài khung hình.")]
        public void TC16_MobileOptimize_ZombiePrefabs_BatAnimatorCullingVaTatUpdateWhenOffscreen()
        {
            string[] zPaths =
            {
                "Assets/_Game/Prefabs/Enemies/Zombie_Normal.prefab",
                "Assets/_Game/Prefabs/Enemies/Zombie_Runner.prefab",
                "Assets/_Game/Prefabs/Enemies/Zombie_GiantBoss.prefab"
            };

            foreach (var zp in zPaths)
            {
                var z = AssetDatabase.LoadAssetAtPath<GameObject>(zp);
                var anim = z.GetComponentInChildren<Animator>(true);
                var smrs = z.GetComponentsInChildren<SkinnedMeshRenderer>(true);

                Assert.AreNotEqual(AnimatorCullingMode.AlwaysAnimate, anim.cullingMode,
                    $"{z.name} đang để AlwaysAnimate — gây tốn CPU skinning ngoài màn hình trên Mobile");
                foreach (var smr in smrs)
                    Assert.IsFalse(smr.updateWhenOffscreen,
                        $"{z.name}/{smr.name} đang bật updateWhenOffscreen = true");
            }
        }

        /// <summary>
        /// Vấn đề kiểm tra: Toàn bộ Texture được tham chiếu bởi cả 2 màn chơi (kể cả _ExternalAssets) đều <= 1024px, tắt Read/Write và bật nén ASTC iOS/Android.
        /// Rủi ro nếu lỗi: Texture 4K/2K chưa nén trong gói Asset Store làm ngốn >2 GB RAM và gây văng game (OOM) khi chuyển sang Màn 2 trên iOS/Android.
        /// </summary>
        [Test, Category("06_ToiUu_Mobile")]
        [Description("Kiểm tra 100% Texture trong Assets/_Game và toàn bộ Texture mà Level1/Level2 sử dụng đều <= 1024px, tắt Read/Write và nén ASTC Android/iOS.")]
        public void TC17_MobileOptimize_TexturesGame_MaxSizeToiUuVaCoNenASTCChoAndroidIOS()
        {
            var checkedPaths = new System.Collections.Generic.HashSet<string>();
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game" }))
                checkedPaths.Add(AssetDatabase.GUIDToAssetPath(g));

            string[] scenePaths =
            {
                "Assets/_Game/Scenes/Level1_MilitaryOutpost.unity",
                "Assets/_Game/Scenes/Level2_HillFortress.unity"
            };
            foreach (var sp in scenePaths)
            {
                foreach (var dep in AssetDatabase.GetDependencies(sp, true))
                {
                    if (dep.StartsWith("Assets/") && !dep.StartsWith("Assets/TextMesh Pro/"))
                        checkedPaths.Add(dep);
                }
            }

            int overSize = 0, readable = 0, missingAndroidAstc = 0, missingIosAstc = 0;

            foreach (var p in checkedPaths)
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;

                if (imp.maxTextureSize > 1024) overSize++;
                if (imp.isReadable) readable++;

                var andSet = imp.GetPlatformTextureSettings("Android");
                var iosSet = imp.GetPlatformTextureSettings("iPhone");
                if (!andSet.overridden || !andSet.format.ToString().Contains("ASTC")) missingAndroidAstc++;
                if (!iosSet.overridden || !iosSet.format.ToString().Contains("ASTC")) missingIosAstc++;
            }

            Assert.AreEqual(0, overSize, $"Có {overSize} texture sử dụng trong 2 màn chơi để maxTextureSize > 1024 (nguy cơ văng OOM Mobile)");
            Assert.AreEqual(0, readable, $"Có {readable} texture bật Read/Write Enabled gây nhân đôi RAM");
            Assert.AreEqual(0, missingAndroidAstc, $"Có {missingAndroidAstc} texture thiếu cấu hình nén ASTC riêng cho Android");
            Assert.AreEqual(0, missingIosAstc, $"Có {missingIosAstc} texture thiếu cấu hình nén ASTC riêng cho iOS");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Nhạc nền dài dùng Streaming + Vorbis (không giải nén cả bài vào RAM) và SFX dùng Mono 22kHz.
        /// Rủi ro nếu lỗi: 4 bài nhạc nền WAV Stereo chưa nén ngốn > 150 MB RAM gây crash Out-of-Memory trên iOS.
        /// </summary>
        [Test, Category("06_ToiUu_Mobile")]
        [Description("Kiểm tra BGM đặt Streaming + Vorbis và SFX chiến đấu bật ForceToMono <= 22050Hz tiết kiệm RAM & dung lượng build.")]
        public void TC18_MobileOptimize_AudioBGMStreamingVorbis_VaSFXMono22kHz()
        {
            string[] bgmPaths =
            {
                "Assets/_ExternalAssets/Audio/Dynamic Music/Audio Files/Wasteland/Parts/Wasteland Menu Loop.wav",
                "Assets/_ExternalAssets/Audio/Dynamic Music/Audio Files/Tension/Parts/Tension Menu Loop.wav",
                "Assets/_ExternalAssets/Audio/Free Game Music Collection/Action Music/Free Action Track 1 (Loop).wav",
                "Assets/_ExternalAssets/Audio/LogLog Games/Epic Combat Music Pack - Free/3. Time For a Revenge - 157bpm - LOOP 33s.wav"
            };

            foreach (var bp in bgmPaths)
            {
                var imp = AssetImporter.GetAtPath(bp) as AudioImporter;
                if (imp == null) continue;
                Assert.AreEqual(AudioClipLoadType.Streaming, imp.defaultSampleSettings.loadType, $"BGM {bp} phải Streaming");
                Assert.AreEqual(AudioCompressionFormat.Vorbis, imp.defaultSampleSettings.compressionFormat, $"BGM {bp} phải nén Vorbis");
            }

            string[] sfxPaths =
            {
                "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/AssaultRifles/AutoGun_1p_01.wav",
                "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_1p_01.wav",
                "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Death/zombie_death_004.wav"
            };

            int notMono = 0, noMobileSampleRate = 0;
            foreach (var sp in sfxPaths)
            {
                var imp = AssetImporter.GetAtPath(sp) as AudioImporter;
                if (imp == null) continue;
                if (!imp.forceToMono) notMono++;
                var andSample = imp.GetOverrideSampleSettings("Android");
                var iosSample = imp.GetOverrideSampleSettings("iOS");
                if (!imp.ContainsSampleSettingsOverride("Android") || andSample.sampleRateOverride > 22050) noMobileSampleRate++;
                if (!imp.ContainsSampleSettingsOverride("iOS") || iosSample.sampleRateOverride > 22050) noMobileSampleRate++;
            }

            Assert.AreEqual(0, notMono, $"Có {notMono} SFX mẫu chưa bật Force To Mono (tốn gấp đôi RAM)");
            Assert.AreEqual(0, noMobileSampleRate, $"Có {noMobileSampleRate} cấu hình Android/iOS SFX chưa hạ Sample Rate <= 22050 Hz");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Cấu hình đồ họa URP Mobile (SRP Batcher, tắt HDR, 1 Shadow Cascade, giới hạn đèn phụ & FixedTimestep 60Hz).
        /// Rủi ro nếu lỗi: Máy điện thoại bị nóng nhanh, tụt khung hình mạnh khi bật nhiều lửa trại & bóng đổ vào ban đêm.
        /// </summary>
        [Test, Category("06_ToiUu_Mobile")]
        [Description("Kiểm tra Mobile_RPAsset URP tối ưu GPU (SRP Batcher ON, HDR OFF, 1 Cascade, shadow <= 38m, đèn phụ <= 2, FixedTimestep 60Hz).")]
        public void TC19_MobileOptimize_URPMobileAsset_ToiUuShadowVaAdditionalLights()
        {
            var mobRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.IsNotNull(mobRp, "Thiếu Mobile_RPAsset.asset");
            Assert.IsTrue(mobRp.useSRPBatcher, "Phải bật SRP Batcher trên Mobile URP");
            Assert.IsFalse(mobRp.supportsHDR, "Mobile URP nên tắt HDR (RGBA8 thay vì RGBA16F) để giữ FPS ổn định và giảm băng thông GPU");
            Assert.LessOrEqual(mobRp.shadowDistance, 38f, $"Mobile Shadow Distance ({mobRp.shadowDistance}m) quá xa cho góc nhìn top-down");
            Assert.LessOrEqual(mobRp.maxAdditionalLightsCount, 2, $"Mobile Additional Lights ({mobRp.maxAdditionalLightsCount}) nên <= 2 để giảm fragment shader cost");
            Assert.AreEqual(1, mobRp.shadowCascadeCount, "Mobile chỉ nên dùng 1 Shadow Cascade");
            Assert.LessOrEqual(Time.fixedDeltaTime, 0.017f, $"Fixed Timestep ({Time.fixedDeltaTime:F4}s) nên là 1/60s (60Hz)");
            Assert.LessOrEqual(Time.maximumDeltaTime, 0.06f, $"Maximum Allowed Timestep ({Time.maximumDeltaTime:F3}s) nên <= 0.05s để chống giật dây chuyền");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Cấu hình xuất bản Mobile chuẩn IL2CPP, kiến trúc ARM64 và Managed Stripping Medium/High.
        /// Rủi ro nếu lỗi: Bị App Store / Google Play từ chối vì thiếu 64-bit ARM64 hoặc dùng Mono chậm trên thiết bị thật.
        /// </summary>
        [Test, Category("06_ToiUu_Mobile")]
        [Description("Kiểm tra PlayerSettings Android & iOS chuẩn IL2CPP + ARM64 + ManagedStripping Medium/High sẵn sàng đóng gói phát hành.")]
        public void TC20_MobileOptimize_PlayerSettings_IL2CPP_ARM64_VaManagedStrippingMedium()
        {
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS));
            Assert.IsTrue((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "Android bắt buộc hỗ trợ ARM64");

            var andStrip = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android);
            var iosStrip = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.iOS);
            Assert.IsTrue(andStrip == ManagedStrippingLevel.Medium || andStrip == ManagedStrippingLevel.High,
                $"Android ManagedStrippingLevel đang là {andStrip}, nên đặt Medium hoặc High");
            Assert.IsTrue(iosStrip == ManagedStrippingLevel.Medium || iosStrip == ManagedStrippingLevel.High,
                $"iOS ManagedStrippingLevel đang là {iosStrip}, nên đặt Medium hoặc High");
        }

        /// <summary>
        /// Vấn đề kiểm tra: Quét tĩnh mã nguồn vòng lặp nóng (Update) đảm bảo không gọi hàm gây cấp phát rác GC mỗi frame.
        /// Rủi ro nếu lỗi: Gọi FindObjectsByType hoặc OverlapSphere liên tục tạo hàng nghìn mảng tạm mỗi giây gây khựng khung hình (GC Spike).
        /// </summary>
        [Test, Category("06_ToiUu_Mobile")]
        [Description("Kiểm tra tĩnh mã nguồn Hot-Path (Soldier, Spawner, Bomb): cấm FindObjectsByType & OverlapSphere cấp phát mảng mỗi frame.")]
        public void TC21_MobileOptimize_CodeHotPath_KhongGoiFindObjectsByTypeVaOverlapSphereCapPhatMoiFrame()
        {
            string soldierCode = File.ReadAllText(Path.GetFullPath("Assets/_Game/Scripts/Controllers/SoldierController.cs"));
            string spawnerCode = File.ReadAllText(Path.GetFullPath("Assets/_Game/Scripts/Controllers/ZombieSpawnerController.cs"));
            string bombCode = File.ReadAllText(Path.GetFullPath("Assets/_Game/Scripts/Controllers/BombController.cs"));

            Assert.IsFalse(soldierCode.Contains("FindObjectsByType<ZombieController>()"),
                "SoldierController đang gọi FindObjectsByType<ZombieController>() — cần dùng ZombieController.ActiveZombies!");
            Assert.IsFalse(spawnerCode.Contains("FindObjectsByType<ZombieController>()"),
                "ZombieSpawnerController đang gọi FindObjectsByType<ZombieController>() — cần dùng ZombieController.ActiveZombies!");
            Assert.IsFalse(soldierCode.Contains("Physics.OverlapSphere("),
                "SoldierController phải dùng Physics.OverlapSphereNonAlloc để tránh GC allocation");
            Assert.IsFalse(bombCode.Contains("Physics.OverlapSphere("),
                "BombController phải dùng Physics.OverlapSphereNonAlloc để tránh GC allocation");
        }
    }
}
