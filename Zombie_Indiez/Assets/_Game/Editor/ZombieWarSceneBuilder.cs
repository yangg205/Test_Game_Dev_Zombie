using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using ZombieWar.Controllers;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.EditorTools
{
    public static class ZombieWarSceneBuilder
    {
        private const string MilitaryRoot = "Assets/_ExternalAssets/Models/Military_Free/ithappy/Military_Free/Prefabs/";
        private const string Level1Path = "Assets/_Game/Scenes/Level1_MilitaryOutpost.unity";
        private const string Level2Path = "Assets/_Game/Scenes/Level2_HillFortress.unity";

        // Đường dẫn các tài sản 3D Low-Poly URP trong _ExternalAssets
        private const string PrefabConcreteFence   = "Assets/_ExternalAssets/Models/ithappy/Apocalypse_Free/Prefabs/Props/Concrete_Fence.prefab";
        private const string PrefabRoadBarrier     = "Assets/_ExternalAssets/Models/ithappy/Apocalypse_Free/Prefabs/Environment/Road_Barrier_01.prefab";
        private const string PrefabPineApoc        = "Assets/_ExternalAssets/Models/ithappy/Apocalypse_Free/Prefabs/Environment/Pine_01.prefab";
        private const string PrefabFuelCan         = "Assets/_ExternalAssets/Models/ithappy/Apocalypse_Free/Prefabs/Props/Fuel_Canister.prefab";
        private const string PrefabFuelCanLit      = "Assets/_ExternalAssets/Models/ithappy/Apocalypse_Free/Prefabs/Props/Fuel_Canister_Lit_01.prefab";
        private const string PrefabSignsShield     = "Assets/_ExternalAssets/Models/ithappy/Apocalypse_Free/Prefabs/Props/Signs_Shield.prefab";
        private const string PrefabSpotlight       = "Assets/_ExternalAssets/Models/ithappy/Cartoon_City_Free/Prefabs/Props/Spotlight_02.prefab";

        private const string PrefabMountainBg      = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Ground/BackgroundMountains/BackgroundMountainA.prefab";
        private const string PrefabRockBig         = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Rocks/RockBigC.prefab";
        private const string PrefabRockNorm        = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Rocks/RockNormD.prefab";
        private const string PrefabRockSmall       = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Rocks/RockSmallA.prefab";
        private const string PrefabPineMature      = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Trees/Pines/PinesVariantA/PineVariantAMatureB.prefab";
        private const string PrefabBush            = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Bushes/BushA.prefab";
        private const string PrefabCampfire        = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Props/Campfires/CampfireASmall.prefab";
        private const string PrefabFirewood        = "Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Props/Campfires/FirewoodPileA.prefab";

        private const string PrefabCliff01         = "Assets/_ExternalAssets/Models/PolyOne/Free Modular Terrain/Prefabs/SM_Cliffs_01.prefab";
        private const string PrefabCliff03         = "Assets/_ExternalAssets/Models/PolyOne/Free Modular Terrain/Prefabs/SM_Cliffs_03.prefab";
        private const string PrefabCliff06         = "Assets/_ExternalAssets/Models/PolyOne/Free Modular Terrain/Prefabs/SM_Cliffs_06.prefab";

        private const string PrefabRuinArch        = "Assets/_ExternalAssets/Models/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Ruins/EA_Arch_Wall04_Ruin_01b_PRE.prefab";
        private const string PrefabStoneLantern    = "Assets/_ExternalAssets/Models/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Props/EA_Exterior_Lantern_Solid_01a_PRE.prefab";
        private const string PrefabCobbleMoss      = "Assets/_ExternalAssets/Models/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Roads/EA01_Env_Road_Cobble_Moss_02c_PRE.prefab";

        // Nhạc nền BGM & âm thanh giao diện trong _ExternalAssets
        private const string MusicMenuLevel1       = "Assets/_ExternalAssets/Audio/Dynamic Music/Audio Files/Wasteland/Parts/Wasteland Menu Loop.wav";
        private const string MusicMenuLevel2       = "Assets/_ExternalAssets/Audio/Dynamic Music/Audio Files/Tension/Parts/Tension Menu Loop.wav";
        private const string MusicCombatMain       = "Assets/_ExternalAssets/Audio/Free Game Music Collection/Action Music/Free Action Track 1 (Loop).wav";
        private const string MusicBossIntense      = "Assets/_ExternalAssets/Audio/LogLog Games/Epic Combat Music Pack - Free/3. Time For a Revenge - 157bpm - LOOP 33s.wav";
        private const string BloodlinesRoot        = "Assets/_ExternalAssets/UI/Alebardium/Bloodlines UI/";
        private const string BloodlinesClickSfx    = "Assets/_ExternalAssets/UI/Alebardium/Bloodlines UI/Audio/Click Button SFX.wav";

        private static TMP_FontAsset _uiFont;
        private static TMP_FontAsset _titleBloodlinesFont;
        private static TMP_FontAsset _hudBloodlinesFont;
        private static TMP_FontAsset _titleVnFont;
        private static TMP_FontAsset _hudVnFont;

        [MenuItem("ZombieWar/Dựng Lại Toàn Bộ Asset & 2 Màn Chơi")]
        public static void RebuildAll()
        {
            ZombieWarAssetBuilder.BuildAllAssets();
            BuildBothScenes();
        }

        [MenuItem("ZombieWar/Dựng Lại 2 Màn Chơi (Giữ Nguyên Asset & Bloodlines UI)")]
        public static void BuildBothScenes()
        {
            _titleBloodlinesFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodlinesRoot + "Fonts/ManufacturingConsent SDF.asset");
            _hudBloodlinesFont   = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BloodlinesRoot + "Fonts/MedievalSharp SDF.asset");
            _titleVnFont         = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ZombieWarAssetBuilder.TitleTmpFontPath);
            _hudVnFont           = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ZombieWarAssetBuilder.BodyTmpFontPath);
            _uiFont              = _hudVnFont != null ? _hudVnFont : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ZombieWarAssetBuilder.BasicTmpFontPath);
            if (_titleBloodlinesFont == null) _titleBloodlinesFont = _titleVnFont != null ? _titleVnFont : _uiFont;
            if (_hudBloodlinesFont == null)   _hudBloodlinesFont   = _uiFont;
            if (_titleVnFont == null)         _titleVnFont         = _uiFont;
            if (_hudVnFont == null)           _hudVnFont           = _uiFont;

            BuildLevel1();
            BuildLevel2();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Level1Path, true),
                new EditorBuildSettingsScene(Level2Path, true)
            };
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(Level1Path, OpenSceneMode.Single);
            Debug.Log("[ZombieWarSceneBuilder] Đã dựng lại hoàn chỉnh Level 1 & Level 2 với Bloodlines - Dark UI, Terrain LOD Mobile & nhạc nền thích ứng.");
        }

        private static void BuildLevel1()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildDuskLighting(false);
            var envRoot = new GameObject("MoiTruong_Man1");
            Terrain terrain = BuildSculptedTerrain(envRoot.transform, isLevel2: false);
            BuildAsymmetricMilitaryOutpost(envRoot.transform, terrain);

            WeaponConfig[] allWeapons = EnsureAllFiveWeaponConfigs();
            BuildArmoryTableAndGreenZone(envRoot.transform, SnapOnTerrain(terrain, 4.4f, 3.8f, 0.04f), -35f, allWeapons);

            // Bake NavMeshSurface bằng PhysicsColliders (AI Navigation 2.0) — TerrainCollider + Obstacle NavMeshModifiers
            var navSurface = envRoot.AddComponent<NavMeshSurface>();
            navSurface.agentTypeID = 0;
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navSurface.BuildNavMesh();

            Vector3[] spawns =
            {
                SnapOnTerrain(terrain, -1.5f,  24.5f),   // Bắc (khe đèo)
                SnapOnTerrain(terrain,  1.5f, -24.5f),   // Nam
                SnapOnTerrain(terrain, 24.5f,  -1.5f),   // Đông
                SnapOnTerrain(terrain,-24.5f,   2.0f),   // Tây
                SnapOnTerrain(terrain, 19.0f,  19.5f),   // Đông Bắc
                SnapOnTerrain(terrain,-19.5f, -19.0f)    // Tây Nam
            };

            Vector3[] medkitSpawns =
            {
                SnapOnTerrain(terrain,  5.5f,  4.2f, 0.42f),
                SnapOnTerrain(terrain, -7.2f, -5.0f, 0.42f),
                SnapOnTerrain(terrain, -4.6f,  4.4f, 0.42f),
                SnapOnTerrain(terrain,  6.2f, -4.8f, 0.42f)
            };

            Vector3 playerPos = SnapOnTerrain(terrain, -1.2f, -0.5f, 0.08f);

            BuildCoreCombat(
                levelIndex: 1,
                levelName: "MÀN 1 • TIỀN ĐỒN QUÂN SỰ",
                nextLevelScene: "Level2_HillFortress",
                playerSpawnPos: playerPos,
                spawnCoords: spawns,
                medkitCoords: medkitSpawns,
                enableGiantBoss: false,
                menuCamRadius: 15.8f,
                menuCamHeight: 8.8f);

            VerifyNavMeshReachability("Level 1", spawns, playerPos);

            EditorSceneManager.SaveScene(scene, Level1Path);
        }

        private static void BuildLevel2()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildDuskLighting(true);
            var envRoot = new GameObject("MoiTruong_Man2");
            Terrain terrain = BuildSculptedTerrain(envRoot.transform, isLevel2: true);
            BuildAsymmetricHillFortress(envRoot.transform, terrain);

            WeaponConfig[] allWeapons = EnsureAllFiveWeaponConfigs();
            BuildArmoryTableAndGreenZone(envRoot.transform, new Vector3(-3.6f, 2.62f, 2.6f), 32f, allWeapons);

            var navSurface = envRoot.AddComponent<NavMeshSurface>();
            navSurface.agentTypeID = 0;
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navSurface.BuildNavMesh();

            Vector3[] spawns =
            {
                SnapOnTerrain(terrain,  2.8f,  25.0f),   // Bắc
                SnapOnTerrain(terrain, -2.0f, -25.0f),   // Nam
                SnapOnTerrain(terrain, 25.0f,  -2.0f),   // Đông
                SnapOnTerrain(terrain,-25.0f,   2.4f),   // Tây
                SnapOnTerrain(terrain, 21.5f,  20.0f),   // Đông Bắc
                SnapOnTerrain(terrain,-21.5f, -20.5f)    // Tây Nam
            };

            Vector3[] medkitSpawns =
            {
                new Vector3( 4.5f, 2.95f,  4.0f),
                new Vector3(-4.8f, 2.95f, -3.5f),
                SnapOnTerrain(terrain,  13.5f,  0.5f, 0.42f),
                SnapOnTerrain(terrain, -13.5f, -0.5f, 0.42f)
            };

            Vector3 playerPos = new Vector3(0.5f, 2.68f, 0.2f);

            BuildCoreCombat(
                levelIndex: 2,
                levelName: "MÀN 2 • PHÁO ĐÀI ĐỒI CỔ",
                nextLevelScene: "",
                playerSpawnPos: playerPos,
                spawnCoords: spawns,
                medkitCoords: medkitSpawns,
                enableGiantBoss: true,
                menuCamRadius: 18.0f,
                menuCamHeight: 10.6f);

            VerifyNavMeshReachability("Level 2", spawns, new Vector3(0.5f, 2.65f, 0.2f));

            EditorSceneManager.SaveScene(scene, Level2Path);
        }

        private static void VerifyNavMeshReachability(string label, Vector3[] spawns, Vector3 goal)
        {
            int ok = 0;
            foreach (var sp in spawns)
            {
                var path = new NavMeshPath();
                if (NavMesh.CalculatePath(sp, goal, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    ok++;
                else
                    Debug.LogWarning($"[NavMeshCheck] {label}: Điểm spawn {sp} bị {path.status}!");
            }
            Debug.Log($"[NavMeshCheck] {label}: {ok}/{spawns.Length} hướng spawn đạt PathComplete tới mục tiêu {goal}");
        }

        // ==================== ĐỊA HÌNH TERRAIN ĐIÊU KHẮC TỰ NHIÊN ĐA LỚP ====================

        private static Terrain BuildSculptedTerrain(Transform parent, bool isLevel2)
        {
            string dataPath = isLevel2
                ? "Assets/_Game/Data/Terrains/Terrain_Level2.asset"
                : "Assets/_Game/Data/Terrains/Terrain_Level1.asset";

            if (AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath) != null)
                AssetDatabase.DeleteAsset(dataPath);

            const float worldSize = 180f;
            const float halfSize = worldSize * 0.5f;
            const float maxHeight = 26f;
            const int hRes = 257;
            const int aRes = 256;

            var tData = new TerrainData
            {
                heightmapResolution = hRes,
                alphamapResolution = aRes,
                size = new Vector3(worldSize, maxHeight, worldSize)
            };

            // Gắn 4 lớp chất liệu hữu cơ chuẩn URP (Đất nén / Đường nhựa nứt / Cỏ khô / Đá vách núi)
            var layers = new[]
            {
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Game/Materials/TerrainLayers/TL_WastelandDirt.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Game/Materials/TerrainLayers/TL_CrackedAsphalt.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Game/Materials/TerrainLayers/TL_DryGrass.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Game/Materials/TerrainLayers/TL_CanyonRock.terrainlayer")
            };
            tData.terrainLayers = layers;

            // 1. Điêu khắc bản đồ độ cao (Heightmap): vùng chiến đấu mượt + rìa thung lũng núi non bao quanh không còn mép lơ lửng
            float[,] heights = new float[hRes, hRes];
            float seedOff = isLevel2 ? 31.7f : 11.3f;

            for (int iz = 0; iz < hRes; iz++)
            {
                float wz = (iz / (float)(hRes - 1)) * worldSize - halfSize;
                for (int ix = 0; ix < hRes; ix++)
                {
                    float wx = (ix / (float)(hRes - 1)) * worldSize - halfSize;
                    float dist = Mathf.Sqrt(wx * wx + wz * wz);
                    float maxAxis = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz));

                    float h = 0f;

                    // Gợn đất tự nhiên cực nhẹ ở rìa sân chơi (tránh phẳng lì như mặt lưới nhưng vẫn bắn rất mượt)
                    float microNoise = (Mathf.PerlinNoise(wx * 0.075f + seedOff, wz * 0.075f + seedOff) - 0.5f) * 0.22f;
                    float playableMask = SmoothRange(11f, 26f, dist) * (1f - SmoothRange(25f, 30f, maxAxis));
                    if (!isLevel2)
                        h += Mathf.Max(0f, microNoise * 0.45f) * playableMask;

                    // Màn 2: đắp gờ đất đá tự nhiên ôm chân thành pháo đài (chừa sạch 4 lối chân dốc!)
                    if (isLevel2)
                    {
                        bool inRampCorridor =
                            (Mathf.Abs(wx + 2.0f) < 4.5f && wz < -6.2f && wz > -17.5f) ||
                            (Mathf.Abs(wz + 2.4f) < 4.0f && wx > 6.5f && wx < 17.5f) ||
                            (Mathf.Abs(wz - 2.2f) < 4.0f && wx < -6.5f && wx > -17.5f) ||
                            (Mathf.Abs(wx + 2.6f) < 3.8f && wz > 6.2f && wz < 17.5f);

                        if (!inRampCorridor)
                        {
                            float dxBox = Mathf.Max(0f, Mathf.Abs(wx) - 7.6f);
                            float dzBox = Mathf.Max(0f, Mathf.Abs(wz) - 7.2f);
                            float dFort = Mathf.Sqrt(dxBox * dxBox + dzBox * dzBox);
                            if (dFort > 0.01f && dFort < 4.2f)
                            {
                                float skirt = (1f - SmoothRange(0.3f, 4.0f, dFort)) * 1.45f;
                                float crag = 0.75f + 0.5f * Mathf.PerlinNoise(wx * 0.25f + 9f, wz * 0.25f + 4f);
                                h = Mathf.Max(h, skirt * crag);
                            }
                        }
                    }

                    // Vành đai đồi núi hẻm núi tự nhiên từ rìa ngoài 30.5m -> 76m (xóa sạch cảm giác bản đồ nổi giữa hư không!)
                    float rimT = SmoothRange(30.5f, 76f, maxAxis);
                    if (rimT > 0.001f)
                    {
                        // Chừa 4 khe đèo tự nhiên phía Bắc/Nam/Đông/Tây để đường zombie tràn vào có lý do địa hình
                        float passN = Mathf.Exp(-Mathf.Pow(wx / 7.5f, 2f)) * (wz > 0f ? 1f : 0f);
                        float passS = Mathf.Exp(-Mathf.Pow(wx / 7.5f, 2f)) * (wz < 0f ? 1f : 0f);
                        float passE = Mathf.Exp(-Mathf.Pow(wz / 7.5f, 2f)) * (wx > 0f ? 1f : 0f);
                        float passW = Mathf.Exp(-Mathf.Pow(wz / 7.5f, 2f)) * (wx < 0f ? 1f : 0f);
                        float passCarve = Mathf.Clamp01(passN + passS + passE + passW) * (1f - SmoothRange(44f, 68f, maxAxis));

                        float ridge1 = Mathf.PerlinNoise(wx * 0.028f + seedOff, wz * 0.028f + seedOff);
                        float ridge2 = Mathf.PerlinNoise(wx * 0.07f + 51.2f, wz * 0.07f + 19.8f);
                        float ridgeSharp = 1f - Mathf.Abs(ridge1 * 2f - 1f);
                        float hillBase = (isLevel2 ? 15.5f : 12.8f) * rimT;
                        float hillVar = (ridgeSharp * 8.5f + ridge2 * 3.8f) * rimT;
                        float rimHeight = (hillBase + hillVar) * (1f - passCarve * 0.68f);
                        h = Mathf.Max(h, rimHeight);
                    }

                    heights[iz, ix] = Mathf.Clamp01(h / maxHeight);
                }
            }
            tData.SetHeights(0, 0, heights);

            // 2. Vẽ bản đồ chất liệu đa lớp (Alphamap): đường mòn, sân đất nén, mảng cỏ khô bụi & vách đá theo độ dốc!
            float[,,] alpha = new float[aRes, aRes, 4];
            for (int iz = 0; iz < aRes; iz++)
            {
                float nz = iz / (float)(aRes - 1);
                float wz = nz * worldSize - halfSize;
                for (int ix = 0; ix < aRes; ix++)
                {
                    float nx = ix / (float)(aRes - 1);
                    float wx = nx * worldSize - halfSize;

                    float slope = tData.GetSteepness(nx, nz);
                    float yVal = tData.GetInterpolatedHeight(nx, nz);
                    float nOrganic = Mathf.PerlinNoise(wx * 0.11f + seedOff, wz * 0.11f + seedOff);
                    float nDetail  = Mathf.PerlinNoise(wx * 0.24f + 77f, wz * 0.24f + 33f);

                    // Lớp 3: Đá vách núi tự động hiện ở mọi sườn dốc & đỉnh đồi
                    float wRock = SmoothRange(11f, 26f, slope) * 0.95f
                                + SmoothRange(5.0f, 13.5f, yVal) * (0.45f + nOrganic * 0.40f);
                    wRock = Mathf.Clamp01(wRock);

                    // Lớp 1: Đường nhựa / đá chiến thuật nối 4 ngả đèo vào trung tâm căn cứ
                    float jitterX = (nOrganic - 0.5f) * 2.4f;
                    float jitterZ = (nDetail - 0.5f) * 2.4f;
                    float roadW = isLevel2 ? 3.2f : 4.2f;
                    float inCrossRoad = Mathf.Max(
                        1f - SmoothRange(roadW * 0.55f, roadW + 1.8f, Mathf.Abs(wx + jitterX)),
                        1f - SmoothRange(roadW * 0.55f, roadW + 1.8f, Mathf.Abs(wz + jitterZ)));
                    float inCenterPlaza = 1f - SmoothRange(9.5f, 15.5f, Mathf.Sqrt(wx * wx + wz * wz) + (nOrganic - 0.5f) * 3.0f);
                    float insideArena = 1f - SmoothRange(28f, 38f, Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)));
                    float wRoad = Mathf.Clamp01(Mathf.Max(inCrossRoad * 0.88f, isLevel2 ? 0f : inCenterPlaza * 0.92f)) * insideArena * (1f - wRock);
                    wRoad *= Mathf.Lerp(0.62f, 1.0f, nDetail);

                    // Lớp 2: Cỏ khô & rêu bụi ở mảng ngoài đường, quanh rìa căn cứ và chân đồi
                    float grassNoise = Mathf.PerlinNoise(wx * 0.085f + 41.3f, wz * 0.085f + 88.1f);
                    float grassThreshold = isLevel2 ? 0.40f : 0.46f;
                    float wGrass = SmoothRange(grassThreshold, grassThreshold + 0.28f, grassNoise) * (1f - wRoad * 0.85f) * (1f - wRock * 0.78f);
                    wGrass *= SmoothRange(7.5f, 15f, Mathf.Sqrt(wx * wx + wz * wz));

                    // Lớp 0: Đất nén hoang mạc làm nền chủ đạo kết nối mọi thứ
                    float wDirt = Mathf.Max(0.08f, 1f - Mathf.Clamp01(wRoad + wGrass + wRock));

                    float sum = wDirt + wRoad + wGrass + wRock;
                    alpha[iz, ix, 0] = wDirt / sum;
                    alpha[iz, ix, 1] = wRoad / sum;
                    alpha[iz, ix, 2] = wGrass / sum;
                    alpha[iz, ix, 3] = wRock / sum;
                }
            }
            tData.SetAlphamaps(0, 0, alpha);

            AssetDatabase.CreateAsset(tData, dataPath);
            AssetDatabase.SaveAssets();

            var terrainGo = Terrain.CreateTerrainGameObject(tData);
            terrainGo.name = isLevel2 ? "DiaHinh_ThungLungPhaoDai" : "DiaHinh_TienDonHoangMac";
            terrainGo.transform.SetParent(parent, false);
            terrainGo.transform.position = new Vector3(-halfSize, 0f, -halfSize);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) terrainGo.layer = groundLayer;

            var terrain = terrainGo.GetComponent<Terrain>();
            terrain.heightmapPixelError = 14f;
            terrain.basemapDistance = 90f;
            terrain.drawTreesAndFoliage = false;
            terrain.shadowCastingMode = ShadowCastingMode.On;
            terrain.drawInstanced = true;

            var tMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tMat != null)
                terrain.materialTemplate = tMat;

            return terrain;
        }

        private static float SmoothRange(float edge0, float edge1, float x)
        {
            if (Mathf.Approximately(edge1, edge0)) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static Vector3 SnapOnTerrain(Terrain terrain, float x, float z, float yOffset = 0f)
        {
            float y = terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : 0f;
            return new Vector3(x, y + yOffset, z);
        }

        // ==================== ÁNH SÁNG HOÀNG HÔN & BẦU KHÔNG KHÍ ====================

        private static void BuildDuskLighting(bool isLevel2)
        {
            var lightingRoot = new GameObject("AnhSang_HoangHon");

            // Đèn mặt trời hoàng hôn ấm áp nghiêng góc tạo bóng đổ dài rõ khối trên địa hình & vách đá
            var sunGo = new GameObject("MatTroi_HoangHon");
            sunGo.transform.SetParent(lightingRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(isLevel2 ? 38f : 42f, isLevel2 ? -46f : -36f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ZombieWarPalette.DuskKeyLight;
            sun.intensity = isLevel2 ? 1.55f : 1.68f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.68f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.35f;

            // Chu kỳ ánh sáng động Ban Ngày -> Hoàng Hôn -> Ban Đêm (kích hoạt nhạc dồn dập & tăng zombie ban đêm)
            var dayNight = lightingRoot.AddComponent<DayNightCycleController>();
            dayNight.CauHinh(sun, isLevel2 ? -46f : -36f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ZombieWarPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = ZombieWarPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = ZombieWarPalette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ZombieWarPalette.DuskFog;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 132f;

            var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_DuskSkybox.mat");
            if (skyMat != null)
                RenderSettings.skybox = skyMat;

            var volGo = new GameObject("Global_URP_Volume");
            volGo.transform.SetParent(lightingRoot.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Game/Settings/ZombieWarVolumeProfile.asset");

            // Hạt tàn lửa / bụi hoàng hôn bay lơ lửng tạo chiều sâu không gian
            var motesGo = new GameObject("TanLua_HoangHon");
            motesGo.transform.SetParent(lightingRoot.transform, false);
            motesGo.transform.position = new Vector3(0f, 3.8f, 0f);
            var ps = motesGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.24f);
            main.startColor = new Color(ZombieWarPalette.CampLampWarm.r, ZombieWarPalette.CampLampWarm.g, ZombieWarPalette.CampLampWarm.b, 0.62f);
            main.maxParticles = 60;
            var em = ps.emission;
            em.rateOverTime = 11f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(52f, 4.5f, 52f);
            var rend = motesGo.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ParticleAdditive.mat");
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Light AddAccentLight(Transform parent, string name, Vector3 pos, Color col, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var pt = go.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = col;
            pt.intensity = intensity;
            pt.range = range;
            pt.shadows = LightShadows.None;
            return pt;
        }

        // ==================== MÀN 1: TIỀN ĐỒN QUÂN SỰ HOANG MẠC ====================

        private static void BuildAsymmetricMilitaryOutpost(Transform parent, Terrain terrain)
        {
            var padMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_CommandPad.mat");
            var stripeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_HazardStripe.mat");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_FortWall.mat");
            var gunDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GunMetal.mat");

            // 1. Sân đáp trực thăng / quảng trường chỉ huy bằng bê tông nứt tự nhiên (KHÔNG kẻ ô lưới!)
            var padRoot = new GameObject("SanChiHuy_TrungTam");
            padRoot.transform.SetParent(parent, false);
            padRoot.transform.position = SnapOnTerrain(terrain, -1.2f, -0.5f, 0.02f);
            padRoot.transform.rotation = Quaternion.Euler(0f, 7f, 0f);
            // Bệ đá viền vát cấp độ dưới + mặt bê tông chính
            CreateBox(padRoot.transform, "VienBeTongDuoi", new Vector3(0f, -0.02f, 0f), new Vector3(13.2f, 0.08f, 11.8f), wallMat, false);
            CreateBox(padRoot.transform, "NenBeTongChinh", new Vector3(0f, 0.03f, 0f), new Vector3(12.2f, 0.06f, 10.8f), padMat, false);
            // Ký hiệu chữ H mờ gọn ở tâm sân đáp + 4 góc vạch cảnh báo tinh tế (thay vì đóng khung vàng cứng nhắc!)
            CreateBox(padRoot.transform, "Helipad_H_L", new Vector3(-1.35f, 0.065f, 0f), new Vector3(0.32f, 0.015f, 3.8f), stripeMat, false);
            CreateBox(padRoot.transform, "Helipad_H_R", new Vector3( 1.35f, 0.065f, 0f), new Vector3(0.32f, 0.015f, 3.8f), stripeMat, false);
            CreateBox(padRoot.transform, "Helipad_H_M", new Vector3( 0.00f, 0.065f, 0f), new Vector3(2.80f, 0.015f, 0.32f), stripeMat, false);
            // 4 góc vạch ngắn + cọc neo kim loại
            float[] cx = { -5.6f, 5.6f };
            float[] cz = { -4.9f, 4.9f };
            foreach (float sx in cx)
            {
                foreach (float sz in cz)
                {
                    CreateBox(padRoot.transform, "GocCanhBaoX", new Vector3(sx - Mathf.Sign(sx) * 0.65f, 0.065f, sz), new Vector3(1.4f, 0.015f, 0.22f), stripeMat, false);
                    CreateBox(padRoot.transform, "GocCanhBaoZ", new Vector3(sx, 0.065f, sz - Mathf.Sign(sz) * 0.65f), new Vector3(0.22f, 0.015f, 1.4f), stripeMat, false);
                    CreateBox(padRoot.transform, "CocGoc", new Vector3(sx * 1.03f, 0.24f, sz * 1.03f), new Vector3(0.28f, 0.42f, 0.28f), gunDark, false);
                }
            }

            // Rào vô hình giữ người chơi trong lòng chảo 58x58m + Viền VFX Neon xanh pastel báo khu giới hạn
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, 28.5f), new Vector3(58f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, -28.5f), new Vector3(58f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(28.5f, 3f, 0f), new Vector3(1f, 6f, 58f));
            CreateInvisibleBoundary(parent, new Vector3(-28.5f, 3f, 0f), new Vector3(1f, 6f, 58f));
            BuildNeonPastelBoundary(parent, 28.0f, 28.0f);

            // === CỤM 1 (TÂY BẮC): BÃI TRỰC THĂNG CỨU HỘ RƠI BỐC KHÓI ===
            var heli = PlaceMilitaryProp(parent, "Vehicles/Helicopter_001.prefab", SnapOnTerrain(terrain, -18.2f, 15.2f, -0.05f), 62f, true, 0.78f);
            if (heli != null) heli.transform.rotation = Quaternion.Euler(-5f, 62f, 8f);
            PlaceVfxInstance(parent, "Assets/_Game/Prefabs/VFX/VFX_WreckSmoke.prefab", SnapOnTerrain(terrain, -17.6f, 15.4f, 1.45f), 1.15f);
            PlaceMilitaryProp(parent, "Vehicles/Blade_001.prefab", SnapOnTerrain(terrain, -13.8f, 19.6f, 0.06f), 28f, false);
            PlaceMilitaryProp(parent, "Vehicles/Blade_002.prefab", SnapOnTerrain(terrain, -21.4f, 10.4f, 0.06f), -44f, false);
            PlaceMilitaryProp(parent, "Vehicles/Door_003.prefab", SnapOnTerrain(terrain, -14.2f, 10.2f, 0.05f), 112f, false);
            PlaceMilitaryProp(parent, "Vehicles/Generator_004.prefab", SnapOnTerrain(terrain, -10.4f, 18.8f), -35f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_003.prefab", SnapOnTerrain(terrain, -9.4f, 17.5f), 22f, true);
            PlaceBurningBarrel(parent, SnapOnTerrain(terrain, -9.8f, 12.6f), 16f, 18f);
            PlaceMilitaryProp(parent, "Decorations/Barrel_005.prefab", SnapOnTerrain(terrain, -9.0f, 13.4f), 80f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_006.prefab", SnapOnTerrain(terrain, -8.2f, 8.6f), 38f, true);
            PlaceAsset(parent, PrefabRoadBarrier, SnapOnTerrain(terrain, -13.6f, 7.6f), 26f, 1.05f, true);
            PlaceSpotlightPole(parent, SnapOnTerrain(terrain, -11.4f, 11.4f), -40f, 0.88f, ZombieWarPalette.CampLampWarm, 18f, 20f);

            // === CỤM 2 (ĐÔNG NAM): CHỐT XE TĂNG CỐ THỦ, SÚNG MÁY & HỐ SÚNG CỐI ===
            PlaceMilitaryProp(parent, "Vehicles/Tank_006.prefab", SnapOnTerrain(terrain, 15.2f, -15.2f), -46f, true, 0.84f);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", SnapOnTerrain(terrain, 10.6f, -11.4f), 22f, true);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", SnapOnTerrain(terrain, 15.4f, -8.2f), 65f, true);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", SnapOnTerrain(terrain, 8.8f, -19.2f), 12f, true);
            PlaceMilitaryProp(parent, "Decorations/Mortar_001.prefab", SnapOnTerrain(terrain, 11.4f, -16.8f), -32f, true);
            PlaceMilitaryProp(parent, "Vehicles/Machine_gun_005.prefab", SnapOnTerrain(terrain, 12.5f, -6.4f), -52f, false);
            PlaceMilitaryProp(parent, "Vehicles/Protection_001.prefab", SnapOnTerrain(terrain, 11.6f, -13.5f), -40f, false);
            PlaceMilitaryProp(parent, "Decorations/Box_022.prefab", SnapOnTerrain(terrain, 9.4f, -15.6f), 18f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_005.prefab", SnapOnTerrain(terrain, 8.1f, -14.8f), -12f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_008.prefab", SnapOnTerrain(terrain, 12.2f, -5.6f), 74f, true);
            PlaceBurningBarrel(parent, SnapOnTerrain(terrain, 10.2f, -8.5f), 14f, 17f);
            PlaceAsset(parent, PrefabRoadBarrier, SnapOnTerrain(terrain, 18.2f, -9.8f), 124f, 1.05f, true);

            // === CỤM 3 (TÂY NAM): ĐOÀN XE HUMMER PHANH GẤP & CHỐT BỊ CHỌC THỦNG ===
            PlaceMilitaryProp(parent, "Vehicles/Hummer_003.prefab", SnapOnTerrain(terrain, -12.6f, -10.4f), 118f, true, 0.84f);
            PlaceMilitaryProp(parent, "Decorations/Tires_001.prefab", SnapOnTerrain(terrain, -9.2f, -13.2f), 24f, true);
            PlaceMilitaryProp(parent, "Decorations/Tire_001.prefab", SnapOnTerrain(terrain, -7.6f, -12.4f), 55f, false);
            PlaceMilitaryProp(parent, "Decorations/Barrier_009.prefab", SnapOnTerrain(terrain, -15.4f, -5.6f), -68f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_003.prefab", SnapOnTerrain(terrain, -16.2f, -13.5f), 42f, true);
            PlaceMilitaryProp(parent, "Buildings/Tent_010.prefab", SnapOnTerrain(terrain, -21.5f, -12.5f), 82f, true, 0.88f);
            PlaceAsset(parent, PrefabSignsShield, SnapOnTerrain(terrain, -9.8f, -7.2f, 0.72f), 32f, 1.15f, false);
            PlaceAsset(parent, PrefabRoadBarrier, SnapOnTerrain(terrain, -17.4f, -8.4f), 52f, 1.05f, true);
            PlaceLanternPost(parent, SnapOnTerrain(terrain, -11.2f, -13.8f), 18f, 0.44f, isTeal: true, intensity: 13f, range: 16f);

            // === CỤM 4 (ĐÔNG BẮC): TRẠI CHỈ HUY, LỬA TRẠI, TRẠM RADIO & THÁP CANH CÓ ĐÈN XOAY ===
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", SnapOnTerrain(terrain, 21.8f, 18.2f), -128f, true, 0.85f);
            AddWatchtowerBeacon(parent, SnapOnTerrain(terrain, 21.8f, 18.2f, 8.7f), ZombieWarPalette.CampLampWarm);
            PlaceMilitaryProp(parent, "Buildings/Tent_002.prefab", SnapOnTerrain(terrain, 19.6f, 10.6f), -102f, true, 0.88f);
            PlaceMilitaryProp(parent, "Buildings/Radiostation_001.prefab", SnapOnTerrain(terrain, 13.6f, 18.6f), -162f, true, 0.85f);
            PlaceMilitaryProp(parent, "Decorations/Table_002.prefab", SnapOnTerrain(terrain, 15.2f, 11.4f), 14f, true);
            PlaceMilitaryProp(parent, "Decorations/Conditioner_002.prefab", SnapOnTerrain(terrain, 17.2f, 14.5f), -90f, true);
            PlaceMilitaryProp(parent, "Decorations/Target_001.prefab", SnapOnTerrain(terrain, 7.4f, 20.5f), 172f, true);
            PlaceMilitaryProp(parent, "Decorations/Target_002.prefab", SnapOnTerrain(terrain, 10.0f, 21.2f), 160f, true);
            PlaceMilitaryProp(parent, "Vehicles/Machine_gun_004.prefab", SnapOnTerrain(terrain, 8.2f, 10.2f), -135f, false);
            PlaceSpotlightPole(parent, SnapOnTerrain(terrain, 14.5f, 13.8f), -140f, 0.88f, ZombieWarPalette.CampLampWarm, 18f, 20f);
            PlaceCampfireSite(parent, SnapOnTerrain(terrain, 11.6f, 8.4f), 1.35f, 16f, 18f);

            // === ĐẢO ẨN NẤP CHIẾN THUẬT LỆCH TÂM (GIỮ HÀNH LANG RỘNG >= 4.5m) ===
            PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", SnapOnTerrain(terrain, 6.8f, 7.6f), -34f, true);
            PlaceAsset(parent, PrefabRoadBarrier, SnapOnTerrain(terrain, -8.6f, 1.4f), 82f, 1.0f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_008.prefab", SnapOnTerrain(terrain, 8.8f, -1.8f), 104f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_005.prefab", SnapOnTerrain(terrain, 9.6f, -3.2f), 22f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_006.prefab", SnapOnTerrain(terrain, -3.8f, -10.8f), 16f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_005.prefab", SnapOnTerrain(terrain, 5.6f, 8.9f), 28f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrel_005.prefab", SnapOnTerrain(terrain, -9.8f, 2.3f), 0f, true);
            PlaceCampfireSite(parent, SnapOnTerrain(terrain, -5.8f, -8.8f), 1.25f, 14f, 16f);

            // === TƯỜNG BÊ TÔNG CHU VI & 4 CỔNG CHỐT CHẶN (MỞ RỘNG HÀNH LANG ZOMBIE) ===
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -15.2f, 26.5f),   3f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  -9.6f, 26.3f),  -4f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  10.8f, 26.5f),   5f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  16.4f, 26.2f),  -6f, 1.12f, true);

            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  16.5f,-26.4f), 175f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  10.5f,-26.6f), 184f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -11.2f,-26.5f), 178f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -17.2f,-26.1f), 170f, 1.12f, true);

            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  26.5f, 14.5f),  94f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  26.6f,  8.8f),  86f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  26.5f,-10.8f),  88f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  26.2f,-16.8f),  96f, 1.12f, true);

            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -26.5f, 11.4f), -84f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -26.4f, 17.2f), -92f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -26.5f,-10.2f), -88f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -26.3f,-16.5f), -96f, 1.12f, true);

            // Biển báo & rào chắn bên lề 4 cổng đèo vào căn cứ
            PlaceAsset(parent, PrefabSignsShield, SnapOnTerrain(terrain,  -5.4f, 25.4f, 0.72f), 175f, 1.25f, false);
            PlaceAsset(parent, PrefabSignsShield, SnapOnTerrain(terrain,   6.0f,-25.4f, 0.72f),  -8f, 1.25f, false);
            PlaceAsset(parent, PrefabRoadBarrier, SnapOnTerrain(terrain,  24.2f,  4.8f),  78f, 1.05f, true);
            PlaceAsset(parent, PrefabRoadBarrier, SnapOnTerrain(terrain, -24.0f, -4.6f), -76f, 1.05f, true);

            // === CẢNH QUAN THIÊN NHIÊN PHONG PHÚ: TẢNG ĐÁ, BỤI CÂY, THÔNG, XƯƠNG RỒNG & CỎ HOANG MẠC ===
            PopulateRichOutpostNatureAndOutskirts(parent, terrain, isLevel2: false);
        }

        // ==================== MÀN 2: PHÁO ĐÀI ĐỒI CỔ + BOSS ====================

        private static void BuildAsymmetricHillFortress(Transform parent, Terrain terrain)
        {
            var padMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_CommandPad.mat");
            var rampMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_RampSteel.mat");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_FortWall.mat");
            var stripeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_HazardStripe.mat");
            var gunDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GunMetal.mat");
            int groundLayer = LayerMask.NameToLayer("Ground");

            // Khối pháo đài trung tâm xây bằng đá cổ có hoa văn mạch vữa + gờ đá chân thành (KHÔNG còn khối hộp xanh trơn!)
            var mainBase = CreateBox(parent, "PhaoDai_KhoiChinh", new Vector3(0f, 1.3f, 0f), new Vector3(15.6f, 2.6f, 14.8f), wallMat, true);
            if (groundLayer >= 0) mainBase.layer = groundLayer;
            CreateBox(parent, "PhaoDai_SanChinh", new Vector3(0f, 2.58f, 0f), new Vector3(15.0f, 0.08f, 14.2f), padMat, false);
            // Bệ chân tường giật cấp tạo dáng thành lũy kiên cố
            CreateBox(parent, "PhaoDai_ChanDe", new Vector3(0f, 0.35f, 0f), new Vector3(16.4f, 0.72f, 15.6f), wallMat, false);

            // Cánh Đông Bắc pháo đài
            var sideWing = CreateBox(parent, "PhaoDai_CanhDongBac", new Vector3(6.2f, 1.3f, 6.2f), new Vector3(6.6f, 2.6f, 6.0f), wallMat, true);
            if (groundLayer >= 0) sideWing.layer = groundLayer;
            CreateBox(parent, "PhaoDai_SanCanhDongBac", new Vector3(6.2f, 2.58f, 6.2f), new Vector3(6.0f, 0.08f, 5.4f), padMat, false);
            CreateBox(parent, "PhaoDai_ChanDeCanh", new Vector3(6.2f, 0.35f, 6.2f), new Vector3(7.2f, 0.72f, 6.6f), wallMat, false);

            // Các trụ góc đá cổ bao quanh thành pháo đài tạo hình khối kiến trúc sống động
            Vector3[] cornerPiers =
            {
                new Vector3(-7.8f, 1.55f, -7.4f),
                new Vector3( 7.8f, 1.55f, -7.4f),
                new Vector3(-7.8f, 1.55f,  7.4f),
                new Vector3( 9.5f, 1.55f,  9.2f),
                new Vector3( 9.5f, 1.55f,  3.2f),
                new Vector3( 2.9f, 1.55f,  9.2f)
            };
            for (int i = 0; i < cornerPiers.Length; i++)
            {
                CreateBox(parent, $"TruThanh_{i + 1}", cornerPiers[i], new Vector3(1.15f, 3.1f, 1.15f), wallMat, false);
                CreateBox(parent, $"DauTruThanh_{i + 1}", cornerPiers[i] + new Vector3(0f, 1.62f, 0f), new Vector3(1.32f, 0.18f, 1.32f), gunDark, false);
            }

            // Ôm tảng đá lớn & tường đổ nát cổ vào các vách tường pháo đài (tránh hoàn toàn lối 4 con dốc!)
            PlaceAsset(parent, PrefabRockBig, new Vector3(-8.4f, 0.25f, -4.6f),  35f, 1.35f, false);
            PlaceAsset(parent, PrefabRockBig, new Vector3( 8.6f, 0.25f, -6.4f), 115f, 1.25f, false);
            PlaceAsset(parent, PrefabRockBig, new Vector3(-6.2f, 0.25f,  8.3f), 205f, 1.30f, false);
            PlaceAsset(parent, PrefabRockBig, new Vector3( 9.9f, 0.25f,  6.2f), -42f, 1.40f, false);
            PlaceAsset(parent, PrefabRockNorm, new Vector3(4.2f, 0.15f, -8.2f),  72f, 1.40f, false);
            PlaceAsset(parent, PrefabRockNorm, new Vector3(-9.0f, 0.15f, -1.8f), 160f, 1.30f, false);
            PlaceAsset(parent, PrefabRuinArch, new Vector3( 5.8f, 0.0f, -9.8f),  12f, 0.78f, false);
            PlaceAsset(parent, PrefabRuinArch, new Vector3(-9.6f, 0.0f, -6.2f),  96f, 0.72f, false);

            // 4 Con dốc leo bằng thép gân chống trượt + lan can thép thấp 2 bên (góc ~20.8° chuẩn NavMesh & Player!)
            BuildDetailedRamp(parent, "DocChinh_Nam", new Vector3(-2.0f, 1.25f, -10.6f), Quaternion.Euler(-20.8f, 0f, 0f), new Vector3(6.2f, 0.35f, 7.6f), rampMat, gunDark, groundLayer, alongZ: true);
            BuildDetailedRamp(parent, "DocSuon_Dong", new Vector3(11.0f, 1.25f, -2.4f), Quaternion.Euler(0f, 0f, -20.8f), new Vector3(7.6f, 0.35f, 5.2f), rampMat, gunDark, groundLayer, alongZ: false);
            BuildDetailedRamp(parent, "DocTiepTe_TayBac", new Vector3(-11.0f, 1.25f, 2.2f), Quaternion.Euler(0f, 0f, 20.8f), new Vector3(7.6f, 0.35f, 5.4f), rampMat, gunDark, groundLayer, alongZ: false);
            BuildDetailedRamp(parent, "DocHau_Bac", new Vector3(-2.6f, 1.25f, 10.6f), Quaternion.Euler(20.8f, 0f, 0f), new Vector3(4.8f, 0.35f, 7.6f), rampMat, gunDark, groundLayer, alongZ: true);

            // Vạch sơn vàng cảnh báo ngay đầu các con dốc
            CreateBox(parent, "VachDoc_Nam", new Vector3(-2.0f, 2.63f, -7.1f), new Vector3(6.2f, 0.03f, 0.30f), stripeMat, false);
            CreateBox(parent, "VachDoc_Dong", new Vector3(7.5f, 2.63f, -2.4f), new Vector3(0.30f, 0.03f, 5.2f), stripeMat, false);
            CreateBox(parent, "VachDoc_Tay", new Vector3(-7.5f, 2.63f, 2.2f), new Vector3(0.30f, 0.03f, 5.4f), stripeMat, false);
            CreateBox(parent, "VachDoc_Bac", new Vector3(-2.6f, 2.63f, 7.1f), new Vector3(4.8f, 0.03f, 0.30f), stripeMat, false);

            // Đá lát cổ rêu phong dẫn lối tại chân 4 con dốc dưới thung lũng (chìm sát đất, không collider)
            PlaceAsset(parent, PrefabCobbleMoss, SnapOnTerrain(terrain, -2.0f, -15.4f, -0.18f),  4f, 1.35f, false);
            PlaceAsset(parent, PrefabCobbleMoss, SnapOnTerrain(terrain, 15.8f,  -2.4f, -0.18f), 92f, 1.30f, false);
            PlaceAsset(parent, PrefabCobbleMoss, SnapOnTerrain(terrain,-15.8f,   2.2f, -0.18f), 88f, 1.30f, false);
            PlaceAsset(parent, PrefabCobbleMoss, SnapOnTerrain(terrain, -2.6f,  15.4f, -0.18f), -5f, 1.25f, false);

            // === VẬT CẢN & LỬA TRẠI TRÊN ĐỈNH PHÁO ĐÀI (GIỮ TÂM & 4 ĐẦU DỐC THÔNG THOÁNG) ===
            PlaceMilitaryProp(parent, "Decorations/Mortar_001.prefab", new Vector3(7.2f, 2.6f, 7.0f), -135f, true);
            PlaceMilitaryProp(parent, "Vehicles/Machine_gun_004.prefab", new Vector3(5.4f, 2.6f, 7.6f), -155f, false);
            PlaceMilitaryProp(parent, "Decorations/Barrier_006.prefab", new Vector3(5.8f, 2.6f, 4.4f), -25f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_005.prefab", new Vector3(8.0f, 2.6f, 5.0f), 14f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_008.prefab", new Vector3(-5.8f, 2.6f, -5.2f), -145f, true);
            PlaceMilitaryProp(parent, "Vehicles/Machine_gun_005.prefab", new Vector3(-5.0f, 2.6f, -5.6f), 152f, false);
            PlaceMilitaryProp(parent, "Decorations/Barrel_005.prefab", new Vector3(-6.2f, 2.6f, -3.5f), 0f, true);
            PlaceMilitaryProp(parent, "Decorations/Table_002.prefab", new Vector3(4.6f, 2.6f, -5.6f), 28f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(2.8f, 2.6f, 5.8f), 12f, true);
            PlaceCampfireSite(parent, new Vector3(-4.6f, 2.62f, 4.4f), 1.28f, 18f, 20f);
            PlaceLanternPost(parent, new Vector3(6.8f, 2.62f, -6.2f), -30f, 0.42f, isTeal: false, intensity: 14f, range: 17f);
            PlaceLanternPost(parent, new Vector3(-6.4f, 2.62f, 6.2f), 145f, 0.42f, isTeal: true, intensity: 12f, range: 16f);

            // Rào vô hình quanh sân thung lũng + Viền VFX Neon xanh pastel báo khu giới hạn
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, 29.5f), new Vector3(60f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, -29.5f), new Vector3(60f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(29.5f, 3f, 0f), new Vector3(1f, 6f, 60f));
            CreateInvisibleBoundary(parent, new Vector3(-29.5f, 3f, 0f), new Vector3(1f, 6f, 60f));
            BuildNeonPastelBoundary(parent, 29.0f, 29.0f);

            // === DƯỚI CHÂN ĐỒI: CHIẾN TRƯỜNG KỂ CHUYỆN BẤT ĐỐI XỨNG + TÀN TÍCH CỔ ===
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", SnapOnTerrain(terrain, -19.2f, 18.2f), 52f, true, 0.85f);
            AddWatchtowerBeacon(parent, SnapOnTerrain(terrain, -19.2f, 18.2f, 8.7f), ZombieWarPalette.CampLampWarm);
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", SnapOnTerrain(terrain, 19.8f, -17.5f), -122f, true, 0.85f);
            AddWatchtowerBeacon(parent, SnapOnTerrain(terrain, 19.8f, -17.5f, 8.7f), ZombieWarPalette.CampLampWarm);

            // Xe tăng hỏng bốc khói & chốt chống tăng Đông Nam
            PlaceMilitaryProp(parent, "Vehicles/Tank_006.prefab", SnapOnTerrain(terrain, 16.5f, -12.8f), -32f, true, 0.84f);
            PlaceVfxInstance(parent, "Assets/_Game/Prefabs/VFX/VFX_WreckSmoke.prefab", SnapOnTerrain(terrain, 16.8f, -12.2f, 1.55f), 0.95f);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", SnapOnTerrain(terrain, 12.2f, -15.4f), 18f, true);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", SnapOnTerrain(terrain, 18.8f, -7.8f), 58f, true);
            PlaceAsset(parent, PrefabRoadBarrier, SnapOnTerrain(terrain, 15.8f, -19.0f), 14f, 1.05f, true);
            PlaceBurningBarrel(parent, SnapOnTerrain(terrain, 13.8f, -11.4f), 15f, 18f);

            // Trại y tế, xe Hummer đâm rào & tàn tích ma mị Tây Nam
            PlaceMilitaryProp(parent, "Vehicles/Hummer_003.prefab", SnapOnTerrain(terrain, -15.8f, -13.2f), 132f, true, 0.84f);
            PlaceMilitaryProp(parent, "Buildings/Tent_002.prefab", SnapOnTerrain(terrain, -20.5f, -6.5f), 78f, true, 0.88f);
            PlaceMilitaryProp(parent, "Decorations/Tires_001.prefab", SnapOnTerrain(terrain, -13.4f, -9.6f), 40f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_009.prefab", SnapOnTerrain(terrain, -11.8f, -16.8f), 25f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -19.8f, -16.5f), 148f, 1.10f, true);
            PlaceLanternPost(parent, SnapOnTerrain(terrain, -14.8f, -17.5f), 20f, 0.46f, isTeal: true, intensity: 14f, range: 18f);

            // Trạm thông tin, máy phát điện & đèn pha Đông Bắc
            PlaceMilitaryProp(parent, "Buildings/Radiostation_001.prefab", SnapOnTerrain(terrain, 18.6f, 13.8f), -105f, true, 0.85f);
            PlaceMilitaryProp(parent, "Vehicles/Generator_004.prefab", SnapOnTerrain(terrain, 15.2f, 17.6f), -40f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_022.prefab", SnapOnTerrain(terrain, 13.8f, 14.5f), 12f, true);
            PlaceSpotlightPole(parent, SnapOnTerrain(terrain, 15.2f, 10.6f), -135f, 0.90f, ZombieWarPalette.CampLampWarm, 18f, 20f);
            PlaceAsset(parent, PrefabRuinArch, SnapOnTerrain(terrain, 22.8f, 7.6f), 84f, 0.92f, true);

            // Bãi trực thăng bỏ hoang bốc khói góc Tây Bắc (đặt cách tháp canh để không vướng cánh quạt)
            var heli2 = PlaceMilitaryProp(parent, "Vehicles/Helicopter_001.prefab", SnapOnTerrain(terrain, -10.8f, 20.6f), 118f, true, 0.78f);
            if (heli2 != null) heli2.transform.rotation = Quaternion.Euler(4f, 118f, -6f);
            PlaceVfxInstance(parent, "Assets/_Game/Prefabs/VFX/VFX_WreckSmoke.prefab", SnapOnTerrain(terrain, -10.3f, 20.4f, 1.4f), 0.9f);
            PlaceAsset(parent, PrefabRuinArch, SnapOnTerrain(terrain, -23.0f, 8.2f), -82f, 0.95f, true);

            // Tường chắn bê tông & tàn tích chu vi thung lũng
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -14.5f, 27.2f),   4f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  13.2f, 27.2f),  -6f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain,  14.8f,-27.2f), 174f, 1.12f, true);
            PlaceAsset(parent, PrefabConcreteFence, SnapOnTerrain(terrain, -14.2f,-27.0f), 185f, 1.12f, true);
            PlaceAsset(parent, PrefabRoadBarrier,   SnapOnTerrain(terrain,  26.5f,  9.5f),  88f, 1.05f, true);
            PlaceAsset(parent, PrefabRoadBarrier,   SnapOnTerrain(terrain, -26.5f, -9.2f), -86f, 1.05f, true);

            // Cảnh quan thiên nhiên, đá núi, cây thông & vành đai vách núi
            PopulateRichOutpostNatureAndOutskirts(parent, terrain, isLevel2: true);
        }

        // ==================== PHỦ CẢNH QUAN THIÊN NHIÊN, ĐÁ, CÂY & VÁCH NÚI 360° ====================

        private static void PopulateRichOutpostNatureAndOutskirts(Transform parent, Terrain terrain, bool isLevel2)
        {
            var natureRoot = new GameObject("CanhQuan_ThienNhien_Va_Nui");
            natureRoot.transform.SetParent(parent, false);

            // 1. Cụm tảng đá, bụi cây, xương rồng & cỏ bên trong và sát rìa chiến trường (không collider trừ đá lớn rìa)
            Vector3[] innerRocks = isLevel2
                ? new[]
                {
                    new Vector3(-23.5f, 0f,  13.5f), new Vector3( 23.2f, 0f,   5.2f),
                    new Vector3(  8.5f, 0f, -22.8f), new Vector3( -9.5f, 0f,  23.2f),
                    new Vector3(-24.8f, 0f,  -1.5f), new Vector3( 24.4f, 0f, -21.8f),
                    new Vector3( 11.2f, 0f,  22.5f), new Vector3(-23.6f, 0f, -20.5f)
                }
                : new[]
                {
                    new Vector3( 17.8f, 0f,  22.8f), new Vector3(-22.8f, 0f, -22.2f),
                    new Vector3( 22.4f, 0f, -22.5f), new Vector3(-23.4f, 0f,  21.5f),
                    new Vector3( 22.8f, 0f,   2.8f), new Vector3(-22.5f, 0f,   6.2f),
                    new Vector3( -6.2f, 0f,  21.8f), new Vector3(  5.8f, 0f, -22.4f)
                };

            var rng = new System.Random(isLevel2 ? 2026 : 1026);
            for (int i = 0; i < innerRocks.Length; i++)
            {
                Vector3 p = innerRocks[i];
                float yaw = (float)rng.NextDouble() * 360f;
                PlaceAsset(natureRoot.transform, PrefabRockBig, SnapOnTerrain(terrain, p.x, p.z, -0.06f), yaw, 0.95f + (float)rng.NextDouble() * 0.45f, false);
                PlaceAsset(natureRoot.transform, PrefabRockNorm, SnapOnTerrain(terrain, p.x + 1.8f, p.z - 1.1f, -0.04f), yaw + 55f, 0.9f + (float)rng.NextDouble() * 0.4f, false);
                PlaceAsset(natureRoot.transform, PrefabRockSmall, SnapOnTerrain(terrain, p.x - 1.4f, p.z + 1.3f, -0.02f), yaw + 120f, 1.3f, false);
                PlaceAsset(natureRoot.transform, PrefabBush, SnapOnTerrain(terrain, p.x + 1.1f, p.z + 1.5f, -0.06f), yaw + 30f, 0.95f + (float)rng.NextDouble() * 0.35f, false);
                PlaceMilitaryProp(natureRoot.transform, (i % 2 == 0) ? "Decorations/Grass_008.prefab" : "Decorations/Grass_003.prefab",
                    SnapOnTerrain(terrain, p.x - 1.5f, p.z - 1.2f), yaw + 80f, false);
                if (!isLevel2 && i % 2 == 0)
                    PlaceMilitaryProp(natureRoot.transform, (i % 4 == 0) ? "Decorations/Cactus_002.prefab" : "Decorations/Cactus_001.prefab",
                        SnapOnTerrain(terrain, p.x + 2.2f, p.z + 0.6f), yaw + 15f, false);
            }

            // Thêm các bụi cỏ & đá vụn rải tự nhiên quanh các cụm công trình bên trong sân chơi
            Vector2[] accentTufts =
            {
                new Vector2( 13.8f,   5.2f), new Vector2(-15.5f,  -1.8f),
                new Vector2( -5.8f,  17.8f), new Vector2(  6.8f, -18.5f),
                new Vector2(-16.2f,   8.2f), new Vector2( 17.5f,  -3.6f),
                new Vector2(  4.5f,  15.6f), new Vector2(-12.2f, -17.4f),
                new Vector2( 19.2f,   6.4f), new Vector2(-19.5f,   3.5f)
            };
            for (int i = 0; i < accentTufts.Length; i++)
            {
                var pt = accentTufts[i];
                float yaw = (float)rng.NextDouble() * 360f;
                PlaceAsset(natureRoot.transform, PrefabRockSmall, SnapOnTerrain(terrain, pt.x, pt.y, -0.02f), yaw, 1.35f, false);
                PlaceMilitaryProp(natureRoot.transform, (i % 2 == 0) ? "Decorations/Grass_008.prefab" : "Decorations/Grass_003.prefab",
                    SnapOnTerrain(terrain, pt.x + 0.7f, pt.y - 0.5f), yaw + 40f, false);
                if (i % 3 == 0)
                    PlaceAsset(natureRoot.transform, PrefabBush, SnapOnTerrain(terrain, pt.x - 0.8f, pt.y + 0.6f, -0.05f), yaw + 90f, 0.82f, false);
            }

            // 2. Vành đai rừng thông, cây hoang mạc & bụi đá phủ kín các triền đồi ngoài rào (bán kính 31m -> 56m)
            int treeCount = isLevel2 ? 42 : 34;
            for (int i = 0; i < treeCount; i++)
            {
                float angle = (i / (float)treeCount) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.14 - 0.07);
                // Tránh đặt cây chặn ngay giữa 4 khe đèo spawn
                float deg = (angle * Mathf.Rad2Deg) % 90f;
                if (deg < 11f || deg > 79f)
                    angle += 0.24f;

                float radius = 31.5f + (float)rng.NextDouble() * 23f;
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;
                float yaw = (float)rng.NextDouble() * 360f;

                bool useApocPine = (i % 3 != 0);
                if (useApocPine)
                {
                    float sc = 1.05f + (float)rng.NextDouble() * 0.55f;
                    PlaceAsset(natureRoot.transform, PrefabPineApoc, SnapOnTerrain(terrain, x, z, -0.25f), yaw, sc, false);
                }
                else
                {
                    // PineVariantAMatureB cao gốc 28.8m -> thu về 0.28-0.42 (~8-12m) hài hòa tỷ lệ nhân vật!
                    float sc = 0.28f + (float)rng.NextDouble() * 0.14f;
                    PlaceAsset(natureRoot.transform, PrefabPineMature, SnapOnTerrain(terrain, x, z, -0.35f), yaw, sc, false);
                }

                // Đệm thêm bụi cây / đá quanh gốc cây trên triền đồi
                if (i % 2 == 0)
                    PlaceAsset(natureRoot.transform, PrefabRockBig, SnapOnTerrain(terrain, x + 2.4f, z - 1.8f, -0.25f), yaw + 70f, 1.3f + (float)rng.NextDouble() * 0.7f, false);
                if (i % 3 == 0)
                    PlaceAsset(natureRoot.transform, PrefabBush, SnapOnTerrain(terrain, x - 2.0f, z + 1.6f, -0.15f), yaw + 140f, 1.25f, false);
            }

            // Thêm vài tường đổ cổ nằm rải rác trên sườn đồi ngoài rào tạo chiều sâu lịch sử
            float[] ruinAngles = { 38f, 132f, 224f, 316f };
            foreach (float angDeg in ruinAngles)
            {
                float rad = angDeg * Mathf.Deg2Rad;
                float r = 35.5f;
                PlaceAsset(natureRoot.transform, PrefabRuinArch, SnapOnTerrain(terrain, Mathf.Cos(rad) * r, Mathf.Sin(rad) * r, -0.2f), angDeg + 90f, 1.15f, false);
            }

            // 3. Vách đá hẻm núi (áp vật liệu đá hẻm núi hoàng hôn Mat_CanyonCliff đồng bộ Art Bible!)
            var cliffMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_CanyonCliff.mat");
            string[] cliffPrefabs = { PrefabCliff01, PrefabCliff03, PrefabCliff06 };
            for (int i = 0; i < 12; i++)
            {
                float angDeg = i * 30f + 15f;
                float rad = angDeg * Mathf.Deg2Rad;
                float dist = 48f + (i % 2) * 8f;
                float sc = 0.24f + (i % 3) * 0.05f;
                Vector3 pos = SnapOnTerrain(terrain, Mathf.Cos(rad) * dist, Mathf.Sin(rad) * dist, -2.5f);
                var cliffGo = PlaceAsset(natureRoot.transform, cliffPrefabs[i % cliffPrefabs.Length], pos, angDeg + 45f, sc, false);
                if (cliffGo != null && cliffMat != null)
                {
                    foreach (var r in cliffGo.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterial = cliffMat;
                }
            }

            // 4. Vòng núi chân trời hùng vĩ hòa vào sương mù hoàng hôn
            for (int i = 0; i < 10; i++)
            {
                float angDeg = i * 36f + 8f;
                float rad = angDeg * Mathf.Deg2Rad;
                float dist = 86f + (i % 2) * 10f;
                float sc = 2.05f + (i % 3) * 0.30f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * dist, -1.5f, Mathf.Sin(rad) * dist);
                var mntGo = PlaceAsset(natureRoot.transform, PrefabMountainBg, pos, angDeg + 180f, sc, false);
                if (mntGo != null && cliffMat != null)
                {
                    foreach (var r in mntGo.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterial = cliffMat;
                }
            }
        }

        // ==================== CÁC CỤM ĐẠO CỤ CÓ ÁNH SÁNG & VFX SỐNG ĐỘNG ====================

        private static void PlaceCampfireSite(Transform parent, Vector3 pos, float scale, float lightIntensity, float lightRange)
        {
            var root = new GameObject("CumLuaTrai");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            PlaceAsset(root.transform, PrefabCampfire, pos, 18f, scale, true, 0.85f);
            PlaceAsset(root.transform, PrefabFirewood, pos + new Vector3(1.15f, 0f, -0.55f), 42f, 1.25f, false);
            PlaceVfxInstance(root.transform, "Assets/_Game/Prefabs/VFX/VFX_CampfireFlame.prefab", pos + new Vector3(0f, 0.25f, 0f), 1.0f);

            var pt = AddAccentLight(root.transform, "DenLuaTrai", pos + new Vector3(0f, 1.35f, 0f), ZombieWarPalette.CampLampWarm, lightIntensity, lightRange);
            var flick = pt.gameObject.AddComponent<FlickeringFlameLight>();
            flick.CauHinh(pt, lightIntensity, lightIntensity * 0.22f, 6.2f);
        }

        private static void PlaceBurningBarrel(Transform parent, Vector3 pos, float lightIntensity, float lightRange)
        {
            var root = new GameObject("ThungDauChay");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            PlaceMilitaryProp(root.transform, "Decorations/Barrel_005.prefab", pos, 15f, true);
            PlaceVfxInstance(root.transform, "Assets/_Game/Prefabs/VFX/VFX_CampfireFlame.prefab", pos + new Vector3(0f, 0.95f, 0f), 0.78f);

            var pt = AddAccentLight(root.transform, "DenThungChay", pos + new Vector3(0f, 1.85f, 0f), ZombieWarPalette.CampLampWarm, lightIntensity, lightRange);
            var flick = pt.gameObject.AddComponent<FlickeringFlameLight>();
            flick.CauHinh(pt, lightIntensity, lightIntensity * 0.20f, 7.0f);
        }

        private static void PlaceSpotlightPole(Transform parent, Vector3 pos, float yawDeg, float scale, Color lightCol, float intensity, float range)
        {
            var pole = PlaceAsset(parent, PrefabSpotlight, pos, yawDeg, scale, true, 0.35f);
            if (pole == null) return;
            AddAccentLight(pole.transform, "DenPhaChieuSan", pos + new Vector3(0f, 5.4f * scale, 0f), lightCol, intensity, range);
        }

        private static void PlaceLanternPost(Transform parent, Vector3 pos, float yawDeg, float scale, bool isTeal, float intensity, float range)
        {
            var lantern = PlaceAsset(parent, PrefabStoneLantern, pos, yawDeg, scale, true, 0.45f);
            if (lantern == null) return;

            var glowMat = AssetDatabase.LoadAssetAtPath<Material>(isTeal
                ? "Assets/_Game/Materials/Mat_LanternTeal.mat"
                : "Assets/_Game/Materials/Mat_LanternWarm.mat");
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "BongDenPhatSang";
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.transform.SetParent(lantern.transform, false);
            orb.transform.position = pos + new Vector3(0f, 3.65f * (scale / 0.44f), 0f);
            orb.transform.localScale = Vector3.one * 0.42f;
            if (glowMat != null) orb.GetComponent<Renderer>().sharedMaterial = glowMat;

            var pt = AddAccentLight(lantern.transform, "AnhSangLongDen", orb.transform.position,
                isTeal ? ZombieWarPalette.SpookyLampTeal : ZombieWarPalette.CampLampWarm, intensity, range);
            var flick = pt.gameObject.AddComponent<FlickeringFlameLight>();
            flick.CauHinh(pt, intensity, intensity * 0.14f, 4.2f);
        }

        private static void AddWatchtowerBeacon(Transform parent, Vector3 topPos, Color col)
        {
            var beaconGo = new GameObject("DenXoayThapCanh");
            beaconGo.transform.SetParent(parent, false);
            beaconGo.transform.position = topPos;

            var glowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_LanternWarm.mat");
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "ChupDenThap";
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.transform.SetParent(beaconGo.transform, false);
            dome.transform.localPosition = Vector3.zero;
            dome.transform.localScale = Vector3.one * 0.55f;
            if (glowMat != null) dome.GetComponent<Renderer>().sharedMaterial = glowMat;

            var pt = AddAccentLight(beaconGo.transform, "AnhSangThapCanh", topPos, col, 16f, 22f);
            var rot = beaconGo.AddComponent<RotatingBeaconLight>();
            rot.CauHinh(48f, pt, 10f, 20f);
        }

        private static void PlaceVfxInstance(Transform parent, string prefabPath, Vector3 pos, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            inst.transform.localScale = Vector3.one * scale;
        }

        private static void BuildDetailedRamp(
            Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale,
            Material rampMat, Material railMat, int groundLayer, bool alongZ)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = rampMat;
            if (groundLayer >= 0) go.layer = groundLayer;

            // Gờ thép thấp trang trí hai bên mép dốc (không collider để không bao giờ kẹt nhân vật)
            var railRoot = new GameObject(name + "_ThanhVien");
            railRoot.transform.SetParent(parent, false);
            railRoot.transform.localPosition = pos;
            railRoot.transform.localRotation = rot;

            float halfSide = (alongZ ? scale.x : scale.z) * 0.5f - 0.12f;
            float length = alongZ ? scale.z : scale.x;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 localPos = alongZ
                    ? new Vector3(side * halfSide, scale.y * 0.5f + 0.16f, 0f)
                    : new Vector3(0f, scale.y * 0.5f + 0.16f, side * halfSide);
                Vector3 railScale = alongZ
                    ? new Vector3(0.18f, 0.34f, length)
                    : new Vector3(length, 0.34f, 0.18f);
                CreateBox(railRoot.transform, side < 0 ? "VienTrai" : "VienPhai", localPos, railScale, railMat, false);
            }
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void CreateInvisibleBoundary(Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject("RaoChanBien");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            int obsLayer = LayerMask.NameToLayer("Obstacle");
            if (obsLayer >= 0) go.layer = obsLayer;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void BuildNeonPastelBoundary(Transform parent, float halfX, float halfZ)
        {
            var neonGo = new GameObject("VFX_BienGioiNeon");
            neonGo.transform.SetParent(parent, false);
            neonGo.transform.localPosition = Vector3.zero;
            var neon = neonGo.AddComponent<ArenaBoundaryNeonVFX>();
            neon.CauHinh(halfX, halfZ);
        }

        private static GameObject PlaceMilitaryProp(Transform parent, string relativePrefabPath, Vector3 pos, float yawDeg, bool addColliderAndNavCut, float colliderFitRatio = 0.86f)
        {
            return PlaceAsset(parent, MilitaryRoot + relativePrefabPath, pos, yawDeg, 1f, addColliderAndNavCut, colliderFitRatio);
        }

        private static GameObject PlaceAsset(
            Transform parent,
            string assetPath,
            Vector3 pos,
            float yawDeg,
            float uniformScale,
            bool addColliderAndNavCut,
            float colliderFitRatio = 0.86f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[ZombieWarSceneBuilder] Không tìm thấy prefab: {assetPath}");
                return null;
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            if (Mathf.Abs(uniformScale - 1f) > 0.001f)
                inst.transform.localScale = Vector3.one * uniformScale;

            // Xóa sạch các collider sẵn có trên prefab bên thứ 3 nếu đây chỉ là đồ trang trí (cỏ, đá nhỏ, núi xa)
            // hoặc để tự tạo BoxCollider khít đẹp và NavMeshModifier chuẩn cho vật cản chiến thuật
            if (!addColliderAndNavCut)
            {
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                return inst;
            }

            int obsLayer = LayerMask.NameToLayer("Obstacle");
            if (obsLayer >= 0)
            {
                inst.layer = obsLayer;
                foreach (Transform child in inst.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = obsLayer;
            }

            // Thay các MeshCollider phức tạp/nặng bằng 1 BoxCollider gọn sạch bám đúng thân hình ảnh
            foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds worldB = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) worldB.Encapsulate(rends[i].bounds);

                var bc = inst.AddComponent<BoxCollider>();
                bc.center = inst.transform.InverseTransformPoint(worldB.center);
                Vector3 lossy = inst.transform.lossyScale;
                float sx = Mathf.Abs(lossy.x) > 0.001f ? Mathf.Abs(lossy.x) : 1f;
                float sy = Mathf.Abs(lossy.y) > 0.001f ? Mathf.Abs(lossy.y) : 1f;
                float sz = Mathf.Abs(lossy.z) > 0.001f ? Mathf.Abs(lossy.z) : 1f;
                Vector3 s = worldB.size;
                bc.size = new Vector3(
                    Mathf.Max(0.35f, s.x * colliderFitRatio) / sx,
                    Mathf.Max(0.40f, s.y * 0.96f) / sy,
                    Mathf.Max(0.35f, s.z * colliderFitRatio) / sz);

                var mod = inst.AddComponent<NavMeshModifier>();
                mod.overrideArea = true;
                mod.area = 1; // Not Walkable
                mod.applyToChildren = true;

                // Gắn thẻ chất liệu bề mặt để súng bắn trúng phát đúng tiếng Kim loại / Gỗ / Bê tông / Đất cát
                LoaiBeMatVaCham matType = SurfaceImpactClassifier.PhanLoaiTheoTuKhoa(assetPath.ToLowerInvariant());
                if (matType != LoaiBeMatVaCham.KhongXacDinh)
                {
                    var surfTag = inst.AddComponent<SurfaceImpactTag>();
                    surfTag.loaiBeMat = matType;
                }
            }

            return inst;
        }

        // ==================== KHO 5 VŨ KHÍ + BÀN SÚNG & VÙNG XANH TƯƠNG TÁC ====================

        private static WeaponConfig[] EnsureAllFiveWeaponConfigs()
        {
            const string gunAudioRoot = "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/";
            const string iconRoot = "Assets/_Game/UI/Sprites/Weapons/";

            var m4 = EnsureSingleWeaponConfig(
                "Assets/_Game/Data/Weapons/Weapon_M4Tactical.asset",
                "Assets/_Game/Prefabs/Weapons/assault2.prefab",
                iconRoot + "Icon_Weapon_M4Tactical.png",
                ten: "M4-TACTICAL", loai: "SÚNG TRƯỜNG", moTa: "Cân bằng sát thương, tốc độ bắn & độ chính xác.",
                chiSoAm: 0, dmg: 28f, rof: 8.5f, pellets: 1, spread: 2.2f, range: 34f, mag: 30, reload: 1.50f,
                kb: 3.2f, recoil: 0.07f, kick: 4.2f, shake: 0.13f, muzzle: 0.90f, tracer: 0.055f,
                aoe: false, aoeR: 0f, pierce: 1, pitch: 1.00f, vol: 0.58f,
                chieuDaiChuan: 0.80f, khoiLuongKg: 3.4f,
                fireClips: LoadClips(gunAudioRoot + "AssaultRifles/AutoGun_1p_01.wav", gunAudioRoot + "AssaultRifles/AutoGun_1p_02.wav"),
                reloadClip: AssetDatabase.LoadAssetAtPath<AudioClip>(gunAudioRoot + "Pistols/Pistol_ClipIn_05.wav"),
                preserveExistingCombatStats: true);

            var jack = EnsureSingleWeaponConfig(
                "Assets/_Game/Data/Weapons/Weapon_JackHammer.asset",
                "Assets/_Game/Prefabs/Weapons/shotgun1.prefab",
                iconRoot + "Icon_Weapon_JackHammer.png",
                ten: "JACKHAMMER", loai: "SHOTGUN", moTa: "Bắn tỏa 6 viên tầm gần, đẩy lùi & nổ lan mạnh.",
                chiSoAm: 1, dmg: 24f, rof: 1.65f, pellets: 6, spread: 11.5f, range: 24f, mag: 8, reload: 1.85f,
                kb: 8.2f, recoil: 0.16f, kick: 11.0f, shake: 0.34f, muzzle: 1.55f, tracer: 0.085f,
                aoe: true, aoeR: 2.6f, pierce: 1, pitch: 1.00f, vol: 0.76f,
                chieuDaiChuan: 0.94f, khoiLuongKg: 4.6f,
                fireClips: LoadClips(gunAudioRoot + "Shotguns/JackHammer_1p_01.wav", gunAudioRoot + "Shotguns/JackHammer_1p_02.wav", gunAudioRoot + "Shotguns/JackHammer_1p_03.wav"),
                reloadClip: AssetDatabase.LoadAssetAtPath<AudioClip>(gunAudioRoot + "Shotguns/JackHammer_Reload.wav"),
                preserveExistingCombatStats: true);

            var heavySg = EnsureSingleWeaponConfig(
                "Assets/_Game/Data/Weapons/Weapon_HeavyShotgun.asset",
                "Assets/_Game/Prefabs/Weapons/shotgun2.prefab",
                iconRoot + "Icon_Weapon_HeavyShotgun.png",
                ten: "BREACHER-12", loai: "SHOTGUN NẶNG", moTa: "Hỏa lực cực đại 7 viên đạn ghém, thổi bay đàn zombie.",
                chiSoAm: 2, dmg: 26f, rof: 1.25f, pellets: 7, spread: 13.0f, range: 21f, mag: 6, reload: 2.05f,
                kb: 10.5f, recoil: 0.20f, kick: 13.5f, shake: 0.42f, muzzle: 1.75f, tracer: 0.095f,
                aoe: true, aoeR: 3.0f, pierce: 1, pitch: 0.84f, vol: 0.86f,
                chieuDaiChuan: 1.00f, khoiLuongKg: 5.8f,
                fireClips: LoadClips(gunAudioRoot + "Shotguns/JackHammer_3p_01.wav", gunAudioRoot + "Shotguns/JackHammer_3p_02.wav", gunAudioRoot + "Shotguns/JackHammer_3p_03.wav"),
                reloadClip: AssetDatabase.LoadAssetAtPath<AudioClip>(gunAudioRoot + "Shotguns/JackHammer_Reload.wav"),
                preserveExistingCombatStats: false);

            var smg = EnsureSingleWeaponConfig(
                "Assets/_Game/Data/Weapons/Weapon_VectorSMG.asset",
                "Assets/_Game/Prefabs/Weapons/smg2.prefab",
                iconRoot + "Icon_Weapon_VectorSMG.png",
                ten: "VECTOR-SMG", loai: "TIỂU LIÊN", moTa: "Gọn nhẹ 2.4kg, xả đạn siêu nhanh 12.5 viên/giây, giữ 100% tốc chạy.",
                chiSoAm: 3, dmg: 16f, rof: 12.5f, pellets: 1, spread: 4.0f, range: 26f, mag: 42, reload: 1.30f,
                kb: 1.9f, recoil: 0.045f, kick: 2.8f, shake: 0.08f, muzzle: 0.72f, tracer: 0.045f,
                aoe: false, aoeR: 0f, pierce: 1, pitch: 1.12f, vol: 0.54f,
                chieuDaiChuan: 0.37f, khoiLuongKg: 2.4f,
                fireClips: LoadClips(gunAudioRoot + "Pistols/Zapper_1p_01.wav", gunAudioRoot + "Pistols/Zapper_1p_02.wav", gunAudioRoot + "Pistols/Zapper_1p_03.wav"),
                reloadClip: AssetDatabase.LoadAssetAtPath<AudioClip>(gunAudioRoot + "Pistols/Pistol_ClipIn_05.wav"),
                preserveExistingCombatStats: false);

            var sniper = EnsureSingleWeaponConfig(
                "Assets/_Game/Data/Weapons/Weapon_AntiMatSniper.asset",
                "Assets/_Game/Prefabs/Weapons/sniper1.prefab",
                iconRoot + "Icon_Weapon_AntiMatSniper.png",
                ten: "BARRETT-50", loai: "BẮN TỈA", moTa: "Nòng dài xuyên thấu 2 mục tiêu, rất nặng 12.5kg (-28% tốc chạy).",
                chiSoAm: 4, dmg: 125f, rof: 1.05f, pellets: 1, spread: 0.45f, range: 48f, mag: 5, reload: 2.15f,
                kb: 9.5f, recoil: 0.22f, kick: 14.0f, shake: 0.45f, muzzle: 1.65f, tracer: 0.105f,
                aoe: false, aoeR: 0f, pierce: 2, pitch: 0.96f, vol: 0.90f,
                chieuDaiChuan: 1.44f, khoiLuongKg: 12.5f,
                fireClips: LoadClips(gunAudioRoot + "SniperRifles/AntiMaterialRifle_1p_01.wav", gunAudioRoot + "SniperRifles/AntiMaterialRifle_1p_02.wav", gunAudioRoot + "SniperRifles/AntiMaterialRifle_1p_03.wav"),
                reloadClip: AssetDatabase.LoadAssetAtPath<AudioClip>(gunAudioRoot + "Miniguns_loop/Minigun_Reload_04.wav"),
                preserveExistingCombatStats: false);

            AssetDatabase.SaveAssets();
            return new[] { m4, jack, heavySg, smg, sniper };
        }

        private static WeaponConfig EnsureSingleWeaponConfig(
            string assetPath, string prefabPath, string iconPath,
            string ten, string loai, string moTa, int chiSoAm,
            float dmg, float rof, int pellets, float spread, float range, int mag, float reload,
            float kb, float recoil, float kick, float shake, float muzzle, float tracer,
            bool aoe, float aoeR, int pierce, float pitch, float vol,
            float chieuDaiChuan, float khoiLuongKg,
            AudioClip[] fireClips, AudioClip reloadClip, bool preserveExistingCombatStats)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>(assetPath);
            bool moiTao = cfg == null;
            if (moiTao)
            {
                cfg = ScriptableObject.CreateInstance<WeaponConfig>();
                AssetDatabase.CreateAsset(cfg, assetPath);
            }

            if (moiTao || !preserveExistingCombatStats)
            {
                cfg.tenVuKhi = ten;
                cfg.loaiSung = loai;
                cfg.chiSoAmThanh = chiSoAm;
                cfg.damage = dmg;
                cfg.tocDoBan = rof;
                cfg.soVienDanToa = pellets;
                cfg.gocTanDan = spread;
                cfg.tamBan = range;
                cfg.dungLuongBangDan = mag;
                cfg.thoiGianNapDan = reload;
                cfg.lucDayLui = kb;
                cfg.doGiatLui = recoil;
                cfg.gocNangNong = kick;
                cfg.doRungCamera = shake;
                cfg.tiLeTiaLua = muzzle;
                cfg.doRongTiaDan = tracer;
                cfg.coDanNoLan = aoe;
                cfg.banKinhNoLan = aoeR;
                cfg.soXuyenThau = pierce;
            }

            // Luôn đảm bảo mô tả, hình ảnh xem trước, kích thước chuẩn từng loại, khối lượng vật lý & âm thanh súng được cập nhật đầy đủ
            cfg.moTaNgan = moTa;
            cfg.iconVuKhi = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            cfg.amThanhBanRieng = fireClips;
            cfg.amThanhNapDanRieng = reloadClip;
            cfg.pitchAmThanh = pitch;
            cfg.amLuongBan = vol;
            cfg.tuDongScaleTheoTay = true;
            cfg.chieuDaiMucTieuMet = chieuDaiChuan;
            cfg.khoiLuongKg = khoiLuongKg;
            if (cfg.modelPrefab == null)
                cfg.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void BuildArmoryTableAndGreenZone(Transform parent, Vector3 pos, float yawDeg, WeaponConfig[] allWeapons)
        {
            var root = new GameObject("BanVuKhi_KhoSung");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Bàn gỗ quân sự dài chứa 5 khẩu súng (có BoxCollider + SurfaceImpactTag Gỗ)
            var tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilitaryRoot + "Decorations/Table_002.prefab");
            if (tablePrefab != null)
            {
                var table = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab, root.transform);
                table.name = "BanTrungBayVuKhi";
                table.transform.localPosition = Vector3.zero;
                table.transform.localRotation = Quaternion.identity;
                table.transform.localScale = new Vector3(1.85f, 1.05f, 1.25f);
                foreach (var c in table.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                var bc = table.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.45f, 0f);
                bc.size = new Vector3(1.55f, 0.90f, 0.78f);
                int obsLayer = LayerMask.NameToLayer("Obstacle");
                if (obsLayer >= 0) table.layer = obsLayer;
                var surf = table.AddComponent<SurfaceImpactTag>();
                surf.loaiBeMat = LoaiBeMatVaCham.Go;
                var mod = table.AddComponent<NavMeshModifier>();
                mod.overrideArea = true;
                mod.area = 1;
            }

            // Hòm đạn trang trí 2 bên bàn vũ khí
            var cratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilitaryRoot + "Decorations/Box_005.prefab");
            if (cratePrefab != null)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var crate = (GameObject)PrefabUtility.InstantiatePrefab(cratePrefab, root.transform);
                    crate.name = side < 0 ? "HomDanTrai" : "HomDanPhai";
                    crate.transform.localPosition = new Vector3(side * 1.92f, 0f, -0.15f);
                    crate.transform.localRotation = Quaternion.Euler(0f, side * 18f, 0f);
                    crate.transform.localScale = Vector3.one * 0.78f;
                    foreach (var c in crate.GetComponentsInChildren<Collider>(true))
                        Object.DestroyImmediate(c);
                }
            }

            var displayRoot = new GameObject("GocTrungBaySung");
            displayRoot.transform.SetParent(root.transform, false);
            displayRoot.transform.localPosition = Vector3.zero;

            var armory = root.AddComponent<ArmoryZoneController>();
            armory.CauHinh(allWeapons, 4.2f, displayRoot.transform);
        }

        // ==================== CỐT LÕI HỆ THỐNG, ÂM NHẠC THÍCH ỨNG & CHIẾN ĐẤU ====================

        private static void BuildCoreCombat(
            int levelIndex,
            string levelName,
            string nextLevelScene,
            Vector3 playerSpawnPos,
            Vector3[] spawnCoords,
            Vector3[] medkitCoords,
            bool enableGiantBoss,
            float menuCamRadius,
            float menuCamHeight)
        {
            // 1. GameManager + SoundManager (Nhạc nền thích ứng Menu / Chiến đấu / Boss + SFX)
            var managerGo = new GameObject("GameManager");
            var gameManager = managerGo.AddComponent<GameManager>();
            gameManager.CauHinhManChoi(levelIndex, levelName, 180f, nextLevelScene);

            var sound = managerGo.AddComponent<SoundManager>();
            sound.GanNhacNen(
                menu: AssetDatabase.LoadAssetAtPath<AudioClip>(levelIndex == 1 ? MusicMenuLevel1 : MusicMenuLevel2),
                chienDau: AssetDatabase.LoadAssetAtPath<AudioClip>(MusicCombatMain),
                caoTraoBoss: AssetDatabase.LoadAssetAtPath<AudioClip>(MusicBossIntense));

            sound.GanDanhSachAmThanh(
                sungTruong: LoadClips(
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/AssaultRifles/AutoGun_1p_01.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/AssaultRifles/AutoGun_1p_02.wav"),
                shotgun: LoadClips(
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_1p_01.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_1p_02.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_1p_03.wav"),
                doiSung: AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Pistols/Pistol_ClipIn_05.wav"),
                noChinh: AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/SniperRifles/AntiMaterialRifle_1p_01.wav"),
                noPhu: AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Z-Extrem/HeavyLaserLauncher1.wav"),
                gam: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Growl/zombie_growl_010.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Growl/zombie_growl_023.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Moan/zombie_moan_001.wav"),
                tanCong: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Aggressive/zombie_agressive_039.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Aggressive/zombie_agressive_044.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Hiss/zombie_hiss_010.wav"),
                chet: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Death/zombie_death_004.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Death/zombie_death_010.wav"),
                trungDan: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Grunt/zombie_grunt_006.wav"),
                clickUi: AssetDatabase.LoadAssetAtPath<AudioClip>(BloodlinesClickSfx));

            sound.GanAmThanhSungMoRong(
                shotgunNang: LoadClips(
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_3p_01.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_3p_02.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_3p_03.wav"),
                smg: LoadClips(
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Pistols/Zapper_1p_01.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Pistols/Zapper_1p_02.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Pistols/Zapper_1p_03.wav"),
                sniper: LoadClips(
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/SniperRifles/AntiMaterialRifle_1p_01.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/SniperRifles/AntiMaterialRifle_1p_02.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/SniperRifles/AntiMaterialRifle_1p_03.wav"));

            sound.GanAmThanhBeMat(
                kimLoai: LoadClips(
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Metal_01.wav",
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Metal_02.wav"),
                go: LoadClips(
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Wood_01.wav",
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Wood_02.wav"),
                beTongDa: LoadClips(
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Concrete_01.wav",
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Concrete_02.wav"),
                datCat: LoadClips(
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Dirt_01.wav",
                    "Assets/_Game/Audio/SFX/Impacts/Impact_Dirt_02.wav"),
                coiBaoDong: AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/SFX/SFX_ZombieSurgeSiren.wav"));

            var vfxMgr = managerGo.AddComponent<PooledVFXManager>();
            vfxMgr.GanPrefabVFX(
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_MuzzleFlash.prefab"),
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_BulletImpact.prefab"),
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_ZombieBlood.prefab"),
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_BombExplosion.prefab"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_BulletTracer.mat"),
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_MedkitHeal.prefab"));

            // 2. Nhân vật Người Lính (SoldierController + SoldierView)
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Soldier_Player.prefab");
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.transform.position = playerSpawnPos;
            var soldier = playerGo.GetComponent<SoldierController>();

            // 3. Hệ thống Camera Cinemachine 6.7 (tầm nhìn xa 240m bao trọn dãy núi chân trời!)
            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            var cam = mainCamGo.AddComponent<Camera>();
            cam.fieldOfView = 48f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 240f;
            cam.clearFlags = CameraClearFlags.Skybox;
            mainCamGo.AddComponent<AudioListener>();
            var urpCam = mainCamGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.volumeLayerMask = ~0;
            var brain = mainCamGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.75f);
            mainCamGo.transform.position = playerSpawnPos + new Vector3(0f, 14.0f, -10.5f);
            mainCamGo.transform.LookAt(playerSpawnPos + Vector3.up * 0.8f);

            var cmCamGo = new GameObject("CM_TopDownCam");
            var cmCam = cmCamGo.AddComponent<CinemachineCamera>();
            cmCam.Priority.Value = 10;
            cmCam.Follow = playerGo.transform;
            cmCam.LookAt = playerGo.transform;
            cmCam.Lens.FieldOfView = 48f;
            cmCam.Lens.FarClipPlane = 240f;

            var follow = cmCamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 14.0f, -10.5f);
            follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = new Vector3(0.45f, 0.55f, 0.45f);

            var rotComp = cmCamGo.AddComponent<CinemachineRotationComposer>();
            rotComp.TargetOffset = new Vector3(0f, 0.85f, 0f);
            rotComp.Damping = new Vector2(0.35f, 0.35f);
            cmCamGo.AddComponent<CinemachineImpulseListener>();

            var menuCamGo = new GameObject("CM_MenuOrbitCam");
            var menuCmCam = menuCamGo.AddComponent<CinemachineCamera>();
            menuCmCam.Priority.Value = 20;
            menuCmCam.Lens.FieldOfView = 44f;
            menuCmCam.Lens.FarClipPlane = 240f;
            menuCamGo.transform.position = playerSpawnPos + new Vector3(-menuCamRadius * 0.6f, menuCamHeight, -menuCamRadius * 0.8f);
            menuCamGo.transform.LookAt(playerSpawnPos + Vector3.up * 1.1f);
            var menuOrbit = menuCamGo.AddComponent<MenuOrbitCamera>();
            menuOrbit.CauHinh(menuCmCam, playerGo.transform, menuCamRadius, menuCamHeight);

            // 4. ZombieSpawnerController (6 điểm sinh zombie từ các khe đèo)
            var spawnerGo = new GameObject("ZombieSpawner");
            var spawner = spawnerGo.AddComponent<ZombieSpawnerController>();
            var pts = new Transform[spawnCoords.Length];
            for (int i = 0; i < spawnCoords.Length; i++)
            {
                var pt = new GameObject($"DiemSpawn_{i + 1}");
                pt.transform.SetParent(spawnerGo.transform, false);
                pt.transform.position = spawnCoords[i];
                pts[i] = pt.transform;
            }
            spawner.CauHinh(
                AssetDatabase.LoadAssetAtPath<ZombieController>("Assets/_Game/Prefabs/Enemies/Zombie_Normal.prefab"),
                AssetDatabase.LoadAssetAtPath<ZombieController>("Assets/_Game/Prefabs/Enemies/Zombie_Runner.prefab"),
                AssetDatabase.LoadAssetAtPath<ZombieController>("Assets/_Game/Prefabs/Enemies/Zombie_GiantBoss.prefab"),
                pts,
                enableGiantBoss);

            // 4b. MedkitSpawnerController (Hộp cấp cứu hồi HP đặt trên bản đồ & rơi từ zombie)
            var medkitSpawnerGo = new GameObject("MedkitSpawner");
            var medkitSpawner = medkitSpawnerGo.AddComponent<MedkitSpawnerController>();
            var medkitPts = new Transform[medkitCoords != null ? medkitCoords.Length : 0];
            for (int i = 0; i < medkitPts.Length; i++)
            {
                var pt = new GameObject($"DiemHopCapCuu_{i + 1}");
                pt.transform.SetParent(medkitSpawnerGo.transform, false);
                pt.transform.position = medkitCoords[i];
                medkitPts[i] = pt.transform;
            }
            medkitSpawner.CauHinh(
                AssetDatabase.LoadAssetAtPath<MedkitPickup>("Assets/_Game/Prefabs/Pickups/Pickup_Medkit.prefab"),
                medkitPts,
                banDau: 2,
                toiDa: 4);

            // 5. EventSystem chuẩn New Input System
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            ObjectFactory.AddComponent<InputSystemUIInputModule>(esGo);

            // 6. Giao diện Basic Tactical tối giản đồng bộ 1 font chữ, 1 phong cách & hiển thị đạn/thể lực
            var hudView = BuildBasicTacticalHUD(soldier, levelName, levelIndex);

            // 7. Nối toàn bộ tham chiếu vào GameManager
            gameManager.GanLienKetScene(hudView, soldier, spawner, menuOrbit);
        }

        private static AudioClip[] LoadClips(params string[] paths)
        {
            var list = new List<AudioClip>();
            foreach (var p in paths)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        // ==================== GIAO DIỆN BLOODLINES - DARK UI (GOTHIC CRIMSON + TIẾNG VIỆT ĐỒNG BỘ) ====================

        private static GameHUDView BuildBasicTacticalHUD(SoldierController soldier, string levelName, int levelIndex)
        {
            // Fallback sprite nội bộ + icon vũ khí/hành động
            var rectSprite      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Rect.png");
            var panelFallback   = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_BasicPanel.png");
            var circleFallback  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Circle.png");
            var vignetteSprite  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Vignette.png");

            var iconCrosshair   = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Crosshair.png");
            var iconGrenade     = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Grenade.png");
            var iconSprint      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Sprint.png");
            var iconReload      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Reload.png");
            var iconGun         = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Gun.png");
            var iconPause       = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Pause.png");
            var iconMedkit      = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Medkit.png");

            // Tài sản chính chủ từ Bloodlines - Dark UI (Assets/_ExternalAssets/UI/Alebardium/Bloodlines UI/Textures/)
            Sprite LoadBL(string rel, Sprite fb) => AssetDatabase.LoadAssetAtPath<Sprite>(BloodlinesRoot + "Textures/" + rel) ?? fb;

            var frameMenuGray   = LoadBL("Frame/Frame_main_menu.png", panelFallback);
            var frameMenuRed    = LoadBL("Frame/Frame_main_menu_red.png", panelFallback);
            var frameNoticeV1   = LoadBL("Notice/Frame_notice_v1.png", panelFallback);
            var frameNoticeV2   = LoadBL("Notice/Frame_notice_v2.png", panelFallback);
            var frameInputGray  = LoadBL("Input Field/Frame_input.png", panelFallback);
            var frameInputRed   = LoadBL("Input Field/Frame_input_red.png", panelFallback);

            // Nút bấm Bloodlines có 4 trạng thái SpriteSwap (Default / Hover / Pressed / Disabled)
            var btn1RedDef      = LoadBL("Button/Button1/Status_Red_Default.png", panelFallback);
            var btn1RedHov      = LoadBL("Button/Button1/Status_Red_Hover.png", btn1RedDef);
            var btn1GreyDef     = LoadBL("Button/Button1/Status_Grey_Default.png", panelFallback);
            var btn1GreyHov     = LoadBL("Button/Button1/Status_Grey_Hover.png", btn1GreyDef);
            var btn1Pressed     = LoadBL("Button/Button1/Status_Pressed.png", btn1GreyDef);
            var btn1Disable     = LoadBL("Button/Button1/Status_Disable.png", btn1GreyDef);

            var btn3RedDef      = LoadBL("Button/Button3/Button3_Status_Red_Default.png", btn1RedDef);
            var btn3RedHov      = LoadBL("Button/Button3/Button3_Status_Red_Hover.png", btn3RedDef);
            var btn3Pressed     = LoadBL("Button/Button3/Button3_Status_Pressed.png", btn3RedDef);
            var btn3Disable     = LoadBL("Button/Button3/Button3_Status_Disable.png", btn3RedDef);

            // Thanh máu mũi giáo xé rách & Thanh thể lực / đạn Bloodlines
            var barHpEmpty      = LoadBL("Progress_Bar/Rectangle/Progress_Bar_Rectangle_empty_v2.png", rectSprite);
            var barHpFull       = LoadBL("Progress_Bar/Rectangle/Progress_Bar_Rectangle_full_v2.png", rectSprite);
            var barRectEmpty    = LoadBL("Progress_Bar/Rectangle/Progress_Bar_Rectangle_empty_v1.png", rectSprite);

            // Vòng tròn la bàn Gothic cho Joystick, Bắn, Bom, Chạy
            var roundDarkRing   = LoadBL("Progress_Bar/Round/Progress_Bar_Round_empty_v1_v4.png", circleFallback);
            var roundRedRing    = LoadBL("Progress_Bar/Round/Progress_Bar_Round_full_v1.png", circleFallback);
            var roundCompassDk  = LoadBL("Progress_Bar/Round/Progress_Bar_Round_empty_v2_v3.png", roundDarkRing);
            var roundCompassRed = LoadBL("Progress_Bar/Round/Progress_Bar_Round_full_v2.png", roundRedRing);

            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            var hudView = canvasGo.AddComponent<GameHUDView>();

            // Viền phản hồi trúng đòn / hồi máu (toàn màn hình, không chặn chạm)
            var dmgGo = CreateUIObject("VienDoBiThuong", canvasGo.transform);
            StretchFull(dmgGo.GetComponent<RectTransform>());
            var dmgImg = dmgGo.AddComponent<UnityEngine.UI.Image>();
            dmgImg.sprite = vignetteSprite;
            dmgImg.color = new Color(ZombieWarPalette.DamageVignette.r, ZombieWarPalette.DamageVignette.g, ZombieWarPalette.DamageVignette.b, 0f);
            dmgImg.raycastTarget = false;

            var safeGo = CreateUIObject("SafeAreaRoot", canvasGo.transform);
            StretchFull(safeGo.GetComponent<RectTransform>());
            safeGo.AddComponent<SafeAreaFitter>();

            // ==================== LỚP HUD KHI ĐANG CHIẾN ĐẤU (BLOODLINES DARK UI) ====================
            var playLayer = CreateUIObject("LopHudKhiChoi", safeGo.transform);
            StretchFull(playLayer.GetComponent<RectTransform>());

            // 1. Góc Trên-Trái: Khung Máu mũi giáo Bloodlines + Thể lực + Tên màn chơi
            var hpCard = CreateBasicCard("KhungTrangThai", playLayer.transform, frameMenuGray, new Color(1f, 1f, 1f, 0.90f));
            AnchorCorner(hpCard.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -22f), new Vector2(404f, 110f));

            var lvLabel = CreateTMP("TenManChoi", hpCard.transform, levelName, 14f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Left, _hudVnFont);
            lvLabel.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(lvLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(220f, 22f));

            var hpTxt = CreateTMP("ChuMau", hpCard.transform, "HP 100 / 100", 17f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Right, _hudBloodlinesFont);
            hpTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(hpTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -13f), new Vector2(138f, 24f));

            if (iconMedkit != null)
            {
                var hpIconGo = CreateUIObject("IconHp", hpCard.transform);
                AnchorCorner(hpIconGo.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -46f), new Vector2(22f, 22f));
                var hpIconImg = hpIconGo.AddComponent<UnityEngine.UI.Image>();
                hpIconImg.sprite = iconMedkit;
                hpIconImg.color = ZombieWarPalette.BloodHoverRed;
                hpIconImg.raycastTarget = false;
            }

            // Thanh HP mũi giáo Bloodlines (nền xám rách + lớp fill đỏ máu rách sắc nét)
            var hpBarBg = CreatePanel("NenThanhMau", hpCard.transform, barHpEmpty, new Color(0.85f, 0.85f, 0.85f, 0.95f));
            hpBarBg.GetComponent<UnityEngine.UI.Image>().type = UnityEngine.UI.Image.Type.Simple;
            AnchorCorner(hpBarBg.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -43f), new Vector2(332f, 28f));

            var hpFillGo = CreateUIObject("ThanhMauFill", hpBarBg.transform);
            StretchFull(hpFillGo.GetComponent<RectTransform>());
            var hpFillImg = hpFillGo.AddComponent<UnityEngine.UI.Image>();
            hpFillImg.sprite = barHpFull;
            hpFillImg.type = UnityEngine.UI.Image.Type.Filled;
            hpFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            hpFillImg.fillAmount = 1f;
            hpFillImg.color = Color.white;
            hpFillImg.raycastTarget = false;

            // Thanh Thể lực chạy (thanh Bloodlines xám rách nhuộm Trắng Ngà / Vàng Hổ Phách)
            var staLabel = CreateTMP("NhanTheLuc", hpCard.transform, "CHẠY", 12f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Left, _hudVnFont);
            staLabel.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(staLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 14f), new Vector2(48f, 18f));

            var staBarBg = CreatePanel("NenThanhTheLuc", hpCard.transform, barRectEmpty, new Color(0.42f, 0.42f, 0.42f, 0.85f));
            staBarBg.GetComponent<UnityEngine.UI.Image>().type = UnityEngine.UI.Image.Type.Simple;
            AnchorCorner(staBarBg.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(74f, 16f), new Vector2(308f, 14f));

            var staFillGo = CreateUIObject("ThanhTheLucFill", staBarBg.transform);
            StretchFull(staFillGo.GetComponent<RectTransform>());
            var staFillImg = staFillGo.AddComponent<UnityEngine.UI.Image>();
            staFillImg.sprite = barRectEmpty;
            staFillImg.type = UnityEngine.UI.Image.Type.Filled;
            staFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            staFillImg.fillAmount = 1f;
            staFillImg.color = ZombieWarPalette.StaminaFill;
            staFillImg.raycastTarget = false;

            // 2. Góc Trên-Giữa: Đồng hồ sinh tồn + Đợt Zombie & Thời điểm Sáng/Tối (Khung Bloodlines viền đôi đỏ máu)
            var timerCard = CreateBasicCard("KhungDongHo", playLayer.transform, frameNoticeV1, new Color(1f, 1f, 1f, 0.92f));
            AnchorCorner(timerCard.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(304f, 88f));

            var timerTxt = CreateTMP("ChuDongHo", timerCard.transform, "03:00", 36f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudBloodlinesFont);
            timerTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(timerTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -13f), new Vector2(260f, 42f));

            var waveTxt = CreateTMP("ChuDotZombie", timerCard.transform, "ĐỢT 1/6 • BAN NGÀY", 15f, FontStyles.Bold, ZombieWarPalette.AccentAmber, TextAlignmentOptions.Center, _hudVnFont);
            waveTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(waveTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(280f, 22f));

            // 2b. Thanh giai đoạn Chuẩn Bị 30s chọn súng + Nút CHIẾN ĐẤU NGAY
            var prepRoot = CreateUIObject("KhungChuanBi", playLayer.transform);
            AnchorCorner(prepRoot.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(660f, 118f));
            var prepTipBg = CreateBasicCard("ThanhThongTinChuanBi", prepRoot.transform, frameNoticeV2, new Color(0.75f, 1.0f, 0.84f, 0.94f));
            AnchorCorner(prepTipBg.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(660f, 44f));
            var prepTxt = CreateTMP("ChuChuanBi", prepTipBg.transform, "ĐI VÀO VÙNG XANH CHỌN SÚNG  •  TỰ CHIẾN ĐẤU SAU 30s", 16f, FontStyles.Bold, new Color(0.32f, 1.0f, 0.60f, 1f), TextAlignmentOptions.Center, _hudVnFont);
            prepTxt.textWrappingMode = TextWrappingModes.NoWrap;
            StretchFull(prepTxt.rectTransform);

            var readyFightBtn = CreateBloodlinesButton("NutSanSangChienDau", prepRoot.transform,
                btn3RedDef, btn3RedHov, btn3Pressed, btn3Disable,
                "CHIẾN ĐẤU NGAY", 26f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, _titleVnFont);
            AnchorCorner(readyFightBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(344f, 60f));
            prepRoot.SetActive(false);

            // 3. Góc Trên-Phải: Hạ gục / Điểm + Nút Tạm dừng (phóng lớn 74x74 dễ chạm trên iOS/Android)
            var scoreCard = CreateBasicCard("KhungDiem", playLayer.transform, frameInputGray, new Color(1f, 1f, 1f, 0.92f));
            AnchorCorner(scoreCard.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-112f, -22f), new Vector2(272f, 64f));

            var killsTxt = CreateTMP("ChuHaGuc", scoreCard.transform, "HẠ GỤC 0  |  0", 18f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudVnFont);
            killsTxt.textWrappingMode = TextWrappingModes.NoWrap;
            StretchFull(killsTxt.rectTransform);

            var pauseBtn = CreateBasicIconButton("NutTamDung", playLayer.transform, frameInputRed, iconPause, new Color(1f, 1f, 1f, 0.96f), ZombieWarPalette.TextPrimary, 32f);
            AnchorCorner(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -18f), new Vector2(74f, 74f));

            // 3b. Nút bật/tắt chế độ Tự Ngắm Zombie (ngay dưới Khung Điểm góc Trên-Phải — dễ chạm trên iPhone)
            var autoAimBtn = CreateBloodlinesButton("NutTuDongNgam", playLayer.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "TỰ NGẮM: BẬT", 16f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudVnFont);
            var autoAimRt = autoAimBtn.GetComponent<RectTransform>();
            AnchorCorner(autoAimRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -92f), new Vector2(246f, 54f));
            var autoAimBg = autoAimBtn.GetComponent<UnityEngine.UI.Image>();
            var autoAimTxt = autoAimBtn.GetComponentInChildren<TextMeshProUGUI>();
            autoAimTxt.textWrappingMode = TextWrappingModes.NoWrap;
            if (iconCrosshair != null)
            {
                var aaIconGo = CreateUIObject("IconTuNgam", autoAimBtn.transform);
                AnchorCorner(aaIconGo.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(26f, 26f));
                var aaIconImg = aaIconGo.AddComponent<UnityEngine.UI.Image>();
                aaIconImg.sprite = iconCrosshair;
                aaIconImg.color = ZombieWarPalette.TextPrimary;
                aaIconImg.raycastTarget = false;
                autoAimTxt.rectTransform.offsetMin = new Vector2(36f, 0f);
            }

            // Thông báo đợt / nhặt hộp cấp cứu / cảnh báo còi 3s zombie tăng trưởng (khung Notice v2 Bloodlines rộng gọn 1 dòng)
            var bannerGo = CreateBasicCard("ThongBaoDot", playLayer.transform, frameNoticeV2, new Color(1f, 1f, 1f, 0.94f));
            var bannerRect = bannerGo.GetComponent<RectTransform>();
            AnchorCorner(bannerRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(820f, 58f));
            var bannerTxt = CreateTMP("ChuThongBao", bannerGo.transform, "SINH TỒN 03:00", 19f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudVnFont);
            bannerTxt.textWrappingMode = TextWrappingModes.NoWrap;
            StretchFull(bannerTxt.rectTransform);

            // Cảnh báo vùng bom nổ nguy hiểm (chỉ bật khi người chơi đang đứng trong bán kính bom nổ)
            var bombWarnGo = CreateBasicCard("KhungCanhBaoBomNo", playLayer.transform, frameNoticeV1, new Color(1.0f, 0.34f, 0.34f, 0.96f));
            AnchorCorner(bombWarnGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -186f), new Vector2(680f, 56f));
            var bombWarnTxt = CreateTMP("ChuCanhBaoBomNo", bombWarnGo.transform, "NGUY HIỂM — CHẠY KHỎI VÙNG BOM NỔ! (2.0s)", 19f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudVnFont);
            bombWarnTxt.textWrappingMode = TextWrappingModes.NoWrap;
            StretchFull(bombWarnTxt.rectTransform);
            bombWarnGo.SetActive(false);

            // 4. Góc Dưới-Trái: VirtualJoystick CỐ ĐỊNH (332x332, pivot đúng tâm 0.5, 0.5, dịch thoáng khỏi mép góc smartphone) + tự scale theo màn hình + kéo xa tự chạy
            var joyBaseGo = CreateUIObject("VirtualJoystick", playLayer.transform);
            var joyBaseRect = joyBaseGo.GetComponent<RectTransform>();
            joyBaseRect.anchorMin = new Vector2(0f, 0f);
            joyBaseRect.anchorMax = new Vector2(0f, 0f);
            joyBaseRect.pivot = new Vector2(0.5f, 0.5f);
            joyBaseRect.anchoredPosition = new Vector2(258f, 232f);
            joyBaseRect.sizeDelta = new Vector2(332f, 332f);
            var joyBgImg = joyBaseGo.AddComponent<UnityEngine.UI.Image>();
            joyBgImg.sprite = roundCompassDk;
            joyBgImg.color = ZombieWarPalette.JoystickRing;
            joyBgImg.raycastTarget = true;

            var joyKnobGo = CreateUIObject("NumJoystick", joyBaseGo.transform);
            var joyKnobRect = joyKnobGo.GetComponent<RectTransform>();
            joyKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            joyKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            joyKnobRect.pivot = new Vector2(0.5f, 0.5f);
            joyKnobRect.sizeDelta = new Vector2(132f, 132f);
            joyKnobRect.anchoredPosition = Vector2.zero;
            var knobImg = joyKnobGo.AddComponent<UnityEngine.UI.Image>();
            knobImg.sprite = roundRedRing;
            knobImg.color = ZombieWarPalette.JoystickKnob;
            knobImg.raycastTarget = false;

            var joyComp = joyBaseGo.AddComponent<VirtualJoystick>();
            joyComp.CauHinh(joyBaseRect, joyKnobRect, 112f);

            // 5. Góc Dưới-Phải: Khung Vũ Khí & Đạn phóng rộng rãi (476x138 — tách hẳn hàng thông số khối lượng không bị ghi đè!)
            var weaponCardGo = CreateBasicCard("NutDoiSung", playLayer.transform, btn1GreyDef, new Color(1f, 1f, 1f, 0.94f));
            AnchorCorner(weaponCardGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 276f), new Vector2(476f, 138f));
            var weaponCardImg = weaponCardGo.GetComponent<UnityEngine.UI.Image>();
            weaponCardImg.raycastTarget = true;
            var switchBtn = weaponCardGo.AddComponent<UnityEngine.UI.Button>();
            switchBtn.targetGraphic = weaponCardImg;
            ApplyBloodlinesSpriteSwap(switchBtn, btn1GreyHov, btn1Pressed, btn1Disable);

            var gIconGo = CreateUIObject("IconSung", weaponCardGo.transform);
            AnchorCorner(gIconGo.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(92f, 44f));
            var gIconImg = gIconGo.AddComponent<UnityEngine.UI.Image>();
            gIconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Weapons/Icon_Weapon_M4Tactical.png") ?? iconGun;
            gIconImg.preserveAspect = true;
            gIconImg.color = Color.white;
            gIconImg.raycastTarget = false;

            var gunNameTxt = CreateTMP("TenSung", weaponCardGo.transform, "M4-TACTICAL", 22f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Left, _hudBloodlinesFont);
            gunNameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(gunNameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(116f, -18f), new Vector2(204f, 34f));

            var ammoTxt = CreateTMP("ChuDan", weaponCardGo.transform, "30 / \u221E", 34f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Right, _hudBloodlinesFont);
            ammoTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(ammoTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(146f, 42f));

            // Hàng riêng biệt phía dưới tên súng cho Loại súng + Khối lượng vật lý (440px rộng thoáng, tuyệt đối không chồng chữ!)
            var gunCodeTxt = CreateTMP("MaSung", weaponCardGo.transform, "1/2  •  SÚNG TRƯỜNG  •  3.4kg (-2% tốc chạy)", 14.5f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Left, _hudVnFont);
            gunCodeTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(gunCodeTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -72f), new Vector2(440f, 26f));

            // Thanh băng đạn / nạp đạn Bloodlines sắc nét ở đáy khung súng
            var ammoBarBg = CreatePanel("NenThanhDan", weaponCardGo.transform, barRectEmpty, new Color(0.35f, 0.35f, 0.35f, 0.85f));
            ammoBarBg.GetComponent<UnityEngine.UI.Image>().type = UnityEngine.UI.Image.Type.Simple;
            AnchorCorner(ammoBarBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(440f, 13f));
            var ammoFillGo = CreateUIObject("ThanhNapDanFill", ammoBarBg.transform);
            StretchFull(ammoFillGo.GetComponent<RectTransform>());
            var ammoFillImg = ammoFillGo.AddComponent<UnityEngine.UI.Image>();
            ammoFillImg.sprite = barRectEmpty;
            ammoFillImg.type = UnityEngine.UI.Image.Type.Filled;
            ammoFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            ammoFillImg.fillAmount = 1f;
            ammoFillImg.color = ZombieWarPalette.TextPrimary;
            ammoFillImg.raycastTarget = false;

            // Nút Nạp đạn đồng bộ chiều cao 138px cùng khung Vũ khí
            var reloadGo = CreateBasicCard("NutNapDan", playLayer.transform, frameNoticeV1, new Color(1f, 1f, 1f, 0.96f));
            AnchorCorner(reloadGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 276f), new Vector2(104f, 138f));
            var reloadImg = reloadGo.GetComponent<UnityEngine.UI.Image>();
            reloadImg.raycastTarget = true;
            var reloadBtn = reloadGo.AddComponent<UnityEngine.UI.Button>();
            reloadBtn.targetGraphic = reloadImg;
            ApplyBasicButtonColors(reloadBtn);

            if (iconReload != null)
            {
                var rIconGo = CreateUIObject("IconNapDan", reloadGo.transform);
                AnchorCorner(rIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(44f, 44f));
                var rIconImg = rIconGo.AddComponent<UnityEngine.UI.Image>();
                rIconImg.sprite = iconReload;
                rIconImg.color = ZombieWarPalette.TextPrimary;
                rIconImg.raycastTarget = false;
            }
            var reloadLbl = CreateTMP("ChuNapDan", reloadGo.transform, "NẠP", 18.5f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudVnFont);
            AnchorCorner(reloadLbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(88f, 28f));

            // 6. Cụm 3 nút hành động Bloodlines Round Medallions phóng lớn tối ưu iPhone (BẮN • BOM • CHẠY)
            // 6a. Nút BẮN (La bàn Gothic đỏ máu lớn nhất để thao tác cực thoải mái trên màn hình điện thoại)
            var fireGo = CreateUIObject("NutBan", playLayer.transform);
            AnchorCorner(fireGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 34f), new Vector2(226f, 226f));
            var fireImg = fireGo.AddComponent<UnityEngine.UI.Image>();
            fireImg.sprite = roundCompassRed;
            fireImg.color = ZombieWarPalette.FireAccentBg;
            fireImg.raycastTarget = true;

            if (iconCrosshair != null)
            {
                var cIconGo = CreateUIObject("IconTamBan", fireGo.transform);
                AnchorCorner(cIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(58f, 58f));
                var cIconImg = cIconGo.AddComponent<UnityEngine.UI.Image>();
                cIconImg.sprite = iconCrosshair;
                cIconImg.color = ZombieWarPalette.TextPrimary;
                cIconImg.raycastTarget = false;
            }
            var fireLabel = CreateTMP("ChuNutBan", fireGo.transform, "BẮN", 27f, FontStyles.Normal, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _titleVnFont);
            AnchorCorner(fireLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(130f, 34f));

            var holdFire = fireGo.AddComponent<HoldButton>();
            holdFire.CauHinhMau(fireImg, ZombieWarPalette.FireAccentBg, new Color(1f, 0.72f, 0.72f, 1f));

            // 6b. Nút NÉM BOM 2 trạng thái phóng lớn (Bấm nhanh ném 1.5m | Giữ & Kéo ngắm quỹ đạo parabol 360°)
            var bombGo = CreateUIObject("NutNemBom", playLayer.transform);
            AnchorCorner(bombGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-280f, 40f), new Vector2(154f, 154f));
            var bombImg = bombGo.AddComponent<UnityEngine.UI.Image>();
            bombImg.sprite = roundDarkRing;
            bombImg.color = new Color(0.95f, 0.95f, 0.95f, 0.94f);
            bombImg.raycastTarget = true;
            var bombThrowBtn = bombGo.AddComponent<BombThrowButton>();

            var bombCdGo = CreateUIObject("VongHoiBom", bombGo.transform);
            StretchFull(bombCdGo.GetComponent<RectTransform>());
            var bombCdImg = bombCdGo.AddComponent<UnityEngine.UI.Image>();
            bombCdImg.sprite = roundRedRing;
            bombCdImg.type = UnityEngine.UI.Image.Type.Filled;
            bombCdImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            bombCdImg.fillAmount = 0f;
            bombCdImg.color = new Color(0.95f, 0.95f, 0.95f, 0.88f);
            bombCdImg.raycastTarget = false;

            if (iconGrenade != null)
            {
                var bIconGo = CreateUIObject("IconBom", bombGo.transform);
                AnchorCorner(bIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 17f), new Vector2(42f, 42f));
                var bIconImg = bIconGo.AddComponent<UnityEngine.UI.Image>();
                bIconImg.sprite = iconGrenade;
                bIconImg.color = ZombieWarPalette.TextPrimary;
                bIconImg.raycastTarget = false;
            }
            var bombCdTxt = CreateTMP("TrangThaiBom", bombGo.transform, "BOM", 19f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudBloodlinesFont);
            AnchorCorner(bombCdTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(108f, 28f));
            bombThrowBtn.CauHinh(bombImg, bombCdTxt);

            // 6c. Nút CHẠY NHANH phóng lớn (HoldButton đồng bộ huy chương Bloodlines với BOM & BẮN)
            var sprintGo = CreateUIObject("NutChay", playLayer.transform);
            AnchorCorner(sprintGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-452f, 40f), new Vector2(148f, 148f));
            var sprintImg = sprintGo.AddComponent<UnityEngine.UI.Image>();
            sprintImg.sprite = roundDarkRing;
            sprintImg.color = new Color(0.95f, 0.95f, 0.95f, 0.94f);
            sprintImg.raycastTarget = true;

            if (iconSprint != null)
            {
                var sIconGo = CreateUIObject("IconChay", sprintGo.transform);
                AnchorCorner(sIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(40f, 40f));
                var sIconImg = sIconGo.AddComponent<UnityEngine.UI.Image>();
                sIconImg.sprite = iconSprint;
                sIconImg.color = ZombieWarPalette.TextPrimary;
                sIconImg.raycastTarget = false;
            }
            var sprintLbl = CreateTMP("ChuChay", sprintGo.transform, "CHẠY", 21f, FontStyles.Normal, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _titleVnFont);
            AnchorCorner(sprintLbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(108f, 28f));

            var holdSprint = sprintGo.AddComponent<HoldButton>();
            holdSprint.CauHinhMau(sprintImg, new Color(0.95f, 0.95f, 0.95f, 0.94f), new Color(1.0f, 0.72f, 0.52f, 1f));

            // ==================== MENU CHÍNH BLOODLINES DARK GOTHIC (CÓ NÚT CHỈNH FPS 30/45/60) ====================
            var startPanel = CreateOverlayBackdrop("PanelMenuChinh", safeGo.transform, 0.46f);
            var startCard = CreateBasicCard("KhungMenuChinh", startPanel.transform, frameMenuRed, new Color(1f, 1f, 1f, 0.95f));
            AnchorCorner(startCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 512f));

            var titleWrap = CreateUIObject("TieuDeMenu", startCard.transform);
            var titleWrapRect = titleWrap.GetComponent<RectTransform>();
            AnchorCorner(titleWrapRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(680f, 102f));

            var titleTxt = CreateTMP("ChuTieuDeChinh", titleWrap.transform, "ZOMBIE SURVIVAL", 58f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, TextAlignmentOptions.Center, _titleBloodlinesFont);
            AnchorCorner(titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(680f, 68f));

            var tagTxt = CreateTMP("PhuDeMenu", titleWrap.transform, $"SINH TỒN 3 PHÚT  •  {levelName}", 16.5f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudVnFont);
            AnchorCorner(tagTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(660f, 26f));

            var startPlayBtn = CreateBloodlinesButton("NutBatDauChoi", startCard.transform,
                btn3RedDef, btn3RedHov, btn3Pressed, btn3Disable,
                "BẮT ĐẦU CHƠI", 32f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, _titleVnFont);
            AnchorCorner(startPlayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 266f), new Vector2(440f, 70f));

            var startLv1Btn = CreateBloodlinesButton("NutChonMan1", startCard.transform,
                levelIndex == 1 ? btn1RedDef : btn1GreyDef,
                levelIndex == 1 ? btn1RedHov : btn1GreyHov,
                btn1Pressed, btn1Disable,
                "MÀN 1 • TIỀN ĐỒN", 17f, FontStyles.Bold,
                levelIndex == 1 ? ZombieWarPalette.TextPrimary : ZombieWarPalette.TextSecondary, _hudVnFont);
            AnchorCorner(startLv1Btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-168f, 184f), new Vector2(320f, 56f));

            var startLv2Btn = CreateBloodlinesButton("NutChonMan2", startCard.transform,
                levelIndex == 2 ? btn1RedDef : btn1GreyDef,
                levelIndex == 2 ? btn1RedHov : btn1GreyHov,
                btn1Pressed, btn1Disable,
                "MÀN 2 • PHÁO ĐÀI + BOSS", 17f, FontStyles.Bold,
                levelIndex == 2 ? ZombieWarPalette.TextPrimary : ZombieWarPalette.TextSecondary, _hudVnFont);
            AnchorCorner(startLv2Btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(168f, 184f), new Vector2(320f, 56f));

            var audioMenuBtn = CreateBloodlinesButton("NutAmThanhMenu", startCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "ÂM THANH: BẬT", 15.5f, FontStyles.Bold, ZombieWarPalette.TextSecondary, _hudVnFont);
            AnchorCorner(audioMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-168f, 110f), new Vector2(320f, 50f));
            var audioMenuTxt = audioMenuBtn.GetComponentInChildren<TextMeshProUGUI>();

            var musicMenuBtn = CreateBloodlinesButton("NutNhacNenMenu", startCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "NHẠC NỀN: BẬT", 15.5f, FontStyles.Bold, ZombieWarPalette.TextSecondary, _hudVnFont);
            AnchorCorner(musicMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(168f, 110f), new Vector2(320f, 50f));
            var musicMenuTxt = musicMenuBtn.GetComponentInChildren<TextMeshProUGUI>();

            var fpsMenuBtn = CreateBloodlinesButton("NutChinhFps", startCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "FPS: 60", 16f, FontStyles.Bold, ZombieWarPalette.AccentAmber, _hudVnFont);
            AnchorCorner(fpsMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-168f, 38f), new Vector2(320f, 50f));
            var fpsMenuTxt = fpsMenuBtn.GetComponentInChildren<TextMeshProUGUI>();

            var quitMenuBtn = CreateBloodlinesButton("NutThoatGameMenu", startCard.transform,
                btn1RedDef, btn1RedHov, btn1Pressed, btn1Disable,
                "THOÁT GAME", 16f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudVnFont);
            AnchorCorner(quitMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(168f, 38f), new Vector2(320f, 50f));

            // ==================== THANH INVENTORY NHANH 2 Ô + POPUP KHO VŨ KHÍ (VÙNG XANH) ====================
            var invHudRoot = CreateUIObject("KhungInventoryNhanh", playLayer.transform);
            AnchorCorner(invHudRoot.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 424f), new Vector2(592f, 52f));

            var quickSlotBtns = new UnityEngine.UI.Button[2];
            var quickSlotBgs = new UnityEngine.UI.Image[2];
            var quickSlotNames = new TextMeshProUGUI[2];
            for (int s = 0; s < 2; s++)
            {
                var qBtn = CreateBloodlinesButton($"SlotInventory_{s + 1}", invHudRoot.transform,
                    btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                    s == 0 ? "[1] M4-TACTICAL" : "[2] JACKHAMMER", 15.5f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudVnFont);
                var qRt = qBtn.GetComponent<RectTransform>();
                AnchorCorner(qRt, new Vector2(s == 0 ? 0f : 1f, 0.5f), new Vector2(s == 0 ? 0f : 1f, 0.5f), Vector2.zero, new Vector2(288f, 48f));
                quickSlotBtns[s] = qBtn;
                quickSlotBgs[s] = qBtn.GetComponent<UnityEngine.UI.Image>();
                quickSlotNames[s] = qBtn.GetComponentInChildren<TextMeshProUGUI>();
                quickSlotNames[s].textWrappingMode = TextWrappingModes.NoWrap;
            }

            // Popup Kho Vũ Khí (hiện khi đi vào vùng xanh quanh Bàn Vũ Khí — có hình ảnh thực từng khẩu súng & chú thích khối lượng vật lý)
            var armoryPanel = CreateBasicCard("PanelKhoVuKhi", playLayer.transform, frameMenuRed, new Color(1f, 1f, 1f, 0.96f));
            AnchorCorner(armoryPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24f, -14f), new Vector2(760f, 616f));

            var armoryTitle = CreateTMP("TieuDeKhoVuKhi", armoryPanel.transform, "KHO VŨ KHÍ & INVENTORY", 36f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, TextAlignmentOptions.Center, _titleVnFont);
            AnchorCorner(armoryTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-16f, -18f), new Vector2(620f, 46f));

            var armoryCloseBtn = CreateBloodlinesButton("NutDongKhoVuKhi", armoryPanel.transform,
                btn1RedDef, btn1RedHov, btn1Pressed, btn1Disable,
                "X", 26f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudBloodlinesFont);
            AnchorCorner(armoryCloseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(48f, 48f));

            // 2 Nút chọn Ô Súng (Ô 1 / Ô 2) ở đầu bảng Kho Vũ Khí
            var popupSlotBtns = new UnityEngine.UI.Button[2];
            var popupSlotTxts = new TextMeshProUGUI[2];
            var popupSlotBgs = new UnityEngine.UI.Image[2];
            for (int s = 0; s < 2; s++)
            {
                var sBtn = CreateBloodlinesButton($"NutChonOSung_{s + 1}", armoryPanel.transform,
                    btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                    s == 0 ? "> Ô SÚNG 1: M4-TACTICAL" : "Ô SÚNG 2: JACKHAMMER", 15f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudVnFont);
                AnchorCorner(sBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(s == 0 ? -176f : 176f, -74f), new Vector2(342f, 46f));
                popupSlotBtns[s] = sBtn;
                popupSlotBgs[s] = sBtn.GetComponent<UnityEngine.UI.Image>();
                popupSlotTxts[s] = sBtn.GetComponentInChildren<TextMeshProUGUI>();
                popupSlotTxts[s].textWrappingMode = TextWrappingModes.NoWrap;
            }

            // 5 Thẻ Vũ Khí từ kho project kèm ảnh xem trước 3D của từng khẩu súng
            const int soTheVuKhi = 5;
            var cardBtns = new UnityEngine.UI.Button[soTheVuKhi];
            var cardBgs = new UnityEngine.UI.Image[soTheVuKhi];
            var cardIcons = new UnityEngine.UI.Image[soTheVuKhi];
            var cardNames = new TextMeshProUGUI[soTheVuKhi];
            var cardStats = new TextMeshProUGUI[soTheVuKhi];
            var cardBadges = new TextMeshProUGUI[soTheVuKhi];

            for (int i = 0; i < soTheVuKhi; i++)
            {
                var cardGo = CreateBasicCard($"TheVuKhi_{i + 1}", armoryPanel.transform, frameInputGray, new Color(1f, 1f, 1f, 0.94f));
                AnchorCorner(cardGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -134f - i * 84f), new Vector2(704f, 76f));
                var cImg = cardGo.GetComponent<UnityEngine.UI.Image>();
                cImg.raycastTarget = true;
                var cBtn = cardGo.AddComponent<UnityEngine.UI.Button>();
                cBtn.targetGraphic = cImg;
                ApplyBasicButtonColors(cBtn);

                // Khung chứa ảnh khẩu súng 3D bên trái thẻ
                var thumbBg = CreatePanel("KhungAnhSung", cardGo.transform, rectSprite, new Color(0.08f, 0.08f, 0.09f, 0.85f));
                AnchorCorner(thumbBg.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(126f, 58f));
                var thumbGo = CreateUIObject("AnhSung", thumbBg.transform);
                var thumbRt = thumbGo.GetComponent<RectTransform>();
                thumbRt.anchorMin = Vector2.zero;
                thumbRt.anchorMax = Vector2.one;
                thumbRt.offsetMin = new Vector2(6f, 4f);
                thumbRt.offsetMax = new Vector2(-6f, -4f);
                var thumbImg = thumbGo.AddComponent<UnityEngine.UI.Image>();
                thumbImg.preserveAspect = true;
                thumbImg.color = Color.white;
                thumbImg.raycastTarget = false;

                var cName = CreateTMP("TenVuKhi", cardGo.transform, "VŨ KHÍ", 18.5f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Left, _hudVnFont);
                cName.textWrappingMode = TextWrappingModes.NoWrap;
                AnchorCorner(cName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -11f), new Vector2(360f, 26f));

                var cStat = CreateTMP("ThongSoVuKhi", cardGo.transform, "ST: 28 • Tốc: 8.5/s • Băng: 30 • 3.4kg (-5% tốc chạy)", 13.5f, FontStyles.Normal, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Left, _hudVnFont);
                cStat.textWrappingMode = TextWrappingModes.NoWrap;
                AnchorCorner(cStat.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 10f), new Vector2(390f, 24f));

                var cBadge = CreateTMP("TrangThaiThe", cardGo.transform, "TRANG BỊ -> Ô 1", 14.5f, FontStyles.Bold, ZombieWarPalette.AccentAmber, TextAlignmentOptions.Right, _hudVnFont);
                cBadge.textWrappingMode = TextWrappingModes.NoWrap;
                AnchorCorner(cBadge.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(168f, 30f));

                cardBtns[i] = cBtn;
                cardBgs[i] = cImg;
                cardIcons[i] = thumbImg;
                cardNames[i] = cName;
                cardStats[i] = cStat;
                cardBadges[i] = cBadge;
            }

            var armoryMassNote = CreateTMP("ChuThichKhoiLuong", armoryPanel.transform,
                "Lưu ý vật lý: Mỗi súng có khối lượng riêng (kg) — cầm súng càng nặng tốc độ di chuyển sẽ chậm hơn.",
                13.5f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center, _hudVnFont);
            armoryMassNote.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(armoryMassNote.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(704f, 24f));
            armoryPanel.SetActive(false);

            var invView = canvasGo.AddComponent<WeaponInventoryUIView>();
            invView.GanThamChieuPopup(armoryPanel, armoryCloseBtn, popupSlotBtns, popupSlotTxts, popupSlotBgs, cardBtns, cardBgs, cardIcons, cardNames, cardStats, cardBadges);
            invView.GanThamChieuInventoryHud(quickSlotBtns, quickSlotBgs, quickSlotNames);

            // ==================== POPUP HƯỚNG DẪN CHƠI (CHỮ TO ĐẬM, NHẤN MẠNH ĐỎ MÁU) ====================
            var guidePanel = CreateOverlayBackdrop("PanelHuongDan", safeGo.transform, 0.68f);
            var guideCard = CreateBasicCard("KhungHuongDanPopup", guidePanel.transform, frameMenuRed, new Color(1f, 1f, 1f, 0.96f));
            AnchorCorner(guideCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 578f));

            var guideTitle = CreateTMP("TieuDeHuongDan", guideCard.transform, "HƯỚNG DẪN CHIẾN ĐẤU", 46f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, TextAlignmentOptions.Center, _titleVnFont);
            AnchorCorner(guideTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(680f, 58f));

            var guideSub = CreateTMP("PhuDeHuongDan", guideCard.transform, "LỆNH CHIẾN ĐẤU & CƠ CHẾ SINH TỒN", 15f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center, _hudVnFont);
            AnchorCorner(guideSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(640f, 24f));

            // Nút dấu X đóng popup hướng dẫn (góc trên-phải, đóng xong tự động vào 30s chuẩn bị)
            var guideCloseBtn = CreateBloodlinesButton("NutDongHuongDan", guideCard.transform,
                btn1RedDef, btn1RedHov, btn1Pressed, btn1Disable,
                "X", 28f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudBloodlinesFont);
            AnchorCorner(guideCloseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(56f, 56f));

            var guideBodyCard = CreateBasicCard("KhungNoiDungHuongDan", guideCard.transform, frameInputGray, new Color(1f, 1f, 1f, 0.92f));
            AnchorCorner(guideBodyCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(816f, 384f));

            var guideBodyTxt = CreateTMP("NoiDungHuongDan", guideBodyCard.transform,
                "<color=#E61919>• CHUẨN BỊ 30s & KHO SÚNG:</color> Đi vào <color=#E61919>vùng xanh</color> quanh bàn vũ khí để chọn súng, hoặc bấm <color=#E61919>CHIẾN ĐẤU NGAY</color>.\n" +
                "<color=#E61919>• DI CHUYỂN & KHỐI LƯỢNG:</color> Joystick / WASD • Giữ <color=#E61919>CHẠY</color> / Shift. <color=#E61919>Súng càng nặng</color> tốc độ chạy càng giảm.\n" +
                "<color=#E61919>• BẮN & TỰ NGẮM:</color> Giữ <color=#E61919>BẮN</color> / Space • Đổi súng [1][2]/[Q] • Bật/tắt nút <color=#E61919>TỰ NGẮM</color> góc trên phải.\n" +
                "<color=#E61919>• NÉM BOM 2 TRẠNG THÁI:</color> Bấm nhanh ném trước mặt (1.5m) • Giữ & kéo ngắm parabol, <color=#E61919>tránh vòng đỏ nổ</color>.\n" +
                "<color=#E61919>• NGÀY & ĐÊM:</color> Đêm xuống zombie tràn vào đông kèm <color=#E61919>còi báo động 3s</color> • Nhặt Hộp Cấp Cứu hồi HP.",
                18.5f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Left, _hudVnFont);
            guideBodyTxt.lineSpacing = 15f;
            var gBodyRt = guideBodyTxt.rectTransform;
            gBodyRt.anchorMin = Vector2.zero;
            gBodyRt.anchorMax = Vector2.one;
            gBodyRt.offsetMin = new Vector2(28f, 20f);
            gBodyRt.offsetMax = new Vector2(-28f, -20f);

            var guideHint = CreateTMP("GoiYDongHuongDan", guideCard.transform, "NHẤN DẤU [ X ] GÓC TRÊN PHẢI ĐỂ ĐÓNG VÀ BẮT ĐẦU CHIẾN ĐẤU", 13.5f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center, _hudVnFont);
            AnchorCorner(guideHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(720f, 24f));
            guidePanel.SetActive(false);

            // ==================== MÀN HÌNH TẠM DỪNG (BLOODLINES + CHỈNH FPS 30/45/60 + THOÁT GAME) ====================
            var pausePanel = CreateOverlayBackdrop("PanelTamDung", safeGo.transform, 0.62f);
            var pauseCard = CreateBasicCard("KhungTamDung", pausePanel.transform, frameMenuGray, new Color(1f, 1f, 1f, 0.96f));
            AnchorCorner(pauseCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 542f));

            var pauseTitle = CreateTMP("TieuDeTamDung", pauseCard.transform, "TẠM DỪNG", 48f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, TextAlignmentOptions.Center, _titleVnFont);
            AnchorCorner(pauseTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(460f, 60f));

            var resumeBtn = CreateBloodlinesButton("NutTiepTuc", pauseCard.transform,
                btn3RedDef, btn3RedHov, btn3Pressed, btn3Disable,
                "TIẾP TỤC", 30f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, _titleVnFont);
            AnchorCorner(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(400f, 66f));

            var pauseRestartBtn = CreateBloodlinesButton("NutChoiLaiTamDung", pauseCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "CHƠI LẠI", 18f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudVnFont);
            AnchorCorner(pauseRestartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 260f), new Vector2(380f, 52f));

            var pauseAudioBtn = CreateBloodlinesButton("NutAmThanhTamDung", pauseCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "ÂM THANH: BẬT", 15f, FontStyles.Bold, ZombieWarPalette.TextSecondary, _hudVnFont);
            AnchorCorner(pauseAudioBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-120f, 188f), new Vector2(226f, 50f));
            var pauseAudioTxt = pauseAudioBtn.GetComponentInChildren<TextMeshProUGUI>();

            var pauseMusicBtn = CreateBloodlinesButton("NutNhacTamDung", pauseCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "NHẠC NỀN: BẬT", 15f, FontStyles.Bold, ZombieWarPalette.TextSecondary, _hudVnFont);
            AnchorCorner(pauseMusicBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(120f, 188f), new Vector2(226f, 50f));
            var pauseMusicTxt = pauseMusicBtn.GetComponentInChildren<TextMeshProUGUI>();

            var pauseFpsBtn = CreateBloodlinesButton("NutChinhFpsTamDung", pauseCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "FPS: 60", 16f, FontStyles.Bold, ZombieWarPalette.AccentAmber, _hudVnFont);
            AnchorCorner(pauseFpsBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(380f, 50f));
            var pauseFpsTxt = pauseFpsBtn.GetComponentInChildren<TextMeshProUGUI>();

            var pauseQuitBtn = CreateBloodlinesButton("NutThoatGameTamDung", pauseCard.transform,
                btn1RedDef, btn1RedHov, btn1Pressed, btn1Disable,
                "THOÁT GAME", 16.5f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudVnFont);
            AnchorCorner(pauseQuitBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(380f, 50f));
            pausePanel.SetActive(false);

            // ==================== MÀN HÌNH KẾT THÚC (THẮNG / THUA — BLOODLINES) ====================
            var endPanel = CreateOverlayBackdrop("PanelKetThuc", safeGo.transform, 0.68f);
            var endCard = CreateBasicCard("KhungKetThuc", endPanel.transform, frameMenuRed, new Color(1f, 1f, 1f, 0.96f));
            AnchorCorner(endCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 368f));

            var endTitleTxt = CreateTMP("TieuDeKetThuc", endCard.transform, "CHIẾN THẮNG", 52f, FontStyles.Normal, ZombieWarPalette.HealthGreen, TextAlignmentOptions.Center, _titleVnFont);
            AnchorCorner(endTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(620f, 66f));

            var endStatsTxt = CreateTMP("ThongKeKetThuc", endCard.transform, "SINH TỒN 03:00   |   HẠ GỤC 0   |   ĐIỂM 0", 20f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center, _hudVnFont);
            AnchorCorner(endStatsTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(640f, 44f));

            var endRestartBtn = CreateBloodlinesButton("NutChoiLaiKetThuc", endCard.transform,
                btn1GreyDef, btn1GreyHov, btn1Pressed, btn1Disable,
                "CHƠI LẠI", 20f, FontStyles.Bold, ZombieWarPalette.TextPrimary, _hudVnFont);
            AnchorCorner(endRestartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-156f, 48f), new Vector2(280f, 60f));

            var endNextBtn = CreateBloodlinesButton("NutManKeTiep", endCard.transform,
                btn3RedDef, btn3RedHov, btn3Pressed, btn3Disable,
                "MÀN TIẾP THEO", 26f, FontStyles.Normal, ZombieWarPalette.BloodHoverRed, _titleVnFont);
            AnchorCorner(endNextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(156f, 48f), new Vector2(280f, 60f));
            endPanel.SetActive(false);

            soldier.GanDieuKhienUI(joyComp, holdFire, holdSprint);

            hudView.GanThamChieuUI(
                hpFillImg, hpTxt, timerTxt, waveTxt, killsTxt, lvLabel, pauseBtn,
                switchBtn, gunNameTxt, gunCodeTxt,
                null, bombCdImg, bombCdTxt,
                dmgImg, bannerRect, bannerTxt,
                playLayer, startPanel, titleWrapRect,
                startPlayBtn, startLv1Btn, startLv2Btn, audioMenuBtn, audioMenuTxt,
                pausePanel, resumeBtn, pauseRestartBtn, pauseAudioBtn, pauseAudioTxt,
                endPanel, endTitleTxt, endStatsTxt, endRestartBtn, endNextBtn);
            hudView.GanThamChieuNutNhac(musicMenuBtn, musicMenuTxt, pauseMusicBtn, pauseMusicTxt);
            hudView.GanThamChieuDanVaTheLuc(ammoTxt, ammoFillImg, reloadBtn, staFillImg);
            hudView.GanThamChieuBomVaHuongDan(bombThrowBtn, bombWarnGo, bombWarnTxt, guidePanel, guideCloseBtn);
            hudView.GanThamChieuFpsChuanBiVaInventory(fpsMenuBtn, fpsMenuTxt, pauseFpsBtn, pauseFpsTxt, prepRoot, prepTxt, readyFightBtn, invView);
            hudView.GanIconSungHud(gIconImg);
            hudView.GanThamChieuTuNgam(autoAimBtn, autoAimBg, autoAimTxt);
            hudView.GanThamChieuNutThoat(quitMenuBtn, pauseQuitBtn);

            return hudView;
        }

        private static GameObject CreateBasicCard(string name, Transform parent, Sprite panelSprite, Color bgColor)
        {
            var go = CreatePanel(name, parent, panelSprite, bgColor);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.pixelsPerUnitMultiplier = 1.0f;
            return go;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = CreateUIObject(name, parent);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateOverlayBackdrop(string name, Transform parent, float alpha)
        {
            var go = CreateUIObject(name, parent);
            StretchFull(go.GetComponent<RectTransform>());
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.03f, 0.02f, 0.02f, alpha);
            img.raycastTarget = true;
            return go;
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align, TMP_FontAsset fontOverride = null)
        {
            var go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset f = fontOverride != null ? fontOverride : _uiFont;
            if (f != null) tmp.font = f;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateBloodlinesButton(
            string name, Transform parent,
            Sprite defaultSprite, Sprite hoverSprite, Sprite pressedSprite, Sprite disabledSprite,
            string label, float fontSize, FontStyles style, Color textColor, TMP_FontAsset fontOverride = null)
        {
            var go = CreateBasicCard(name, parent, defaultSprite, Color.white);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            ApplyBloodlinesSpriteSwap(btn, hoverSprite, pressedSprite, disabledSprite);

            var tmp = CreateTMP("Nhan", go.transform, label, fontSize, style, textColor, TextAlignmentOptions.Center, fontOverride);
            StretchFull(tmp.rectTransform);
            return btn;
        }

        private static void ApplyBloodlinesSpriteSwap(UnityEngine.UI.Button btn, Sprite hoverSprite, Sprite pressedSprite, Sprite disabledSprite)
        {
            btn.transition = Selectable.Transition.SpriteSwap;
            var st = btn.spriteState;
            st.highlightedSprite = hoverSprite;
            st.pressedSprite = pressedSprite;
            st.selectedSprite = hoverSprite;
            st.disabledSprite = disabledSprite;
            btn.spriteState = st;
        }

        private static UnityEngine.UI.Button CreateBasicIconButton(string name, Transform parent, Sprite bgSprite, Sprite iconSprite, Color bgColor, Color iconColor, float iconSize)
        {
            var go = CreateBasicCard(name, parent, bgSprite, bgColor);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            ApplyBasicButtonColors(btn);

            if (iconSprite != null)
            {
                var iconGo = CreateUIObject("Icon", go.transform);
                AnchorCorner(iconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
                var iconImg = iconGo.AddComponent<UnityEngine.UI.Image>();
                iconImg.sprite = iconSprite;
                iconImg.preserveAspect = true;
                iconImg.color = iconColor;
                iconImg.raycastTarget = false;
            }
            return btn;
        }

        private static void ApplyBasicButtonColors(UnityEngine.UI.Button btn)
        {
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.55f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AnchorCorner(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }
    }
}
