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
    /// Bộ kiểm toán tự động (EditMode Audit Tests) đánh giá tính toàn vẹn Prefab/Physics/Scene
    /// và các tiêu chuẩn tối ưu bắt buộc để build chạy mượt trên điện thoại iOS & Android.
    /// </summary>
    [TestFixture]
    public class MobileReadinessAuditTests
    {
        // ==================== PHẦN A: TOÀN VẸN ASSET, PHYSICS & PREFAB ====================

        [Test]
        public void TC11_Physics_TrongLucToanCucChuanThucTe981()
        {
            Assert.AreEqual(-9.81f, Physics.gravity.y, 0.01f, "ProjectSettings Physics Gravity Y phải là -9.81 m/s²");
            int playerLayer = LayerMask.NameToLayer("Player");
            int bombLayer = LayerMask.NameToLayer("Bomb");
            Assert.GreaterOrEqual(playerLayer, 0, "Thiếu Layer Player");
            Assert.GreaterOrEqual(bombLayer, 0, "Thiếu Layer Bomb");
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(playerLayer, bombLayer), "Player và Bomb phải bỏ qua va chạm nhau");
        }

        [Test]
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
            Assert.AreEqual("spine_03", backHolster.parent.name);
            Assert.AreEqual("hand_r", handSocket.parent.name);
        }

        [Test]
        public void TC13_WeaponConfigs_DayDuPrefabVaBangDanHopLe()
        {
            string[] paths =
            {
                "Assets/_Game/Data/Weapon_M4Tactical.asset",
                "Assets/_Game/Data/Weapon_JackHammer.asset"
            };

            foreach (var p in paths)
            {
                var cfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>(p);
                Assert.IsNotNull(cfg, $"Không tìm thấy {p}");
                Assert.IsNotNull(cfg.modelPrefab, $"{cfg.name} bị thiếu modelPrefab");
                Assert.Greater(cfg.dungLuongBangDan, 0, $"{cfg.name} dungLuongBangDan phải > 0");
                Assert.Greater(cfg.thoiGianNapDan, 0.2f, $"{cfg.name} thoiGianNapDan không hợp lệ");
            }
        }

        [Test]
        public void TC14_CorePrefabs_MedkitVfxVaPhanTangKhoiLuongZombie()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pickups/Pickup_Medkit.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/VFX/VFX_ZombieBlood.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/VFX/VFX_MedkitHeal.prefab"));

            var zRunner = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Zombie_Runner.prefab").GetComponent<ZombieController>();
            var zNormal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Zombie_Normal.prefab").GetComponent<ZombieController>();
            var zBoss = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Zombie_GiantBoss.prefab").GetComponent<ZombieController>();

            Assert.Less(zRunner.Model.khoiLuong, zNormal.Model.khoiLuong, "Runner phải nhẹ hơn Zombie Thường");
            Assert.Less(zNormal.Model.khoiLuong, zBoss.Model.khoiLuong, "Zombie Thường phải nhẹ hơn Boss Khổng Lồ");
        }

        [Test]
        public void TC15_BuildScenes_KhongChuaDemoSceneThuaCuaAssetStore()
        {
            var enabledScenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.AreEqual(2, enabledScenes.Length, "Chỉ nên đưa đúng 2 màn chơi chính vào Build Settings");
            Assert.IsTrue(enabledScenes.Contains("Assets/_Game/Scenes/Level1_MilitaryOutpost.unity"));
            Assert.IsTrue(enabledScenes.Contains("Assets/_Game/Scenes/Level2_HillFortress.unity"));
            Assert.IsFalse(enabledScenes.Any(s => s.Contains("Low Poly Guns")), "Không kéo Demo Scene vào bản build");
        }

        // ==================== PHẦN B: KIỂM TOÁN TỐI ƯU MOBILE (iOS & ANDROID) ====================

        [Test]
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

        [Test]
        public void TC17_MobileOptimize_TexturesGame_MaxSizeToiUuVaCoNenASTCChoAndroidIOS()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game" });
            int overSize = 0, readable = 0, missingAndroidAstc = 0, missingIosAstc = 0;

            foreach (var g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;

                if (imp.maxTextureSize > 1024) overSize++;
                if (imp.isReadable) readable++;

                var andSet = imp.GetPlatformTextureSettings("Android");
                var iosSet = imp.GetPlatformTextureSettings("iPhone");
                if (!andSet.overridden || !andSet.format.ToString().Contains("ASTC")) missingAndroidAstc++;
                if (!iosSet.overridden || !iosSet.format.ToString().Contains("ASTC")) missingIosAstc++;
            }

            Assert.AreEqual(0, overSize, $"Có {overSize} texture trong Assets/_Game để maxTextureSize > 1024");
            Assert.AreEqual(0, readable, $"Có {readable} texture bật Read/Write Enabled gây nhân đôi RAM");
            Assert.AreEqual(0, missingAndroidAstc, $"Có {missingAndroidAstc} texture thiếu cấu hình nén ASTC riêng cho Android");
            Assert.AreEqual(0, missingIosAstc, $"Có {missingIosAstc} texture thiếu cấu hình nén ASTC riêng cho iOS");
        }

        [Test]
        public void TC18_MobileOptimize_AudioBGMStreamingVorbis_VaSFXMono22kHz()
        {
            string[] bgmPaths =
            {
                "Assets/Dynamic Music/Audio Files/Wasteland/Parts/Wasteland Menu Loop.wav",
                "Assets/Dynamic Music/Audio Files/Tension/Parts/Tension Menu Loop.wav",
                "Assets/Free Game Music Collection/Action Music/Free Action Track 1 (Loop).wav",
                "Assets/LogLog Games/Epic Combat Music Pack - Free/3. Time For a Revenge - 157bpm - LOOP 33s.wav"
            };

            foreach (var bp in bgmPaths)
            {
                var imp = AssetImporter.GetAtPath(bp) as AudioImporter;
                if (imp == null) continue;
                Assert.AreEqual(AudioClipLoadType.Streaming, imp.defaultSampleSettings.loadType, $"BGM {bp} phải Streaming");
                Assert.AreEqual(AudioCompressionFormat.Vorbis, imp.defaultSampleSettings.compressionFormat, $"BGM {bp} phải nén Vorbis");
            }

            // Kiểm tra các SFX chiến đấu trong Post_Apocalypse_Guns_Demo & Zombie_Voice_Audio_Pack_Free được SoundManager dùng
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

        [Test]
        public void TC19_MobileOptimize_URPMobileAsset_ToiUuShadowVaAdditionalLights()
        {
            var mobRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.IsNotNull(mobRp, "Thiếu Mobile_RPAsset.asset");
            Assert.IsTrue(mobRp.useSRPBatcher, "Phải bật SRP Batcher trên Mobile URP");
            Assert.IsFalse(mobRp.supportsHDR, "Mobile URP nên tắt HDR (RGBA8 thay vì RGBA16F) để giữ 60–90 FPS mượt và giảm băng thông GPU");
            Assert.LessOrEqual(mobRp.shadowDistance, 38f, $"Mobile Shadow Distance ({mobRp.shadowDistance}m) quá xa cho góc nhìn top-down");
            Assert.LessOrEqual(mobRp.maxAdditionalLightsCount, 2, $"Mobile Additional Lights ({mobRp.maxAdditionalLightsCount}) nên <= 2 để giảm fragment shader cost");
            Assert.AreEqual(1, mobRp.shadowCascadeCount, "Mobile chỉ nên dùng 1 Shadow Cascade");
            Assert.LessOrEqual(Time.fixedDeltaTime, 0.017f, $"Fixed Timestep ({Time.fixedDeltaTime:F4}s) nên là 1/60s (60Hz) để khớp mượt với 60/90 FPS");
            Assert.LessOrEqual(Time.maximumDeltaTime, 0.06f, $"Maximum Allowed Timestep ({Time.maximumDeltaTime:F3}s) nên <= 0.05s để chống giật dây chuyền");
        }

        [Test]
        public void TC20_MobileOptimize_PlayerSettings_IL2CPP_ARM64_VaManagedStrippingMedium()
        {
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS));
            Assert.IsTrue((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "Android bắt buộc hỗ trợ ARM64");

            var andStrip = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android);
            var iosStrip = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.iOS);
            Assert.IsTrue(andStrip == ManagedStrippingLevel.Medium || andStrip == ManagedStrippingLevel.High,
                $"Android ManagedStrippingLevel đang là {andStrip}, nên đặt Medium hoặc High để giảm dung lượng build");
            Assert.IsTrue(iosStrip == ManagedStrippingLevel.Medium || iosStrip == ManagedStrippingLevel.High,
                $"iOS ManagedStrippingLevel đang là {iosStrip}, nên đặt Medium hoặc High để giảm dung lượng build");
        }

        [Test]
        public void TC21_MobileOptimize_CodeHotPath_KhongGoiFindObjectsByTypeVaOverlapSphereCapPhatMoiFrame()
        {
            string soldierCode = File.ReadAllText(Path.GetFullPath("Assets/_Game/Scripts/Controllers/SoldierController.cs"));
            string spawnerCode = File.ReadAllText(Path.GetFullPath("Assets/_Game/Scripts/Controllers/ZombieSpawnerController.cs"));
            string bombCode = File.ReadAllText(Path.GetFullPath("Assets/_Game/Scripts/Controllers/BombController.cs"));

            Assert.IsFalse(soldierCode.Contains("FindObjectsByType<ZombieController>()"),
                "SoldierController đang gọi FindObjectsByType<ZombieController>() mỗi frame — cần thay bằng danh sách tĩnh ActiveZombies!");
            Assert.IsFalse(spawnerCode.Contains("FindObjectsByType<ZombieController>()"),
                "ZombieSpawnerController đang gọi FindObjectsByType<ZombieController>() — cần dùng ZombieController.ActiveZombies!");
            Assert.IsFalse(soldierCode.Contains("Physics.OverlapSphere("),
                "SoldierController nên dùng Physics.OverlapSphereNonAlloc để tránh GC allocation");
            Assert.IsFalse(bombCode.Contains("Physics.OverlapSphere("),
                "BombController nên dùng Physics.OverlapSphereNonAlloc để tránh GC allocation");
        }
    }
}
