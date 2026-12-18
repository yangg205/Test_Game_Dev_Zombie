using UnityEngine;
using ZombieWar.Controllers;

namespace ZombieWar.Views
{
    /// <summary>
    /// Viền năng lượng Đen - Đỏ (Bloodlines Obsidian & Crimson) ôm sát địa hình 4 cạnh chiến trường,
    /// gồm khung viền đen nền tương phản cao kết hợp 3 tầng tia đỏ rực phát sáng, trụ đen-đỏ ở 4 góc/trung điểm và tàn lửa đỏ đen bay lên.
    /// Thiết kế siêu nhẹ (0 GC mỗi frame) chạy mượt 60–90 FPS trên iOS & Android.
    /// </summary>
    public class ArenaBoundaryNeonVFX : MonoBehaviour
    {
        [Header("Kích thước khu giới hạn (tâm 0,0)")]
        [SerializeField] private float nuaKichThuocX = 28.0f;
        [SerializeField] private float nuaKichThuocZ = 28.0f;
        [SerializeField] private int soDoanMoiCanh = 28;

        [Header("Màu viền Đen - Đỏ (Bloodlines)")]
        [SerializeField] private Color mauVienDen      = new Color(0.04f, 0.02f, 0.02f, 0.94f); // Đen tuyền tương phản cao
        [SerializeField] private Color mauDoChinh      = new Color(0.92f, 0.06f, 0.08f, 0.95f); // #EB0F14 đỏ máu rực
        [SerializeField] private Color mauDoLoiSang    = new Color(1.00f, 0.24f, 0.20f, 1.00f); // #FF3D33 lõi đỏ tươi
        [SerializeField] private Color mauHatTanLua    = new Color(0.95f, 0.14f, 0.12f, 0.85f);

        private LineRenderer[] _cacTiaVien;
        private Material _vatLieuVienDen;
        private Material _vatLieuLine;
        private Material _vatLieuHat;
        private Transform _player;
        private Color _mauGocTang0;
        private Color _mauGocTang1;
        private Color _mauGocTang2;

        public float NuaKichThuocX => nuaKichThuocX;
        public float NuaKichThuocZ => nuaKichThuocZ;

        public void CauHinh(float halfX, float halfZ)
        {
            nuaKichThuocX = halfX;
            nuaKichThuocZ = halfZ;
        }

        private void Start()
        {
            var soldier = FindAnyObjectByType<SoldierController>();
            if (soldier != null) _player = soldier.transform;

            DungHeThongVienNeon();
        }

        private void OnDestroy()
        {
            if (_vatLieuVienDen != null) Destroy(_vatLieuVienDen);
            if (_vatLieuLine != null) Destroy(_vatLieuLine);
            if (_vatLieuHat != null) Destroy(_vatLieuHat);
        }

        private void DungHeThongVienNeon()
        {
            Terrain terrain = FindAnyObjectByType<Terrain>();
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                              ?? Shader.Find("Universal Render Pipeline/Unlit")
                              ?? Shader.Find("Sprites/Default");
            if (unlitShader == null) return;

            // Vật liệu Đen tuyền (Alpha Blend - vẽ nền viền đen phía sau để đỏ máu nổi bật tuyệt đối)
            _vatLieuVienDen = new Material(unlitShader);
            CauHinhVatLieuAlpha(_vatLieuVienDen, mauVienDen, 2995);

            // Vật liệu Đỏ rực phát sáng (Additive - lõi năng lượng đỏ máu chạy trong lòng viền đen)
            _vatLieuLine = new Material(unlitShader);
            CauHinhVatLieuAdditive(_vatLieuLine, mauDoChinh, 3005);

            // 1. Dải viền Đen nền (2 tầng dưới) + 3 tầng tia Đỏ máu phát sáng bám sát địa hình 4 cạnh
            float[] doCaoTang = { 0.20f, 0.82f, 1.46f };
            float[] doRongDen = { 0.44f, 0.24f, 0.14f };
            float[] doRongDo  = { 0.17f, 0.095f, 0.06f };
            float[] alphaDo   = { 0.96f, 0.78f, 0.56f };

            _mauGocTang0 = new Color(mauDoLoiSang.r, mauDoLoiSang.g, mauDoLoiSang.b, alphaDo[0]);
            _mauGocTang1 = new Color(mauDoChinh.r, mauDoChinh.g, mauDoChinh.b, alphaDo[1]);
            _mauGocTang2 = new Color(mauDoChinh.r, mauDoChinh.g, mauDoChinh.b, alphaDo[2]);

            _cacTiaVien = new LineRenderer[3];
            for (int t = 0; t < 3; t++)
            {
                // Dải viền ĐEN tuyền bọc ngoài
                var darkGo = new GameObject($"VienDenNen_Tang{t + 1}");
                darkGo.transform.SetParent(transform, false);
                var dlr = KhoiTaoLineVongQuanhMap(darkGo, terrain, doCaoTang[t] - 0.015f, doRongDen[t], _vatLieuVienDen,
                    new Color(mauVienDen.r, mauVienDen.g, mauVienDen.b, t == 0 ? 0.94f : (t == 1 ? 0.84f : 0.68f)));

                // Tia ĐỎ máu phát sáng nằm nổi giữa dải đen
                var railGo = new GameObject($"TiaDoMau_Tang{t + 1}");
                railGo.transform.SetParent(transform, false);
                Color c = t == 0 ? _mauGocTang0 : (t == 1 ? _mauGocTang1 : _mauGocTang2);
                _cacTiaVien[t] = KhoiTaoLineVongQuanhMap(railGo, terrain, doCaoTang[t] + 0.015f, doRongDo[t], _vatLieuLine, c);
                _ = dlr;
            }

            // 2. 8 Cột biên giới Đen bọc ngoài + lõi tia Đỏ ở 4 góc & 4 trung điểm
            Vector2[] viTriTru =
            {
                new Vector2(-nuaKichThuocX,  nuaKichThuocZ),
                new Vector2( nuaKichThuocX,  nuaKichThuocZ),
                new Vector2( nuaKichThuocX, -nuaKichThuocZ),
                new Vector2(-nuaKichThuocX, -nuaKichThuocZ),
                new Vector2(0f,  nuaKichThuocZ),
                new Vector2(0f, -nuaKichThuocZ),
                new Vector2( nuaKichThuocX, 0f),
                new Vector2(-nuaKichThuocX, 0f),
            };
            for (int p = 0; p < viTriTru.Length; p++)
            {
                bool laGoc = p < 4;
                Vector3 chan = LayDiemTrenDat(terrain, viTriTru[p].x, viTriTru[p].y, 0.04f);
                float chieuCao = laGoc ? 3.3f : 2.2f;

                // Trụ bóng đen bao ngoài
                var darkPostGo = new GameObject($"TruDenGoc_{p + 1}");
                darkPostGo.transform.SetParent(transform, false);
                var dplr = darkPostGo.AddComponent<LineRenderer>();
                dplr.useWorldSpace = true;
                dplr.positionCount = 2;
                dplr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dplr.receiveShadows = false;
                dplr.sharedMaterial = _vatLieuVienDen;
                dplr.startWidth = laGoc ? 0.36f : 0.24f;
                dplr.endWidth = 0.06f;
                dplr.startColor = mauVienDen;
                dplr.endColor = new Color(mauVienDen.r, mauVienDen.g, mauVienDen.b, 0f);
                dplr.SetPosition(0, chan);
                dplr.SetPosition(1, chan + Vector3.up * chieuCao);

                // Lõi đỏ rực bên trong trụ đen
                var postGo = new GameObject($"TruDoGoc_{p + 1}");
                postGo.transform.SetParent(transform, false);
                var plr = postGo.AddComponent<LineRenderer>();
                plr.useWorldSpace = true;
                plr.positionCount = 2;
                plr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                plr.receiveShadows = false;
                plr.sharedMaterial = _vatLieuLine;
                plr.startWidth = laGoc ? 0.16f : 0.10f;
                plr.endWidth = 0.02f;
                plr.startColor = _mauGocTang0;
                plr.endColor = new Color(mauDoChinh.r, mauDoChinh.g, mauDoChinh.b, 0f);
                plr.SetPosition(0, chan + Vector3.up * 0.02f);
                plr.SetPosition(1, chan + Vector3.up * chieuCao);
            }

            // 3. Hệ thống tàn lửa Đỏ - Đen bay lên dọc 4 cạnh (siêu nhẹ cho Mobile)
            _vatLieuHat = new Material(unlitShader);
            CauHinhVatLieuAlpha(_vatLieuHat, Color.white, 3008);
            TaoLuongHatCanh(terrain, "HatVien_Bac",  new Vector3(0f, 0.35f,  nuaKichThuocZ), new Vector3(nuaKichThuocX * 2f, 0.3f, 0.25f));
            TaoLuongHatCanh(terrain, "HatVien_Nam",  new Vector3(0f, 0.35f, -nuaKichThuocZ), new Vector3(nuaKichThuocX * 2f, 0.3f, 0.25f));
            TaoLuongHatCanh(terrain, "HatVien_Dong", new Vector3( nuaKichThuocX, 0.35f, 0f), new Vector3(0.25f, 0.3f, nuaKichThuocZ * 2f));
            TaoLuongHatCanh(terrain, "HatVien_Tay",  new Vector3(-nuaKichThuocX, 0.35f, 0f), new Vector3(0.25f, 0.3f, nuaKichThuocZ * 2f));
        }

        private LineRenderer KhoiTaoLineVongQuanhMap(GameObject go, Terrain terrain, float doCao, float doRong, Material mat, Color mau)
        {
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCornerVertices = 4;
            lr.startWidth = doRong;
            lr.endWidth = doRong;
            lr.sharedMaterial = mat;
            lr.startColor = mau;
            lr.endColor = mau;

            int tongDiem = soDoanMoiCanh * 4;
            lr.positionCount = tongDiem;
            int idx = 0;
            for (int i = 0; i < soDoanMoiCanh; i++)
            {
                float x = Mathf.Lerp(-nuaKichThuocX, nuaKichThuocX, i / (float)soDoanMoiCanh);
                lr.SetPosition(idx++, LayDiemTrenDat(terrain, x, nuaKichThuocZ, doCao));
            }
            for (int i = 0; i < soDoanMoiCanh; i++)
            {
                float z = Mathf.Lerp(nuaKichThuocZ, -nuaKichThuocZ, i / (float)soDoanMoiCanh);
                lr.SetPosition(idx++, LayDiemTrenDat(terrain, nuaKichThuocX, z, doCao));
            }
            for (int i = 0; i < soDoanMoiCanh; i++)
            {
                float x = Mathf.Lerp(nuaKichThuocX, -nuaKichThuocX, i / (float)soDoanMoiCanh);
                lr.SetPosition(idx++, LayDiemTrenDat(terrain, x, -nuaKichThuocZ, doCao));
            }
            for (int i = 0; i < soDoanMoiCanh; i++)
            {
                float z = Mathf.Lerp(-nuaKichThuocZ, nuaKichThuocZ, i / (float)soDoanMoiCanh);
                lr.SetPosition(idx++, LayDiemTrenDat(terrain, -nuaKichThuocX, z, doCao));
            }
            return lr;
        }

        private void TaoLuongHatCanh(Terrain terrain, string ten, Vector3 tam, Vector3 kichThuocHop)
        {
            var psGo = new GameObject(ten);
            psGo.transform.SetParent(transform, false);
            psGo.transform.position = LayDiemTrenDat(terrain, tam.x, tam.z, tam.y);

            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            main.startColor = new ParticleSystem.MinMaxGradient(mauHatTanLua, mauVienDen);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 10f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = kichThuocHop;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(mauDoLoiSang, 0f),
                    new GradientColorKey(mauDoChinh, 0.45f),
                    new GradientColorKey(mauVienDen, 1f)
                },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.90f, 0.22f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = _vatLieuHat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private void Update()
        {
            if (_cacTiaVien == null || _cacTiaVien.Length == 0) return;

            // Nhịp thở ánh sáng pastel nhẹ + tăng sáng rõ khi người chơi tiến sát ranh giới (< 5m)
            float nhipTho = 0.86f + 0.14f * Mathf.Sin(Time.time * 2.4f);
            float tangSangGanBien = 1f;
            if (_player != null)
            {
                float kcX = nuaKichThuocX - Mathf.Abs(_player.position.x);
                float kcZ = nuaKichThuocZ - Mathf.Abs(_player.position.z);
                float kcMin = Mathf.Min(kcX, kcZ);
                if (kcMin < 5.0f)
                {
                    float gan01 = 1f - Mathf.Clamp01(kcMin / 5.0f);
                    tangSangGanBien = 1f + gan01 * 0.65f;
                }
            }

            float cuongDo = nhipTho * tangSangGanBien;
            if (_cacTiaVien[0] != null)
            {
                Color c0 = _mauGocTang0;
                c0.a = Mathf.Clamp01(_mauGocTang0.a * cuongDo);
                _cacTiaVien[0].startColor = c0;
                _cacTiaVien[0].endColor = c0;
                _cacTiaVien[0].startWidth = 0.17f * (0.95f + 0.30f * (tangSangGanBien - 1f));
                _cacTiaVien[0].endWidth = _cacTiaVien[0].startWidth;
            }
            if (_cacTiaVien[1] != null)
            {
                Color c1 = _mauGocTang1;
                c1.a = Mathf.Clamp01(_mauGocTang1.a * cuongDo);
                _cacTiaVien[1].startColor = c1;
                _cacTiaVien[1].endColor = c1;
            }
            if (_cacTiaVien[2] != null)
            {
                Color c2 = _mauGocTang2;
                c2.a = Mathf.Clamp01(_mauGocTang2.a * cuongDo);
                _cacTiaVien[2].startColor = c2;
                _cacTiaVien[2].endColor = c2;
            }
        }

        private static Vector3 LayDiemTrenDat(Terrain terrain, float x, float z, float yOffset)
        {
            float y = terrain != null
                ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y
                : 0f;
            return new Vector3(x, y + yOffset, z);
        }

        private static void CauHinhVatLieuAlpha(Material mat, Color mau, int renderQueue)
        {
            if (mat == null) return;
            mat.color = mau;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mau);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);     // Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = renderQueue;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_BLENDMODE_ADD");
        }

        private static void CauHinhVatLieuAdditive(Material mat, Color mau, int renderQueue = 3000)
        {
            if (mat == null) return;
            mat.color = mau;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mau);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);     // Additive
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = renderQueue;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_BLENDMODE_ADD");
        }
    }
}
