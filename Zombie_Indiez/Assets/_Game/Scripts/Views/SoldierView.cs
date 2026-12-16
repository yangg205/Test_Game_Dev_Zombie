using UnityEngine;
using Unity.Cinemachine;
using ZombieWar.Models;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW] Chịu trách nhiệm toàn bộ phần hiển thị của Người Lính:
    /// Animator (2D Blend Tree + Layer 1 bắn súng), mô hình súng 3D, giật súng vật lý, nháy đỏ khi trúng đòn & rung camera.
    /// </summary>
    public class SoldierView : MonoBehaviour
    {
        [Header("Tham chiếu hiển thị")]
        [Tooltip("Animator của mô hình nhân vật Survivalist")]
        [SerializeField] private Animator animator;

        [Tooltip("Điểm gắn súng 3D trên tay phải nhân vật")]
        [SerializeField] private Transform diemGanSung;

        [Header("Cân chỉnh cảm giác giật súng")]
        [Tooltip("Tốc độ đàn hồi thân súng về vị trí cũ sau mỗi phát bắn")]
        [SerializeField] private float tocDoHoiGiat = 16f;

        [Tooltip("Tốc độ chuyển trọng số Animation Layer 1 (ngắm/bắn)")]
        [SerializeField] private float tocDoChuyenLayerBan = 8f;

        private CinemachineImpulseSource _nguonRungCamera;
        private Renderer[] _danhSachRenderer;
        private MaterialPropertyBlock _mpb;

        private GameObject[] _moHinhSung;
        private Transform[] _diemDauNong;
        private Vector3 _viTriGocSung;
        private Quaternion _gocGocSung;
        private Vector3 _doGiatHienTai;
        private float _gocNangHienTai;
        private float _cuongDoNhayDo;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int IsShootingHash = Animator.StringToHash("IsShooting");
        private static readonly int FireTriggerHash = Animator.StringToHash("Fire");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _nguonRungCamera = GetComponent<CinemachineImpulseSource>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            _danhSachRenderer = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            if (diemGanSung != null)
            {
                _viTriGocSung = diemGanSung.localPosition;
                _gocGocSung = diemGanSung.localRotation;
            }
        }

        public void CauHinhView(Transform viTriGanSung, Animator anim)
        {
            diemGanSung = viTriGanSung;
            animator = anim;
        }

        public void KhoiTaoMoHinhSung(WeaponConfig[] danhSachSung)
        {
            if (danhSachSung == null || danhSachSung.Length == 0 || diemGanSung == null)
                return;

            _moHinhSung = new GameObject[danhSachSung.Length];
            _diemDauNong = new Transform[danhSachSung.Length];

            for (int i = 0; i < danhSachSung.Length; i++)
            {
                if (danhSachSung[i] == null || danhSachSung[i].modelPrefab == null)
                    continue;

                var banSao = Instantiate(danhSachSung[i].modelPrefab, diemGanSung);
                banSao.transform.localPosition = Vector3.zero;
                banSao.transform.localRotation = Quaternion.identity;
                banSao.SetActive(i == 0);
                _moHinhSung[i] = banSao;

                Transform dauNong = banSao.transform.Find("MuzzlePoint");
                _diemDauNong[i] = dauNong != null ? dauNong : banSao.transform;
            }
        }

        public void HienThiSung(int chiSo)
        {
            if (_moHinhSung == null) return;
            for (int i = 0; i < _moHinhSung.Length; i++)
            {
                if (_moHinhSung[i] != null)
                    _moHinhSung[i].SetActive(i == chiSo);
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
            if (diemGanSung != null)
            {
                _doGiatHienTai = Vector3.Lerp(_doGiatHienTai, Vector3.zero, Time.deltaTime * tocDoHoiGiat);
                _gocNangHienTai = Mathf.Lerp(_gocNangHienTai, 0f, Time.deltaTime * tocDoHoiGiat);
                diemGanSung.localPosition = _viTriGocSung + _doGiatHienTai;
                diemGanSung.localRotation = _gocGocSung * Quaternion.Euler(-_gocNangHienTai, 0f, 0f);
            }

            if (_cuongDoNhayDo > 0f)
            {
                _cuongDoNhayDo = Mathf.Max(0f, _cuongDoNhayDo - Time.deltaTime * 5f);
                ApDungMauBiThuong(_cuongDoNhayDo);
            }
        }

        public void CapNhatAnimator(Vector3 huongDiChuyen, Vector3 huongMat, bool dangBan)
        {
            if (animator == null) return;

            float speed01 = Mathf.Clamp01(huongDiChuyen.magnitude);
            float tichVoHuong = Vector3.Dot(huongMat, huongDiChuyen);

            animator.SetFloat(SpeedHash, speed01, 0.08f, Time.deltaTime);
            animator.SetFloat(MoveZHash, tichVoHuong, 0.08f, Time.deltaTime);
            animator.SetBool(IsShootingHash, dangBan);

            // Chuyển mượt trọng số Layer 1 (UpperBodyCombat) khi ngắm/bắn
            if (animator.layerCount > 1)
            {
                float trongSoMucTieu = dangBan ? 1f : 0.35f;
                float trongSoHienTai = animator.GetLayerWeight(1);
                animator.SetLayerWeight(1, Mathf.MoveTowards(trongSoHienTai, trongSoMucTieu, Time.deltaTime * tocDoChuyenLayerBan));
            }
        }

        public void KichHoatHieuUngBan(WeaponConfig vuKhi)
        {
            if (vuKhi == null) return;

            _doGiatHienTai = new Vector3(0f, 0f, -vuKhi.doGiatLui);
            _gocNangHienTai = Mathf.Min(18f, _gocNangHienTai + vuKhi.gocNangNong);

            KichHoatRungCamera(vuKhi.doRungCamera);

            if (animator != null)
                animator.SetTrigger(FireTriggerHash);
        }

        public void KichHoatNhayBiThuong()
        {
            _cuongDoNhayDo = 1f;
            ApDungMauBiThuong(1f);
            KichHoatRungCamera(0.45f);
        }

        public void KichHoatRungCamera(float cuongDo)
        {
            if (_nguonRungCamera != null && cuongDo > 0f)
                _nguonRungCamera.GenerateImpulseWithForce(cuongDo);
        }

        private void ApDungMauBiThuong(float cuongDo)
        {
            if (_danhSachRenderer == null || _mpb == null) return;
            Color mauPha = Color.Lerp(Color.white, new Color(1.6f, 0.35f, 0.35f, 1f), cuongDo);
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
