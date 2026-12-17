using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using Unity.Cinemachine;
using ZombieWar.Controllers;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.EditorTools
{
    public static class ZombieWarAssetBuilder
    {
        public const string GameRoot = "Assets/_Game";
        public const string StoneUiRoot = "Assets/_ExternalAssets/UI/Stone_UI";
        public const string TitleFontTtfPath = "Assets/_ExternalAssets/Fonts/Grenze_Gotisch/GrenzeGotisch-800.ttf";
        public const string BodyFontTtfPath = "Assets/_ExternalAssets/Fonts/Texturina/Texturina-700.ttf";
        public const string BasicFontTtfPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        public const string TitleTmpFontPath = "Assets/_Game/UI/Fonts/Font_GrenzeGotisch_VN.asset";
        public const string BodyTmpFontPath = "Assets/_Game/UI/Fonts/Font_Texturina_VN.asset";
        public const string BasicTmpFontPath = "Assets/_Game/UI/Fonts/Font_BasicUI_VN.asset";

        // Tập ký tự đầy đủ ASCII + toàn bộ nguyên âm có dấu tiếng Việt + ký hiệu HUD
        private const string FullVietnameseCharset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
            "abcdefghijklmnopqrstuvwxyz{|}~•—–°±×" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý" +
            "ĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặ" +
            "ẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊị" +
            "ỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợ" +
            "ỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";

        public static void BuildAllAssets()
        {
            EnsureFolders();
            ConfigureProjectLayersAndPhysics();
            GenerateSpritesAndExtractStoneUI();
            BuildVietnameseTMPFonts();
            EnsureLocomotionClipsLoop();
            OptimizeImportedMusicClips();
            CreateMaterials();
            CreateVolumeProfile();
            CreateAnimators();
            CreateVFXPrefabs();
            CreateWeaponsAndBomb();
            CreateMedkitPrefab();
            CreateZombiePrefabs();
            CreatePlayerPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ZombieWarAssetBuilder] Đã dựng xong toàn bộ Asset, Physics, Font tiếng Việt & Prefab MVC.");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Game/UI/Sprites",
                "Assets/_Game/UI/Fonts",
                "Assets/_Game/Materials/Textures",
                "Assets/_Game/Materials/TerrainLayers",
                "Assets/_Game/Animators",
                "Assets/_Game/Data/Weapons",
                "Assets/_Game/Data/Terrains",
                "Assets/_Game/Data/Physics",
                "Assets/_Game/Settings",
                "Assets/_Game/Prefabs/Player",
                "Assets/_Game/Prefabs/Enemies",
                "Assets/_Game/Prefabs/Weapons",
                "Assets/_Game/Prefabs/Pickups",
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

        /// <summary>
        /// Hiệu chỉnh trực tiếp Physics Project Settings & Layer Collision Matrix ở chế độ Edit
        /// giúp trọng lực bom ném, độ nảy và va chạm zombie trở nên đầm chắc, chân thật hơn.
        /// </summary>
        public static void ConfigureProjectLayersAndPhysics()
        {
            // 1. Thiết lập các Layer chuẩn trong ProjectSettings/TagManager.asset
            var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets != null && tagManagerAssets.Length > 0)
            {
                var tagSo = new SerializedObject(tagManagerAssets[0]);
                var layersProp = tagSo.FindProperty("layers");
                if (layersProp != null && layersProp.isArray && layersProp.arraySize >= 12)
                {
                    SetLayerName(layersProp, 6, "Ground");
                    SetLayerName(layersProp, 7, "Obstacle");
                    SetLayerName(layersProp, 8, "Player");
                    SetLayerName(layersProp, 9, "Zombie");
                    SetLayerName(layersProp, 10, "Bomb");
                    tagSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 2. Hiệu chỉnh thông số PhysX trong ProjectSettings/DynamicsManager.asset theo chuẩn thực tế Trái Đất
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
            Physics.bounceThreshold = 2.0f;
            Physics.defaultSolverIterations = 6;
            Physics.defaultSolverVelocityIterations = 1;

            // Tách va chạm hợp lý: Bom ném ra không vướng chính người lính hoặc bom khác
            int playerLayer = LayerMask.NameToLayer("Player");
            int bombLayer = LayerMask.NameToLayer("Bomb");
            if (playerLayer >= 0 && bombLayer >= 0)
            {
                Physics.IgnoreLayerCollision(playerLayer, bombLayer, true);
                Physics.IgnoreLayerCollision(bombLayer, bombLayer, true);
            }

            var dynamicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
            if (dynamicsAssets != null && dynamicsAssets.Length > 0)
                EditorUtility.SetDirty(dynamicsAssets[0]);

            AssetDatabase.SaveAssets();
        }

        private static void SetLayerName(SerializedProperty layersProp, int index, string name)
        {
            var sp = layersProp.GetArrayElementAtIndex(index);
            if (sp != null)
                sp.stringValue = name;
        }

        private static void GenerateSpritesAndExtractStoneUI()
        {
            // Các sprite cơ bản hỗ trợ Fill/Joystick/Vignette & texture địa hình
            WritePng("Assets/_Game/UI/Sprites/UI_Rect.png", CreateSolidTex(32, 32, Color.white), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/UI_RoundedPanel.png", CreateRoundedPanelTex(64, 12, 2), true, new Vector4(16, 16, 16, 16));
            WritePng("Assets/_Game/UI/Sprites/UI_Circle.png", CreateCircleTex(128, false), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/UI_Ring.png", CreateCircleTex(128, true), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/UI_Vignette.png", CreateVignetteTex(256), true, Vector4.zero);
            WritePng("Assets/_Game/Materials/Textures/VFX_SoftGlow.png", CreateSoftGlowTex(128), false, Vector4.zero);
            WritePng("Assets/_Game/Materials/Textures/VFX_BloodDrop.png", CreateBloodDropTex(64), false, Vector4.zero);
            GenerateBasicTacticalUISprites();
            GenerateOrganicEnvironmentTextures();

            // Cắt sẵn các tấm khung đá & nút đá từ gói Stone UI (OtherUI_2-1K: 2000x1444) thành Sprite 9-slice sắc nét!
            // Tọa độ Top-Left đo trực tiếp trên 2000x1444:
            //   MidLeftFrame:  x=22..986 (w=964),   yTop=487..1213 (h=726)
            //   BottomLeftBar: x=30..686 (w=656),   yTop=1225..1391 (h=166)
            //   TopRightSlab:  x=1506..1944 (w=438),yTop=20..246 (h=226)
            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/2.png", "Assets/_Game/UI/Sprites/StoneFrame_Moss.png", 22, 487, 964, 726, new Vector4(96, 96, 96, 96));
            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/5.png", "Assets/_Game/UI/Sprites/StoneFrame_Red.png", 22, 487, 964, 726, new Vector4(96, 96, 96, 96));
            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/1.png", "Assets/_Game/UI/Sprites/StoneFrame_Grey.png", 22, 487, 964, 726, new Vector4(96, 96, 96, 96));

            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/2.png", "Assets/_Game/UI/Sprites/StoneBar_Moss.png", 30, 1225, 656, 166, new Vector4(48, 36, 48, 36));
            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/6.png", "Assets/_Game/UI/Sprites/StoneBar_Amber.png", 30, 1225, 656, 166, new Vector4(48, 36, 48, 36));
            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/3.png", "Assets/_Game/UI/Sprites/StoneBar_Teal.png", 30, 1225, 656, 166, new Vector4(48, 36, 48, 36));
            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/5.png", "Assets/_Game/UI/Sprites/StoneBar_Red.png", 30, 1225, 656, 166, new Vector4(48, 36, 48, 36));
            ExtractStoneCrop(StoneUiRoot + "/OtherUI_2-1K/1.png", "Assets/_Game/UI/Sprites/StoneSlab_Grey.png", 1506, 20, 438, 226, new Vector4(48, 44, 48, 44));

            // Đảm bảo các icon nút đá 512x512 được import dạng Sprite
            EnsureImportedAsSprite(StoneUiRoot + "/Buttons_512x512/Moss_Green/button_moss_green4.png");  // Pause ||
            EnsureImportedAsSprite(StoneUiRoot + "/Buttons_512x512/Moss_Green/button_moss_green30.png"); // Audio Speaker
            EnsureImportedAsSprite(StoneUiRoot + "/Buttons_512x512/Moss_Green/button_moss_green1.png");  // Play >
            EnsureImportedAsSprite(StoneUiRoot + "/Buttons_512x512/Moss_Green/button_moss_green17.png"); // Restart
            EnsureImportedAsSprite(StoneUiRoot + "/Buttons_512x512/Moss_Red/button_moss_red23.png");     // Heart

            AssetDatabase.Refresh();
        }

        private static void ExtractStoneCrop(string srcAssetPath, string dstAssetPath, int x, int yTop, int width, int height, Vector4 sliceBorder)
        {
            string fullSrc = Path.GetFullPath(srcAssetPath);
            if (!File.Exists(fullSrc))
            {
                Debug.LogWarning($"[ZombieWarAssetBuilder] Không tìm thấy ảnh StoneUI nguồn: {srcAssetPath}");
                return;
            }

            byte[] rawBytes = File.ReadAllBytes(fullSrc);
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!srcTex.LoadImage(rawBytes))
            {
                Object.DestroyImmediate(srcTex);
                return;
            }

            // Chuyển tọa độ y từ gốc trên (top-left) sang gốc dưới (Unity bottom-left)
            int yBottom = Mathf.Clamp(srcTex.height - yTop - height, 0, srcTex.height - 1);
            int safeX = Mathf.Clamp(x, 0, srcTex.width - 1);
            int safeW = Mathf.Clamp(width, 1, srcTex.width - safeX);
            int safeH = Mathf.Clamp(height, 1, srcTex.height - yBottom);

            Color[] pixels = srcTex.GetPixels(safeX, yBottom, safeW, safeH);
            Object.DestroyImmediate(srcTex);

            var outTex = new Texture2D(safeW, safeH, TextureFormat.RGBA32, false);
            outTex.SetPixels(pixels);
            outTex.Apply();

            WritePng(dstAssetPath, outTex, true, sliceBorder);
        }

        private static void EnsureImportedAsSprite(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Tạo 2 TMP SDF Font Asset (Grenze Gotisch cho tiêu đề ma mị cổ điển & Texturina cho HUD rõ nét),
        /// bake sẵn đầy đủ bộ dấu tiếng Việt (Static SDF Atlas 1024x1024, Scale = 1, Padding/Size ~ 10%).
        /// </summary>
        private static void BuildVietnameseTMPFonts()
        {
            BuildSingleVietnameseTMPFont(BasicFontTtfPath, BasicTmpFontPath, 64, 6, 1024, false, cleanBasicStyle: true);
            BuildSingleVietnameseTMPFont(TitleFontTtfPath, TitleTmpFontPath, 68, 7, 1024, true, cleanBasicStyle: false);
            BuildSingleVietnameseTMPFont(BodyFontTtfPath, BodyTmpFontPath, 64, 6, 1024, false, cleanBasicStyle: false);
        }

        private static void BuildSingleVietnameseTMPFont(
            string ttfPath,
            string savePath,
            int samplingPointSize,
            int padding,
            int atlasSize,
            bool isDisplayTitle,
            bool cleanBasicStyle = false)
        {
            // Đảm bảo TTF bật Include Font Data để TMP trích xuất glyph chuẩn
            var ttfImporter = AssetImporter.GetAtPath(ttfPath) as TrueTypeFontImporter;
            if (ttfImporter != null && !ttfImporter.includeFontData)
            {
                ttfImporter.includeFontData = true;
                ttfImporter.SaveAndReimport();
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning($"[ZombieWarAssetBuilder] Không tải được font nguồn: {ttfPath}");
                return;
            }

            if (File.Exists(Path.GetFullPath(savePath)))
                AssetDatabase.DeleteAsset(savePath);

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize,
                padding,
                GlyphRenderMode.SDFAA,
                atlasSize,
                atlasSize,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                Debug.LogError($"[ZombieWarAssetBuilder] Tạo TMP_FontAsset thất bại cho {ttfPath}");
                return;
            }

            // Chuẩn hóa Scale = 1 theo hướng dẫn optimize-text-mesh-pro
            var faceInfo = fontAsset.faceInfo;
            faceInfo.scale = 1f;
            fontAsset.faceInfo = faceInfo;

            // Bake đầy đủ toàn bộ bảng chữ cái & dấu tiếng Việt vào atlas
            fontAsset.TryAddCharacters(FullVietnameseCharset, out string missingChars);
            if (!string.IsNullOrEmpty(missingChars))
                Debug.LogWarning($"[TMP Font] {Path.GetFileName(savePath)} thiếu ký tự: {missingChars}");

            // Chuyển sang Static sau khi bake đủ ký tự để tối ưu hiệu năng & tránh cấp phát atlas trên Mobile
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            fontAsset.name = Path.GetFileNameWithoutExtension(savePath);

            AssetDatabase.CreateAsset(fontAsset, savePath);

            if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
            {
                fontAsset.atlasTextures[0].name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                if (cleanBasicStyle)
                {
                    // Font Basic sắc nét: không viền dày rườm rà, chỉ đổ bóng cực nhẹ tăng độ đọc trên nền 3D
                    fontAsset.material.DisableKeyword("OUTLINE_ON");
                    fontAsset.material.EnableKeyword("UNDERLAY_ON");
                    fontAsset.material.SetFloat("_OutlineWidth", 0f);
                    fontAsset.material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.45f));
                    fontAsset.material.SetFloat("_UnderlayOffsetX", 0.25f);
                    fontAsset.material.SetFloat("_UnderlayOffsetY", -0.35f);
                    fontAsset.material.SetFloat("_UnderlayDilate", 0.05f);
                    fontAsset.material.SetFloat("_UnderlaySoftness", 0.22f);
                }
                else
                {
                    fontAsset.material.EnableKeyword("OUTLINE_ON");
                    fontAsset.material.EnableKeyword("UNDERLAY_ON");
                    fontAsset.material.SetColor("_OutlineColor", new Color(0.06f, 0.05f, 0.04f, 0.96f));
                    fontAsset.material.SetFloat("_OutlineWidth", isDisplayTitle ? 0.22f : 0.14f);
                    fontAsset.material.SetFloat("_OutlineSoftness", 0.05f);
                    fontAsset.material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.78f));
                    fontAsset.material.SetFloat("_UnderlayOffsetX", 0.45f);
                    fontAsset.material.SetFloat("_UnderlayOffsetY", -0.65f);
                    fontAsset.material.SetFloat("_UnderlayDilate", 0.18f);
                    fontAsset.material.SetFloat("_UnderlaySoftness", 0.25f);
                }
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ZombieWarAssetBuilder] Đã bake font TMP tiếng Việt: {savePath} (glyphs={fontAsset.characterTable.Count})");
        }

        private static void WritePng(string assetPath, Texture2D tex, bool asSprite, Vector4 border, bool repeatWrap = false, bool isNormalMap = false)
        {
            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.mipmapEnabled = !asSprite;
                if (isNormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.alphaIsTransparency = false;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.anisoLevel = 4;
                }
                else if (asSprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spriteBorder = border;
                    importer.alphaIsTransparency = true;
                    importer.filterMode = FilterMode.Bilinear;
                }
                else
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaIsTransparency = !repeatWrap;
                    importer.wrapMode = (repeatWrap || assetPath.Contains("Asphalt") || assetPath.Contains("Terrain"))
                        ? TextureWrapMode.Repeat
                        : TextureWrapMode.Clamp;
                    importer.anisoLevel = repeatWrap ? 4 : 1;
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

        private static Texture2D CreateBloodDropTex(int size)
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
                    float ang = Mathf.Atan2(ny, nx);
                    float wobble = 1f + 0.16f * Mathf.Sin(ang * 3f + 0.6f) + 0.10f * Mathf.Cos(ang * 5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny) / wobble;
                    float a = Mathf.Clamp01((0.88f - r) * 5.2f);
                    float coreShade = Mathf.Lerp(0.75f, 1.0f, Mathf.Clamp01(1f - r));
                    px[y * size + x] = new Color(coreShade, coreShade, coreShade, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Tạo bộ Sprite & Icon phong cách Basic Tactical sắc nét, phẳng, đồng bộ 100% (viền mảnh + icon tối giản).
        /// </summary>
        private static void GenerateBasicTacticalUISprites()
        {
            WritePng("Assets/_Game/UI/Sprites/UI_BasicPanel.png", CreateBasicPanelTex(64, 8, 2), true, new Vector4(14, 14, 14, 14));
            WritePng("Assets/_Game/UI/Sprites/UI_BasicCircleBtn.png", CreateBasicCircleBtnTex(128, 3.5f), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/UI_BasicKnob.png", CreateBasicKnobTex(128), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/UI_JoystickTicks.png", CreateJoystickTicksTex(128), true, Vector4.zero);

            WritePng("Assets/_Game/UI/Sprites/Icon_Crosshair.png", CreateIconCrosshairTex(128), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/Icon_Grenade.png", CreateIconGrenadeTex(128), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/Icon_Sprint.png", CreateIconSprintTex(128), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/Icon_Reload.png", CreateIconReloadTex(128), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/Icon_Gun.png", CreateIconGunTex(128), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/Icon_Pause.png", CreateIconPauseTex(128), true, Vector4.zero);
            WritePng("Assets/_Game/UI/Sprites/Icon_Medkit.png", CreateIconMedkitTex(128), true, Vector4.zero);
        }

        private static Texture2D CreateBasicPanelTex(int size, int radius, int borderWidth)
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
                    float borderMask = Mathf.Clamp01((dist - (radius - borderWidth - 0.5f)) * 1.4f);
                    float lum = Mathf.Lerp(0.86f, 1.0f, borderMask);
                    px[y * size + x] = new Color(lum, lum, lum, alpha);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBasicCircleBtnTex(int size, float borderPx)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            float outerR = c - 2f;
            float innerR = outerR - borderPx;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    float fillA = Mathf.Clamp01(outerR - d + 0.5f);
                    float ringFactor = Mathf.Clamp01(d - innerR + 0.5f) * fillA;
                    float lum = Mathf.Lerp(0.82f, 1.0f, ringFactor);
                    px[y * size + x] = new Color(lum, lum, lum, fillA);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBasicKnobTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            float outerR = c - 3f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    float a = Mathf.Clamp01(outerR - d + 0.5f);
                    float centerDot = Mathf.Clamp01((10f - d) * 0.8f);
                    float rim = Mathf.Clamp01((d - (outerR - 6f)) * 0.6f);
                    float lum = Mathf.Lerp(0.86f, 1.0f, Mathf.Max(centerDot, rim));
                    px[y * size + x] = new Color(lum, lum, lum, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateJoystickTicksTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            float outerR = c - 3f;
            float ringW = 3.2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01(outerR - d + 0.5f) * Mathf.Clamp01(d - (outerR - ringW) + 0.5f);

                    // 4 mũi tên định hướng nhỏ tối giản trên 4 cạnh
                    float tick = 0f;
                    float absX = Mathf.Abs(dx), absY = Mathf.Abs(dy);
                    float distFromEdge = outerR - 14f;
                    if (absY > distFromEdge - 6f && absY < distFromEdge + 5f && absX < (distFromEdge + 5f - absY) * 0.85f)
                        tick = 0.72f;
                    if (absX > distFromEdge - 6f && absX < distFromEdge + 5f && absY < (distFromEdge + 5f - absX) * 0.85f)
                        tick = 0.72f;

                    float a = Mathf.Clamp01(Mathf.Max(ring, tick));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIconCrosshairTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01(34f - d + 0.5f) * Mathf.Clamp01(d - 28.5f + 0.5f);
                    float dot = Mathf.Clamp01(5.2f - d + 0.5f);
                    bool hLine = Mathf.Abs(dy) < 3.0f && Mathf.Abs(dx) > 13f && Mathf.Abs(dx) < 46f;
                    bool vLine = Mathf.Abs(dx) < 3.0f && Mathf.Abs(dy) > 13f && Mathf.Abs(dy) < 46f;
                    float a = Mathf.Clamp01(Mathf.Max(ring, Mathf.Max(dot, (hLine || vLine) ? 1f : 0f)));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIconGrenadeTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - c) / 26f;
                    float ny = (y + 0.5f - (c - 6f)) / 32f;
                    float body = Mathf.Clamp01((1f - Mathf.Sqrt(nx * nx + ny * ny)) * 10f);
                    if (Mathf.Abs(y - (c - 6f)) < 2.2f || Mathf.Abs(x - c) < 2.0f) body *= 0.25f;
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - (c + 30f);
                    bool cap = Mathf.Abs(dx) < 11f && Mathf.Abs(dy) < 6f;
                    bool lever = dx > 8f && dx < 22f && dy > -14f && dy < 8f && Mathf.Abs((dx - 16f) - (dy * 0.3f)) < 3.5f;
                    float pinD = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c - 16f, c + 30f));
                    float pin = Mathf.Clamp01(9f - pinD + 0.5f) * Mathf.Clamp01(pinD - 5.2f + 0.5f);
                    float a = Mathf.Clamp01(Mathf.Max(body, Mathf.Max(pin, (cap || lever) ? 1f : 0f)));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIconSprintTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = Mathf.Abs(y + 0.5f - c);
                    float a = 0f;
                    if (dy < 28f)
                    {
                        float x1 = 18f - dy * 0.72f;
                        float x2 = -8f - dy * 0.72f;
                        if (Mathf.Abs(dx - x1) < 5.5f || Mathf.Abs(dx - x2) < 5.5f)
                            a = 1f;
                    }
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIconReloadTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    float arc = 0f;
                    if (ang < 38f || ang > 105f)
                        arc = Mathf.Clamp01(40f - d + 0.5f) * Mathf.Clamp01(d - 27f + 0.5f);
                    float ax = dx - 25f;
                    float ay = dy - 22f;
                    bool head = ax > -18f && ax < 8f && ay > -10f && ay < 16f && (ax + ay) > -8f && (ax - ay) > -18f;
                    float a = Mathf.Clamp01(Mathf.Max(arc, head ? 1f : 0f));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIconGunTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool receiver = x >= 28 && x <= 84 && y >= 58 && y <= 76;
                    bool barrel = x >= 82 && x <= 114 && y >= 64 && y <= 72;
                    bool stock = x >= 12 && x <= 32 && y >= 50 && y <= 72;
                    bool grip = x >= 40 && x <= 50 && y >= 38 && y <= 60;
                    bool mag = x >= 60 && x <= 70 && y >= 36 && y <= 60 && Mathf.Abs((x - 65f) - (56f - y) * 0.25f) < 5.5f;
                    bool optic = x >= 46 && x <= 68 && y >= 76 && y <= 84;
                    float a = (receiver || barrel || stock || grip || mag || optic) ? 1f : 0f;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIconPauseTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool barL = x >= 38 && x <= 54 && y >= 32 && y <= 96;
                    bool barR = x >= 74 && x <= 90 && y >= 32 && y <= 96;
                    px[y * size + x] = new Color(1f, 1f, 1f, (barL || barR) ? 1f : 0f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIconMedkitTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool vBar = x >= 52 && x <= 76 && y >= 24 && y <= 104;
                    bool hBar = x >= 24 && x <= 104 && y >= 52 && y <= 76;
                    px[y * size + x] = new Color(1f, 1f, 1f, (vBar || hBar) ? 1f : 0f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }


        /// <summary>
        /// Tạo toàn bộ bộ Texture hữu cơ liền mạch (Albedo + Normal Map) cho địa hình Terrain đa lớp,
        /// mặt sân chỉ huy, thép dốc chống trượt và tường thành pháo đài — loại bỏ hoàn toàn kiểu ô lưới phẳng.
        /// </summary>
        private static void GenerateOrganicEnvironmentTextures()
        {
            const int sz = 512;

            // 1. Đất hoang mạc nén & sỏi vụn (Wasteland Dirt)
            BuildOrganicTexturePair(
                "Assets/_Game/Materials/Textures/Tex_Terrain_Dirt.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Dirt_N.png",
                sz, seed: 101, normalStrength: 2.0f,
                (u, v, h) =>
                {
                    float fine = PeriodicFbm(u * 24f, v * 24f, 24, 3, 211);
                    float pebble = SmoothRange(0.68f, 0.86f, PeriodicValueNoise(u * 40f, v * 40f, 40, 307));
                    Color c = Color.Lerp(ZombieWarPalette.TerrainDirtDark, ZombieWarPalette.TerrainDirtBase, Mathf.Clamp01(h * 0.80f + fine * 0.24f));
                    c = Color.Lerp(c, ZombieWarPalette.GroundConcrete * 1.04f, pebble * 0.24f);
                    return c;
                },
                (u, v) =>
                {
                    float macro = PeriodicFbm(u * 6f, v * 6f, 6, 4, 101);
                    float detail = PeriodicFbm(u * 20f, v * 20f, 20, 3, 151);
                    float pebble = PeriodicValueNoise(u * 40f, v * 40f, 40, 307);
                    return macro * 0.58f + detail * 0.27f + pebble * 0.15f;
                });

            // 2. Đường nhựa / sân quân sự cũ tự nhiên (sỏi mịn + vết nứt tinh tế, không kẻ ô lưới!)
            BuildOrganicTexturePair(
                "Assets/_Game/Materials/Textures/Tex_Terrain_Road.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Road_N.png",
                sz, seed: 202, normalStrength: 1.9f,
                (u, v, h) =>
                {
                    float grain = PeriodicFbm(u * 32f, v * 32f, 32, 3, 257);
                    float dust = SmoothRange(0.54f, 0.84f, PeriodicFbm(u * 5f, v * 5f, 5, 3, 281));
                    float crackMask = SmoothRange(0.55f, 0.78f, PeriodicFbm(u * 4f, v * 4f, 4, 2, 269));
                    float crack = Mathf.Clamp01(1f - Mathf.Abs(PeriodicFbm(u * 10f, v * 10f, 10, 4, 293) - 0.5f) * 34f) * crackMask;
                    Color baseRoad = Color.Lerp(ZombieWarPalette.TerrainRoadAsphalt * 0.88f, ZombieWarPalette.GroundAsphalt * 0.96f, grain * 0.65f + h * 0.25f);
                    baseRoad = Color.Lerp(baseRoad, ZombieWarPalette.TerrainDirtBase * 0.92f, dust * 0.36f);
                    baseRoad = Color.Lerp(baseRoad, ZombieWarPalette.PerimeterDark * 0.72f, crack * 0.28f);
                    return baseRoad;
                },
                (u, v) =>
                {
                    float grain = PeriodicFbm(u * 28f, v * 28f, 28, 3, 257);
                    float crackMask = SmoothRange(0.55f, 0.78f, PeriodicFbm(u * 4f, v * 4f, 4, 2, 269));
                    float crack = Mathf.Clamp01(1f - Mathf.Abs(PeriodicFbm(u * 10f, v * 10f, 10, 4, 293) - 0.5f) * 34f) * crackMask;
                    float macro = PeriodicFbm(u * 5f, v * 5f, 5, 3, 202);
                    return Mathf.Clamp01(macro * 0.45f + grain * 0.35f - crack * 0.22f + 0.12f);
                });

            // 3. Cỏ khô & rêu bụi hoang mạc (Dry Wasteland Grass)
            BuildOrganicTexturePair(
                "Assets/_Game/Materials/Textures/Tex_Terrain_DryGrass.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_DryGrass_N.png",
                sz, seed: 303, normalStrength: 2.2f,
                (u, v, h) =>
                {
                    float blades = PeriodicFbm(u * 28f, v * 28f, 28, 3, 353);
                    float patch = PeriodicFbm(u * 6f, v * 6f, 6, 3, 389);
                    Color grassWarm = ZombieWarPalette.TerrainDryGrass * 1.12f;
                    Color grassDry = Color.Lerp(ZombieWarPalette.TerrainDirtBase, ZombieWarPalette.TerrainDryGrass, 0.55f);
                    Color c = Color.Lerp(grassDry, grassWarm, Mathf.Clamp01(patch * 0.65f + blades * 0.45f));
                    return Color.Lerp(c, ZombieWarPalette.FortOlive, SmoothRange(0.55f, 0.85f, blades) * 0.34f);
                },
                (u, v) =>
                {
                    float blades = PeriodicFbm(u * 28f, v * 28f, 28, 3, 353);
                    float clumps = PeriodicFbm(u * 9f, v * 9f, 9, 3, 303);
                    return clumps * 0.55f + blades * 0.45f;
                });

            // 4. Đá vách núi & đá pháo đài phân tầng (Canyon Rock)
            BuildOrganicTexturePair(
                "Assets/_Game/Materials/Textures/Tex_Terrain_Rock.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Rock_N.png",
                sz, seed: 404, normalStrength: 3.1f,
                (u, v, h) =>
                {
                    float strata = Mathf.Sin((v * 7f + PeriodicFbm(u * 4f, v * 4f, 4, 3, 419) * 1.6f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float crag = PeriodicFbm(u * 14f, v * 14f, 14, 4, 431);
                    Color darkRock = ZombieWarPalette.PerimeterDark * 1.28f;
                    Color lightRock = ZombieWarPalette.TerrainAncientStone * 1.06f;
                    Color c = Color.Lerp(darkRock, ZombieWarPalette.TerrainCanyonRock, strata * 0.50f + h * 0.50f);
                    return Color.Lerp(c, lightRock, SmoothRange(0.55f, 0.88f, crag) * 0.45f);
                },
                (u, v) =>
                {
                    float strata = Mathf.Sin((v * 7f + PeriodicFbm(u * 4f, v * 4f, 4, 3, 419) * 1.6f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float crag = PeriodicFbm(u * 14f, v * 14f, 14, 4, 431);
                    float fine = PeriodicFbm(u * 30f, v * 30f, 30, 2, 449);
                    return strata * 0.35f + crag * 0.48f + fine * 0.17f;
                });

            // 5. Bê tông sân đáp trực thăng / sân chỉ huy (bề mặt bê tông mịn phong hóa tự nhiên, không vòng nét đen)
            BuildOrganicTexturePair(
                "Assets/_Game/Materials/Textures/Tex_ConcretePad.png",
                "Assets/_Game/Materials/Textures/Tex_ConcretePad_N.png",
                sz, seed: 505, normalStrength: 1.35f,
                (u, v, h) =>
                {
                    float stain = PeriodicFbm(u * 4f, v * 4f, 4, 4, 521);
                    float grain = PeriodicFbm(u * 28f, v * 28f, 28, 3, 541);
                    float speckle = PeriodicValueNoise(u * 48f, v * 48f, 48, 577);
                    float dustPatch = SmoothRange(0.58f, 0.85f, PeriodicFbm(u * 5f, v * 5f, 5, 3, 563));
                    Color c = Color.Lerp(ZombieWarPalette.GroundConcrete * 0.86f, ZombieWarPalette.GroundConcrete * 1.06f, stain * 0.55f + grain * 0.35f + speckle * 0.10f);
                    c = Color.Lerp(c, ZombieWarPalette.TerrainDirtBase * 0.94f, dustPatch * 0.25f);
                    return c;
                },
                (u, v) =>
                {
                    float grain = PeriodicFbm(u * 28f, v * 28f, 28, 3, 541);
                    float stain = PeriodicFbm(u * 6f, v * 6f, 6, 3, 521);
                    return Mathf.Clamp01(0.45f + grain * 0.35f + stain * 0.20f);
                });

            // 6. Tấm thép chống trượt cho cầu dốc Màn 2
            BuildOrganicTexturePair(
                "Assets/_Game/Materials/Textures/Tex_RampMetal.png",
                "Assets/_Game/Materials/Textures/Tex_RampMetal_N.png",
                sz, seed: 606, normalStrength: 2.4f,
                (u, v, h) =>
                {
                    float rust = SmoothRange(0.58f, 0.86f, PeriodicFbm(u * 6f, v * 6f, 6, 3, 613));
                    float scratch = PeriodicFbm(u * 30f, v * 6f, 30, 2, 631);
                    Color steel = Color.Lerp(ZombieWarPalette.RampSteel * 0.82f, ZombieWarPalette.GunAccentSteel * 1.02f, h * 0.55f + scratch * 0.35f);
                    return Color.Lerp(steel, ZombieWarPalette.TerrainDirtBase * 0.88f, rust * 0.34f);
                },
                (u, v) =>
                {
                    float a = Mathf.Sin((u * 20f + v * 20f) * Mathf.PI * 2f);
                    float b = Mathf.Sin((u * 20f - v * 20f) * Mathf.PI * 2f);
                    float diamond = SmoothRange(0.45f, 0.92f, Mathf.Max(a * b, 0f));
                    float rib = SmoothRange(0.82f, 0.98f, Mathf.Abs(Mathf.Sin(v * 6f * Mathf.PI)));
                    float wear = PeriodicFbm(u * 12f, v * 12f, 12, 3, 606);
                    return Mathf.Clamp01(0.35f + diamond * 0.30f + rib * 0.22f + wear * 0.14f);
                });

            // 7. Tường đá cổ pháo đài đồi (gạch đá so le có mạch vữa chìm)
            BuildOrganicTexturePair(
                "Assets/_Game/Materials/Textures/Tex_FortStoneWall.png",
                "Assets/_Game/Materials/Textures/Tex_FortStoneWall_N.png",
                sz, seed: 707, normalStrength: 3.2f,
                (u, v, h) =>
                {
                    float moss = SmoothRange(0.54f, 0.82f, PeriodicFbm(u * 5f, v * 5f, 5, 3, 733));
                    float grain = PeriodicFbm(u * 22f, v * 22f, 22, 3, 751);
                    int row = Mathf.FloorToInt(v * 6f);
                    float rowOffset = (row % 2 == 0) ? 0f : 0.5f;
                    int col = Mathf.FloorToInt((u * 4f + rowOffset) % 4f);
                    float blockTone = 0.86f + 0.22f * Hash01(col * 17 + row * 31, 707);
                    Color stone = Color.Lerp(ZombieWarPalette.TerrainCanyonRock, ZombieWarPalette.TerrainAncientStone, grain) * blockTone;
                    stone = Color.Lerp(stone, ZombieWarPalette.FortOlive * 1.05f, moss * 0.42f);
                    stone = Color.Lerp(ZombieWarPalette.PerimeterDark * 0.72f, stone, SmoothRange(0.15f, 0.42f, h));
                    return stone;
                },
                (u, v) =>
                {
                    float rows = 6f;
                    float cols = 4f;
                    float fy = (v * rows) % 1f;
                    int rowIdx = Mathf.FloorToInt(v * rows);
                    float fx = (u * cols + (rowIdx % 2 == 0 ? 0f : 0.5f)) % 1f;
                    float mortarY = Mathf.Min(fy, 1f - fy);
                    float mortarX = Mathf.Min(fx, 1f - fx);
                    float edge = SmoothRange(0.025f, 0.09f, Mathf.Min(mortarX, mortarY * 1.15f));
                    float stoneRough = PeriodicFbm(u * 18f, v * 18f, 18, 3, 751);
                    return Mathf.Clamp01(edge * (0.65f + stoneRough * 0.35f));
                });

            // Đồng bộ luôn Tex_AsphaltTactical.png sang chất liệu mặt đường hữu cơ để không còn lưới ô vuông ở bất kỳ đâu
            WritePng("Assets/_Game/Materials/Textures/Tex_AsphaltTactical.png", CreateOrganicRoadPreviewTex(512), false, Vector4.zero, repeatWrap: true);
        }

        private static Texture2D CreateOrganicRoadPreviewTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float n = PeriodicFbm(u * 14f, v * 14f, 14, 4, 809);
                    float g = PeriodicFbm(u * 32f, v * 32f, 32, 2, 821);
                    float val = Mathf.Clamp01(0.76f + (n - 0.5f) * 0.24f + (g - 0.5f) * 0.12f);
                    px[y * size + x] = new Color(val, val * 0.98f, val * 0.95f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }


        private static void BuildOrganicTexturePair(
            string albedoPath,
            string normalPath,
            int size,
            int seed,
            float normalStrength,
            System.Func<float, float, float, Color> colorFunc,
            System.Func<float, float, float> heightFunc)
        {
            float[] heights = new float[size * size];
            Color[] albedoPx = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float h = Mathf.Clamp01(heightFunc(u, v));
                    heights[y * size + x] = h;
                    Color c = colorFunc(u, v, h);
                    c.a = 1f;
                    albedoPx[y * size + x] = c;
                }
            }

            var albedoTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            albedoTex.SetPixels(albedoPx);
            albedoTex.Apply();
            WritePng(albedoPath, albedoTex, false, Vector4.zero, repeatWrap: true, isNormalMap: false);

            // Tạo bản đồ Normal Map từ trường độ cao (Sobel 3x3 wrap-around liền mạch)
            Color[] normPx = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float tl = heights[yp * size + xm];
                    float t  = heights[yp * size + x];
                    float tr = heights[yp * size + xp];
                    float l  = heights[y  * size + xm];
                    float r  = heights[y  * size + xp];
                    float bl = heights[ym * size + xm];
                    float b  = heights[ym * size + x];
                    float br = heights[ym * size + xp];

                    float dx = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dy = (tl + 2f * t + tr) - (bl + 2f * b + br);

                    Vector3 n = new Vector3(-dx * normalStrength, -dy * normalStrength, 1f).normalized;
                    normPx[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            var normalTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            normalTex.SetPixels(normPx);
            normalTex.Apply();
            WritePng(normalPath, normalTex, false, Vector4.zero, repeatWrap: true, isNormalMap: true);
        }

        private static float SmoothRange(float edge0, float edge1, float x)
        {
            if (Mathf.Approximately(edge1, edge0)) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Hash01(int n, int seed)
        {
            uint x = (uint)(n * 374761393 + seed * 668265263);
            x = (x ^ (x >> 13)) * 1274126177u;
            return ((x ^ (x >> 16)) & 0x00FFFFFFu) / 16777215f;
        }

        private static float PeriodicValueNoise(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            int x0 = ((ix % period) + period) % period;
            int x1 = (x0 + 1) % period;
            int y0 = ((iy % period) + period) % period;
            int y1 = (y0 + 1) % period;

            float v00 = Hash01(x0 + y0 * 1021, seed);
            float v10 = Hash01(x1 + y0 * 1021, seed);
            float v01 = Hash01(x0 + y1 * 1021, seed);
            float v11 = Hash01(x1 + y1 * 1021, seed);

            float a = Mathf.Lerp(v00, v10, sx);
            float b = Mathf.Lerp(v01, v11, sx);
            return Mathf.Lerp(a, b, sy);
        }

        private static float PeriodicFbm(float x, float y, int basePeriod, int octaves, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            float freq = 1f;
            int p = Mathf.Max(2, basePeriod);
            for (int i = 0; i < octaves; i++)
            {
                sum += PeriodicValueNoise(x * freq, y * freq, p, seed + i * 97) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
                p *= 2;
            }
            return norm > 0f ? sum / norm : 0.5f;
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

        /// <summary>
        /// Tối ưu cài đặt import cho các bản nhạc nền BGM dài (Streaming + Vorbis 0.72 + giữ Stereo 2D)
        /// theo chuẩn optimize-audio để tránh nở bộ nhớ PCM khi tải màn chơi.
        /// </summary>
        public static void OptimizeImportedMusicClips()
        {
            string[] musicPaths =
            {
                "Assets/_ExternalAssets/Audio/Dynamic Music/Audio Files/Wasteland/Parts/Wasteland Menu Loop.wav",
                "Assets/_ExternalAssets/Audio/Dynamic Music/Audio Files/Tension/Parts/Tension Menu Loop.wav",
                "Assets/_ExternalAssets/Audio/Free Game Music Collection/Action Music/Free Action Track 1 (Loop).wav",
                "Assets/_ExternalAssets/Audio/LogLog Games/Epic Combat Music Pack - Free/3. Time For a Revenge - 157bpm - LOOP 33s.wav"
            };

            foreach (var p in musicPaths)
            {
                var importer = AssetImporter.GetAtPath(p) as AudioImporter;
                if (importer == null) continue;

                var settings = importer.defaultSampleSettings;
                bool dirty = false;
                if (importer.forceToMono)
                {
                    importer.forceToMono = false;
                    dirty = true;
                }
                if (settings.loadType != AudioClipLoadType.Streaming)
                {
                    settings.loadType = AudioClipLoadType.Streaming;
                    dirty = true;
                }
                if (settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    dirty = true;
                }
                if (Mathf.Abs(settings.quality - 0.72f) > 0.02f)
                {
                    settings.quality = 0.72f;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                    Debug.Log($"[AudioOptimize] Đã tối ưu BGM Streaming+Vorbis(0.72): {p}");
                }
            }
        }

        private static void CreateMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader dissolveShader = Shader.Find("ZombieWar/URP/ZombieDissolveLit");
            Texture2D asphaltTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_Terrain_Dirt.png");
            Texture2D dirtNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_Terrain_Dirt_N.png");
            Texture2D concreteTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_ConcretePad.png");
            Texture2D concreteNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_ConcretePad_N.png");
            Texture2D rampTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_RampMetal.png");
            Texture2D rampNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_RampMetal_N.png");
            Texture2D fortWallTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_FortStoneWall.png");
            Texture2D fortWallNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_FortStoneWall_N.png");
            Texture2D softGlow = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/VFX_SoftGlow.png");

            var groundMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_ArenaGround.mat", urpLit);
            groundMat.SetColor("_BaseColor", Color.white);
            groundMat.SetTexture("_BaseMap", asphaltTex);
            groundMat.SetTextureScale("_BaseMap", new Vector2(14f, 14f));
            if (dirtNormal != null)
            {
                groundMat.SetTexture("_BumpMap", dirtNormal);
                groundMat.SetFloat("_BumpScale", 0.85f);
                groundMat.EnableKeyword("_NORMALMAP");
            }
            groundMat.SetFloat("_Smoothness", 0.10f);
            EditorUtility.SetDirty(groundMat);

            var padMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_CommandPad.mat", urpLit);
            padMat.SetColor("_BaseColor", Color.white);
            padMat.SetTexture("_BaseMap", concreteTex);
            padMat.SetTextureScale("_BaseMap", new Vector2(2.5f, 2.5f));
            if (concreteNormal != null)
            {
                padMat.SetTexture("_BumpMap", concreteNormal);
                padMat.SetFloat("_BumpScale", 0.9f);
                padMat.EnableKeyword("_NORMALMAP");
            }
            padMat.SetFloat("_Smoothness", 0.16f);
            EditorUtility.SetDirty(padMat);

            var rampMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_RampSteel.mat", urpLit);
            rampMat.SetColor("_BaseColor", Color.white);
            rampMat.SetTexture("_BaseMap", rampTex);
            rampMat.SetTextureScale("_BaseMap", new Vector2(2f, 3.5f));
            if (rampNormal != null)
            {
                rampMat.SetTexture("_BumpMap", rampNormal);
                rampMat.SetFloat("_BumpScale", 1.15f);
                rampMat.EnableKeyword("_NORMALMAP");
            }
            rampMat.SetFloat("_Metallic", 0.42f);
            rampMat.SetFloat("_Smoothness", 0.40f);
            EditorUtility.SetDirty(rampMat);

            var stripeMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_HazardStripe.mat", urpLit);
            stripeMat.SetColor("_BaseColor", ZombieWarPalette.AccentAmber);
            stripeMat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(stripeMat);

            var wallMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_FortWall.mat", urpLit);
            wallMat.SetColor("_BaseColor", Color.white);
            wallMat.SetTexture("_BaseMap", fortWallTex);
            wallMat.SetTextureScale("_BaseMap", new Vector2(3.5f, 1.2f));
            if (fortWallNormal != null)
            {
                wallMat.SetTexture("_BumpMap", fortWallNormal);
                wallMat.SetFloat("_BumpScale", 1.35f);
                wallMat.EnableKeyword("_NORMALMAP");
            }
            wallMat.SetFloat("_Smoothness", 0.14f);
            EditorUtility.SetDirty(wallMat);

            // Vật liệu phát sáng HDR cho đèn trại, đèn pha tháp canh và lồng đèn ma mị
            var lanternWarm = CreateOrLoadMat("Assets/_Game/Materials/Mat_LanternWarm.mat", urpUnlit);
            lanternWarm.SetColor("_BaseColor", ZombieWarPalette.BeaconAmberHDR);
            EditorUtility.SetDirty(lanternWarm);

            var lanternTeal = CreateOrLoadMat("Assets/_Game/Materials/Mat_LanternTeal.mat", urpUnlit);
            lanternTeal.SetColor("_BaseColor", ZombieWarPalette.LanternTealHDR);
            EditorUtility.SetDirty(lanternTeal);

            // Vật liệu đá vách núi hoàng hôn đồng bộ Art Bible cho SM_Cliffs & dãy núi xa (tránh mảng xanh lá chói)
            Texture2D rockTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_Terrain_Rock.png");
            Texture2D rockNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/Tex_Terrain_Rock_N.png");
            var cliffMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_CanyonCliff.mat", urpLit);
            cliffMat.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.84f, 1f));
            cliffMat.SetTexture("_BaseMap", rockTex);
            cliffMat.SetTextureScale("_BaseMap", new Vector2(4f, 3f));
            if (rockNormal != null)
            {
                cliffMat.SetTexture("_BumpMap", rockNormal);
                cliffMat.SetFloat("_BumpScale", 1.2f);
                cliffMat.EnableKeyword("_NORMALMAP");
            }
            cliffMat.SetFloat("_Smoothness", 0.10f);
            EditorUtility.SetDirty(cliffMat);

            // Đồng bộ tông hoàng hôn ấm trầm nhẹ cho vật liệu thiên nhiên nhập về để hòa quyện 100% Art Bible
            HarmonizeImportedMaterialTint("Assets/_ExternalAssets/Models/VertexRageStudio/LowPolyNatureEssentials/Materials/Base Material.mat", new Color(0.84f, 0.78f, 0.70f, 1f), 0.12f);
            HarmonizeImportedMaterialTint("Assets/_ExternalAssets/Models/ithappy/Apocalypse_Free/Materials/Color.mat", new Color(0.88f, 0.83f, 0.76f, 1f), 0.14f);

            // Tạo 4 TerrainLayer chuẩn URP cho địa hình tự nhiên
            CreateTerrainLayer("Assets/_Game/Materials/TerrainLayers/TL_WastelandDirt.terrainlayer",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Dirt.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Dirt_N.png",
                new Vector2(10f, 10f), 0.08f, 0f, 0.9f);
            CreateTerrainLayer("Assets/_Game/Materials/TerrainLayers/TL_CrackedAsphalt.terrainlayer",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Road.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Road_N.png",
                new Vector2(8f, 8f), 0.16f, 0.04f, 1.0f);
            CreateTerrainLayer("Assets/_Game/Materials/TerrainLayers/TL_DryGrass.terrainlayer",
                "Assets/_Game/Materials/Textures/Tex_Terrain_DryGrass.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_DryGrass_N.png",
                new Vector2(9f, 9f), 0.06f, 0f, 0.85f);
            CreateTerrainLayer("Assets/_Game/Materials/TerrainLayers/TL_CanyonRock.terrainlayer",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Rock.png",
                "Assets/_Game/Materials/Textures/Tex_Terrain_Rock_N.png",
                new Vector2(11f, 11f), 0.14f, 0.05f, 1.25f);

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

            var partAdd = CreateOrLoadMat("Assets/_Game/Materials/Mat_ParticleAdditive.mat", urpParticle);
            ConfigureUrpParticleMat(partAdd, softGlow, true);

            var partAlpha = CreateOrLoadMat("Assets/_Game/Materials/Mat_ParticleAlpha.mat", urpParticle);
            ConfigureUrpParticleMat(partAlpha, softGlow, false);

            Texture2D bloodDrop = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Materials/Textures/VFX_BloodDrop.png");
            var bloodPartMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_BloodParticle.mat", urpParticle);
            ConfigureUrpParticleMat(bloodPartMat, bloodDrop != null ? bloodDrop : softGlow, false);

            var medkitWhite = CreateOrLoadMat("Assets/_Game/Materials/Mat_MedkitWhite.mat", urpLit);
            medkitWhite.SetColor("_BaseColor", ZombieWarPalette.MedkitWhite);
            medkitWhite.SetFloat("_Smoothness", 0.42f);
            EditorUtility.SetDirty(medkitWhite);

            var medkitCross = CreateOrLoadMat("Assets/_Game/Materials/Mat_MedkitCross.mat", urpLit);
            medkitCross.SetColor("_BaseColor", ZombieWarPalette.MedkitCrossRed);
            medkitCross.EnableKeyword("_EMISSION");
            medkitCross.SetColor("_EmissionColor", new Color(1.5f, 0.14f, 0.14f, 1f));
            medkitCross.SetFloat("_Smoothness", 0.45f);
            EditorUtility.SetDirty(medkitCross);

            var medkitBeacon = CreateOrLoadMat("Assets/_Game/Materials/Mat_MedkitBeacon.mat", urpUnlit);
            medkitBeacon.SetColor("_BaseColor", new Color(0.25f, 1.85f, 0.85f, 1f));
            EditorUtility.SetDirty(medkitBeacon);

            var tracerMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_BulletTracer.mat", urpParticle);
            ConfigureUrpParticleMat(tracerMat, softGlow, true);

            if (dissolveShader != null)
            {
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

                var scMat = CreateOrLoadMat("Assets/_Game/Materials/Mat_ShirtlessClothes_Dissolve.mat", dissolveShader);
                scMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Textures/ZombieBB_Clothes_AlbedoTransparency.png"));
                scMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_ExternalAssets/Animations/Free_Shirtless_Zombie/NewPunch/ShirtlessZombieFree/Textures/ZombieBB_Clothes_Normal.png"));
                scMat.SetColor("_BaseColor", Color.white);
                scMat.SetFloat("_Smoothness", 0.2f);
                scMat.SetColor("_HitColor", ZombieWarPalette.HitFlashHDR);
                scMat.SetColor("_EdgeColor", ZombieWarPalette.DissolveEdgeHDR);
                scMat.SetFloat("_DissolveScale", 12f);
                EditorUtility.SetDirty(scMat);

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
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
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

        private static void HarmonizeImportedMaterialTint(string matPath, Color duskTint, float smoothness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", duskTint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
        }

        private static void CreateTerrainLayer(
            string savePath,
            string diffusePath,
            string normalPath,
            Vector2 tileSize,
            float smoothness,
            float metallic,
            float normalScale)
        {
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(savePath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, savePath);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diffusePath);
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            layer.tileSize = tileSize;
            layer.tileOffset = Vector2.zero;
            layer.smoothness = smoothness;
            layer.metallic = metallic;
            layer.normalScale = normalScale;
            layer.specular = new Color(0.18f, 0.16f, 0.15f, 1f);
            EditorUtility.SetDirty(layer);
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

            var idleClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Stand--Idle.anim.fbx");
            var walkClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Walk_N.anim.fbx");
            var runNClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Run_N.anim.fbx");
            var runSClip = LoadFirstClip("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/Locomotion--Run_S.anim.fbx");
            var combatIdleClip = LoadFirstClip("Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_idle.FBX");
            var combatRunClip = LoadFirstClip("Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_run.FBX");
            var combatShootClip = LoadFirstClip("Assets/_ExternalAssets/Animations/Toon_Soldiers_WW2_Demo/ToonSoldiers_WW2_demo/animation/infantry_combat_shoot.FBX");

            string soldierCtrlPath = "Assets/_Game/Animators/SoldierAnimator.controller";
            if (File.Exists(Path.GetFullPath(soldierCtrlPath)))
                AssetDatabase.DeleteAsset(soldierCtrlPath);

            var soldierCtrl = AnimatorController.CreateAnimatorControllerAtPath(soldierCtrlPath);
            soldierCtrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            soldierCtrl.AddParameter("ShootBlend", AnimatorControllerParameterType.Float);
            soldierCtrl.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            soldierCtrl.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            soldierCtrl.AddParameter("IsShooting", AnimatorControllerParameterType.Bool);
            soldierCtrl.AddParameter("Fire", AnimatorControllerParameterType.Trigger);

            // BlendTree chuẩn 4 giai đoạn: Đứng yên (0,0) -> Đi bộ (0.5,0) -> Chạy (1,0) -> Chạy bắn (1,1)
            var baseSm = soldierCtrl.layers[0].stateMachine;
            var locoState = soldierCtrl.CreateBlendTreeInController("LocomotionBlendTree", out BlendTree soldierTree, 0);
            soldierTree.blendType = BlendTreeType.FreeformCartesian2D;
            soldierTree.blendParameter = "Speed";
            soldierTree.blendParameterY = "ShootBlend";
            soldierTree.AddChild(idleClip != null ? idleClip : combatIdleClip, new Vector2(0.0f, 0.0f));       // Đứng yên
            soldierTree.AddChild(walkClip != null ? walkClip : combatRunClip, new Vector2(0.5f, 0.0f));        // Đi bộ
            soldierTree.AddChild(runNClip != null ? runNClip : combatRunClip, new Vector2(1.0f, 0.0f));        // Chạy
            soldierTree.AddChild(combatIdleClip != null ? combatIdleClip : idleClip, new Vector2(0.0f, 1.0f)); // Đứng bắn
            var shootWalkClip = combatRunClip != null ? combatRunClip : walkClip;
            var shootRunClip = combatRunClip != null ? combatRunClip : runNClip;
            soldierTree.AddChild(shootWalkClip, new Vector2(0.5f, 1.0f));                                       // Đi bắn
            soldierTree.AddChild(shootRunClip, new Vector2(1.0f, 1.0f));                                        // Chạy bắn
            var treeChildren = soldierTree.children;
            if (treeChildren.Length >= 6)
            {
                treeChildren[4].timeScale = 0.72f;
                treeChildren[5].timeScale = 1.08f;
                soldierTree.children = treeChildren;
            }
            baseSm.defaultState = locoState;

            var upperLayer = new AnimatorControllerLayer
            {
                name = "UpperBodyCombat",
                avatarMask = mask,
                defaultWeight = 0f,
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

            var zombieReachClip = CreateZombieReachClip("Assets/_Game/Animators/Zombie_Reach.anim");
            var zombieAttackClip = CreateZombieAttackClip("Assets/_Game/Animators/Zombie_AttackSwipe.anim");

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

            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_MuzzleFlash.prefab", root =>
            {
                var ps = ConfigureBasePS(root, 0.18f, 0.08f, 0.14f, 1.5f, 3.5f, 0.35f, 0.65f, ZombieWarPalette.MuzzleAmberHDR, addMat, 10);
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 22f;
                shape.radius = 0.06f;
                AddSizeFade(ps);
                AddColorFade(ps, ZombieWarPalette.MuzzleAmberHDR, new Color(1f, 0.4f, 0.05f, 0f));

                var lightGo = new GameObject("FlashLight");
                lightGo.transform.SetParent(root.transform, false);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = ZombieWarPalette.CampLampWarm;
                l.intensity = 4.5f;
                l.range = 6.5f;
                l.shadows = LightShadows.None;
            });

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

            var bloodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_BloodParticle.mat");
            if (bloodMat == null) bloodMat = alphaMat;

            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_ZombieBlood.prefab", root =>
            {
                // Lớp 1: Tia máu phụt có hướng tự nhiên (StretchedBillboard vừa độ dài, không bị nhọn cứng)
                Color arterialRed = new Color(0.84f, 0.05f, 0.08f, 0.96f);
                Color darkBlood = new Color(0.28f, 0.01f, 0.02f, 0f);
                var jet = ConfigureBasePS(root, 0.52f, 0.22f, 0.44f, 4.4f, 8.8f, 0.14f, 0.26f, arterialRed, bloodMat, 20);
                var jetMain = jet.main;
                jetMain.gravityModifier = 2.4f;
                var jetShape = jet.shape;
                jetShape.shapeType = ParticleSystemShapeType.Cone;
                jetShape.angle = 30f;
                jetShape.radius = 0.10f;
                var jetRend = root.GetComponent<ParticleSystemRenderer>();
                jetRend.renderMode = ParticleSystemRenderMode.Stretch;
                jetRend.lengthScale = 1.35f;
                jetRend.velocityScale = 0.14f;
                AddSizeFade(jet);
                AddColorFade(jet, arterialRed, darkBlood);

                // Lớp 2: Sương máu bung ngay tại vết đạn giúp mỗi phát trúng nổi bật tức thì
                var mistGo = new GameObject("BloodMist");
                mistGo.transform.SetParent(root.transform, false);
                var mist = ConfigureBasePS(mistGo, 0.46f, 0.22f, 0.42f, 1.0f, 2.8f, 0.42f, 0.80f, new Color(0.68f, 0.04f, 0.06f, 0.86f), alphaMat, 10);
                var mistMain = mist.main;
                mistMain.gravityModifier = 0.35f;
                var mistShape = mist.shape;
                mistShape.shapeType = ParticleSystemShapeType.Sphere;
                mistShape.radius = 0.16f;
                AddSizeGrowThenFade(mist);
                AddColorFade(mist, new Color(0.72f, 0.05f, 0.07f, 0.85f), new Color(0.22f, 0.01f, 0.02f, 0f));

                // Lớp 3: Giọt máu văng tỏa rơi xuống nền đất (hạt tròn tự nhiên)
                var dropGo = new GameObject("BloodDroplets");
                dropGo.transform.SetParent(root.transform, false);
                var drops = ConfigureBasePS(dropGo, 0.65f, 0.30f, 0.56f, 2.4f, 6.2f, 0.12f, 0.25f, arterialRed, bloodMat, 18);
                var dropMain = drops.main;
                dropMain.gravityModifier = 2.9f;
                var dropShape = drops.shape;
                dropShape.shapeType = ParticleSystemShapeType.Hemisphere;
                dropShape.radius = 0.18f;
                AddSizeFade(drops);
                AddColorFade(drops, new Color(0.82f, 0.05f, 0.07f, 0.96f), darkBlood);
            });

            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_MedkitHeal.prefab", root =>
            {
                Color healBright = new Color(0.25f, 1.65f, 0.72f, 1f);
                var sparks = ConfigureBasePS(root, 0.85f, 0.45f, 0.78f, 1.8f, 4.2f, 0.16f, 0.34f, healBright, addMat, 20);
                var sMain = sparks.main;
                sMain.gravityModifier = -0.55f;
                var sShape = sparks.shape;
                sShape.shapeType = ParticleSystemShapeType.Circle;
                sShape.radius = 0.55f;
                sShape.rotation = new Vector3(-90f, 0f, 0f);
                AddSizeFade(sparks);
                AddColorFade(sparks, healBright, new Color(0.15f, 0.85f, 0.45f, 0f));
            });

            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_BombExplosion.prefab", root =>
            {
                var core = ConfigureBasePS(root, 0.9f, 0.24f, 0.46f, 1.4f, 4.2f, 0.85f, 1.65f, ZombieWarPalette.ExplosionCoreHDR, addMat, 14);
                var coreShape = core.shape;
                coreShape.shapeType = ParticleSystemShapeType.Sphere;
                coreShape.radius = 0.45f;
                AddSizeFade(core);
                AddColorFade(core, ZombieWarPalette.ExplosionCoreHDR, new Color(0.65f, 0.08f, 0.01f, 0f));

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

            // 5. Lửa trại & thùng dầu cháy (Looping Fire + Embers + Smoke)
            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_CampfireFlame.prefab", root =>
            {
                var flame = ConfigureLoopingPS(root, 0.45f, 0.85f, 0.9f, 2.0f, 0.32f, 0.62f, ZombieWarPalette.FireFlameHDR, addMat, 14f, 28);
                var fShape = flame.shape;
                fShape.shapeType = ParticleSystemShapeType.Cone;
                fShape.angle = 14f;
                fShape.radius = 0.24f;
                fShape.rotation = new Vector3(-90f, 0f, 0f);
                AddSizeFade(flame);
                AddColorFade(flame, ZombieWarPalette.FireFlameHDR, new Color(0.95f, 0.22f, 0.02f, 0f));

                var emberGo = new GameObject("Embers");
                emberGo.transform.SetParent(root.transform, false);
                emberGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                var embers = ConfigureLoopingPS(emberGo, 1.1f, 2.2f, 1.4f, 2.8f, 0.06f, 0.13f, ZombieWarPalette.FireEmberHDR, addMat, 7f, 24);
                var eShape = embers.shape;
                eShape.shapeType = ParticleSystemShapeType.Cone;
                eShape.angle = 26f;
                eShape.radius = 0.28f;
                eShape.rotation = new Vector3(-90f, 0f, 0f);
                AddSizeFade(embers);
                AddColorFade(embers, ZombieWarPalette.TracerGoldHDR, new Color(0.8f, 0.18f, 0.02f, 0f));

                var smokeGo = new GameObject("CampSmoke");
                smokeGo.transform.SetParent(root.transform, false);
                smokeGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                var smoke = ConfigureLoopingPS(smokeGo, 2.0f, 3.4f, 0.8f, 1.4f, 0.45f, 0.95f, ZombieWarPalette.SmokeDark, alphaMat, 4.5f, 20);
                var sShape = smoke.shape;
                sShape.shapeType = ParticleSystemShapeType.Cone;
                sShape.angle = 18f;
                sShape.radius = 0.22f;
                sShape.rotation = new Vector3(-90f, 0f, 0f);
                AddSizeGrowThenFade(smoke);
                AddColorFade(smoke, new Color(0.18f, 0.17f, 0.18f, 0.48f), new Color(0.12f, 0.12f, 0.14f, 0f));
            });

            // 6. Cột khói đen xác trực thăng / xe tăng hỏng bốc lên bầu trời hoàng hôn
            SaveVfxPrefab("Assets/_Game/Prefabs/VFX/VFX_WreckSmoke.prefab", root =>
            {
                var plume = ConfigureLoopingPS(root, 3.5f, 5.5f, 1.3f, 2.2f, 1.1f, 2.4f, ZombieWarPalette.SmokeDark, alphaMat, 5.5f, 36);
                var pShape = plume.shape;
                pShape.shapeType = ParticleSystemShapeType.Cone;
                pShape.angle = 16f;
                pShape.radius = 0.65f;
                pShape.rotation = new Vector3(-80f, 18f, 0f);
                AddSizeGrowThenFade(plume);
                AddColorFade(plume, new Color(0.14f, 0.13f, 0.15f, 0.68f), new Color(0.10f, 0.11f, 0.14f, 0f));

                var sparkGo = new GameObject("WreckSparks");
                sparkGo.transform.SetParent(root.transform, false);
                var sparks = ConfigureLoopingPS(sparkGo, 1.2f, 2.4f, 1.5f, 3.0f, 0.08f, 0.16f, ZombieWarPalette.FireEmberHDR, addMat, 5f, 20);
                var spShape = sparks.shape;
                spShape.shapeType = ParticleSystemShapeType.Cone;
                spShape.angle = 24f;
                spShape.radius = 0.55f;
                spShape.rotation = new Vector3(-84f, 12f, 0f);
                AddSizeFade(sparks);
                AddColorFade(sparks, ZombieWarPalette.FireFlameHDR, new Color(0.85f, 0.22f, 0.02f, 0f));
            });
        }

        private static ParticleSystem ConfigureLoopingPS(
            GameObject go, float lifeMin, float lifeMax,
            float speedMin, float speedMax, float sizeMin, float sizeMax,
            Color startColor, Material mat, float rateOverTime, int maxParticles)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 4f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = startColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;

            var em = ps.emission;
            em.rateOverTime = rateOverTime;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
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

            // Súng 1: M4-Tactical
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

            // Súng 2: JackHammer Shotgun Nổ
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

            // Cập nhật ScriptableObject 2 súng TẠI CHỖ để luôn giữ nguyên modelPrefab mà người dùng đã tùy chọn!
            var arCfg = LoadOrCreateAsset<WeaponConfig>("Assets/_Game/Data/Weapons/Weapon_M4Tactical.asset");
            arCfg.tenVuKhi = "M4-TACTICAL";
            arCfg.loaiSung = "SÚNG TRƯỜNG";
            arCfg.chiSoAmThanh = 0;
            arCfg.damage = 28f;
            arCfg.tocDoBan = 8.5f;
            arCfg.soVienDanToa = 1;
            arCfg.gocTanDan = 2.2f;
            arCfg.tamBan = 34f;
            arCfg.dungLuongBangDan = 30;
            arCfg.thoiGianNapDan = 1.50f;
            arCfg.lucDayLui = 3.2f;
            arCfg.doGiatLui = 0.07f;
            arCfg.gocNangNong = 4.2f;
            arCfg.doRungCamera = 0.13f;
            arCfg.tiLeTiaLua = 0.9f;
            arCfg.doRongTiaDan = 0.055f;
            arCfg.coDanNoLan = false;
            arCfg.banKinhNoLan = 0f;
            if (arCfg.modelPrefab == null) arCfg.modelPrefab = arPrefab;
            EditorUtility.SetDirty(arCfg);

            var sgCfg = LoadOrCreateAsset<WeaponConfig>("Assets/_Game/Data/Weapons/Weapon_JackHammer.asset");
            sgCfg.tenVuKhi = "JACKHAMMER";
            sgCfg.loaiSung = "SHOTGUN";
            sgCfg.chiSoAmThanh = 1;
            sgCfg.damage = 24f;
            sgCfg.tocDoBan = 1.65f;
            sgCfg.soVienDanToa = 6;
            sgCfg.gocTanDan = 11.5f;
            sgCfg.tamBan = 24f;
            sgCfg.dungLuongBangDan = 8;
            sgCfg.thoiGianNapDan = 1.85f;
            sgCfg.lucDayLui = 8.2f;
            sgCfg.doGiatLui = 0.16f;
            sgCfg.gocNangNong = 11f;
            sgCfg.doRungCamera = 0.34f;
            sgCfg.tiLeTiaLua = 1.55f;
            sgCfg.doRongTiaDan = 0.085f;
            sgCfg.coDanNoLan = true;
            sgCfg.banKinhNoLan = 2.6f;
            if (sgCfg.modelPrefab == null) sgCfg.modelPrefab = sgPrefab;
            EditorUtility.SetDirty(sgCfg);

            // Vật liệu vật lý thật cho Lựu đạn (nảy 1-2 nhịp đầm tay, có ma sát lăn)
            var physMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Game/Data/Physics/PM_GrenadeBounce.physicMaterial");
            if (physMat == null)
            {
                physMat = new PhysicsMaterial("PM_GrenadeBounce");
                AssetDatabase.CreateAsset(physMat, "Assets/_Game/Data/Physics/PM_GrenadeBounce.physicMaterial");
            }
            physMat.bounciness = 0.34f;
            physMat.dynamicFriction = 0.62f;
            physMat.staticFriction = 0.68f;
            physMat.bounceCombine = PhysicsMaterialCombine.Average;
            physMat.frictionCombine = PhysicsMaterialCombine.Maximum;
            EditorUtility.SetDirty(physMat);

            var bombMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GrenadeBody.mat");
            var ringMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GrenadeRing.mat");
            var tracerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_BulletTracer.mat");

            var bombGo = new GameObject("Bomb_FragGrenade");
            int bombLayer = LayerMask.NameToLayer("Bomb");
            if (bombLayer >= 0) bombGo.layer = bombLayer;

            var rb = bombGo.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.35f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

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
            bombGo.AddComponent<BombController>();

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

        private static void CreateMedkitPrefab()
        {
            var whiteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_MedkitWhite.mat");
            var crossMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_MedkitCross.mat");
            var metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_GunMetal.mat");
            var beaconMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Mat_MedkitBeacon.mat");

            var root = new GameObject("Pickup_Medkit");
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.35f;
            col.center = new Vector3(0f, 0.2f, 0f);

            // Thân hộp cấp cứu trắng sạch + tay cầm & chốt đen
            AddPart(root, "CaseBody", PrimitiveType.Cube, Vector3.zero, new Vector3(0.76f, 0.44f, 0.56f), whiteMat);
            AddPart(root, "LidTrim", PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), new Vector3(0.79f, 0.05f, 0.59f), metalMat);
            AddPart(root, "HandleTop", PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f), new Vector3(0.28f, 0.055f, 0.07f), metalMat);
            AddPart(root, "HandleLeft", PrimitiveType.Cube, new Vector3(-0.12f, 0.25f, 0f), new Vector3(0.05f, 0.09f, 0.07f), metalMat);
            AddPart(root, "HandleRight", PrimitiveType.Cube, new Vector3(0.12f, 0.25f, 0f), new Vector3(0.05f, 0.09f, 0.07f), metalMat);

            // Chữ thập đỏ nổi trên mặt trên và 2 mặt trước/sau để nhìn rõ ở mọi góc camera
            AddPart(root, "CrossTopH", PrimitiveType.Cube, new Vector3(0f, 0.23f, 0f), new Vector3(0.30f, 0.025f, 0.10f), crossMat);
            AddPart(root, "CrossTopV", PrimitiveType.Cube, new Vector3(0f, 0.23f, 0f), new Vector3(0.10f, 0.025f, 0.30f), crossMat);
            AddPart(root, "CrossFrontH", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.29f), new Vector3(0.28f, 0.085f, 0.025f), crossMat);
            AddPart(root, "CrossFrontV", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.29f), new Vector3(0.085f, 0.26f, 0.025f), crossMat);
            AddPart(root, "CrossBackH", PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.29f), new Vector3(0.28f, 0.085f, 0.025f), crossMat);
            AddPart(root, "CrossBackV", PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.29f), new Vector3(0.085f, 0.26f, 0.025f), crossMat);

            // Vòng sáng xanh mỏng dưới đáy giúp nhận biết hộp cấp cứu ngay lập tức trên nền đất hoàng hôn
            AddPart(root, "HealHalo", PrimitiveType.Cylinder, new Vector3(0f, -0.32f, 0f), new Vector3(0.95f, 0.015f, 0.95f), beaconMat);

            root.AddComponent<MedkitPickup>();

            PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Pickups/Pickup_Medkit.prefab");
            Object.DestroyImmediate(root);
        }

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
                return existing;
            var a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static T RecreateAsset<T>(string path) where T : ScriptableObject
        {
            if (File.Exists(Path.GetFullPath(path)))
                AssetDatabase.DeleteAsset(path);
            var a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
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

            // 1. Zombie Thường (68 kg — đầm tay vừa phải)
            BuildZombiePrefab(
                "Assets/_Game/Prefabs/Enemies/Zombie_Normal.prefab",
                z1Prefab, zCtrl,
                LoaiZombie.Thuong, 72f, 3.25f, 10f, 1.75f, 100,
                68f, 0.65f, 1.0f,
                1.12f, 0.45f, 2.05f,
                rend => new[] { z1Dissolve });

            // 2. Zombie Chạy Nhanh (48 kg — nhẹ hơn, bị bom hất bay xa hơn!)
            BuildZombiePrefab(
                "Assets/_Game/Prefabs/Enemies/Zombie_Runner.prefab",
                shirtlessPrefab, zCtrl,
                LoaiZombie.ChayNhanh, 55f, 4.65f, 12f, 1.75f, 150,
                48f, 0.45f, 1.15f,
                1.12f, 0.45f, 2.05f,
                rend => MapShirtlessMaterials(rend.sharedMaterials, sbDissolve, scDissolve));

            // 3. Boss Khổng Lồ (290 kg — siêu đầm nặng, trúng bom chỉ loạng choạng trượt lùi!)
            BuildZombiePrefab(
                "Assets/_Game/Prefabs/Enemies/Zombie_GiantBoss.prefab",
                shirtlessPrefab, zCtrl,
                LoaiZombie.BossKhongLo, 560f, 2.75f, 28f, 2.85f, 1000,
                290f, 1.6f, 0.45f,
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
            LoaiZombie loai,
            float hp, float speed, float damage, float atkRange, int score,
            float khoiLuong, float lucCanKhongKhi, float heSoChiuLucNo,
            float visualScale, float radius, float height,
            System.Func<Renderer, Material[]> matMapper)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(savePath));
            int zombieLayer = LayerMask.NameToLayer("Zombie");
            if (zombieLayer >= 0) root.layer = zombieLayer;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = 0;
            agent.speed = speed;
            agent.angularSpeed = 360f;
            agent.acceleration = 14f;
            agent.radius = radius;
            agent.height = height;
            agent.stoppingDistance = Mathf.Max(0.8f, atkRange * 0.72f);
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.mass = khoiLuong;
            rb.linearDamping = lucCanKhongKhi;
            rb.angularDamping = loai == LoaiZombie.BossKhongLo ? 5.5f : 2.5f;
            rb.interpolation = RigidbodyInterpolation.None;

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = radius;
            col.height = height;
            col.center = new Vector3(0f, height * 0.5f, 0f);

            root.AddComponent<ZombieView>();
            var zCtrlComp = root.AddComponent<ZombieController>();
            zCtrlComp.CauHinhChiSo(loai, hp, speed, damage, atkRange, score, khoiLuong, lucCanKhongKhi, heSoChiuLucNo);

            if (visualSource != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(visualSource);
                PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                visual.name = "Model";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * visualScale;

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
                    anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                }

                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = matMapper(r);
                    if (r is SkinnedMeshRenderer smr)
                        smr.updateWhenOffscreen = false;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
        }

        private static void CreatePlayerPrefab()
        {
            var urpSource = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_ExternalAssets/Models/Survivalist_Character/Survivalist/Prefab/URP.prefab");
            var soldierCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Game/Animators/SoldierAnimator.controller");
            var arCfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Game/Data/Weapons/Weapon_M4Tactical.asset");
            var sgCfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Game/Data/Weapons/Weapon_JackHammer.asset");
            var bombPrefab = AssetDatabase.LoadAssetAtPath<BombController>("Assets/_Game/Prefabs/Weapons/Bomb_FragGrenade.prefab");

            var root = new GameObject("Soldier_Player");
            root.tag = "Player";
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) root.layer = playerLayer;

            var cc = root.AddComponent<CharacterController>();
            cc.radius = 0.40f;
            cc.height = 1.85f;
            cc.center = new Vector3(0f, 0.925f, 0f);
            cc.skinWidth = 0.04f;
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.45f;

            var imp = root.AddComponent<CinemachineImpulseSource>();
            imp.DefaultVelocity = new Vector3(0f, -1f, 0f);

            Animator charAnim = null;
            if (urpSource != null)
            {
                var temp = (GameObject)PrefabUtility.InstantiatePrefab(urpSource);
                PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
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

            var mountGo = new GameObject("WeaponMount");
            mountGo.transform.SetParent(root.transform, false);
            mountGo.transform.localPosition = new Vector3(0.24f, 1.24f, 0.44f);
            mountGo.transform.localRotation = Quaternion.identity;

            Transform backHolster = null;
            Transform handSocket = null;
            if (charAnim != null && charAnim.isHuman)
            {
                Transform spine = charAnim.GetBoneTransform(HumanBodyBones.UpperChest);
                if (spine == null) spine = charAnim.GetBoneTransform(HumanBodyBones.Chest);
                if (spine != null)
                {
                    var holsterGo = new GameObject("WeaponBackHolster");
                    holsterGo.transform.SetParent(spine, false);
                    holsterGo.transform.localPosition = SoldierView.BackHolsterLocalPos;
                    holsterGo.transform.localRotation = SoldierView.BackHolsterLocalRot;
                    backHolster = holsterGo.transform;
                }

                Transform handR = charAnim.GetBoneTransform(HumanBodyBones.RightHand);
                if (handR != null)
                {
                    var handGo = new GameObject("WeaponHandSocket");
                    handGo.transform.SetParent(handR, false);
                    handGo.transform.localPosition = SoldierView.HandSocketLocalPos;
                    handGo.transform.localRotation = Quaternion.Euler(SoldierView.HandSocketLocalEuler);
                    handSocket = handGo.transform;
                }
            }

            var viewComp = root.AddComponent<SoldierView>();
            viewComp.CauHinhView(mountGo.transform, charAnim, backHolster, handSocket);

            var ctrlComp = root.AddComponent<SoldierController>();
            ctrlComp.CauHinhRuntime(null, null, new[] { arCfg, sgCfg }, bombPrefab, viewComp);

            PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Player/Soldier_Player.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
