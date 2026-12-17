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
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.EditorTools
{
    public static class ZombieWarSceneBuilder
    {
        private const string MilitaryRoot = "Assets/_ExternalAssets/Models/Military_Free/ithappy/Military_Free/Prefabs/";
        private const string Level1Path = "Assets/_Game/Scenes/Level1_MilitaryOutpost.unity";
        private const string Level2Path = "Assets/_Game/Scenes/Level2_HillFortress.unity";

        // Đường dẫn các tài sản 3D Low-Poly URP mới nhập bổ sung cho bản đồ sinh động
        private const string PrefabConcreteFence   = "Assets/ithappy/Apocalypse_Free/Prefabs/Props/Concrete_Fence.prefab";
        private const string PrefabRoadBarrier     = "Assets/ithappy/Apocalypse_Free/Prefabs/Environment/Road_Barrier_01.prefab";
        private const string PrefabPineApoc        = "Assets/ithappy/Apocalypse_Free/Prefabs/Environment/Pine_01.prefab";
        private const string PrefabFuelCan         = "Assets/ithappy/Apocalypse_Free/Prefabs/Props/Fuel_Canister.prefab";
        private const string PrefabFuelCanLit      = "Assets/ithappy/Apocalypse_Free/Prefabs/Props/Fuel_Canister_Lit_01.prefab";
        private const string PrefabSignsShield     = "Assets/ithappy/Apocalypse_Free/Prefabs/Props/Signs_Shield.prefab";
        private const string PrefabSpotlight       = "Assets/ithappy/Cartoon_City_Free/Prefabs/Props/Spotlight_02.prefab";

        private const string PrefabMountainBg      = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Ground/BackgroundMountains/BackgroundMountainA.prefab";
        private const string PrefabRockBig         = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Rocks/RockBigC.prefab";
        private const string PrefabRockNorm        = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Rocks/RockNormD.prefab";
        private const string PrefabRockSmall       = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Rocks/RockSmallA.prefab";
        private const string PrefabPineMature      = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Trees/Pines/PinesVariantA/PineVariantAMatureB.prefab";
        private const string PrefabBush            = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Env/Bushes/BushA.prefab";
        private const string PrefabCampfire        = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Props/Campfires/CampfireASmall.prefab";
        private const string PrefabFirewood        = "Assets/VertexRageStudio/LowPolyNatureEssentials/Prefabs/Props/Campfires/FirewoodPileA.prefab";

        private const string PrefabCliff01         = "Assets/PolyOne/Free Modular Terrain/Prefabs/SM_Cliffs_01.prefab";
        private const string PrefabCliff03         = "Assets/PolyOne/Free Modular Terrain/Prefabs/SM_Cliffs_03.prefab";
        private const string PrefabCliff06         = "Assets/PolyOne/Free Modular Terrain/Prefabs/SM_Cliffs_06.prefab";

        private const string PrefabRuinArch        = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Ruins/EA_Arch_Wall04_Ruin_01b_PRE.prefab";
        private const string PrefabStoneLantern    = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Props/EA_Exterior_Lantern_Solid_01a_PRE.prefab";
        private const string PrefabCobbleMoss      = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Roads/EA01_Env_Road_Cobble_Moss_02c_PRE.prefab";

        // Nhạc nền BGM bản quyền miễn phí từ Unity Asset Store
        private const string MusicMenuLevel1       = "Assets/Dynamic Music/Audio Files/Wasteland/Parts/Wasteland Menu Loop.wav";
        private const string MusicMenuLevel2       = "Assets/Dynamic Music/Audio Files/Tension/Parts/Tension Menu Loop.wav";
        private const string MusicCombatMain       = "Assets/Free Game Music Collection/Action Music/Free Action Track 1 (Loop).wav";
        private const string MusicBossIntense      = "Assets/LogLog Games/Epic Combat Music Pack - Free/3. Time For a Revenge - 157bpm - LOOP 33s.wav";

        private static TMP_FontAsset _uiFont;

        [MenuItem("ZombieWar/Dựng Lại Toàn Bộ Asset & 2 Màn Chơi (MVC)")]
        public static void RebuildAll()
        {
            ZombieWarAssetBuilder.BuildAllAssets();
            BuildBothScenes();
        }

        public static void BuildBothScenes()
        {
            _uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ZombieWarAssetBuilder.BasicTmpFontPath);
            if (_uiFont == null)
                _uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ZombieWarAssetBuilder.BodyTmpFontPath);

            BuildLevel1();
            BuildLevel2();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Level1Path, true),
                new EditorBuildSettingsScene(Level2Path, true)
            };
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(Level1Path, OpenSceneMode.Single);
            Debug.Log("[ZombieWarSceneBuilder] Đã dựng lại hoàn chỉnh Level 1 & Level 2 với Terrain tự nhiên đa lớp, cảnh quan sống động & nhạc nền thích ứng.");
        }

        private static void BuildLevel1()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildDuskLighting(false);
            var envRoot = new GameObject("MoiTruong_Man1");
            Terrain terrain = BuildSculptedTerrain(envRoot.transform, isLevel2: false);
            BuildAsymmetricMilitaryOutpost(envRoot.transform, terrain);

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

            BuildCoreMVCAndCombat(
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

            BuildCoreMVCAndCombat(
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
                ? "Assets/_Game/Data/Terrain_Level2.asset"
                : "Assets/_Game/Data/Terrain_Level1.asset";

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

            // Rào vô hình giữ người chơi trong lòng chảo 58x58m
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, 28.5f), new Vector3(58f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, -28.5f), new Vector3(58f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(28.5f, 3f, 0f), new Vector3(1f, 6f, 58f));
            CreateInvisibleBoundary(parent, new Vector3(-28.5f, 3f, 0f), new Vector3(1f, 6f, 58f));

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

            // Rào vô hình quanh sân thung lũng
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, 29.5f), new Vector3(60f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(0f, 3f, -29.5f), new Vector3(60f, 6f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(29.5f, 3f, 0f), new Vector3(1f, 6f, 60f));
            CreateInvisibleBoundary(parent, new Vector3(-29.5f, 3f, 0f), new Vector3(1f, 6f, 60f));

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
            }

            return inst;
        }

        // ==================== CỐT LÕI MVC, ÂM NHẠC THÍCH ỨNG & CHIẾN ĐẤU ====================

        private static void BuildCoreMVCAndCombat(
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
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Grunt/zombie_grunt_006.wav"));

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

            // 7. Nối toàn bộ dây MVC vào GameManager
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

        // ==================== GIAO DIỆN BASIC TACTICAL TỐI GIẢN ĐỒNG BỘ 100% ====================

        private static GameHUDView BuildBasicTacticalHUD(SoldierController soldier, string levelName, int levelIndex)
        {
            var rectSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Rect.png");
            var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_BasicPanel.png");
            var circleBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_BasicCircleBtn.png");
            var knobSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_BasicKnob.png");
            var joyTicksSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_JoystickTicks.png");
            var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Ring.png");
            var circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Circle.png");
            var vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Vignette.png");

            var iconCrosshair = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Crosshair.png");
            var iconGrenade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Grenade.png");
            var iconSprint = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Sprint.png");
            var iconReload = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Reload.png");
            var iconGun = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Gun.png");
            var iconPause = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Pause.png");
            var iconMedkit = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/Icon_Medkit.png");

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

            // ==================== LỚP HUD KHI ĐANG CHIẾN ĐẤU ====================
            var playLayer = CreateUIObject("LopHudKhiChoi", safeGo.transform);
            StretchFull(playLayer.GetComponent<RectTransform>());

            // 1. Góc Trên-Trái: Khung Máu + Thể lực chạy + Tên màn chơi
            var hpCard = CreateBasicCard("KhungTrangThai", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(hpCard.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(368f, 94f));

            var lvLabel = CreateTMP("TenManChoi", hpCard.transform, levelName, 14f, FontStyles.Normal, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Left);
            AnchorCorner(lvLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(218f, 20f));

            var hpTxt = CreateTMP("ChuMau", hpCard.transform, "HP 100 / 100", 16f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Right);
            AnchorCorner(hpTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -11f), new Vector2(126f, 22f));

            // Biểu tượng chữ thập y tế nhỏ + Thanh HP phẳng gọn
            if (iconMedkit != null)
            {
                var hpIconGo = CreateUIObject("IconHp", hpCard.transform);
                AnchorCorner(hpIconGo.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -42f), new Vector2(18f, 18f));
                var hpIconImg = hpIconGo.AddComponent<UnityEngine.UI.Image>();
                hpIconImg.sprite = iconMedkit;
                hpIconImg.color = ZombieWarPalette.HealthGreen;
                hpIconImg.raycastTarget = false;
            }

            var hpBarBg = CreatePanel("NenThanhMau", hpCard.transform, rectSprite, new Color(1f, 1f, 1f, 0.12f));
            AnchorCorner(hpBarBg.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -44f), new Vector2(310f, 14f));

            var hpFillGo = CreateUIObject("ThanhMauFill", hpBarBg.transform);
            StretchFull(hpFillGo.GetComponent<RectTransform>());
            var hpFillImg = hpFillGo.AddComponent<UnityEngine.UI.Image>();
            hpFillImg.sprite = rectSprite;
            hpFillImg.type = UnityEngine.UI.Image.Type.Filled;
            hpFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            hpFillImg.fillAmount = 1f;
            hpFillImg.color = ZombieWarPalette.HealthGreen;
            hpFillImg.raycastTarget = false;

            // Thanh Thể lực chạy (mảnh gọn ngay dưới thanh HP)
            var staLabel = CreateTMP("NhanTheLuc", hpCard.transform, "CHẠY", 11f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Left);
            AnchorCorner(staLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(42f, 16f));

            var staBarBg = CreatePanel("NenThanhTheLuc", hpCard.transform, rectSprite, new Color(1f, 1f, 1f, 0.10f));
            AnchorCorner(staBarBg.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(62f, 17f), new Vector2(290f, 7f));

            var staFillGo = CreateUIObject("ThanhTheLucFill", staBarBg.transform);
            StretchFull(staFillGo.GetComponent<RectTransform>());
            var staFillImg = staFillGo.AddComponent<UnityEngine.UI.Image>();
            staFillImg.sprite = rectSprite;
            staFillImg.type = UnityEngine.UI.Image.Type.Filled;
            staFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            staFillImg.fillAmount = 1f;
            staFillImg.color = ZombieWarPalette.StaminaFill;
            staFillImg.raycastTarget = false;

            // 2. Góc Trên-Giữa: Đồng hồ sinh tồn + Đợt Zombie
            var timerCard = CreateBasicCard("KhungDongHo", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(timerCard.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(216f, 80f));

            var timerTxt = CreateTMP("ChuDongHo", timerCard.transform, "03:00", 34f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(timerTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(196f, 40f));

            var waveTxt = CreateTMP("ChuDotZombie", timerCard.transform, "ĐỢT 1 / 6", 14f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center);
            AnchorCorner(waveTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(196f, 20f));

            // 3. Góc Trên-Phải: Hạ gục / Điểm + Nút Tạm dừng (cùng chiều cao 56px, thẳng hàng mép trên)
            var scoreCard = CreateBasicCard("KhungDiem", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(scoreCard.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-96f, -24f), new Vector2(248f, 56f));

            var killsTxt = CreateTMP("ChuHaGuc", scoreCard.transform, "HẠ GỤC 0  |  0", 18f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            StretchFull(killsTxt.rectTransform);

            var pauseBtn = CreateBasicIconButton("NutTamDung", playLayer.transform, panelSprite, iconPause, ZombieWarPalette.PanelBg, ZombieWarPalette.TextPrimary, 26f);
            AnchorCorner(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(56f, 56f));

            // Thông báo đợt / nhặt hộp cấp cứu (dạng thanh basic tinh gọn)
            var bannerGo = CreateBasicCard("ThongBaoDot", playLayer.transform, panelSprite, new Color(0.08f, 0.09f, 0.11f, 0.92f));
            var bannerRect = bannerGo.GetComponent<RectTransform>();
            AnchorCorner(bannerRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(520f, 46f));
            var bannerTxt = CreateTMP("ChuThongBao", bannerGo.transform, "SINH TỒN 03:00", 18f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            StretchFull(bannerTxt.rectTransform);

            // 4. Góc Dưới-Trái: VirtualJoystick đồng bộ cùng phong cách Dark Basic + 4 mũi tên định hướng
            var joyBaseGo = CreateUIObject("VirtualJoystick", playLayer.transform);
            var joyBaseRect = joyBaseGo.GetComponent<RectTransform>();
            AnchorCorner(joyBaseRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(44f, 44f), new Vector2(212f, 212f));
            var joyBgImg = joyBaseGo.AddComponent<UnityEngine.UI.Image>();
            joyBgImg.sprite = circleBtnSprite;
            joyBgImg.color = ZombieWarPalette.JoystickRing;
            joyBgImg.raycastTarget = true;

            var joyTicksGo = CreateUIObject("MuiTenJoystick", joyBaseGo.transform);
            StretchFull(joyTicksGo.GetComponent<RectTransform>());
            var joyTicksImg = joyTicksGo.AddComponent<UnityEngine.UI.Image>();
            joyTicksImg.sprite = joyTicksSprite != null ? joyTicksSprite : ringSprite;
            joyTicksImg.color = ZombieWarPalette.ControlBorder;
            joyTicksImg.raycastTarget = false;

            var joyKnobGo = CreateUIObject("NumJoystick", joyBaseGo.transform);
            var joyKnobRect = joyKnobGo.GetComponent<RectTransform>();
            joyKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            joyKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            joyKnobRect.pivot = new Vector2(0.5f, 0.5f);
            joyKnobRect.sizeDelta = new Vector2(82f, 82f);
            joyKnobRect.anchoredPosition = Vector2.zero;
            var knobImg = joyKnobGo.AddComponent<UnityEngine.UI.Image>();
            knobImg.sprite = knobSprite != null ? knobSprite : circleSprite;
            knobImg.color = ZombieWarPalette.JoystickKnob;
            knobImg.raycastTarget = false;

            var joyComp = joyBaseGo.AddComponent<VirtualJoystick>();
            joyComp.CauHinh(joyBaseRect, joyKnobRect, 72f);

            // 5. Góc Dưới-Phải: Khung Vũ Khí & Đạn + Nút Nạp Đạn (tách 2 cột trái/phải rõ ràng, không chạm chữ)
            var weaponCardGo = CreateBasicCard("NutDoiSung", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(weaponCardGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-112f, 228f), new Vector2(332f, 90f));
            var weaponCardImg = weaponCardGo.GetComponent<UnityEngine.UI.Image>();
            weaponCardImg.raycastTarget = true;
            var switchBtn = weaponCardGo.AddComponent<UnityEngine.UI.Button>();
            switchBtn.targetGraphic = weaponCardImg;
            ApplyBasicButtonColors(switchBtn);

            if (iconGun != null)
            {
                var gIconGo = CreateUIObject("IconSung", weaponCardGo.transform);
                AnchorCorner(gIconGo.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -15f), new Vector2(30f, 22f));
                var gIconImg = gIconGo.AddComponent<UnityEngine.UI.Image>();
                gIconImg.sprite = iconGun;
                gIconImg.preserveAspect = true;
                gIconImg.color = ZombieWarPalette.TextSecondary;
                gIconImg.raycastTarget = false;
            }

            var gunNameTxt = CreateTMP("TenSung", weaponCardGo.transform, "M4-TACTICAL", 16f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Left);
            gunNameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(gunNameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -14f), new Vector2(148f, 24f));

            var gunCodeTxt = CreateTMP("MaSung", weaponCardGo.transform, "1/2  •  SÚNG TRƯỜNG", 12f, FontStyles.Normal, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Left);
            gunCodeTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(gunCodeTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -45f), new Vector2(180f, 18f));

            var ammoTxt = CreateTMP("ChuDan", weaponCardGo.transform, "30 / 30", 25f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Right);
            ammoTxt.textWrappingMode = TextWrappingModes.NoWrap;
            AnchorCorner(ammoTxt.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 6f), new Vector2(124f, 34f));

            // Thanh tiến độ băng đạn / nạp đạn sát đáy khung súng
            var ammoBarBg = CreatePanel("NenThanhDan", weaponCardGo.transform, rectSprite, new Color(1f, 1f, 1f, 0.12f));
            AnchorCorner(ammoBarBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(304f, 5f));
            var ammoFillGo = CreateUIObject("ThanhNapDanFill", ammoBarBg.transform);
            StretchFull(ammoFillGo.GetComponent<RectTransform>());
            var ammoFillImg = ammoFillGo.AddComponent<UnityEngine.UI.Image>();
            ammoFillImg.sprite = rectSprite;
            ammoFillImg.type = UnityEngine.UI.Image.Type.Filled;
            ammoFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            ammoFillImg.fillAmount = 1f;
            ammoFillImg.color = ZombieWarPalette.TextPrimary;
            ammoFillImg.raycastTarget = false;

            // Nút Nạp đạn đồng bộ ngay cạnh phải khung súng
            var reloadGo = CreateBasicCard("NutNapDan", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(reloadGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 228f), new Vector2(68f, 90f));
            var reloadImg = reloadGo.GetComponent<UnityEngine.UI.Image>();
            reloadImg.raycastTarget = true;
            var reloadBtn = reloadGo.AddComponent<UnityEngine.UI.Button>();
            reloadBtn.targetGraphic = reloadImg;
            ApplyBasicButtonColors(reloadBtn);

            if (iconReload != null)
            {
                var rIconGo = CreateUIObject("IconNapDan", reloadGo.transform);
                AnchorCorner(rIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -15f), new Vector2(34f, 34f));
                var rIconImg = rIconGo.AddComponent<UnityEngine.UI.Image>();
                rIconImg.sprite = iconReload;
                rIconImg.color = ZombieWarPalette.TextPrimary;
                rIconImg.raycastTarget = false;
            }
            var reloadLbl = CreateTMP("ChuNapDan", reloadGo.transform, "NẠP", 13f, FontStyles.Bold, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center);
            AnchorCorner(reloadLbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(60f, 20f));

            // 6. Cụm 3 nút hành động đồng bộ tuyệt đối (BẮN • BOM • CHẠY)
            // 6a. Nút BẮN (lớn nhất, góc dưới phải)
            var fireGo = CreateUIObject("NutBan", playLayer.transform);
            AnchorCorner(fireGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 42f), new Vector2(164f, 164f));
            var fireImg = fireGo.AddComponent<UnityEngine.UI.Image>();
            fireImg.sprite = circleBtnSprite;
            fireImg.color = ZombieWarPalette.FireAccentBg;
            fireImg.raycastTarget = true;

            var fireRingGo = CreateUIObject("VienNutBan", fireGo.transform);
            StretchFull(fireRingGo.GetComponent<RectTransform>());
            var fireRingImg = fireRingGo.AddComponent<UnityEngine.UI.Image>();
            fireRingImg.sprite = ringSprite;
            fireRingImg.color = ZombieWarPalette.FireAccentRing;
            fireRingImg.raycastTarget = false;

            if (iconCrosshair != null)
            {
                var cIconGo = CreateUIObject("IconTamBan", fireGo.transform);
                AnchorCorner(cIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(60f, 60f));
                var cIconImg = cIconGo.AddComponent<UnityEngine.UI.Image>();
                cIconImg.sprite = iconCrosshair;
                cIconImg.color = ZombieWarPalette.TextPrimary;
                cIconImg.raycastTarget = false;
            }
            var fireLabel = CreateTMP("ChuNutBan", fireGo.transform, "BẮN", 18f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(fireLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(120f, 26f));

            var holdFire = fireGo.AddComponent<HoldButton>();
            holdFire.CauHinhMau(fireImg, ZombieWarPalette.FireAccentBg, new Color(0.75f, 0.18f, 0.18f, 0.94f));

            // 6b. Nút NÉM BOM (đồng bộ vòng tròn tối giản + icon lựu đạn + vòng hồi chiêu)
            var bombGo = CreateUIObject("NutNemBom", playLayer.transform);
            AnchorCorner(bombGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-218f, 44f), new Vector2(108f, 108f));
            var bombImg = bombGo.AddComponent<UnityEngine.UI.Image>();
            bombImg.sprite = circleBtnSprite;
            bombImg.color = ZombieWarPalette.ControlFill;
            bombImg.raycastTarget = true;
            var bombBtn = bombGo.AddComponent<UnityEngine.UI.Button>();
            bombBtn.targetGraphic = bombImg;
            ApplyBasicButtonColors(bombBtn);

            var bombRingGo = CreateUIObject("VienNutBom", bombGo.transform);
            StretchFull(bombRingGo.GetComponent<RectTransform>());
            var bombRingImg = bombRingGo.AddComponent<UnityEngine.UI.Image>();
            bombRingImg.sprite = ringSprite;
            bombRingImg.color = ZombieWarPalette.ControlBorder;
            bombRingImg.raycastTarget = false;

            var bombCdGo = CreateUIObject("VongHoiBom", bombGo.transform);
            StretchFull(bombCdGo.GetComponent<RectTransform>());
            var bombCdImg = bombCdGo.AddComponent<UnityEngine.UI.Image>();
            bombCdImg.sprite = circleSprite;
            bombCdImg.type = UnityEngine.UI.Image.Type.Filled;
            bombCdImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            bombCdImg.fillAmount = 0f;
            bombCdImg.color = new Color(0.04f, 0.05f, 0.07f, 0.78f);
            bombCdImg.raycastTarget = false;

            if (iconGrenade != null)
            {
                var bIconGo = CreateUIObject("IconBom", bombGo.transform);
                AnchorCorner(bIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(40f, 40f));
                var bIconImg = bIconGo.AddComponent<UnityEngine.UI.Image>();
                bIconImg.sprite = iconGrenade;
                bIconImg.color = ZombieWarPalette.TextPrimary;
                bIconImg.raycastTarget = false;
            }
            var bombCdTxt = CreateTMP("TrangThaiBom", bombGo.transform, "BOM", 14f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(bombCdTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(92f, 22f));

            // 6c. Nút CHẠY NHANH (HoldButton đồng bộ 100% cùng kiểu dáng & font với BOM và BẮN)
            var sprintGo = CreateUIObject("NutChay", playLayer.transform);
            AnchorCorner(sprintGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-344f, 44f), new Vector2(104f, 104f));
            var sprintImg = sprintGo.AddComponent<UnityEngine.UI.Image>();
            sprintImg.sprite = circleBtnSprite;
            sprintImg.color = ZombieWarPalette.ControlFill;
            sprintImg.raycastTarget = true;

            var sprintRingGo = CreateUIObject("VienNutChay", sprintGo.transform);
            StretchFull(sprintRingGo.GetComponent<RectTransform>());
            var sprintRingImg = sprintRingGo.AddComponent<UnityEngine.UI.Image>();
            sprintRingImg.sprite = ringSprite;
            sprintRingImg.color = ZombieWarPalette.ControlBorder;
            sprintRingImg.raycastTarget = false;

            if (iconSprint != null)
            {
                var sIconGo = CreateUIObject("IconChay", sprintGo.transform);
                AnchorCorner(sIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(38f, 38f));
                var sIconImg = sIconGo.AddComponent<UnityEngine.UI.Image>();
                sIconImg.sprite = iconSprint;
                sIconImg.color = ZombieWarPalette.TextPrimary;
                sIconImg.raycastTarget = false;
            }
            var sprintLbl = CreateTMP("ChuChay", sprintGo.transform, "CHẠY", 14f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(sprintLbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(88f, 22f));

            var holdSprint = sprintGo.AddComponent<HoldButton>();
            holdSprint.CauHinhMau(sprintImg, ZombieWarPalette.ControlFill, new Color(0.24f, 0.28f, 0.34f, 0.92f));

            // ==================== MENU CHÍNH BASIC SẠCH GỌN ====================
            var startPanel = CreateOverlayBackdrop("PanelMenuChinh", safeGo.transform, 0.42f);
            var startCard = CreateBasicCard("KhungMenuChinh", startPanel.transform, panelSprite, new Color(0.08f, 0.09f, 0.11f, 0.92f));
            AnchorCorner(startCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 490f));

            var titleWrap = CreateUIObject("TieuDeMenu", startCard.transform);
            var titleWrapRect = titleWrap.GetComponent<RectTransform>();
            AnchorCorner(titleWrapRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(640f, 92f));

            var titleTxt = CreateTMP("ChuTieuDeChinh", titleWrap.transform, "ZOMBIE SURVIVAL", 46f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(640f, 56f));

            var tagTxt = CreateTMP("PhuDeMenu", titleWrap.transform, $"SINH TỒN 3 PHÚT  •  {levelName}", 16f, FontStyles.Normal, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center);
            AnchorCorner(tagTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(640f, 24f));

            var briefBg = CreatePanel("KhungHuongDan", startCard.transform, panelSprite, new Color(0.03f, 0.04f, 0.05f, 0.64f));
            AnchorCorner(briefBg.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(640f, 70f));
            var subTxt = CreateTMP("MoTaNhiemVu", briefBg.transform,
                "Di chuyển: Joystick / WASD  •  Chạy: Shift / CHẠY  •  Bắn: Space / BẮN\nĐổi súng: [Q]  •  Nạp đạn: [R]  •  Bom: [E]  •  Nhặt hộp cấp cứu để hồi HP",
                15f, FontStyles.Normal, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center);
            StretchFull(subTxt.rectTransform);

            var startPlayBtn = CreateBasicButton("NutBatDauChoi", startCard.transform, panelSprite, "BẮT ĐẦU CHƠI", 22f, FontStyles.Bold, ZombieWarPalette.TextPrimary, new Color(0.08f, 0.09f, 0.11f, 1f));
            AnchorCorner(startPlayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 178f), new Vector2(420f, 62f));

            Color lv1Bg = levelIndex == 1 ? new Color(0.24f, 0.27f, 0.32f, 0.96f) : ZombieWarPalette.PanelBgLight;
            Color lv2Bg = levelIndex == 2 ? new Color(0.24f, 0.27f, 0.32f, 0.96f) : ZombieWarPalette.PanelBgLight;

            var startLv1Btn = CreateBasicButton("NutChonMan1", startCard.transform, panelSprite, "MÀN 1 • TIỀN ĐỒN", 17f, FontStyles.Bold, lv1Bg, ZombieWarPalette.TextPrimary);
            AnchorCorner(startLv1Btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-164f, 102f), new Vector2(312f, 54f));

            var startLv2Btn = CreateBasicButton("NutChonMan2", startCard.transform, panelSprite, "MÀN 2 • PHÁO ĐÀI + BOSS", 17f, FontStyles.Bold, lv2Bg, ZombieWarPalette.TextPrimary);
            AnchorCorner(startLv2Btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(164f, 102f), new Vector2(312f, 54f));

            var audioMenuBtn = CreateBasicButton("NutAmThanhMenu", startCard.transform, panelSprite, "ÂM THANH: BẬT", 16f, FontStyles.Normal, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextSecondary);
            AnchorCorner(audioMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-164f, 36f), new Vector2(312f, 48f));
            var audioMenuTxt = audioMenuBtn.GetComponentInChildren<TextMeshProUGUI>();

            var musicMenuBtn = CreateBasicButton("NutNhacNenMenu", startCard.transform, panelSprite, "NHẠC NỀN: BẬT", 16f, FontStyles.Normal, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextSecondary);
            AnchorCorner(musicMenuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(164f, 36f), new Vector2(312f, 48f));
            var musicMenuTxt = musicMenuBtn.GetComponentInChildren<TextMeshProUGUI>();

            // ==================== MÀN HÌNH TẠM DỪNG ====================
            var pausePanel = CreateOverlayBackdrop("PanelTamDung", safeGo.transform, 0.58f);
            var pauseCard = CreateBasicCard("KhungTamDung", pausePanel.transform, panelSprite, new Color(0.08f, 0.09f, 0.11f, 0.94f));
            AnchorCorner(pauseCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 380f));

            var pauseTitle = CreateTMP("TieuDeTamDung", pauseCard.transform, "TẠM DỪNG", 36f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(pauseTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(440f, 48f));

            var resumeBtn = CreateBasicButton("NutTiepTuc", pauseCard.transform, panelSprite, "TIẾP TỤC", 20f, FontStyles.Bold, ZombieWarPalette.TextPrimary, new Color(0.08f, 0.09f, 0.11f, 1f));
            AnchorCorner(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 186f), new Vector2(360f, 56f));

            var pauseRestartBtn = CreateBasicButton("NutChoiLaiTamDung", pauseCard.transform, panelSprite, "CHƠI LẠI", 18f, FontStyles.Bold, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextPrimary);
            AnchorCorner(pauseRestartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(360f, 52f));

            var pauseAudioBtn = CreateBasicButton("NutAmThanhTamDung", pauseCard.transform, panelSprite, "ÂM THANH: BẬT", 15f, FontStyles.Normal, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextSecondary);
            AnchorCorner(pauseAudioBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-114f, 42f), new Vector2(212f, 48f));
            var pauseAudioTxt = pauseAudioBtn.GetComponentInChildren<TextMeshProUGUI>();

            var pauseMusicBtn = CreateBasicButton("NutNhacTamDung", pauseCard.transform, panelSprite, "NHẠC NỀN: BẬT", 15f, FontStyles.Normal, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextSecondary);
            AnchorCorner(pauseMusicBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(114f, 42f), new Vector2(212f, 48f));
            var pauseMusicTxt = pauseMusicBtn.GetComponentInChildren<TextMeshProUGUI>();
            pausePanel.SetActive(false);

            // ==================== MÀN HÌNH KẾT THÚC (THẮNG / THUA) ====================
            var endPanel = CreateOverlayBackdrop("PanelKetThuc", safeGo.transform, 0.64f);
            var endCard = CreateBasicCard("KhungKetThuc", endPanel.transform, panelSprite, new Color(0.08f, 0.09f, 0.11f, 0.94f));
            AnchorCorner(endCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 340f));

            var endTitleTxt = CreateTMP("TieuDeKetThuc", endCard.transform, "CHIẾN THẮNG", 42f, FontStyles.Bold, ZombieWarPalette.HealthGreen, TextAlignmentOptions.Center);
            AnchorCorner(endTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(600f, 56f));

            var endStatsTxt = CreateTMP("ThongKeKetThuc", endCard.transform, "SINH TỒN 03:00   |   HẠ GỤC 0   |   ĐIỂM 0", 20f, FontStyles.Normal, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center);
            AnchorCorner(endStatsTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(620f, 42f));

            var endRestartBtn = CreateBasicButton("NutChoiLaiKetThuc", endCard.transform, panelSprite, "CHƠI LẠI", 20f, FontStyles.Bold, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextPrimary);
            AnchorCorner(endRestartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 46f), new Vector2(270f, 58f));

            var endNextBtn = CreateBasicButton("NutManKeTiep", endCard.transform, panelSprite, "MÀN TIẾP THEO", 20f, FontStyles.Bold, ZombieWarPalette.TextPrimary, new Color(0.08f, 0.09f, 0.11f, 1f));
            AnchorCorner(endNextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(150f, 46f), new Vector2(270f, 58f));
            endPanel.SetActive(false);

            soldier.GanDieuKhienUI(joyComp, holdFire, holdSprint);

            hudView.GanThamChieuUI(
                hpFillImg, hpTxt, timerTxt, waveTxt, killsTxt, lvLabel, pauseBtn,
                switchBtn, gunNameTxt, gunCodeTxt,
                bombBtn, bombCdImg, bombCdTxt,
                dmgImg, bannerRect, bannerTxt,
                playLayer, startPanel, titleWrapRect,
                startPlayBtn, startLv1Btn, startLv2Btn, audioMenuBtn, audioMenuTxt,
                pausePanel, resumeBtn, pauseRestartBtn, pauseAudioBtn, pauseAudioTxt,
                endPanel, endTitleTxt, endStatsTxt, endRestartBtn, endNextBtn);
            hudView.GanThamChieuNutNhac(musicMenuBtn, musicMenuTxt, pauseMusicBtn, pauseMusicTxt);
            hudView.GanThamChieuDanVaTheLuc(ammoTxt, ammoFillImg, reloadBtn, staFillImg);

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
            img.color = new Color(0.03f, 0.04f, 0.06f, alpha);
            img.raycastTarget = true;
            return go;
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_uiFont != null) tmp.font = _uiFont;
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

        private static UnityEngine.UI.Button CreateBasicButton(string name, Transform parent, Sprite sprite, string label, float fontSize, FontStyles style, Color bgColor, Color textColor)
        {
            var go = CreateBasicCard(name, parent, sprite, bgColor);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            ApplyBasicButtonColors(btn);

            var tmp = CreateTMP("Nhan", go.transform, label, fontSize, style, textColor, TextAlignmentOptions.Center);
            StretchFull(tmp.rectTransform);
            return btn;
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
