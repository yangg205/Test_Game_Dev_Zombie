using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER ZOMBIE] Điều khiển AI đuổi theo người lính bằng NavMeshAgent,
    /// chuyển giao mượt sang Dynamic Rigidbody khi trúng bom nổ, và kích hoạt hiệu ứng Dissolve qua ZombieView.
    /// Hỗ trợ danh sách tĩnh ActiveZombies (tránh FindObjectsByType mỗi frame) và Object Pooling cho Mobile.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    [RequireComponent(typeof(ZombieView))]
    public class ZombieController : MonoBehaviour
    {
        public static readonly List<ZombieController> ActiveZombies = new List<ZombieController>(48);

        [Header("Dữ liệu Zombie (MVC - Model)")]
        [Tooltip("Chỉ số máu, tốc độ, khối lượng vật lý và thời gian tan biến")]
        [SerializeField] private ZombieModel model = new ZombieModel();

        [Header("Tham chiếu hiển thị (MVC - View)")]
        [SerializeField] private ZombieView view;

        public event Action<ZombieController> OnSanSangThuHoi;

        private NavMeshAgent _agent;
        private Rigidbody _rb;
        private CapsuleCollider _collider;
        private Transform _mucTieu;
        private SoldierController _nguoiLinhMucTieu;

        private float _baseMaxHp;
        private float _baseSpeed;
        private bool _daLuuChiSoGoc;
        private bool _thuocPool;
        private float _thoiDiemDanhCuoi;
        private float _boDemTimDuong;
        private float _boDemTiengGam;

        public ZombieModel Model => model;
        public bool IsDead => model.IsDead;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _rb = GetComponent<Rigidbody>();
            _collider = GetComponent<CapsuleCollider>();
            if (view == null)
                view = GetComponent<ZombieView>();

            if (!_daLuuChiSoGoc)
            {
                _baseMaxHp = model.maxHp;
                _baseSpeed = model.speed;
                _daLuuChiSoGoc = true;
            }

            model.KhoiTao();

            // Áp dụng thông số vật lý thực tế từ Model (phân biệt rõ Thường 68kg / Runner 48kg / Boss 290kg)
            _rb.mass = Mathf.Max(10f, model.khoiLuong);
            _rb.linearDamping = model.lucCanKhongKhi;
            _rb.angularDamping = model.lucCanXoay;
            _rb.useGravity = true;

            // Quy tắc vàng NavMeshAgent + Rigidbody: luôn kinematic + Interpolation=None khi AI dẫn đường
            // để lệnh NavMeshAgent.Warp() không bao giờ bị Physics kéo ngược về vị trí cũ!
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.None;

            _agent.speed = model.speed;
            _agent.stoppingDistance = Mathf.Max(0.8f, model.khoangCachTanCong * 0.72f);
            _boDemTiengGam = UnityEngine.Random.Range(2.5f, 7f);
        }

        private void OnEnable()
        {
            if (!ActiveZombies.Contains(this))
                ActiveZombies.Add(this);
        }

        private void OnDisable()
        {
            ActiveZombies.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveZombies.Remove(this);
        }

        public void DatThuocPool(bool thuocPool)
        {
            _thuocPool = thuocPool;
        }

        /// <summary>
        /// Khôi phục hoàn chỉnh trạng thái Zombie khi lấy lại từ ObjectPool (không tốn Instantiate/GC trên Mobile).
        /// </summary>
        public void TaiSuDungTai(Vector3 viTri, float cuongDo01)
        {
            StopAllCoroutines();

            if (!_daLuuChiSoGoc)
            {
                _baseMaxHp = model.maxHp;
                _baseSpeed = model.speed;
                _daLuuChiSoGoc = true;
            }

            model.maxHp = _baseMaxHp;
            model.speed = _baseSpeed;
            model.KhoiTao();
            model.TangDoKhoTheoThoiGian(cuongDo01);

            transform.SetPositionAndRotation(viTri, Quaternion.identity);

            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.interpolation = RigidbodyInterpolation.None;
                _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                _rb.position = viTri;
            }

            if (_collider != null)
                _collider.enabled = true;

            if (_agent != null)
            {
                _agent.enabled = true;
                _agent.speed = model.speed;
                _agent.stoppingDistance = Mathf.Max(0.8f, model.khoangCachTanCong * 0.72f);
                _agent.Warp(viTri);
            }

            view?.DatTocDoAnimator(1f);
            view?.ApDungThuocTinhShader(0f, 0f);
            _boDemTimDuong = 0f;
            _thoiDiemDanhCuoi = 0f;
            _boDemTiengGam = UnityEngine.Random.Range(2.5f, 7f);
        }

        private void Start()
        {
            TimMucTieuNguoiLinh();
        }

        public void CauHinhChiSo(
            LoaiZombie loai,
            float hp,
            float tocDo,
            float satThuong,
            float tamDanh,
            int diem,
            float khoiLuong,
            float canKhongKhi,
            float heSoChiuNo)
        {
            model.CauHinhChiSo(loai, hp, tocDo, satThuong, tamDanh, diem, khoiLuong, canKhongKhi, heSoChiuNo);

            if (_agent == null) _agent = GetComponent<NavMeshAgent>();
            if (_rb == null) _rb = GetComponent<Rigidbody>();

            if (_agent != null)
            {
                _agent.speed = tocDo;
                _agent.stoppingDistance = Mathf.Max(0.8f, tamDanh * 0.72f);
            }
            if (_rb != null)
            {
                _rb.mass = khoiLuong;
                _rb.linearDamping = canKhongKhi;
            }
        }

        public void TangDoKhoTheoThoiGian(float cuongDo01)
        {
            model.TangDoKhoTheoThoiGian(cuongDo01);
            if (_agent != null)
                _agent.speed = model.speed;
        }

        private void Update()
        {
            view?.CapNhatNhayTrungDan(model.IsDead);

            if (model.IsDead)
                return;

            if (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
            {
                if (_agent.enabled && _agent.isOnNavMesh)
                    _agent.isStopped = true;
                view?.CapNhatTocDoChay(0f);
                return;
            }

            if (model.DangBiHatVang)
            {
                if (Time.time >= model.ThoiDiemHetHatVang)
                    HoiPhucVeNavMesh();
                return;
            }

            if (_mucTieu == null)
            {
                TimMucTieuNguoiLinh();
                if (_mucTieu == null) return;
            }

            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _boDemTimDuong -= Time.deltaTime;
                if (_boDemTimDuong <= 0f)
                {
                    _boDemTimDuong = 0.2f;
                    _agent.SetDestination(_mucTieu.position);
                }

                float tiLeTocDo = model.speed > 0.01f ? Mathf.Clamp01(_agent.velocity.magnitude / model.speed) : 0f;
                view?.CapNhatTocDoChay(tiLeTocDo);

                float khoangCachSqr = (transform.position - _mucTieu.position).sqrMagnitude;
                float tamDanhSqr = model.khoangCachTanCong * model.khoangCachTanCong;
                if (khoangCachSqr <= tamDanhSqr)
                {
                    XoayMatVeMucTieu();
                    if (Time.time - _thoiDiemDanhCuoi >= model.thoiGianHoiTanCong)
                        ThucHienTanCong();
                }
            }

            _boDemTiengGam -= Time.deltaTime;
            if (_boDemTiengGam <= 0f)
            {
                _boDemTiengGam = UnityEngine.Random.Range(4.5f, 10f);
                if (SoundManager.Instance != null && _mucTieu != null && (transform.position - _mucTieu.position).sqrMagnitude < 256f)
                    SoundManager.Instance.PhatZombieGam();
            }
        }

        private void TimMucTieuNguoiLinh()
        {
            _nguoiLinhMucTieu = FindAnyObjectByType<SoldierController>();
            if (_nguoiLinhMucTieu != null)
                _mucTieu = _nguoiLinhMucTieu.transform;
        }

        private void XoayMatVeMucTieu()
        {
            if (_mucTieu == null) return;
            Vector3 huong = _mucTieu.position - transform.position;
            huong.y = 0f;
            if (huong.sqrMagnitude > 0.001f)
            {
                float tXoay = 1f - Mathf.Exp(-10f * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(huong), tXoay);
            }
        }

        private void ThucHienTanCong()
        {
            _thoiDiemDanhCuoi = Time.time;
            view?.KichHoatTanCong();
            SoundManager.Instance?.PhatZombieTanCong();

            if (_nguoiLinhMucTieu != null && Vector3.Distance(transform.position, _nguoiLinhMucTieu.transform.position) <= model.khoangCachTanCong + 0.55f)
                _nguoiLinhMucTieu.NhanSatThuong(model.damage, transform.position);
        }

        public void NhanSatThuongDan(float satThuong, Vector3 diemTrung, Vector3 phapTuyen, Vector3 huongDay, float lucDayLui)
        {
            if (model.IsDead) return;

            bool vuaChet = model.TruMau(satThuong);
            view?.KichHoatNhayTrungDan();

            // Phụt máu hướng mạnh theo chiều đạn xuyên + nảy nhẹ lên để thấy rõ từ góc nhìn trên cao
            Vector3 huongPhut = (huongDay.normalized * 0.72f + phapTuyen.normalized * 0.28f + Vector3.up * 0.22f);
            if (huongPhut.sqrMagnitude < 0.01f) huongPhut = Vector3.up;
            PooledVFXManager.Instance?.HienThiMauZombie(diemTrung, huongPhut.normalized, vuaChet ? 1.45f : 1.05f);
            if (vuaChet)
                PooledVFXManager.Instance?.HienThiMauZombie(diemTrung + Vector3.up * 0.15f, (phapTuyen + Vector3.up * 0.45f).normalized, 1.25f);
            SoundManager.Instance?.PhatZombieTrungDan();

            // Giật lùi vật lý tỷ lệ nghịch theo khối lượng thật của zombie
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                float heSoKhoiLuong = Mathf.Clamp(68f / Mathf.Max(20f, model.khoiLuong), 0.18f, 1.4f);
                Vector3 dayPhang = new Vector3(huongDay.x, 0f, huongDay.z);
                if (dayPhang.sqrMagnitude > 0.001f)
                    _agent.velocity += dayPhang.normalized * (lucDayLui * heSoKhoiLuong);
            }

            if (vuaChet)
                XuLyChet(false, Vector3.zero);
        }

        public void NhanSatThuongBomNo(float satThuong, Vector3 tamNo, float lucNo, float banKinhNo, float lucNangLen)
        {
            if (model.IsDead) return;

            bool vuaChet = model.TruMau(satThuong);
            view?.KichHoatNhayTrungDan();

            Vector3 huongBay = (transform.position - tamNo);
            huongBay.y = 0f;
            Vector3 huongChuan = huongBay.sqrMagnitude > 0.001f ? huongBay.normalized : transform.forward;

            PooledVFXManager.Instance?.HienThiMauZombie(transform.position + Vector3.up * 1.0f, huongChuan);

            // Chuyển quyền từ NavMeshAgent sang Dynamic Rigidbody để hất văng thật bằng PhysX
            if (_agent != null && _agent.enabled)
                _agent.enabled = false;

            _rb.isKinematic = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.WakeUp();

            if (vuaChet)
            {
                // Khi chết vì bom: mở khóa xoay để xác ngã lăn tự nhiên trước khi tan biến!
                _rb.constraints = RigidbodyConstraints.None;
            }
            else
            {
                // Còn sống: giữ thân thẳng để tiếp đất xong hồi phục lại NavMesh mượt mà
                _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }

            float lucThucTe = lucNo * model.heSoChiuLucNo;
            _rb.AddExplosionForce(lucThucTe, tamNo, banKinhNo, lucNangLen, ForceMode.Impulse);

            // Giới hạn vận tốc văng cực đại tránh xuyên tường bản đồ
            if (_rb.linearVelocity.magnitude > 16.5f)
                _rb.linearVelocity = _rb.linearVelocity.normalized * 16.5f;

            if (vuaChet)
            {
                // Thêm mô-men lật nhẹ tạo cảm giác xác bị sóng xung kích hất ngã thật
                Vector3 trucLat = Vector3.Cross(Vector3.up, huongChuan);
                _rb.AddTorque(trucLat * (model.khoiLuong * 0.14f), ForceMode.Impulse);
                XuLyChet(true, huongChuan);
            }
            else
            {
                model.DangBiHatVang = true;
                model.ThoiDiemHetHatVang = Time.time + model.thoiGianBiHatVang;
            }
        }

        private void HoiPhucVeNavMesh()
        {
            model.DangBiHatVang = false;
            if (model.IsDead) return;

            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.None;

            // Cân bằng lại góc đứng thẳng mượt mà
            Vector3 euler = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);

            if (_agent != null)
            {
                _agent.enabled = true;
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                {
                    _rb.position = hit.position;
                    _agent.Warp(hit.position);
                }
            }
        }

        private void XuLyChet(bool biHatBoiBom, Vector3 huongBay)
        {
            SoundManager.Instance?.PhatZombieChet();
            GameManager.Instance?.GhiNhanHaGuc(model.scoreKhiHaGuc);
            MedkitSpawnerController.Instance?.ThuRoiHopCapCuuTai(transform.position, model.loaiZombie == LoaiZombie.BossKhongLo);

            if (!biHatBoiBom)
            {
                if (_agent != null && _agent.enabled)
                    _agent.enabled = false;
                if (_collider != null)
                    _collider.enabled = false;
                _rb.isKinematic = true;
            }

            StartCoroutine(ChayTanBienVaHuy(biHatBoiBom));
        }

        private IEnumerator ChayTanBienVaHuy(bool biHatBoiBom)
        {
            if (biHatBoiBom)
            {
                yield return new WaitForSeconds(0.42f);
                if (_collider != null)
                    _collider.enabled = false;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
            }

            view?.DatTocDoAnimator(0.25f);

            float daTroi = 0f;
            float tongThoiGian = Mathf.Max(0.2f, model.thoiGianTanBien);
            while (daTroi < tongThoiGian)
            {
                daTroi += Time.deltaTime;
                float t = Mathf.Clamp01(daTroi / tongThoiGian);
                float mucNhay = Mathf.Max(0f, 1f - t * 3f);
                view?.ApDungThuocTinhShader(mucNhay, Ease.InOutQuad(t));
                yield return null;
            }

            view?.ApDungThuocTinhShader(0f, 1f);
            if (_thuocPool && OnSanSangThuHoi != null)
                OnSanSangThuHoi.Invoke(this);
            else
                Destroy(gameObject);
        }
    }
}
