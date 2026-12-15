using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;

namespace ZombieWar.EditorTools
{
    public static class ZombieWarAssetBuilder
    {
        public const string GameRoot = "Assets/_Game";

        public static void BuildAllAssets()
        {
            EnsureFolders();
            GenerateSpritesAndTextures();
            EnsureLocomotionClipsLoop();
            CreateMaterials();
            CreateVolumeProfile();
            CreateAnimators();
            CreateVFXPrefabs();
            CreateWeaponsAndBomb();
            CreateZombiePrefabs();
            CreatePlayerPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ZombieWarAssetBuilder] All assets built cleanly.");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Game/UI/Sprites",
                "Assets/_Game/Materials/Textures",
                "Assets/_Game/Animators",
                "Assets/_Game/Data",
                "Assets/_Game/Settings",
                "Assets/_Game/Prefabs/Player",
                "Assets/_Game/Prefabs/Enemies",
                "Assets/_Game/Prefabs/Weapons",
                "Assets/_Game/Prefabs/VFX",
                "Assets/_Game/Scenes"
            };
            foreach (var folder in folders)
            {
                string[] parts = folder.Split('/');
                string cur = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = cur + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(cur, parts[i]);
                    cur = next;
                }
            }
        }

        private static void GenerateSpritesAndTextures()
        {
            // 1. UI_Rect (32x32 crisp solid white for Image.Type.Filled)
            WritePng("Assets/_Game/UI/Sprites/UI_Rect.png", CreateSolidTex(32, 32, Color.white), true, Vector4.zero);

            // 2. UI_RoundedPanel (64x64 rounded tactical card with subtle border, 9-sliced)
            WritePng("Assets/_Game/UI/Sprites/UI_RoundedPanel.png", CreateRoundedPanelTex(64, 12, 2), true, new Vector4(16, 16, 16, 16));

            // 3. UI_Circle (128x128 smooth anti-aliased disc)
            WritePng("Assets/_Game/UI/Sprites/UI_Circle.png", CreateCircleTex(128, false), true, Vector4.zero);

            // 4. UI_Ring (128x128 smooth anti-aliased ring for Virtual Joystick base)
            WritePng("Assets/_Game/UI/Sprites/UI_Ring.png", CreateCircleTex(128, true), true, Vector4.zero);

            // 5. UI_Vignette (256x256 radial damage vignette)
            WritePng("Assets/_Game/UI/Sprites/UI_Vignette.png", CreateVignetteTex(256), true, Vector4.zero);

            // 6. VFX_SoftGlow (128x128 radial soft glow for URP particles)
            WritePng("Assets/_Game/Materials/Textures/VFX_SoftGlow.png", CreateSoftGlowTex(128), false, Vector4.zero);

            // 7. Tex_AsphaltTactical (512x512 subtle weathered tactical concrete grid)
            WritePng("Assets/_Game/Materials/Textures/Tex_AsphaltTactical.png", CreateAsphaltGridTex(512), false, Vector4.zero);

            AssetDatabase.Refresh();
        }

        private static void WritePng(string assetPath, Texture2D tex, bool asSprite, Vector4 border)
        {
            string fullPath = Path.GetFullPath(assetPath);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = !asSprite;
                if (asSprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spriteBorder = border;
                    importer.filterMode = FilterMode.Bilinear;
                }
                else
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.wrapMode = assetPath.Contains("Asphalt") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                }
                importer.SaveAndReimport();
            }
        }

        private static Texture2D CreateSolidTex(int w, int h, Color c)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRoundedPanelTex(int size, int radius, int borderWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * 0.5f;
            float inner = half - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - inner);
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - inner);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    bool isBorder = dist > radius - borderWidth - 0.5f;
                    Color col = isBorder ? new Color(1f, 1f, 1f, alpha) : new Color(0.82f, 0.85f, 0.90f, alpha);
                    px[y * size + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCircleTex(int size, bool ringOnly)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            float outerR = c - 3f;
            float innerR = outerR - 8f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    float alpha;
                    if (ringOnly)
                    {
                        float outerA = Mathf.Clamp01(outerR - d + 0.5f);
                        float innerA = Mathf.Clamp01(d - innerR + 0.5f);
                        float fillBg = Mathf.Clamp01(outerR - d) * 0.22f;
                        alpha = Mathf.Max(fillBg, outerA * innerA);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(outerR - d + 0.5f);
                    }
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateVignetteTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ny = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.SmoothStep(0.42f, 1.15f, r);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSoftGlowTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateAsphaltGridTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            var rng = new System.Random(42);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)(rng.NextDouble() * 0.08 - 0.04);
                    bool seam = (x % 128 < 3) || (y % 128 < 3);
                    float v = seam ? 0.68f : 0.86f + n;
                    px[y * size + x] = new Color(v, v * 0.98f, v * 0.94f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static void EnsureLocomotionClipsLoop()
        {
            string[] loopFbx =
            {
                "Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Stand--Idle.anim.fbx",
                "Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Walk_N.anim.fbx",
                "Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Run_N.anim.fbx",
                "Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Run_S.anim.fbx",
                "Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_idle.FBX",
                "Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_run.FBX",
                "Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_shoot.FBX"
            };

            foreach (var p in loopFbx)
            {
                var importer = AssetImporter.GetAtPath(p) as ModelImporter;
                if (importer == null) continue;
                var clips = importer.clipAnimations;
                if (clips == null || clips.Length == 0)
                    clips = importer.defaultClipAnimations;

                bool changed = false;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (!clips[i].loopTime)
                    {
                        clips[i].loopTime = true;
                        changed = true;
                    }
                }
                if (changed)
                {
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }
        }

        private static void CreateMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader dissolveShader = Shader.Find("ZombieWar/URP/ZombieDissolveLit");
            Texture2D asphaltTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_AsphaltTactical.png");
            Texture2D softGlow = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/VFX_SoftGlow.png");

            // Environment Materials
            var groundMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_ArenaGround.mat", urpLit);
            groundMat.SetColor("_BaseColor", ZombieWarPalette.GroundAsphalt);
            groundMat.SetTexture("_BaseMap", asphaltTex);
            groundMat.SetTextureScale("_BaseMap", new Vector2(18f, 18f));
            groundMat.SetFloat("_Smoothness", 0.14f);
            EditorUtility.SetDirty(groundMat);

            var padMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_CommandPad.mat", urpLit);
            padMat.SetColor("_BaseColor", ZombieWarPalette.GroundConcrete);
            padMat.SetTexture("_BaseMap", asphaltTex);
            padMat.SetTextureScale("_BaseMap", new Vector2(5f, 5f));
            padMat.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(padMat);

            var rampMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_RampSteel.mat", urpLit);
            rampMat.SetColor("_BaseColor", ZombieWarPalette.RampSteel);
            rampMat.SetTexture("_BaseMap", asphaltTex);
            rampMat.SetTextureScale("_BaseMap", new Vector2(3f, 5f));
            rampMat.SetFloat("_Metallic", 0.35f);
            rampMat.SetFloat("_Smoothness", 0.38f);
            EditorUtility.SetDirty(rampMat);

            var stripeMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_HazardStripe.mat", urpLit);
            stripeMat.SetColor("_BaseColor", ZombieWarPalette.AccentAmber);
            stripeMat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(stripeMat);

            var wallMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_FortWall.mat", urpLit);
            wallMat.SetColor("_BaseColor", ZombieWarPalette.FortOlive);
            wallMat.SetFloat("_Smoothness", 0.22f);
            EditorUtility.SetDirty(wallMat);

            // Dusk Skybox Material (never use default skybox!)
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var skyMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_DuskSkybox.mat", skyShader);
                if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", ZombieWarPalette.SkyZenith);
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", ZombieWarPalette.AmbientGround);
                if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 1.35f);
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 0.85f);
                if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.03f);
                EditorUtility.SetDirty(skyMat);
            }

            // Weapon & Bomb Materials
            var gunDark = CreateOrLoadMat("Assets/_Game/Materials/Mat_GunMetal.mat", urpLit);
            gunDark.SetColor("_BaseColor", ZombieWarPalette.GunMetalDark);
            gunDark.SetFloat("_Metallic", 0.72f);
            gunDark.SetFloat("_Smoothness", 0.55f);
            EditorUtility.SetDirty(gunDark);

            var gunOlive = CreateOrLoadMat("Assets/_Game/Materials/Mat_GunOlive.mat", urpLit);
            gunOlive.SetColor("_BaseColor", ZombieWarPalette.GunPolymerOlive);
            gunOlive.SetFloat("_Metallic", 0.15f);
            gunOlive.SetFloat("_Smoothness", 0.32f);
            EditorUtility.SetDirty(gunOlive);

            var gunSteel = CreateOrLoadMat("Assets/_Game/Materials/Mat_GunSteel.mat", urpLit);
            gunSteel.SetColor("_BaseColor", ZombieWarPalette.GunAccentSteel);
            gunSteel.SetFloat("_Metallic", 0.85f);
            gunSteel.SetFloat("_Smoothness", 0.62f);
            EditorUtility.SetDirty(gunSteel);

            var opticGlow = CreateOrLoadMat("Assets/_Game/Materials/Mat_OpticGlow.mat", urpUnlit);
            opticGlow.SetColor("_BaseColor", ZombieWarPalette.AccentCyan * 2.2f);
            EditorUtility.SetDirty(opticGlow);

            var amberGlow = CreateOrLoadMat("Assets/_Game/Materials/Mat_AmberGlow.mat", urpUnlit);
            amberGlow.SetColor("_BaseColor", ZombieWarPalette.MuzzleAmberHDR);
            EditorUtility.SetDirty(amberGlow);

            var grenadeBody = CreateOrLoadMat("Assets/_Game/Materials/Mat_GrenadeBody.mat", urpLit);
            grenadeBody.SetColor("_BaseColor", ZombieWarPalette.GrenadeBody);
            grenadeBody.SetFloat("_Metallic", 0.35f);
            grenadeBody.SetFloat("_Smoothness", 0.42f);
            EditorUtility.SetDirty(grenadeBody);

            var grenadeRing = CreateOrLoadMat("Assets/_Game/Materials/Mat_GrenadeRing.mat", urpLit);
            grenadeRing.SetColor("_BaseColor", ZombieWarPalette.DangerRed);
            grenadeRing.EnableKeyword("_EMISSION");
            grenadeRing.SetColor("_EmissionColor", ZombieWarPalette.GrenadeRingHDR);
            EditorUtility.SetDirty(grenadeRing);

            // Particle Materials (URP Transparent & Additive — explicit Surface Type = Transparent!)
            var partAdd = CreateOrLoadMat("Assets/_Game/Materials/Mat_ParticleAdditive.mat", urpParticle);
            ConfigureUrpParticleMat(partAdd, softGlow, true);

            var partAlpha = CreateOrLoadMat("Assets/_Game/Materials/Mat_ParticleAlpha.mat", urpParticle);
            ConfigureUrpParticleMat(partAlpha, softGlow, false);

            var tracerMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_BulletTracer.mat", urpParticle);
            ConfigureUrpParticleMat(tracerMat, softGlow, true);

            // Custom URP Dissolve Zombie Materials
            if (dissolveShader != null)
            {
                // 1. Zombie 1
                var z1Mat = CreateOrLoadMat("Assets/_Game/Materials/Mat_Zombie1_Dissolve.mat", dissolveShader);
                z1Mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Models/Zombie_1/ArtStore3D/Zombie/Texture/Zombie_BaseMap.png"));
                z1Mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Models/Zombie_1/ArtStore3D/Zombie/Texture/Zombie_Normal.png"));
                z1Mat.SetColor("_BaseColor", Color.white);
                z1Mat.SetFloat("_Smoothness", 0.25f);
                z1Mat.SetColor("_HitColor", ZombieWarPalette.HitFlashHDR);
                z1Mat.SetColor("_EdgeColor", ZombieWarPalette.DissolveEdgeHDR);
                z1Mat.SetFloat("_DissolveScale", 11f);
                z1Mat.SetFloat("_EdgeWidth", 0.09f);
                EditorUtility.SetDirty(z1Mat);

                // 2. Shirtless Zombie Body (Normal Runner)
                var sbMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_ShirtlessBody_Dissolve.mat", dissolveShader);
                sbMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Textures/ZombieBB_Body_AlbedoTransparency.png"));
                sbMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Textures/ZombieBB_Body_Normal.png"));
                sbMat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Textures/ZombieBB_Body_Emission_V3 1.png"));
                sbMat.SetColor("_EmissionColor", new Color(2.2f, 0.85f, 0.2f, 1f));
                sbMat.SetColor("_BaseColor", Color.white);
                sbMat.SetFloat("_Smoothness", 0.28f);
                sbMat.SetColor("_HitColor", ZombieWarPalette.HitFlashHDR);
                sbMat.SetColor("_EdgeColor", ZombieWarPalette.DissolveEdgeHDR);
                sbMat.SetFloat("_DissolveScale", 12f);
                EditorUtility.SetDirty(sbMat);

                // 3. Shirtless Zombie Clothes
                var scMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_ShirtlessClothes_Dissolve.mat", dissolveShader);
                scMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Textures/ZombieBB_Clothes_AlbedoTransparency.png"));
                scMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Textures/ZombieBB_Clothes_Normal.png"));
                scMat.SetColor("_BaseColor", Color.white);
                scMat.SetFloat("_Smoothness", 0.2f);
                scMat.SetColor("_HitColor", ZombieWarPalette.HitFlashHDR);
                scMat.SetColor("_EdgeColor", ZombieWarPalette.DissolveEdgeHDR);
                scMat.SetFloat("_DissolveScale", 12f);
                EditorUtility.SetDirty(scMat);

                // 4. Giant Boss Body (Darker menacing tint + intense crimson eyes!)
                var bossMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_GiantBossBody_Dissolve.mat", dissolveShader);
                bossMat.CopyPropertiesFromMaterial(sbMat);
                bossMat.SetColor("_BaseColor", new Color(0.88f, 0.72f, 0.70f, 1f));
                bossMat.SetColor("_EmissionColor", new Color(4.0f, 0.25f, 0.15f, 1f));
                bossMat.SetColor("_EdgeColor", new Color(4.2f, 0.35f, 0.12f, 1f));
                bossMat.SetFloat("_DissolveScale", 7.5f);
                EditorUtility.SetDirty(bossMat);
            }
        }

        private static void ConfigureUrpParticleMat(Material mat, Texture2D tex, bool additive)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", additive ? 2f : 0f); // 2 = Additive, 0 = Alpha
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive)
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            else
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
        }

        private static Material CreateOrLoadMat(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static void CreateVolumeProfile()
        {
            string profilePath = "Assets/_Game/Settings/ZombieWarVolumeProfile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (existing != null)
                AssetDatabase.DeleteAsset(profilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);

            var tonemap = AddPersistentOverride<Tonemapping>(profile);
            tonemap.mode.Override(TonemappingMode.ACES);

            var bloom = AddPersistentOverride<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.38f);
            bloom.scatter.Override(0.65f);

            var vignette = AddPersistentOverride<Vignette>(profile);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.35f);
            vignette.color.Override(ZombieWarPalette.SkyZenith);

            var colorAdj = AddPersistentOverride<ColorAdjustments>(profile);
            colorAdj.postExposure.Override(0.12f);
            colorAdj.contrast.Override(7f);
            colorAdj.saturation.Override(8f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static T AddPersistentOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var comp = profile.Add<T>(true);
            comp.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
            return comp;
        }

        private static AnimationClip LoadFirstClip(string fbxPath)
        {
            var objs = AssetDatabase.LoadAllAssetRepresentationsAtPath(fbxPath);
            foreach (var o in objs)
            {
                if (o is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
            return null;
        }

        private static void CreateAnimators()
        {
            // 1. UpperBody AvatarMask (separates running legs on Base Layer from upper-body aiming/shooting on Layer 1)
            string maskPath = "Assets/_Game/Animators/UpperBodyMask.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, maskPath);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);

            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);
            EditorUtility.SetDirty(mask);

            // Load Humanoid clips
            var idleClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Stand--Idle.anim.fbx");
            var walkClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Walk_N.anim.fbx");
            var runNClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Run_N.anim.fbx");
            var runSClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Run_S.anim.fbx");
            var combatIdleClip = LoadFirstClip("Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_idle.FBX");
            var combatRunClip = LoadFirstClip("Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_run.FBX");
            var combatShootClip = LoadFirstClip("Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_shoot.FBX");

            // 2. SoldierAnimator.controller (2D Blend Tree Base Layer + UpperBody Combat Layer!)
            string soldierCtrlPath = "Assets/_Game/Animators/SoldierAnimator.controller";
            if (File.Exists(Path.GetFullPath(soldierCtrlPath)))
                AssetDatabase.DeleteAsset(soldierCtrlPath);

            var soldierCtrl = AnimatorController.CreateAnimatorControllerAtPath(soldierCtrlPath);
            soldierCtrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            soldierCtrl.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            soldierCtrl.AddParameter("IsShooting", AnimatorControllerParameterType.Bool);
            soldierCtrl.AddParameter("Fire", AnimatorControllerParameterType.Trigger);

            // Base Layer: 2D Freeform Cartesian Blend Tree (MoveZ, Speed)
            var baseSm = soldierCtrl.layers[0].stateMachine;
            var locoState = soldierCtrl.CreateBlendTreeInController("LocomotionBlendTree", out BlendTree soldierTree, 0);
            soldierTree.blendType = BlendTreeType.FreeformCartesian2D;
            soldierTree.blendParameter = "MoveZ";
            soldierTree.blendParameterY = "Speed";
            soldierTree.AddChild(idleClip != null ? idleClip : combatIdleClip, new Vector2(0f, 0f));
            soldierTree.AddChild(walkClip != null ? walkClip : combatRunClip, new Vector2(0.45f, 0.45f));
            soldierTree.AddChild(combatRunClip != null ? combatRunClip : runNClip, new Vector2(1f, 1f));
            soldierTree.AddChild(runNClip != null ? runNClip : combatRunClip, new Vector2(0f, 1f));
            soldierTree.AddChild(runSClip != null ? runSClip : runNClip, new Vector2(-1f, 1f));
            baseSm.defaultState = locoState;

            // Layer 1: UpperBody Combat Layer (separate from running!)
            var upperLayer = new AnimatorControllerLayer
            {
                name = "UpperBodyCombat",
                avatarMask = mask,
                defaultWeight = 1f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = new AnimatorStateMachine { name = "UpperBodyCombat", hideFlags = HideFlags.HideInHierarchy }
            };
            AssetDatabase.AddObjectToAsset(upperLayer.stateMachine, soldierCtrl);
            soldierCtrl.AddLayer(upperLayer);

            var aimState = upperLayer.stateMachine.AddState("CombatAim");
            aimState.motion = combatIdleClip != null ? combatIdleClip : idleClip;
            var shootState = upperLayer.stateMachine.AddState("CombatShoot");
            shootState.motion = combatShootClip != null ? combatShootClip : combatIdleClip;
            shootState.speed = 1.65f;
            upperLayer.stateMachine.defaultState = aimState;

            var toShoot = aimState.AddTransition(shootState);
            toShoot.AddCondition(AnimatorConditionMode.If, 0f, "IsShooting");
            toShoot.hasExitTime = false;
            toShoot.duration = 0.06f;

            var toAim = shootState.AddTransition(aimState);
            toAim.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsShooting");
            toAim.hasExitTime = false;
            toAim.duration = 0.14f;

            EditorUtility.SetDirty(soldierCtrl);

            // 3. Procedural Humanoid Zombie Upper-Body Clips (Arms outstretched lurch + Attack swipe)
            var zombieReachClip = CreateZombieReachClip("Assets/_Game/Animators/Zombie_Reach.anim");
            var zombieAttackClip = CreateZombieAttackClip("Assets/_Game/Animators/Zombie_AttackSwipe.anim");

            // 4. ZombieAnimator.controller (1D Blend Tree + UpperBody Zombie Lurch/Attack Layer)
            string zombieCtrlPath = "Assets/_Game/Animators/ZombieAnimator.controller";
            if (File.Exists(Path.GetFullPath(zombieCtrlPath)))
                AssetDatabase.DeleteAsset(zombieCtrlPath);

            var zombieCtrl = AnimatorController.CreateAnimatorControllerAtPath(zombieCtrlPath);
            zombieCtrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            zombieCtrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            var zBaseSm = zombieCtrl.layers[0].stateMachine;
            var zLocoState = zombieCtrl.CreateBlendTreeInController("ZombieLocomotion", out BlendTree zTree, 0);
            zTree.blendType = BlendTreeType.Simple1D;
            zTree.blendParameter = "Speed";
            zTree.AddChild(idleClip, 0f);
            zTree.AddChild(walkClip, 0.45f);
            zTree.AddChild(runNClip, 1.0f);
            zBaseSm.defaultState = zLocoState;

            var zUpper = new AnimatorControllerLayer
            {
                name = "ZombieUpperBody",
                avatarMask = mask,
                defaultWeight = 0.88f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = new AnimatorStateMachine { name = "ZombieUpperBody", hideFlags = HideFlags.HideInHierarchy }
            };
            AssetDatabase.AddObjectToAsset(zUpper.stateMachine, zombieCtrl);
            zombieCtrl.AddLayer(zUpper);

            var reachState = zUpper.stateMachine.AddState("ZombieReach");
            reachState.motion = zombieReachClip;
            var atkState = zUpper.stateMachine.AddState("ZombieAttack");
            atkState.motion = zombieAttackClip;
            zUpper.stateMachine.defaultState = reachState;

            var toAtk = reachState.AddTransition(atkState);
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            toAtk.hasExitTime = false;
            toAtk.duration = 0.08f;

            var backReach = atkState.AddTransition(reachState);
            backReach.hasExitTime = true;
            backReach.exitTime = 0.88f;
            backReach.duration = 0.14f;

            EditorUtility.SetDirty(zombieCtrl);
        }

        private static AnimationClip CreateZombieReachClip(string path)
        {
            if (File.Exists(Path.GetFullPath(path)))
                AssetDatabase.DeleteAsset(path);

            var clip = new AnimationClip { name = "Zombie_Reach" };
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            // Menacing hunch + arms reaching straight FORWARD toward the Soldier (negative Front-Back = forward!)
            clip.SetCurve("", typeof(Animator), "Spine Front-Back", new AnimationCurve(
                new Keyframe(0f, -0.22f), new Keyframe(0.5f, -0.30f), new Keyframe(1f, -0.22f)));
            clip.SetCurve("", typeof(Animator), "Chest Front-Back", new AnimationCurve(
                new Keyframe(0f, -0.18f), new Keyframe(0.5f, -0.24f), new Keyframe(1f, -0.18f)));
            clip.SetCurve("", typeof(Animator), "Left Arm Down-Up", new AnimationCurve(
                new Keyframe(0f, -0.22f), new Keyframe(0.5f, -0.14f), new Keyframe(1f, -0.22f)));
            clip.SetCurve("", typeof(Animator), "Right Arm Down-Up", new AnimationCurve(
                new Keyframe(0f, -0.16f), new Keyframe(0.5f, -0.24f), new Keyframe(1f, -0.16f)));
            clip.SetCurve("", typeof(Animator), "Left Arm Front-Back", new AnimationCurve(
                new Keyframe(0f, -0.78f), new Keyframe(0.5f, -0.88f), new Keyframe(1f, -0.78f)));
            clip.SetCurve("", typeof(Animator), "Right Arm Front-Back", new AnimationCurve(
                new Keyframe(0f, -0.84f), new Keyframe(0.5f, -0.74f), new Keyframe(1f, -0.84f)));
            clip.SetCurve("", typeof(Animator), "Left Forearm Stretch", AnimationCurve.Constant(0f, 1f, 0.72f));
            clip.SetCurve("", typeof(Animator), "Right Forearm Stretch", AnimationCurve.Constant(0f, 1f, 0.72f));

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AnimationClip CreateZombieAttackClip(string path)
        {
            if (File.Exists(Path.GetFullPath(path)))
                AssetDatabase.DeleteAsset(path);

            var clip = new AnimationClip { name = "Zombie_AttackSwipe" };
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            // Dramatic wind-up -> double-arm forward claw slam -> recover (0.55s)
            clip.SetCurve("", typeof(Animator), "Spine Front-Back", new AnimationCurve(
                new Keyframe(0f, -0.20f), new Keyframe(0.18f, 0.12f), new Keyframe(0.35f, -0.52f), new Keyframe(0.55f, -0.22f)));
            clip.SetCurve("", typeof(Animator), "Left Arm Down-Up", new AnimationCurve(
                new Keyframe(0f, -0.20f), new Keyframe(0.18f, 0.55f), new Keyframe(0.35f, -0.45f), new Keyframe(0.55f, -0.20f)));
            clip.SetCurve("", typeof(Animator), "Right Arm Down-Up", new AnimationCurve(
                new Keyframe(0f, -0.18f), new Keyframe(0.18f, 0.60f), new Keyframe(0.35f, -0.45f), new Keyframe(0.55f, -0.18f)));
            clip.SetCurve("", typeof(Animator), "Left Arm Front-Back", new AnimationCurve(
                new Keyframe(0f, -0.78f), new Keyframe(0.18f, -0.35f), new Keyframe(0.35f, -0.95f), new Keyframe(0.55f, -0.78f)));
            clip.SetCurve("", typeof(Animator), "Right Arm Front-Back", new AnimationCurve(
                new Keyframe(0f, -0.82f), new Keyframe(0.18f, -0.35f), new Keyframe(0.35f, -0.95f), new Keyframe(0.55f, -0.82f)));

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void CreateVFXPrefabs()
        {
            var addMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ParticleAdditive.mat");
            var alphaMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ParticleAlpha.mat");

            // 1. Muzzle Flash
            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_MuzzleFlash.prefab", root =>
            {
                var ps = ConfigureBasePS(root, 0.18f, 0.08f, 0.14f, 1.5f, 3.5f, 0.35f, 0.65f, ZombieWarPalette.MuzzleAmberHDR, addMat, 10);
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 22f;
                shape.radius = 0.06f;
                AddSizeFade(ps);
                AddColorFade(ps, ZombieWarPalette.MuzzleAmberHDR, new Color(1f, 0.4f, 0.05f, 0f));

                // Muzzle light pulse
                var lightGo = new GameObject("FlashLight");
                lightGo.transform.SetParent(root.transform, false);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = ZombieWarPalette.CampLampWarm;
                l.intensity = 4.5f;
                l.range = 6.5f;
                l.shadows = LightShadows.None;
            });

            // 2. Bullet Impact Sparks
            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_BulletImpact.prefab", root =>
            {
                var ps = ConfigureBasePS(root, 0.35f, 0.14f, 0.30f, 3.0f, 7.0f, 0.16f, 0.32f, ZombieWarPalette.MuzzleAmberHDR, addMat, 14);
                var main = ps.main;
                main.gravityModifier = 0.8f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 0.12f;
                AddSizeFade(ps);
                AddColorFade(ps, ZombieWarPalette.TracerGoldHDR, new Color(0.9f, 0.25f, 0.05f, 0f));
            });

            // 3. Zombie Blood Hit Splatter
            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_ZombieBlood.prefab", root =>
            {
                var ps = ConfigureBasePS(root, 0.45f, 0.22f, 0.42f, 2.2f, 5.5f, 0.22f, 0.48f, ZombieWarPalette.BloodCrimson, alphaMat, 16);
                var main = ps.main;
                main.gravityModifier = 1.1f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 38f;
                shape.radius = 0.12f;
                AddSizeFade(ps);
                AddColorFade(ps, ZombieWarPalette.BloodCrimson, new Color(0.32f, 0.03f, 0.03f, 0f));
            });

            // 4. Multi-layered Bomb Explosion (Crisp Fiery Orange Core + Dark Smoke + Sharp Embers + Shockwave)
            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_BombExplosion.prefab", root =>
            {
                // Layer 1: Fiery Orange-Red Fireball Core (controlled count & HDR so it stays fiery orange, not neon yellow)
                var core = ConfigureBasePS(root, 0.9f, 0.24f, 0.46f, 1.4f, 4.2f, 0.85f, 1.65f, ZombieWarPalette.ExplosionCoreHDR, addMat, 14);
                var coreShape = core.shape;
                coreShape.shapeType = ParticleSystemShapeType.Sphere;
                coreShape.radius = 0.45f;
                AddSizeFade(core);
                AddColorFade(core, ZombieWarPalette.ExplosionCoreHDR, new Color(0.65f, 0.08f, 0.01f, 0f));

                // Layer 2: Rising Dark Smoke Plume
                var smokeGo = new GameObject("SmokePlume");
                smokeGo.transform.SetParent(root.transform, false);
                var smoke = ConfigureBasePS(smokeGo, 1.5f, 0.65f, 1.30f, 1.2f, 3.6f, 1.2f, 2.5f, ZombieWarPalette.SmokeDark, alphaMat, 20);
                var sMain = smoke.main;
                sMain.gravityModifier = -0.35f;
                var sShape = smoke.shape;
                sShape.shapeType = ParticleSystemShapeType.Sphere;
                sShape.radius = 0.9f;
                AddSizeGrowThenFade(smoke);
                AddColorFade(smoke, new Color(0.16f, 0.15f, 0.17f, 0.88f), new Color(0.10f, 0.10f, 0.12f, 0f));

                // Layer 3: Fast Glowing Debris Sparks
                var sparkGo = new GameObject("ExplosionSparks");
                sparkGo.transform.SetParent(root.transform, false);
                var sparks = ConfigureBasePS(sparkGo, 1.0f, 0.32f, 0.70f, 7f, 15f, 0.12f, 0.26f, ZombieWarPalette.TracerGoldHDR, addMat, 42);
                var spMain = sparks.main;
                spMain.gravityModifier = 1.5f;
                var spShape = sparks.shape;
                spShape.shapeType = ParticleSystemShapeType.Hemisphere;
                spShape.radius = 0.55f;
                AddSizeFade(sparks);
                AddColorFade(sparks, ZombieWarPalette.MuzzleAmberHDR, new Color(0.85f, 0.18f, 0.02f, 0f));

                // Layer 4: Ground Shockwave Ring
                var ringGo = new GameObject("ShockwaveRing");
                ringGo.transform.SetParent(root.transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                var ring = ConfigureBasePS(ringGo, 0.45f, 0.24f, 0.32f, 8.5f, 11.5f, 0.30f, 0.55f, ZombieWarPalette.ExplosionCoreHDR, addMat, 24);
                var rShape = ring.shape;
                rShape.shapeType = ParticleSystemShapeType.Circle;
                rShape.radius = 0.45f;
                rShape.rotation = new Vector3(90f, 0f, 0f);
                AddSizeFade(ring);
                AddColorFade(ring, ZombieWarPalette.ExplosionCoreHDR, new Color(0.8f, 0.2f, 0.02f, 0f));
            });
        }

        private static void SaveVfxPrefab(string path, System.Action<GameObject> build)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            build(go);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        private static ParticleSystem ConfigureBasePS(
            GameObject go, float duration, float lifeMin, float lifeMax,
            float speedMin, float speedMax, float sizeMin, float sizeMax,
            Color startColor, Material mat, short burstCount)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = startColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
        }

        private static void AddSizeFade(ParticleSystem ps)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.7f, 0.55f), new Keyframe(1f, 0f)));
        }

        private static void AddSizeGrowThenFade(ParticleSystem ps)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.4f), new Keyframe(0.35f, 1.3f), new Keyframe(1f, 0.1f)));
        }

        private static void AddColorFade(ParticleSystem ps, Color start, Color end)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(start.a, 0f), new GradientAlphaKey(end.a, 1f) });
            col.color = g;
        }

        private static void CreateWeaponsAndBomb()
        {
            var gunDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GunMetal.mat");
            var gunOlive = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GunOlive.mat");
            var gunSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GunSteel.mat");
            var opticGlow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_OpticGlow.mat");
            var amberGlow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_AmberGlow.mat");

            // Weapon 1: M4-Tactical Assault Rifle Prefab
            var arGo = new GameObject("Weapon_M4Tactical");
            AddPart(arGo, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.08f), new Vector3(0.08f, 0.11f, 0.42f), gunDark);
            AddPart(arGo, "Handguard", PrimitiveType.Cube, new Vector3(0f, 0.01f, 0.36f), new Vector3(0.075f, 0.085f, 0.28f), gunOlive);
            AddPart(arGo, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0.56f), new Vector3(0.03f, 0.16f, 0.03f), gunSteel, Quaternion.Euler(90f, 0f, 0f));
            AddPart(arGo, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.01f, -0.22f), new Vector3(0.06f, 0.12f, 0.24f), gunOlive);
            AddPart(arGo, "Magazine", PrimitiveType.Cube, new Vector3(0f, -0.11f, 0.14f), new Vector3(0.045f, 0.18f, 0.08f), gunDark, Quaternion.Euler(14f, 0f, 0f));
            AddPart(arGo, "Optic", PrimitiveType.Cube, new Vector3(0f, 0.085f, 0.06f), new Vector3(0.05f, 0.055f, 0.14f), gunDark);
            AddPart(arGo, "OpticLens", PrimitiveType.Cube, new Vector3(0f, 0.085f, 0.132f), new Vector3(0.032f, 0.032f, 0.01f), opticGlow);
            var arMuzzle = new GameObject("MuzzlePoint");
            arMuzzle.transform.SetParent(arGo.transform, false);
            arMuzzle.transform.localPosition = new Vector3(0f, 0.015f, 0.74f);
            var arPrefab = PrefabUtility.SaveAsPrefabAsset(arGo, "Assets/_Game/Prefabs/Weapons/Weapon_M4Tactical.prefab");
            Object.DestroyImmediate(arGo);

            // Weapon 2: JackHammer Heavy Combat Shotgun Prefab (distinct silhouette & amber stripe!)
            var sgGo = new GameObject("Weapon_JackHammer");
            AddPart(sgGo, "HeavyBody", PrimitiveType.Cube, new Vector3(0f, 0f, 0.12f), new Vector3(0.11f, 0.14f, 0.52f), gunDark);
            AddPart(sgGo, "HazardStripe", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.28f), new Vector3(0.115f, 0.03f, 0.22f), amberGlow);
            AddPart(sgGo, "BarrelTop", PrimitiveType.Cylinder, new Vector3(0f, 0.035f, 0.50f), new Vector3(0.048f, 0.22f, 0.048f), gunSteel, Quaternion.Euler(90f, 0f, 0f));
            AddPart(sgGo, "BarrelBottom", PrimitiveType.Cylinder, new Vector3(0f, -0.025f, 0.45f), new Vector3(0.042f, 0.18f, 0.042f), gunOlive, Quaternion.Euler(90f, 0f, 0f));
            AddPart(sgGo, "DrumMag", PrimitiveType.Cylinder, new Vector3(0f, -0.09f, 0.06f), new Vector3(0.16f, 0.05f, 0.16f), gunDark, Quaternion.Euler(0f, 0f, 90f));
            AddPart(sgGo, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.01f, -0.22f), new Vector3(0.08f, 0.13f, 0.20f), gunDark);
            var sgMuzzle = new GameObject("MuzzlePoint");
            sgMuzzle.transform.SetParent(sgGo.transform, false);
            sgMuzzle.transform.localPosition = new Vector3(0f, 0.03f, 0.74f);
            var sgPrefab = PrefabUtility.SaveAsPrefabAsset(sgGo, "Assets/_Game/Prefabs/Weapons/Weapon_JackHammer.prefab");
            Object.DestroyImmediate(sgGo);

            // Weapon Config Assets
            var arCfg = CreateOrLoadAsset<WeaponConfig>("Assets/_Game/Data/Weapon_M4Tactical.asset");
            arCfg.weaponName = "M4-TACTICAL";
            arCfg.shortCode = "RIFLE";
            arCfg.audioIndex = 0;
            arCfg.damage = 28f;
            arCfg.fireRate = 8.5f;
            arCfg.pelletsPerShot = 1;
            arCfg.spreadAngle = 2.2f;
            arCfg.range = 34f;
            arCfg.knockbackForce = 3.2f;
            arCfg.recoilKickBack = 0.07f;
            arCfg.recoilPitchDegrees = 4.2f;
            arCfg.cameraShakeAmplitude = 0.13f;
            arCfg.muzzleScale = 0.9f;
            arCfg.tracerWidth = 0.055f;
            arCfg.explosiveRounds = false;
            arCfg.explosiveRadius = 0f;
            arCfg.modelPrefab = arPrefab;
            EditorUtility.SetDirty(arCfg);

            var sgCfg = CreateOrLoadAsset<WeaponConfig>("Assets/_Game/Data/Weapon_JackHammer.asset");
            sgCfg.weaponName = "JACKHAMMER";
            sgCfg.shortCode = "EXPLOSIVE SG";
            sgCfg.audioIndex = 1;
            sgCfg.damage = 24f;
            sgCfg.fireRate = 1.65f;
            sgCfg.pelletsPerShot = 6;
            sgCfg.spreadAngle = 11.5f;
            sgCfg.range = 24f;
            sgCfg.knockbackForce = 7.5f;
            sgCfg.recoilKickBack = 0.16f;
            sgCfg.recoilPitchDegrees = 11f;
            sgCfg.cameraShakeAmplitude = 0.34f;
            sgCfg.muzzleScale = 1.55f;
            sgCfg.tracerWidth = 0.085f;
            sgCfg.explosiveRounds = true;
            sgCfg.explosiveRadius = 2.6f;
            sgCfg.modelPrefab = sgPrefab;
            EditorUtility.SetDirty(sgCfg);

            // Bomb Prefab (Frag Grenade with Physics Bounce + Trail + Cinemachine Impulse)
            var bombMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GrenadeBody.mat");
            var ringMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GrenadeRing.mat");
            var tracerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_BulletTracer.mat");

            var physMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Game/Data/PM_GrenadeBounce.physicMaterial");
            if (physMat == null)
            {
                physMat = new PhysicsMaterial("PM_GrenadeBounce") { bounciness = 0.42f, dynamicFriction = 0.55f, staticFriction = 0.55f };
                AssetDatabase.CreateAsset(physMat, "Assets/_Game/Data/PM_GrenadeBounce.physicMaterial");
            }

            var bombGo = new GameObject("Bomb_FragGrenade");
            var rb = bombGo.AddComponent<Rigidbody>();
            rb.mass = 1.2f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            var sc = bombGo.AddComponent<SphereCollider>();
            sc.radius = 0.24f;
            sc.sharedMaterial = physMat;

            AddPart(bombGo, "Body", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f), bombMat);
            AddPart(bombGo, "Cap", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.14f, 0.08f, 0.14f), gunSteel);
            AddPart(bombGo, "FuseRing", PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(0.40f, 0.045f, 0.40f), ringMat);

            var trail = bombGo.AddComponent<TrailRenderer>();
            trail.time = 0.32f;
            trail.startWidth = 0.18f;
            trail.endWidth = 0.02f;
            trail.sharedMaterial = tracerMat;
            trail.startColor = ZombieWarPalette.MuzzleAmberHDR;
            trail.endColor = new Color(1f, 0.25f, 0.05f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;

            var imp = bombGo.AddComponent<CinemachineImpulseSource>();
            imp.DefaultVelocity = new Vector3(0f, -1f, 0f);
            bombGo.AddComponent<BombProjectile>();

            PrefabUtility.SaveAsPrefabAsset(bombGo, "Assets/_Game/Prefabs/Weapons/Bomb_FragGrenade.prefab");
            Object.DestroyImmediate(bombGo);
        }

        private static void AddPart(GameObject parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(a, path);
            }
            return a;
        }

        private static void CreateZombiePrefabs()
        {
            var zCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Game/Animators/ZombieAnimator.controller");
            var z1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_ExternalAssets/Models/Zombie_1/ArtStore3D/Zombie/Prefab/Zombie.prefab");
            var shirtlessPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Prefabs/ShirtlessZombie_FREE_URP.prefab");

            var z1Dissolve = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_Zombie1_Dissolve.mat");
            var sbDissolve = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ShirtlessBody_Dissolve.mat");
            var scDissolve = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_ShirtlessClothes_Dissolve.mat");
            var bossDissolve = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GiantBossBody_Dissolve.mat");

            // 1. Zombie_Normal (Zombie_1 model)
            BuildZombiePrefab(
                "Assets/_Game/Prefabs/Enemies/Zombie_Normal.prefab",
                z1Prefab, zCtrl,
                ZombieArchetype.Normal, 72f, 3.25f, 10f, 1.75f, 100,
                1.12f, 0.45f, 2.05f,
                rend => new[] { z1Dissolve });

            // 2. Zombie_Runner (Free_Shirtless_Zombie URP model — faster!)
            BuildZombiePrefab(
                "Assets/_Game/Prefabs/Enemies/Zombie_Runner.prefab",
                shirtlessPrefab, zCtrl,
                ZombieArchetype.Runner, 55f, 4.65f, 12f, 1.75f, 150,
                1.12f, 0.45f, 2.05f,
                rend => MapShirtlessMaterials(rend.sharedMaterials, sbDissolve, scDissolve));

            // 3. Zombie_GiantBoss (Scaled 2.25x Shirtless Zombie with glowing red eyes — Level 2 Boss!)
            BuildZombiePrefab(
                "Assets/_Game/Prefabs/Enemies/Zombie_GiantBoss.prefab",
                shirtlessPrefab, zCtrl,
                ZombieArchetype.GiantBoss, 560f, 2.7f, 28f, 2.85f, 1000,
                2.25f, 0.85f, 4.0f,
                rend => MapShirtlessMaterials(rend.sharedMaterials, bossDissolve, scDissolve));
        }

        private static Material[] MapShirtlessMaterials(Material[] current, Material bodyMat, Material clothesMat)
        {
            var result = new Material[current.Length];
            for (int i = 0; i < current.Length; i++)
            {
                bool isClothes = current[i] != null && current[i].name.ToLowerInvariant().Contains("clothes");
                result[i] = isClothes ? clothesMat : bodyMat;
            }
            return result;
        }

        private static void BuildZombiePrefab(
            string savePath,
            GameObject visualSource,
            RuntimeAnimatorController ctrl,
            ZombieArchetype type,
            float hp, float speed, float damage, float atkRange, int score,
            float visualScale, float radius, float height,
            System.Func<Renderer, Material[]> matMapper)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(savePath));

            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = 0; // Humanoid
            agent.speed = speed;
            agent.angularSpeed = 360f;
            agent.acceleration = 14f;
            agent.radius = radius;
            agent.height = height;
            agent.stoppingDistance = Mathf.Max(0.8f, atkRange * 0.72f);
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.mass = type == ZombieArchetype.GiantBoss ? 5f : 1.5f;

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = radius;
            col.height = height;
            col.center = new Vector3(0f, height * 0.5f, 0f);

            var ai = root.AddComponent<ZombieAI>();
            ai.ConfigureStats(type, hp, speed, damage, atkRange, score);

            if (visualSource != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(visualSource);
                PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                visual.name = "Model";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * visualScale;

                // Remove aggressive LODGroup and LOD1/LOD2 meshes so top-down camera NEVER culls zombies or Boss!
                foreach (var lod in visual.GetComponentsInChildren<LODGroup>(true))
                    Object.DestroyImmediate(lod);

                var toDestroy = new List<GameObject>();
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.Contains("_LOD1") || r.name.Contains("_LOD2"))
                        toDestroy.Add(r.gameObject);
                }
                foreach (var g in toDestroy)
                    Object.DestroyImmediate(g);

                // Remove any demo scripts that conflict with our Dissolve shader
                foreach (var mb in visual.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb != null && mb.GetType().Name.Contains("FreeZombie_EyesGlow"))
                        Object.DestroyImmediate(mb);
                }

                var anim = visual.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.runtimeAnimatorController = ctrl;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }

                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = matMapper(r);
                    if (r is SkinnedMeshRenderer smr)
                        smr.updateWhenOffscreen = true;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
        }

        private static void CreatePlayerPrefab()
        {
            var urpSource = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/Prefab/URP.prefab");
            var soldierCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Game/Animators/SoldierAnimator.controller");
            var arCfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Game/Data/Weapon_M4Tactical.asset");
            var sgCfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Game/Data/Weapon_JackHammer.asset");
            var bombPrefab = AssetDatabase.LoadAssetAtPath<BombProjectile>("Assets/_Game/Prefabs/Weapons/Bomb_FragGrenade.prefab");

            var root = new GameObject("Soldier_Player");
            root.tag = "Player";

            var cc = root.AddComponent<CharacterController>();
            cc.radius = 0.42f;
            cc.height = 1.85f;
            cc.center = new Vector3(0f, 0.925f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.45f;

            var imp = root.AddComponent<CinemachineImpulseSource>();
            imp.DefaultVelocity = new Vector3(0f, -1f, 0f);

            Animator charAnim = null;
            if (urpSource != null)
            {
                var temp = (GameObject)PrefabUtility.InstantiatePrefab(urpSource);
                PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                // Extract ONLY child[1]: SK_Military_Survivalist (9) (single clean URP soldier!)
                Transform chosen = temp.transform.Find("SK_Military_Survivalist (9)");
                if (chosen == null && temp.transform.childCount > 1)
                    chosen = temp.transform.GetChild(1);

                if (chosen != null)
                {
                    chosen.SetParent(root.transform, false);
                    chosen.name = "SoldierModel";
                    chosen.localPosition = Vector3.zero;
                    chosen.localRotation = Quaternion.identity;
                    chosen.localScale = Vector3.one;

                    charAnim = chosen.GetComponent<Animator>();
                    if (charAnim != null)
                    {
                        charAnim.runtimeAnimatorController = soldierCtrl;
                        charAnim.applyRootMotion = false;
                    }
                }
                Object.DestroyImmediate(temp);
            }

            // Weapon Mount aligned with right-hand forward combat shooting stance
            var mountGo = new GameObject("WeaponMount");
            mountGo.transform.SetParent(root.transform, false);
            mountGo.transform.localPosition = new Vector3(0.24f, 1.24f, 0.44f);
            mountGo.transform.localRotation = Quaternion.identity;

            var ctrlComp = root.AddComponent<SoldierController>();
            ctrlComp.ConfigureRuntime(null, null, new[] { arCfg, sgCfg }, mountGo.transform, bombPrefab, charAnim);

            PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Player/Soldier_Player.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
