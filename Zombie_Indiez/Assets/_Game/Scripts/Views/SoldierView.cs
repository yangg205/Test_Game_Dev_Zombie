using UnityEngine;
using Unity.Cinemachine;
using ZombieWar.Models;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW] Chịu trách nhiệm toàn bộ phần hiển thị của Người Lính:
    /// Animator (Blend Tree Đứng yên -> Đi bộ -> Chạy -> Chạy bắn + Layer 1 chiến đấu),
    /// đeo súng sau lưng (spine_03), rút/cất súng mượt vòng qua vai vào bàn tay phải (hand_r),
    /// giật súng vật lý, nháy đỏ/xanh & rung camera.
    /// </summary>
    public class SoldierView : MonoBehaviour
    {
        [Header("Tham chiếu hiển thị")]
        [Tooltip("Animator của mô hình nhân vật Survivalist")]
        [SerializeField] private Animator animator;

        [Tooltip("Node gốc chứa các mô hình súng 3D (di chuyển mượt giữa lưng và tay trong LateUpdate)")]
        [SerializeField] private Transform diemGanSung;

        [Tooltip("Điểm đeo súng sau lưng gắn trên xương spine_03 (tự tìm nếu để trống)")]
        [SerializeField] private Transform diemDeoSauLung;

        [Tooltip("Điểm cầm súng trên tay phải gắn trên xương hand_r (tự tìm nếu để trống)")]
        [SerializeField] private Transform diemCamTrenTay;

        [Header("Animation Rút / Cất súng đồng bộ tay")]
        [Tooltip("Thời gian rút súng từ sau lưng lên tay phải (giây)")]
        [SerializeField] private float thoiGianRutSung = 0.24f;

        [Tooltip("Thời gian cất súng từ tay phải vòng về sau lưng (giây)")]
        [SerializeField] private float thoiGianCatSung = 0.34f;

        [Tooltip("Thời gian giữ súng trên tay sau phát bắn cuối trước khi cất về sau lưng (giây)")]
        [SerializeField] private float thoiGianGiuSungTrenTay = 1.25f;

        [Tooltip("Độ mở vòng cung ra phía vai phải khi rút/cất để súng không xuyên qua thân người (mét)")]
        [SerializeField] private float bienDoVongVai = 0.34f;

        [Tooltip("Nếu bật, súng sẽ ẩn hoàn toàn khi đã cất gọn; tắt để luôn thấy súng đeo sau lưng")]
        [SerializeField] private bool anSungKhiCat = false;

        [Header("Cân chỉnh cảm giác giật súng")]
        [Tooltip("Tốc độ đàn hồi thân súng về vị trí cũ sau mỗi phát bắn")]
        [SerializeField] private float tocDoHoiGiat = 16f;

        private CinemachineImpulseSource _nguonRungCamera;
        private Renderer[] _danhSachRenderer;
        private MaterialPropertyBlock _mpb;

        private GameObject[] _moHinhSung;
        private Transform[] _diemDauNong;
        private int _chiSoSungDangChon;
        private float _tienDoRutSung; // 0 = đeo sau lưng (spine_03), 1 = cầm trên tay phải (hand_r)
        private float _thoiGianGiuChienDau;
        private bool _dangBanFrameNay;

        private Vector3 _doGiatHienTai;
        private float _gocNangHienTai;
        private float _cuongDoNhayMau;
        private Color _mauNhayHienTai = new Color(1.6f, 0.35f, 0.35f, 1f);

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int ShootBlendHash = Animator.StringToHash("ShootBlend");
        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int IsShootingHash = Animator.StringToHash("IsShooting");
        private static readonly int FireTriggerHash = Animator.StringToHash("Fire");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        // Tọa độ cục bộ đã đo chuẩn xác theo xương Humanoid của Survivalist (UE4 rig)
        // Trên spine_03 (Idle): +X hướng xuống, +Y hướng ra sau lưng, +Z hướng sang phải
        public static readonly Vector3 BackHolsterLocalPos = new Vector3(0.06f, 0.19f, -0.02f);
        public static readonly Quaternion BackHolsterLocalRot = Quaternion.LookRotation(
            new Vector3(-0.78f, 0f, 0.62f).normalized,
            new Vector3(-0.62f, 0f, -0.78f).normalized);
        public static readonly Vector3 HandSocketLocalPos = new Vector3(0.05f, 0.03f, 0.01f);
        public static readonly Vector3 HandSocketLocalEuler = new Vector3(352.20f, 105.98f, 67.35f);

        public float TiLeRutSung => _tienDoRutSung;
        public bool DangCamSungTrenTay => _tienDoRutSung > 0.5f;
        public bool SanSangKhaiHoa => _tienDoRutSung >= 0.72f;
        public bool DangHienSung => !anSungKhiCat || _tienDoRutSung > 0.02f;

        private void Awake()
        {
            _nguonRungCamera = GetComponent<CinemachineImpulseSource>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            _danhSachRenderer = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            DamBaoSocketXuong();
        }

        public void CauHinhView(Transform viTriGanSung, Animator anim, Transform backHolster = null, Transform handSocket = null)
        {
            diemGanSung = viTriGanSung;
            animator = anim;
            if (backHolster != null) diemDeoSauLung = backHolster;
            if (handSocket != null) diemCamTrenTay = handSocket;
        }

        private void DamBaoSocketXuong()
        {
            if (animator == null || !animator.isHuman) return;

            if (diemDeoSauLung == null)
            {
                Transform spine = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                if (spine == null) spine = animator.GetBoneTransform(HumanBodyBones.Chest);
                if (spine != null)
                {
                    Transform existing = spine.Find("WeaponBackHolster");
                    if (existing != null)
                    {
                        diemDeoSauLung = existing;
                    }
                    else
                    {
                        var holsterGo = new GameObject("WeaponBackHolster");
                        holsterGo.transform.SetParent(spine, false);
                        holsterGo.transform.localPosition = BackHolsterLocalPos;
                        holsterGo.transform.localRotation = BackHolsterLocalRot;
                        diemDeoSauLung = holsterGo.transform;
                    }
                }
            }

            if (diemCamTrenTay == null)
            {
                Transform handR = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (handR != null)
                {
                    Transform existing = handR.Find("WeaponHandSocket");
                    if (existing != null)
                    {
                        diemCamTrenTay = existing;
                    }
                    else
                    {
                        var handGo = new GameObject("WeaponHandSocket");
                        handGo.transform.SetParent(handR, false);
                        handGo.transform.localPosition = HandSocketLocalPos;
                        handGo.transform.localRotation = Quaternion.Euler(HandSocketLocalEuler);
                        diemCamTrenTay = handGo.transform;
                    }
                }
            }
        }

        public void KhoiTaoMoHinhSung(WeaponConfig[] danhSachSung)
        {
            if (danhSachSung == null || danhSachSung.Length == 0 || diemGanSung == null)
                return;

            DamBaoSocketXuong();

            _moHinhSung = new GameObject[danhSachSung.Length];
            _diemDauNong = new Transform[danhSachSung.Length];
            _chiSoSungDangChon = 0;
            _tienDoRutSung = 0f;
            _thoiGianGiuChienDau = 0f;

            for (int i = 0; i < danhSachSung.Length; i++)
            {
                if (danhSachSung[i] == null || danhSachSung[i].modelPrefab == null)
                    continue;

                var banSao = Instantiate(danhSachSung[i].modelPrefab, diemGanSung);
                banSao.transform.localPosition = Vector3.zero;
                banSao.transform.localRotation = Quaternion.identity;

                Transform dauNong = banSao.transform.Find("MuzzlePoint");
                if (dauNong == null)
                    dauNong = TaoDiemDauNongTuDong(banSao);
                _diemDauNong[i] = dauNong;

                banSao.SetActive(!anSungKhiCat && i == 0);
                _moHinhSung[i] = banSao;
            }

            CapNhatViTriSungTheoXuong();
        }

        private static Transform TaoDiemDauNongTuDong(GameObject modelSung)
        {
            var muzzleGo = new GameObject("MuzzlePoint");
            muzzleGo.transform.SetParent(modelSung.transform, false);

            var mf = modelSung.GetComponentInChildren<MeshFilter>(true);
            if (mf != null && mf.sharedMesh != null)
            {
                Bounds mb = mf.sharedMesh.bounds;
                muzzleGo.transform.localPosition = new Vector3(0f, mb.center.y * 0.25f, mb.max.z);
            }
            else
            {
                muzzleGo.transform.localPosition = new Vector3(0f, 0.02f, 0.65f);
            }

            return muzzleGo.transform;
        }

        public void HienThiSung(int chiSo)
        {
            _chiSoSungDangChon = chiSo;
            CapNhatHienThiMoHinhSung();
        }

        /// <summary>
        /// Khi đổi vũ khí lúc đang cầm súng: tạo nhịp rút nhanh khẩu súng mới từ lưng lên tay.
        /// </summary>
        public void KichHoatRutLaiSung()
        {
            if (_tienDoRutSung > 0.35f)
                _tienDoRutSung = 0.25f;
            CapNhatHienThiMoHinhSung();
        }

        private void CapNhatHienThiMoHinhSung()
        {
            if (_moHinhSung == null) return;
            bool hien = DangHienSung;
            for (int i = 0; i < _moHinhSung.Length; i++)
            {
                if (_moHinhSung[i] != null)
                    _moHinhSung[i].SetActive(hien && i == _chiSoSungDangChon);
            }
        }

        public Transform LayDiemDauNong(int chiSo)
        {
            if (_diemDauNong != null && chiSo >= 0 && chiSo < _diemDauNong.Length && _diemDauNong[chiSo] != null)
                return _diemDauNong[chiSo];
            return diemGanSung != null ? diemGanSung : transform;
        }

        public void CapNhatHieuUngMoiFrame()
        {
            if (_thoiGianGiuChienDau > 0f && !_dangBanFrameNay)
                _thoiGianGiuChienDau = Mathf.Max(0f, _thoiGianGiuChienDau - Time.deltaTime);

            _doGiatHienTai = Vector3.Lerp(_doGiatHienTai, Vector3.zero, Time.deltaTime * tocDoHoiGiat);
            _gocNangHienTai = Mathf.Lerp(_gocNangHienTai, 0f, Time.deltaTime * tocDoHoiGiat);

            if (_cuongDoNhayMau > 0f)
            {
                _cuongDoNhayMau = Mathf.Max(0f, _cuongDoNhayMau - Time.deltaTime * 5f);
                ApDungMauNhay(_cuongDoNhayMau, _mauNhayHienTai);
            }
        }

        /// <summary>
        /// Cập nhật BlendTree 4 trạng thái (Đứng yên -> Đi bộ -> Chạy -> Chạy bắn)
        /// và đồng bộ 100% tiến độ rút/cất súng với trọng số Layer 1 (UpperBodyCombat).
        /// </summary>
        public void CapNhatAnimator(Vector3 huongDiChuyen, Vector3 huongMat, bool dangChayNhanh, bool dangBan)
        {
            _dangBanFrameNay = dangBan;
            if (dangBan)
                _thoiGianGiuChienDau = thoiGianGiuSungTrenTay;

            bool muonCamSung = dangBan || _thoiGianGiuChienDau > 0f;
            float tocDoChuyen = muonCamSung
                ? (1f / Mathf.Max(0.08f, thoiGianRutSung))
                : (1f / Mathf.Max(0.08f, thoiGianCatSung));

            float truoc = _tienDoRutSung;
            _tienDoRutSung = Mathf.MoveTowards(_tienDoRutSung, muonCamSung ? 1f : 0f, Time.deltaTime * tocDoChuyen);

            if (anSungKhiCat && ((truoc <= 0.02f) != (_tienDoRutSung <= 0.02f)))
                CapNhatHienThiMoHinhSung();

            if (animator == null) return;

            float inputMag = Mathf.Clamp01(huongDiChuyen.magnitude);
            float mucTocDo;
            if (inputMag < 0.05f)
                mucTocDo = 0f; // Đứng yên
            else if (dangChayNhanh || muonCamSung)
                mucTocDo = Mathf.Lerp(0.58f, 1.0f, inputMag); // Chạy / Chạy bắn
            else
                mucTocDo = Mathf.Lerp(0.22f, 0.50f, inputMag); // Đi bộ

            float tichVoHuong = Vector3.Dot(huongMat, huongDiChuyen);
            float trongSoMuot = Mathf.SmoothStep(0f, 1f, _tienDoRutSung);

            animator.SetFloat(SpeedHash, mucTocDo, 0.09f, Time.deltaTime);
            animator.SetFloat(MoveZHash, tichVoHuong, 0.09f, Time.deltaTime);
            animator.SetFloat(ShootBlendHash, trongSoMuot);
            animator.SetBool(IsRunningHash, dangChayNhanh && inputMag > 0.05f);
            animator.SetBool(IsShootingHash, dangBan && SanSangKhaiHoa);

            // Trọng số Layer 1 khớp chính xác 1:1 với tiến độ rút súng từ lưng ra tay!
            if (animator.layerCount > 1)
                animator.SetLayerWeight(1, trongSoMuot);
        }

        private void LateUpdate()
        {
            // Chạy sau khi Animator cập nhật xong toàn bộ vị trí xương spine_03 & hand_r
            CapNhatViTriSungTheoXuong();
        }

        private void CapNhatViTriSungTheoXuong()
        {
            if (diemGanSung == null) return;
            if (diemDeoSauLung == null || diemCamTrenTay == null) return;

            float t = Mathf.SmoothStep(0f, 1f, _tienDoRutSung);

            Vector3 pBack = diemDeoSauLung.position;
            Vector3 pHand = diemCamTrenTay.position;

            // Điểm uốn vòng cung ra phía vai phải giúp súng rút từ sau lưng qua vai vào tay không xuyên thân
            Vector3 pShoulderArc = Vector3.Lerp(pBack, pHand, 0.48f)
                                 + transform.right * bienDoVongVai
                                 + Vector3.up * 0.22f
                                 - transform.forward * 0.04f;

            float inv = 1f - t;
            Vector3 viTri = (inv * inv) * pBack
                          + (2f * inv * t) * pShoulderArc
                          + (t * t) * pHand;

            Quaternion gocXoay = Quaternion.Slerp(diemDeoSauLung.rotation, diemCamTrenTay.rotation, t);

            // Cộng hiệu ứng giật súng theo không gian nòng súng khi đã cầm trên tay
            if (t > 0.5f)
            {
                float heSoGiat = Mathf.InverseLerp(0.5f, 1f, t);
                viTri += gocXoay * (_doGiatHienTai * heSoGiat);
                gocXoay *= Quaternion.Euler(-_gocNangHienTai * heSoGiat, 0f, 0f);
            }

            diemGanSung.SetPositionAndRotation(viTri, gocXoay);
        }

        public void KichHoatHieuUngBan(WeaponConfig vuKhi)
        {
            if (vuKhi == null) return;

            _thoiGianGiuChienDau = thoiGianGiuSungTrenTay;
            _doGiatHienTai = new Vector3(0f, 0f, -vuKhi.doGiatLui);
            _gocNangHienTai = Mathf.Min(18f, _gocNangHienTai + vuKhi.gocNangNong);

            KichHoatRungCamera(vuKhi.doRungCamera);

            if (animator != null)
                animator.SetTrigger(FireTriggerHash);
        }

        public void KichHoatNhayBiThuong()
        {
            _mauNhayHienTai = new Color(1.6f, 0.35f, 0.35f, 1f);
            _cuongDoNhayMau = 1f;
            ApDungMauNhay(1f, _mauNhayHienTai);
            KichHoatRungCamera(0.45f);
        }

        public void KichHoatNhayHoiMau()
        {
            _mauNhayHienTai = new Color(0.45f, 1.45f, 0.65f, 1f);
            _cuongDoNhayMau = 0.85f;
            ApDungMauNhay(0.85f, _mauNhayHienTai);
        }

        public void KichHoatRungCamera(float cuongDo)
        {
            if (_nguonRungCamera != null && cuongDo > 0f)
                _nguonRungCamera.GenerateImpulseWithForce(cuongDo);
        }

        private void ApDungMauNhay(float cuongDo, Color mauDich)
        {
            if (_danhSachRenderer == null || _mpb == null) return;
            Color mauPha = Color.Lerp(Color.white, mauDich, cuongDo);
            for (int i = 0; i < _danhSachRenderer.Length; i++)
            {
                var r = _danhSachRenderer[i];
                if (r == null || (diemGanSung != null && r.transform.IsChildOf(diemGanSung)))
                    continue;

                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, mauPha);
                _mpb.SetColor(ColorId, mauPha);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
