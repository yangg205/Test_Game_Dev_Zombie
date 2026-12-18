using UnityEngine;

namespace ZombieWar.Views
{
    /// <summary>
    /// Hiển thị đường bay parabol (LineRenderer + hạt Particle chảy dọc quỹ đạo)
    /// kết hợp Raycast từng đoạn để phát hiện chính xác điểm bom rơi trên mặt đất / đồi / vật cản,
    /// kèm vòng tròn tâm rơi & vòng xem trước bán kính nổ. (0 GC allocation mỗi frame).
    /// </summary>
    public class BombTrajectoryPreview : MonoBehaviour
    {
        private const int SoDiemQuyDao = 32;
        private const int SoDiemVongTron = 36;

        [SerializeField] private Color mauTiaDau = new Color(0.54f, 0.95f, 1.00f, 0.95f);  // Neon pastel cyan
        [SerializeField] private Color mauTiaCuoi = new Color(1.00f, 0.32f, 0.22f, 0.95f); // Crimson cảnh báo

        private LineRenderer _lineQuyDao;
        private LineRenderer _vongTamRoi;
        private LineRenderer _vongBanKinhNo;
        private ParticleSystem _hatQuyDao;
        private Material _vatLieuLine;
        private Material _vatLieuHat;

        private readonly Vector3[] _diemBuffer = new Vector3[SoDiemQuyDao];
        private int _soDiemHopLe;
        private float _boDemPhatHat;
        private int _lopVaChamRaycast = ~0;
        private bool _dangHienThi;
        private Vector3 _diemRoiCuoi;

        public bool DangHienThi => _dangHienThi;
        public Vector3 DiemRoiCuoi => _diemRoiCuoi;

        private void Awake()
        {
            int lopPlayer = LayerMask.NameToLayer("Player");
            int lopBom = LayerMask.NameToLayer("Bomb");
            _lopVaChamRaycast = ~0;
            if (lopPlayer >= 0) _lopVaChamRaycast &= ~(1 << lopPlayer);
            if (lopBom >= 0) _lopVaChamRaycast &= ~(1 << lopBom);

            KhoiTaoHinhAnh();
            AnDuBao();
        }

        private void OnDestroy()
        {
            if (_vatLieuLine != null) Destroy(_vatLieuLine);
            if (_vatLieuHat != null) Destroy(_vatLieuHat);
        }

        private void KhoiTaoHinhAnh()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Sprites/Default");
            if (unlit == null) return;

            _vatLieuLine = new Material(unlit);
            CauHinhAdditive(_vatLieuLine, Color.white);

            _vatLieuHat = new Material(unlit);
            CauHinhAdditive(_vatLieuHat, mauTiaDau);

            // 1. Đường cong quỹ đạo parabol
            var arcGo = new GameObject("DuongQuyDaoBom");
            arcGo.transform.SetParent(transform, false);
            _lineQuyDao = arcGo.AddComponent<LineRenderer>();
            _lineQuyDao.useWorldSpace = true;
            _lineQuyDao.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lineQuyDao.receiveShadows = false;
            _lineQuyDao.startWidth = 0.14f;
            _lineQuyDao.endWidth = 0.09f;
            _lineQuyDao.sharedMaterial = _vatLieuLine;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(mauTiaDau, 0f), new GradientColorKey(new Color(1f, 0.78f, 0.35f), 0.65f), new GradientColorKey(mauTiaCuoi, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.95f, 0.85f), new GradientAlphaKey(1f, 1f) });
            _lineQuyDao.colorGradient = grad;

            // 2. Vòng tròn tâm rơi chính xác
            var innerGo = new GameObject("VongTamRoiBom");
            innerGo.transform.SetParent(transform, false);
            _vongTamRoi = TaoVongLine(innerGo, 0.12f, mauTiaCuoi);

            // 3. Vòng xem trước phạm vi nổ
            var outerGo = new GameObject("VongXemTruocNo");
            outerGo.transform.SetParent(transform, false);
            _vongBanKinhNo = TaoVongLine(outerGo, 0.08f, new Color(1f, 0.25f, 0.18f, 0.45f));

            // 4. Dòng hạt Particle chạy sáng dọc đường parabol
            var psGo = new GameObject("HatQuyDaoBom");
            psGo.transform.SetParent(transform, false);
            _hatQuyDao = psGo.AddComponent<ParticleSystem>();
            var main = _hatQuyDao.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.22f;
            main.startSpeed = 0f;
            main.startSize = 0.20f;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = _hatQuyDao.emission;
            emission.enabled = false;
            var col = _hatQuyDao.colorOverLifetime;
            col.enabled = true;
            var pGrad = new Gradient();
            pGrad.SetKeys(
                new[] { new GradientColorKey(mauTiaDau, 0f), new GradientColorKey(mauTiaCuoi, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = pGrad;
            var rend = _hatQuyDao.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = _vatLieuHat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private LineRenderer TaoVongLine(GameObject go, float width, Color mau)
        {
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = SoDiemVongTron;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = mau;
            lr.endColor = mau;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = _vatLieuLine;
            return lr;
        }

        /// <summary>
        /// Mô phỏng quỹ đạo parabol thực tế (g = Physics.gravity) bằng Raycast từng đoạn và cập nhật Line + Particle + Vòng đáp.
        /// </summary>
        public Vector3 CapNhatQuyDao(Vector3 diemDau, Vector3 vanTocNem, float banKinhNoPreview)
        {
            _dangHienThi = true;
            if (_lineQuyDao != null) _lineQuyDao.enabled = true;
            if (_vongTamRoi != null) _vongTamRoi.enabled = true;
            if (_vongBanKinhNo != null) _vongBanKinhNo.enabled = true;

            Vector3 g = Physics.gravity;
            float dtBuoc = 0.055f;
            Vector3 truoc = diemDau;
            _diemBuffer[0] = diemDau;
            _soDiemHopLe = 1;
            Vector3 diemRoi = diemDau;
            Vector3 phapTuyenRoi = Vector3.up;

            for (int i = 1; i < SoDiemQuyDao; i++)
            {
                float t = i * dtBuoc;
                Vector3 keTiep = diemDau + vanTocNem * t + 0.5f * g * (t * t);

                if (Physics.Linecast(truoc, keTiep, out RaycastHit hit, _lopVaChamRaycast, QueryTriggerInteraction.Ignore))
                {
                    _diemBuffer[_soDiemHopLe++] = hit.point;
                    diemRoi = hit.point;
                    phapTuyenRoi = hit.normal;
                    break;
                }

                _diemBuffer[_soDiemHopLe++] = keTiep;
                diemRoi = keTiep;
                truoc = keTiep;
            }

            _diemRoiCuoi = diemRoi;

            if (_lineQuyDao != null)
            {
                _lineQuyDao.positionCount = _soDiemHopLe;
                for (int i = 0; i < _soDiemHopLe; i++)
                    _lineQuyDao.SetPosition(i, _diemBuffer[i]);
            }

            // Vẽ vòng tâm rơi & vòng bán kính nổ trên mặt phẳng tiếp đất
            Vector3 tamVong = diemRoi + phapTuyenRoi * 0.08f;
            VeVongTron(_vongTamRoi, tamVong, 0.72f);
            VeVongTron(_vongBanKinhNo, tamVong, Mathf.Max(1.0f, banKinhNoPreview));

            // Phát hạt particle chạy sáng dọc theo đường parabol
            _boDemPhatHat -= Time.deltaTime;
            if (_boDemPhatHat <= 0f && _hatQuyDao != null && _soDiemHopLe >= 2)
            {
                _boDemPhatHat = 0.045f;
                int buocHat = Mathf.Max(1, _soDiemHopLe / 10);
                float pha = (Time.time * 6f) % 1f;
                for (int i = 0; i < _soDiemHopLe - 1; i += buocHat)
                {
                    Vector3 pos = Vector3.Lerp(_diemBuffer[i], _diemBuffer[i + 1], pha);
                    float tiLe = i / (float)Mathf.Max(1, _soDiemHopLe - 1);
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = pos,
                        startSize = Mathf.Lerp(0.18f, 0.28f, tiLe),
                        startColor = Color.Lerp(mauTiaDau, mauTiaCuoi, tiLe),
                        startLifetime = 0.18f
                    };
                    _hatQuyDao.Emit(ep, 1);
                }
            }

            return diemRoi;
        }

        public void AnDuBao()
        {
            _dangHienThi = false;
            if (_lineQuyDao != null) _lineQuyDao.enabled = false;
            if (_vongTamRoi != null) _vongTamRoi.enabled = false;
            if (_vongBanKinhNo != null) _vongBanKinhNo.enabled = false;
        }

        private static void VeVongTron(LineRenderer lr, Vector3 tam, float banKinh)
        {
            if (lr == null) return;
            for (int i = 0; i < SoDiemVongTron; i++)
            {
                float goc = (i / (float)SoDiemVongTron) * Mathf.PI * 2f;
                Vector3 p = tam + new Vector3(Mathf.Cos(goc) * banKinh, 0f, Mathf.Sin(goc) * banKinh);
                lr.SetPosition(i, p);
            }
        }

        private static void CauHinhAdditive(Material mat, Color mau)
        {
            mat.color = mau;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mau);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3010;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_BLENDMODE_ADD");
        }
    }
}
