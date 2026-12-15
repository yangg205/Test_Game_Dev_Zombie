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
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using Unity.AI.Navigation;

namespace ZombieWar.EditorTools
{
    public static class ZombieWarSceneBuilder
    {
        private const string MilitaryRoot = "Assets/_ExternalAssets/Models/Military_Free/ithappy/Military_Free/Prefabs/";
        private const string Level1Path = "Assets/_Game/Scenes/Level1_MilitaryOutpost.unity";
        private const string Level2Path = "Assets/_Game/Scenes/Level2_HillFortress.unity";

        [MenuItem("ZombieWar/Rebuild All Assets And Scenes")]
        public static void BuildEverything()
        {
            ZombieWarAssetBuilder.BuildAllAssets();
            BuildLevel1Scene();
            BuildLevel2Scene();
            ConfigureBuildSettings();
            EditorSceneManager.OpenScene(Level1Path, OpenSceneMode.Single);
            Debug.Log("[ZombieWarSceneBuilder] Level 1 & Level 2 built, NavMesh baked, BuildSettings updated.");
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Level1Path, true),
                new EditorBuildSettingsScene(Level2Path, true)
            };
        }

        public static void BuildLevel1Scene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndAtmosphere();
            var envRoot = new GameObject("Environment_Level1");
            BuildFlatMilitaryOutpost(envRoot.transform);

            // Bake NavMeshSurface over Environment
            var surface = envRoot.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0; // Humanoid
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            // 4-Direction Zombie Spawn Points (North, South, East, West)
            var spawner = BuildCoreSystemsAndCombat(
                levelIndex: 1,
                levelName: "LEVEL 1 - MILITARY OUTPOST",
                nextLevelScene: "Level2_HillFortress",
                playerSpawnPos: new Vector3(0f, 0.05f, 0f),
                spawnCoords: new[]
                {
                    new Vector3(0f, 0f, 17.5f),   // North
                    new Vector3(0f, 0f, -17.5f),  // South
                    new Vector3(17.5f, 0f, 0f),   // East
                    new Vector3(-17.5f, 0f, 0f),  // West
                    new Vector3(15.5f, 0f, 15.5f),    // NE
                    new Vector3(-15.5f, 0f, -15.5f)   // SW
                },
                enableGiantBoss: false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level1Path);
            Debug.Log($"[ZombieWarSceneBuilder] Saved {Level1Path} (NavMeshData={(surface.navMeshData != null ? "OK" : "NULL")})");
        }

        public static void BuildLevel2Scene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndAtmosphere();
            var envRoot = new GameObject("Environment_Level2");
            BuildSlopedHillFortress(envRoot.transform);

            var surface = envRoot.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0; // Humanoid
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            // Player starts on the elevated central fortress platform (y = 2.65), zombies charge up all 4 ramps + Giant Boss!
            BuildCoreSystemsAndCombat(
                levelIndex: 2,
                levelName: "LEVEL 2 - HILL FORTRESS (BOSS)",
                nextLevelScene: "",
                playerSpawnPos: new Vector3(0f, 2.65f, 0f),
                spawnCoords: new[]
                {
                    new Vector3(0f, 0f, 18.5f),
                    new Vector3(0f, 0f, -18.5f),
                    new Vector3(18.5f, 0f, 0f),
                    new Vector3(-18.5f, 0f, 0f),
                    new Vector3(16.5f, 0f, -16.5f),
                    new Vector3(-16.5f, 0f, 16.5f)
                },
                enableGiantBoss: true);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level2Path);
            Debug.Log($"[ZombieWarSceneBuilder] Saved {Level2Path} (NavMeshData={(surface.navMeshData != null ? "OK" : "NULL")})");
        }

        private static void SetupLightingAndAtmosphere()
        {
            var lightingRoot = new GameObject("Lighting_And_Atmosphere");

            // Directional Dusk Key Light
            var sunGo = new GameObject("Directional_DuskKeyLight");
            sunGo.transform.SetParent(lightingRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(44f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ZombieWarPalette.DuskKeyLight;
            sun.intensity = 1.72f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.68f;

            // Gradient Ambient + Dusk Fog + Custom Skybox (never default gray/sky!)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ZombieWarPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = ZombieWarPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = ZombieWarPalette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ZombieWarPalette.DuskFog;
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 72f;

            var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_DuskSkybox.mat");
            if (skyMat != null)
                RenderSettings.skybox = skyMat;

            // Global URP Post-Processing Volume
            var volGo = new GameObject("Global_URP_Volume");
            volGo.transform.SetParent(lightingRoot.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Game/Settings/ZombieWarVolumeProfile.asset");

            // Tactical Camp Warm Floodlights (give warm/cool contrast across the outpost)
            Vector3[] lampPositions =
            {
                new Vector3(-11f, 5.2f, 11f),
                new Vector3(11f, 5.2f, -11f),
                new Vector3(11f, 5.2f, 11f),
                new Vector3(-11f, 5.2f, -11f)
            };
            for (int i = 0; i < lampPositions.Length; i++)
            {
                var lamp = new GameObject($"CampFloodlight_{i + 1}");
                lamp.transform.SetParent(lightingRoot.transform, false);
                lamp.transform.position = lampPositions[i];
                var pt = lamp.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = ZombieWarPalette.CampLampWarm;
                pt.intensity = 16f;
                pt.range = 18f;
                pt.shadows = LightShadows.None;
            }

            // Ambient Dusk Embers / Dust Motes (makes the battlefield feel alive)
            var motesGo = new GameObject("Ambient_DuskEmbers");
            motesGo.transform.SetParent(lightingRoot.transform, false);
            motesGo.transform.position = new Vector3(0f, 3.5f, 0f);
            var ps = motesGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new Color(1f, 0.65f, 0.28f, 0.65f);
            main.maxParticles = 45;
            var em = ps.emission;
            em.rateOverTime = 8f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 4f, 44f);
            var rend = motesGo.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ParticleAdditive.mat");
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildFlatMilitaryOutpost(Transform parent)
        {
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ArenaGround.mat");
            var padMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_CommandPad.mat");
            var stripeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_HazardStripe.mat");

            // Main flat ground (64m x 64m)
            CreateBox(parent, "ArenaGround", new Vector3(0f, -0.5f, 0f), new Vector3(64f, 1f, 64f), groundMat, true);

            // Central Tactical Helipad / Command Pad
            CreateBox(parent, "CentralCommandPad", new Vector3(0f, 0.01f, 0f), new Vector3(13f, 0.04f, 13f), padMat, false);
            CreateBox(parent, "PadBorder_N", new Vector3(0f, 0.035f, 6.4f), new Vector3(13f, 0.02f, 0.25f), stripeMat, false);
            CreateBox(parent, "PadBorder_S", new Vector3(0f, 0.035f, -6.4f), new Vector3(13f, 0.02f, 0.25f), stripeMat, false);
            CreateBox(parent, "PadBorder_E", new Vector3(6.4f, 0.035f, 0f), new Vector3(0.25f, 0.02f, 13f), stripeMat, false);
            CreateBox(parent, "PadBorder_W", new Vector3(-6.4f, 0.035f, 0f), new Vector3(0.25f, 0.02f, 13f), stripeMat, false);

            // Invisible Perimeter Colliders (keep player inside 27.5m arena while allowing zombies to enter from 24.5m lanes)
            CreateInvisibleBoundary(parent, new Vector3(0f, 2f, 28.5f), new Vector3(58f, 4f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(0f, 2f, -28.5f), new Vector3(58f, 4f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(28.5f, 2f, 0f), new Vector3(1f, 4f, 58f));
            CreateInvisibleBoundary(parent, new Vector3(-28.5f, 2f, 0f), new Vector3(1f, 4f, 58f));

            // --- Tactical Cover Obstacles (Level 1 flat arena with navigable cover lanes!) ---
            // Low barriers flanking the central pad (clear wide passages so zombies never get stuck)
            PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(0f, 0f, 10.5f), 0f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(0f, 0f, -10.5f), 180f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(10.5f, 0f, 0f), 90f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(-10.5f, 0f, 0f), -90f, true);

            // Corner military vehicles & supply crates (distinct landmarks in each quadrant)
            PlaceMilitaryProp(parent, "Vehicles/Hummer_003.prefab", new Vector3(-11.5f, 0f, 11.5f), 135f, true);
            PlaceMilitaryProp(parent, "Vehicles/Generator_004.prefab", new Vector3(12f, 0f, 10f), -45f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_022.prefab", new Vector3(11.5f, 0f, -10.5f), 20f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_005.prefab", new Vector3(13.2f, 0f, -10.2f), 5f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrel_005.prefab", new Vector3(10.4f, 0f, -11.4f), 0f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_006.prefab", new Vector3(-11.5f, 0f, -11f), 45f, true);
            PlaceMilitaryProp(parent, "Decorations/Tires_001.prefab", new Vector3(-8.5f, 0f, 12.2f), 0f, true);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", new Vector3(7.8f, 0f, 14.5f), 25f, true);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", new Vector3(-7.8f, 0f, -14.5f), 15f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_003.prefab", new Vector3(-14.5f, 0f, 4.5f), 85f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrel_005.prefab", new Vector3(14.5f, 0f, -4.5f), 0f, true);

            // Outer Perimeter Military Base Landmarks (Tents, Watchtowers, Radiostation, Tank, Helicopter)
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", new Vector3(-22f, 0f, 22f), 45f, true);
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", new Vector3(22f, 0f, -22f), -135f, true);
            PlaceMilitaryProp(parent, "Buildings/Tent_002.prefab", new Vector3(21f, 0f, 14f), -90f, true);
            PlaceMilitaryProp(parent, "Buildings/Tent_010.prefab", new Vector3(-21f, 0f, -13f), 90f, true);
            PlaceMilitaryProp(parent, "Buildings/Radiostation_001.prefab", new Vector3(-15f, 0f, 22f), 0f, true);
            PlaceMilitaryProp(parent, "Vehicles/Tank_006.prefab", new Vector3(17f, 0f, -21f), -40f, true);
            PlaceMilitaryProp(parent, "Vehicles/Helicopter_001.prefab", new Vector3(-20f, 0f, 15.5f), 55f, true);

            // Perimeter Barricades framing the 4 zombie approach gates (leaving 10m wide open entry corridors N/S/E/W)
            float[] gateSides = { -16f, -9.5f, 9.5f, 16f };
            foreach (float x in gateSides)
            {
                PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(x, 0f, 27f), 0f, true);
                PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(x, 0f, -27f), 180f, true);
                PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(27f, 0f, x), 90f, true);
                PlaceMilitaryProp(parent, "Decorations/Barrier_007.prefab", new Vector3(-27f, 0f, x), -90f, true);
            }

            // Desert/Outpost foliage accents (no collider needed)
            PlaceMilitaryProp(parent, "Decorations/Grass_008.prefab", new Vector3(16f, 0f, 6f), 15f, false);
            PlaceMilitaryProp(parent, "Decorations/Grass_003.prefab", new Vector3(-16f, 0f, -5f), 40f, false);
            PlaceMilitaryProp(parent, "Decorations/Cactus_002.prefab", new Vector3(18f, 0f, 23f), 0f, false);
            PlaceMilitaryProp(parent, "Decorations/Cactus_001.prefab", new Vector3(-18f, 0f, -23f), 0f, false);
        }

        private static void BuildSlopedHillFortress(Transform parent)
        {
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ArenaGround.mat");
            var padMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_CommandPad.mat");
            var rampMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_RampSteel.mat");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_FortWall.mat");
            var stripeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_HazardStripe.mat");

            // Outer lower battlefield floor (66m x 66m)
            CreateBox(parent, "LowerGround", new Vector3(0f, -0.5f, 0f), new Vector3(66f, 1f, 66f), groundMat, true);

            // Elevated Central Citadel Platform (16m x 16m, top surface at y = 2.6m)
            CreateBox(parent, "UpperCitadelBase", new Vector3(0f, 1.3f, 0f), new Vector3(16f, 2.6f, 16f), wallMat, true);
            CreateBox(parent, "UpperCitadelFloor", new Vector3(0f, 2.58f, 0f), new Vector3(15.6f, 0.08f, 15.6f), padMat, false);

            // 4 Wide Walkable Sloped Ramps (~21 degrees — well under Humanoid 45 deg NavMesh slope & 50 deg CC slope!)
            // Rise = 2.6m, Run = 6.8m -> angle = atan(2.6/6.8) = 20.9 deg, length = 7.28m
            BuildRamp(parent, "Ramp_North", new Vector3(0f, 1.25f, 11.2f), Quaternion.Euler(20.9f, 0f, 0f), new Vector3(5.6f, 0.35f, 7.5f), rampMat);
            BuildRamp(parent, "Ramp_South", new Vector3(0f, 1.25f, -11.2f), Quaternion.Euler(-20.9f, 0f, 0f), new Vector3(5.6f, 0.35f, 7.5f), rampMat);
            BuildRamp(parent, "Ramp_East", new Vector3(11.2f, 1.25f, 0f), Quaternion.Euler(0f, 0f, -20.9f), new Vector3(7.5f, 0.35f, 5.6f), rampMat);
            BuildRamp(parent, "Ramp_West", new Vector3(-11.2f, 1.25f, 0f), Quaternion.Euler(0f, 0f, 20.9f), new Vector3(7.5f, 0.35f, 5.6f), rampMat);

            // Corner hazard trims & upper cover crates on the fortress
            CreateBox(parent, "RampMarker_N", new Vector3(0f, 2.63f, 7.7f), new Vector3(5.6f, 0.03f, 0.35f), stripeMat, false);
            CreateBox(parent, "RampMarker_S", new Vector3(0f, 2.63f, -7.7f), new Vector3(5.6f, 0.03f, 0.35f), stripeMat, false);
            CreateBox(parent, "RampMarker_E", new Vector3(7.7f, 2.63f, 0f), new Vector3(0.35f, 0.03f, 5.6f), stripeMat, false);
            CreateBox(parent, "RampMarker_W", new Vector3(-7.7f, 2.63f, 0f), new Vector3(0.35f, 0.03f, 5.6f), stripeMat, false);

            // Low parapet corners on top of the fortress (leave ramps 100% open!)
            PlaceMilitaryProp(parent, "Decorations/Barrier_004.prefab", new Vector3(6.2f, 2.6f, 6.2f), 45f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_004.prefab", new Vector3(-6.2f, 2.6f, 6.2f), -45f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_004.prefab", new Vector3(6.2f, 2.6f, -6.2f), 135f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrier_004.prefab", new Vector3(-6.2f, 2.6f, -6.2f), -135f, true);
            PlaceMilitaryProp(parent, "Decorations/Box_005.prefab", new Vector3(-5.2f, 2.6f, 5.2f), 0f, true);
            PlaceMilitaryProp(parent, "Decorations/Barrel_005.prefab", new Vector3(5.3f, 2.6f, -5.3f), 0f, true);

            // Lower perimeter military base props
            CreateInvisibleBoundary(parent, new Vector3(0f, 2f, 29.5f), new Vector3(60f, 4f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(0f, 2f, -29.5f), new Vector3(60f, 4f, 1f));
            CreateInvisibleBoundary(parent, new Vector3(29.5f, 2f, 0f), new Vector3(1f, 4f, 60f));
            CreateInvisibleBoundary(parent, new Vector3(-29.5f, 2f, 0f), new Vector3(1f, 4f, 60f));

            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", new Vector3(-20f, 0f, 20f), 45f, true);
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", new Vector3(20f, 0f, 20f), -45f, true);
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", new Vector3(-20f, 0f, -20f), 135f, true);
            PlaceMilitaryProp(parent, "Buildings/Tower_003.prefab", new Vector3(20f, 0f, -20f), -135f, true);
            PlaceMilitaryProp(parent, "Vehicles/Tank_006.prefab", new Vector3(17f, 0f, -15f), -35f, true);
            PlaceMilitaryProp(parent, "Vehicles/Hummer_003.prefab", new Vector3(-16f, 0f, 14f), 125f, true);
            PlaceMilitaryProp(parent, "Buildings/Tent_002.prefab", new Vector3(-19f, 0f, -10f), 90f, true);
            PlaceMilitaryProp(parent, "Buildings/Radiostation_001.prefab", new Vector3(19f, 0f, 11f), -90f, true);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", new Vector3(14f, 0f, 14f), 25f, true);
            PlaceMilitaryProp(parent, "Decorations/Hedgehog_001.prefab", new Vector3(-14f, 0f, -14f), 60f, true);
        }

        private static void BuildRamp(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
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
            var go = new GameObject("BoundaryWall");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void PlaceMilitaryProp(Transform parent, string relativePrefabPath, Vector3 pos, float yawDeg, bool addColliderAndNavCut)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MilitaryRoot + relativePrefabPath);
            if (prefab == null) return;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            if (addColliderAndNavCut && inst.GetComponentInChildren<Collider>() == null)
            {
                // Fit one crisp world-aligned BoxCollider from child renderers so physics & NavMesh bake cleanly!
                var rends = inst.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds worldB = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) worldB.Encapsulate(rends[i].bounds);

                    var bc = inst.AddComponent<BoxCollider>();
                    bc.center = inst.transform.InverseTransformPoint(worldB.center);
                    Vector3 s = worldB.size;
                    bc.size = new Vector3(Mathf.Max(0.4f, s.x * 0.92f), Mathf.Max(0.4f, s.y), Mathf.Max(0.4f, s.z * 0.92f));

                    // Mark as NotWalkable for NavMeshSurface bake so zombies path cleanly AROUND obstacles instead of climbing onto crates!
                    var mod = inst.AddComponent<NavMeshModifier>();
                    mod.overrideArea = true;
                    mod.area = 1; // Not Walkable
                    mod.applyToChildren = true;
                }
            }
        }

        private static ZombieSpawner BuildCoreSystemsAndCombat(
            int levelIndex,
            string levelName,
            string nextLevelScene,
            Vector3 playerSpawnPos,
            Vector3[] spawnCoords,
            bool enableGiantBoss)
        {
            // 1. Managers Root (GameLoop, SoundManager, PooledVFXManager)
            var managers = new GameObject("GameSystems");

            var loop = managers.AddComponent<GameLoop>();
            loop.ConfigureLevel(levelIndex, levelName, 180f, nextLevelScene);

            var sound = managers.AddComponent<SoundManager>();
            sound.AssignClips(
                rifle: LoadClips(
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/AssaultRifles/AutoGun_1p_01.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/AssaultRifles/AutoGun_1p_02.wav"),
                shotgun: LoadClips(
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_1p_01.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_1p_02.wav",
                    "Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Shotguns/JackHammer_1p_03.wav"),
                switchGun: AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Pistols/Pistol_ClipIn_05.wav"),
                bombMain: AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/SniperRifles/AntiMaterialRifle_1p_01.wav"),
                bombSub: AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_ExternalAssets/Audio/Post_Apocalypse_Guns_Demo/PostApocalypseGunsDemo/Z-Extrem/HeavyLaserLauncher1.wav"),
                growls: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Growl/zombie_growl_010.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Growl/zombie_growl_023.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Moan/zombie_moan_001.wav"),
                attacks: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Aggressive/zombie_agressive_039.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Aggressive/zombie_agressive_044.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Hiss/zombie_hiss_010.wav"),
                deaths: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Death/zombie_death_004.wav",
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Death/zombie_death_010.wav"),
                hits: LoadClips(
                    "Assets/_ExternalAssets/Audio/Zombie_Voice_Audio_Pack_Free/Tybug Studios/Zombie Voice Pack - Free/Zombie Grunt/zombie_grunt_006.wav"));

            var vfxMgr = managers.AddComponent<PooledVFXManager>();
            vfxMgr.AssignPrefabs(
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_MuzzleFlash.prefab"),
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_BulletImpact.prefab"),
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_ZombieBlood.prefab"),
                AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Game/Prefabs/VFX/VFX_BombExplosion.prefab"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_BulletTracer.mat"));

            // 2. Player Soldier Instance
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Soldier_Player.prefab");
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.transform.position = playerSpawnPos;
            var soldier = playerGo.GetComponent<SoldierController>();

            // 3. Cinemachine Top-Down Follow Camera Rig (Requirement #1!)
            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            var cam = mainCamGo.AddComponent<Camera>();
            cam.fieldOfView = 48f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 140f;
            cam.clearFlags = CameraClearFlags.Skybox;
            mainCamGo.AddComponent<AudioListener>();
            var urpCam = mainCamGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            mainCamGo.AddComponent<CinemachineBrain>();
            mainCamGo.transform.position = playerSpawnPos + new Vector3(0f, 14.0f, -10.5f);
            mainCamGo.transform.LookAt(playerSpawnPos + Vector3.up * 0.8f);

            var cmCamGo = new GameObject("CM_TopDownCam");
            var cmCam = cmCamGo.AddComponent<CinemachineCamera>();
            cmCam.Follow = playerGo.transform;
            cmCam.LookAt = playerGo.transform;
            cmCam.Lens.FieldOfView = 48f;

            var follow = cmCamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 14.0f, -10.5f);
            follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = new Vector3(0.45f, 0.55f, 0.45f);

            var rotComp = cmCamGo.AddComponent<CinemachineRotationComposer>();
            rotComp.TargetOffset = new Vector3(0f, 0.85f, 0f);
            rotComp.Damping = new Vector2(0.35f, 0.35f);

            cmCamGo.AddComponent<CinemachineImpulseListener>();

            // 4. Zombie Spawner (4 cardinal sides + escalating intensity)
            var spawnerGo = new GameObject("ZombieSpawner");
            var spawner = spawnerGo.AddComponent<ZombieSpawner>();
            var pts = new Transform[spawnCoords.Length];
            for (int i = 0; i < spawnCoords.Length; i++)
            {
                var pt = new GameObject($"SpawnPoint_{i + 1}");
                pt.transform.SetParent(spawnerGo.transform, false);
                pt.transform.position = spawnCoords[i];
                pts[i] = pt.transform;
            }
            spawner.Configure(
                AssetDatabase.LoadAssetAtPath<ZombieAI>("Assets/_Game/Prefabs/Enemies/Zombie_Normal.prefab"),
                AssetDatabase.LoadAssetAtPath<ZombieAI>("Assets/_Game/Prefabs/Enemies/Zombie_Runner.prefab"),
                AssetDatabase.LoadAssetAtPath<ZombieAI>("Assets/_Game/Prefabs/Enemies/Zombie_GiantBoss.prefab"),
                pts,
                enableGiantBoss);

            // 5. EventSystem (InputSystemUIInputModule — required since activeInputHandler == 1!)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 6. Multi-Resolution Tactical uGUI HUD + Virtual Joystick
            BuildMultiResolutionHUD(soldier, spawner, levelName);

            return spawner;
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

        private static void BuildMultiResolutionHUD(SoldierController soldier, ZombieSpawner spawner, string levelName)
        {
            var rectSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Rect.png");
            var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_RoundedPanel.png");
            var circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Circle.png");
            var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Ring.png");
            var vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/UI/Sprites/UI_Vignette.png");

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
            var hudCtrl = canvasGo.AddComponent<GameHUDController>();

            // Damage Red Vignette (full-screen edge overlay, non-raycast!)
            var dmgGo = CreateUIObject("DamageVignette", canvasGo.transform);
            StretchFull(dmgGo.GetComponent<RectTransform>());
            var dmgImg = dmgGo.AddComponent<UnityEngine.UI.Image>();
            dmgImg.sprite = vignetteSprite;
            dmgImg.color = new Color(ZombieWarPalette.DamageVignette.r, ZombieWarPalette.DamageVignette.g, ZombieWarPalette.DamageVignette.b, 0f);
            dmgImg.raycastTarget = false;

            // SafeArea Root (adapts cleanly to phone notches / multi-resolution!)
            var safeGo = CreateUIObject("SafeAreaRoot", canvasGo.transform);
            StretchFull(safeGo.GetComponent<RectTransform>());
            safeGo.AddComponent<SafeAreaFitter>();

            // --- PLAY HUD LAYER ---
            var playLayer = CreateUIObject("PlayHUDLayer", safeGo.transform);
            StretchFull(playLayer.GetComponent<RectTransform>());

            // 1. TOP-LEFT: Soldier HP Bar + Level Tag
            var hpCard = CreatePanel("HealthCard", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(hpCard.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -32f), new Vector2(440f, 112f));

            var lvLabel = CreateTMP("LevelLabel", hpCard.transform, levelName, 17f, FontStyles.Bold, ZombieWarPalette.AccentAmber, TextAlignmentOptions.Left);
            AnchorCorner(lvLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(400f, 24f));

            var hpBarBg = CreatePanel("HealthBarBg", hpCard.transform, rectSprite, ZombieWarPalette.PanelBgLight);
            AnchorCorner(hpBarBg.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(400f, 36f));

            var hpFillGo = CreateUIObject("HealthFill", hpBarBg.transform);
            StretchFull(hpFillGo.GetComponent<RectTransform>());
            var hpFillImg = hpFillGo.AddComponent<UnityEngine.UI.Image>();
            hpFillImg.sprite = rectSprite;
            hpFillImg.type = UnityEngine.UI.Image.Type.Filled;
            hpFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            hpFillImg.fillAmount = 1f;
            hpFillImg.color = ZombieWarPalette.HealthGreen;
            hpFillImg.raycastTarget = false;

            var hpTxt = CreateTMP("HealthText", hpBarBg.transform, "100 / 100", 22f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            StretchFull(hpTxt.rectTransform);

            // 2. TOP-CENTER: 3-Minute Survival Countdown + Wave Counter
            var timerCard = CreatePanel("TimerCard", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(timerCard.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(290f, 112f));

            var timerTxt = CreateTMP("TimerText", timerCard.transform, "03:00", 48f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(timerTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(260f, 58f));

            var waveTxt = CreateTMP("WaveText", timerCard.transform, "WAVE 1/6", 20f, FontStyles.Bold, ZombieWarPalette.AccentAmber, TextAlignmentOptions.Center);
            AnchorCorner(waveTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(260f, 28f));

            // 3. TOP-RIGHT: Kills & Score + Pause Button
            var scoreCard = CreatePanel("ScoreCard", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(scoreCard.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-124f, -32f), new Vector2(300f, 76f));

            var killsTxt = CreateTMP("KillsText", scoreCard.transform, "KILLS 0  •  0", 24f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            StretchFull(killsTxt.rectTransform);

            var pauseBtn = CreateTacticalButton("PauseButton", playLayer.transform, panelSprite, "II", 28f, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextPrimary);
            AnchorCorner(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -32f), new Vector2(76f, 76f));

            // 4. WAVE / BOSS ALERT BANNER (Upper-center below timer)
            var bannerGo = CreatePanel("WaveBanner", playLayer.transform, panelSprite, ZombieWarPalette.PanelBg);
            var bannerRect = bannerGo.GetComponent<RectTransform>();
            AnchorCorner(bannerRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(560f, 64f));
            var bannerTxt = CreateTMP("BannerText", bannerGo.transform, "WAVE 1 — SURVIVE!", 28f, FontStyles.Bold, ZombieWarPalette.AccentAmber, TextAlignmentOptions.Center);
            StretchFull(bannerTxt.rectTransform);

            // 5. BOTTOM-LEFT: Virtual Joystick (Multi-touch mobile control!)
            var joyBaseGo = CreateUIObject("VirtualJoystick", playLayer.transform);
            var joyBaseRect = joyBaseGo.GetComponent<RectTransform>();
            AnchorCorner(joyBaseRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(72f, 68f), new Vector2(240f, 240f));
            var joyRingImg = joyBaseGo.AddComponent<UnityEngine.UI.Image>();
            joyRingImg.sprite = ringSprite;
            joyRingImg.color = ZombieWarPalette.JoystickRing;
            joyRingImg.raycastTarget = true;

            var joyKnobGo = CreateUIObject("JoystickKnob", joyBaseGo.transform);
            var joyKnobRect = joyKnobGo.GetComponent<RectTransform>();
            joyKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            joyKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            joyKnobRect.pivot = new Vector2(0.5f, 0.5f);
            joyKnobRect.sizeDelta = new Vector2(96f, 96f);
            joyKnobRect.anchoredPosition = Vector2.zero;
            var knobImg = joyKnobGo.AddComponent<UnityEngine.UI.Image>();
            knobImg.sprite = circleSprite;
            knobImg.color = ZombieWarPalette.JoystickKnob;
            knobImg.raycastTarget = false;

            var joyComp = joyBaseGo.AddComponent<VirtualJoystick>();
            joyComp.Configure(joyBaseRect, joyKnobRect, 80f);

            // 6. BOTTOM-RIGHT: FIRE (HoldButton) + BOMB (Radial Cooldown) + SWITCH GUN Button
            // Big FIRE button
            var fireGo = CreateUIObject("FireButton", playLayer.transform);
            AnchorCorner(fireGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-64f, 68f), new Vector2(204f, 204f));
            var fireImg = fireGo.AddComponent<UnityEngine.UI.Image>();
            fireImg.sprite = circleSprite;
            fireImg.color = new Color(0.86f, 0.24f, 0.16f, 0.90f);
            fireImg.raycastTarget = true;
            var fireOutline = CreateUIObject("FireRing", fireGo.transform);
            StretchFull(fireOutline.GetComponent<RectTransform>());
            var fireRingImg = fireOutline.AddComponent<UnityEngine.UI.Image>();
            fireRingImg.sprite = ringSprite;
            fireRingImg.color = ZombieWarPalette.AccentAmber;
            fireRingImg.raycastTarget = false;
            var fireLabel = CreateTMP("FireLabel", fireGo.transform, "FIRE", 36f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            StretchFull(fireLabel.rectTransform);
            var holdFire = fireGo.AddComponent<HoldButton>();

            // BOMB button (to the left of FIRE)
            var bombGo = CreateUIObject("BombButton", playLayer.transform);
            AnchorCorner(bombGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-296f, 76f), new Vector2(142f, 142f));
            var bombImg = bombGo.AddComponent<UnityEngine.UI.Image>();
            bombImg.sprite = circleSprite;
            bombImg.color = new Color(0.88f, 0.52f, 0.08f, 0.92f);
            var bombBtn = bombGo.AddComponent<UnityEngine.UI.Button>();
            bombBtn.targetGraphic = bombImg;

            var bombCdGo = CreateUIObject("BombCooldownFill", bombGo.transform);
            StretchFull(bombCdGo.GetComponent<RectTransform>());
            var bombCdImg = bombCdGo.AddComponent<UnityEngine.UI.Image>();
            bombCdImg.sprite = circleSprite;
            bombCdImg.type = UnityEngine.UI.Image.Type.Filled;
            bombCdImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            bombCdImg.fillAmount = 0f;
            bombCdImg.color = new Color(0.05f, 0.07f, 0.10f, 0.78f);
            bombCdImg.raycastTarget = false;

            var bombTitle = CreateTMP("BombTitle", bombGo.transform, "BOMB", 24f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(bombTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(128f, 34f));

            var bombCdTxt = CreateTMP("BombStatus", bombGo.transform, "READY", 18f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(bombCdTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(128f, 28f));

            // SWITCH GUN button (above FIRE / BOMB)
            var switchGo = CreatePanel("SwitchGunButton", playLayer.transform, panelSprite, ZombieWarPalette.PanelBgLight);
            AnchorCorner(switchGo.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-64f, 296f), new Vector2(310f, 92f));
            switchGo.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var switchBtn = switchGo.AddComponent<UnityEngine.UI.Button>();
            switchBtn.targetGraphic = switchGo.GetComponent<UnityEngine.UI.Image>();

            var gunCodeTxt = CreateTMP("GunCode", switchGo.transform, "[1/2] RIFLE  •  SWITCH", 16f, FontStyles.Bold, ZombieWarPalette.AccentCyan, TextAlignmentOptions.Left);
            AnchorCorner(gunCodeTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(276f, 24f));

            var gunNameTxt = CreateTMP("GunName", switchGo.transform, "M4-TACTICAL", 28f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Left);
            AnchorCorner(gunNameTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 14f), new Vector2(276f, 38f));

            // --- START / TITLE OVERLAY ---
            var startPanel = CreateOverlayBackdrop("StartPanel", safeGo.transform);
            var startCard = CreatePanel("StartCard", startPanel.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(startCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 470f));

            var titleTxt = CreateTMP("Title", startCard.transform, "ZOMBIE WAR", 62f, FontStyles.Bold, ZombieWarPalette.AccentAmber, TextAlignmentOptions.Center);
            AnchorCorner(titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 74f));

            var subTxt = CreateTMP("Brief", startCard.transform,
                $"{levelName}\nSurvive 03:00 against zombie hordes from all 4 sides.\nJoystick / WASD: Move  •  FIRE / Space  •  Gun [Q]  •  Bomb [E]",
                21f, FontStyles.Normal, ZombieWarPalette.TextSecondary, TextAlignmentOptions.Center);
            AnchorCorner(subTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(700f, 110f));

            var startPlayBtn = CreateTacticalButton("StartPlayButton", startCard.transform, panelSprite, "DEPLOY & FIGHT", 32f, ZombieWarPalette.AccentAmber, ZombieWarPalette.PanelBg);
            AnchorCorner(startPlayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(360f, 84f));

            var startLv1Btn = CreateTacticalButton("SelectLevel1Button", startCard.transform, panelSprite, "LEVEL 1: OUTPOST", 20f, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextPrimary);
            AnchorCorner(startLv1Btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-175f, 36f), new Vector2(310f, 64f));

            var startLv2Btn = CreateTacticalButton("SelectLevel2Button", startCard.transform, panelSprite, "LEVEL 2: SLOPES + BOSS", 20f, ZombieWarPalette.PanelBgLight, ZombieWarPalette.AccentCyan);
            AnchorCorner(startLv2Btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(175f, 36f), new Vector2(310f, 64f));

            // --- PAUSE OVERLAY ---
            var pausePanel = CreateOverlayBackdrop("PausePanel", safeGo.transform);
            var pauseCard = CreatePanel("PauseCard", pausePanel.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(pauseCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 340f));
            var pauseTitle = CreateTMP("PauseTitle", pauseCard.transform, "PAUSED", 48f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(pauseTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(460f, 60f));

            var resumeBtn = CreateTacticalButton("ResumeButton", pauseCard.transform, panelSprite, "RESUME", 28f, ZombieWarPalette.HealthGreen, ZombieWarPalette.PanelBg);
            AnchorCorner(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(320f, 72f));

            var pauseRestartBtn = CreateTacticalButton("PauseRestartButton", pauseCard.transform, panelSprite, "RESTART LEVEL", 24f, ZombieWarPalette.PanelBgLight, ZombieWarPalette.TextPrimary);
            AnchorCorner(pauseRestartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(320f, 68f));
            pausePanel.SetActive(false);

            // --- END (WIN / LOSE) OVERLAY ---
            var endPanel = CreateOverlayBackdrop("EndPanel", safeGo.transform);
            var endCard = CreatePanel("EndCard", endPanel.transform, panelSprite, ZombieWarPalette.PanelBg);
            AnchorCorner(endCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 390f));

            var endTitleTxt = CreateTMP("EndTitle", endCard.transform, "SECTOR CLEARED!", 54f, FontStyles.Bold, ZombieWarPalette.HealthGreen, TextAlignmentOptions.Center);
            AnchorCorner(endTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(680f, 72f));

            var endStatsTxt = CreateTMP("EndStats", endCard.transform, "SURVIVED: 03:00  |  KILLS: 0  |  SCORE: 0", 26f, FontStyles.Bold, ZombieWarPalette.TextPrimary, TextAlignmentOptions.Center);
            AnchorCorner(endStatsTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(680f, 54f));

            var endRestartBtn = CreateTacticalButton("EndRestartButton", endCard.transform, panelSprite, "PLAY AGAIN", 26f, ZombieWarPalette.AccentAmber, ZombieWarPalette.PanelBg);
            AnchorCorner(endRestartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-175f, 44f), new Vector2(310f, 76f));

            var endNextBtn = CreateTacticalButton("EndNextLevelButton", endCard.transform, panelSprite, "NEXT LEVEL →", 26f, ZombieWarPalette.HealthGreen, ZombieWarPalette.PanelBg);
            AnchorCorner(endNextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(175f, 44f), new Vector2(310f, 76f));
            endPanel.SetActive(false);

            // Wire SoldierController runtime references (VirtualJoystick + HoldFire)
            var so = new SerializedObject(soldier);
            so.FindProperty("joystick").objectReferenceValue = joyComp;
            so.FindProperty("fireButton").objectReferenceValue = holdFire;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire GameHUDController references
            hudCtrl.AssignReferences(
                soldier, spawner,
                hpFillImg, hpTxt, timerTxt, waveTxt, killsTxt, lvLabel, pauseBtn,
                switchBtn, gunNameTxt, gunCodeTxt,
                bombBtn, bombCdImg, bombCdTxt,
                dmgImg, bannerRect, bannerTxt,
                playLayer,
                startPanel, startPlayBtn, startLv1Btn, startLv2Btn,
                pausePanel, resumeBtn, pauseRestartBtn,
                endPanel, endTitleTxt, endStatsTxt, endRestartBtn, endNextBtn);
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

        private static GameObject CreateOverlayBackdrop(string name, Transform parent)
        {
            var go = CreateUIObject(name, parent);
            StretchFull(go.GetComponent<RectTransform>());
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.03f, 0.04f, 0.06f, 0.72f);
            img.raycastTarget = true;
            return go;
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateTacticalButton(string name, Transform parent, Sprite sprite, string label, float fontSize, Color bgColor, Color textColor)
        {
            var go = CreatePanel(name, parent, sprite, bgColor);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            btn.colors = cb;

            var tmp = CreateTMP("Label", go.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchFull(tmp.rectTransform);
            return btn;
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
