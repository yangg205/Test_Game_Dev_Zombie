using System;
using UnityEngine;
using ZombieWar.Services;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER VẬT PHẨM] Hộp cấp cứu 3D nằm trên chiến trường: xoay nhẹ, nhấp nhô dễ nhận diện,
    /// tự động hồi HP cho người lính khi chạm vào (chỉ nhặt khi HP chưa đầy).
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class MedkitPickup : MonoBehaviour
    {
        [Header("Thông số hồi máu")]
        [Tooltip("Lượng HP hồi lại cho người lính khi nhặt hộp cấp cứu")]
        [SerializeField] private float luongHoiMau = 35f;

        [Tooltip("Tốc độ xoay tròn chậm giúp hộp cấp cứu nổi bật trên địa hình")]
        [SerializeField] private float tocDoXoay = 65f;

        [Tooltip("Biên độ nhấp nhô lên xuống (mét)")]
        [SerializeField] private float bienDoNhay = 0.10f;

        [Tooltip("Tần số nhấp nhô (rad/s)")]
        [SerializeField] private float tanSoNhay = 2.6f;

        public event Action<MedkitPickup> OnDaNhat;

        private Vector3 _viTriGoc;
        private bool _daNhat;
        private float _phaNgauNhien;

        private void Awake()
        {
            var col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            if (col.radius < 1.1f)
                col.radius = 1.35f;

            _phaNgauNhien = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void Start()
        {
            _viTriGoc = transform.position;
        }

        public void DatViTriGoc(Vector3 viTri)
        {
            transform.position = viTri;
            _viTriGoc = viTri;
        }

        private void Update()
        {
            if (_daNhat) return;

            transform.Rotate(0f, tocDoXoay * Time.deltaTime, 0f, Space.World);
            float lechY = Mathf.Sin(Time.time * tanSoNhay + _phaNgauNhien) * bienDoNhay;
            transform.position = _viTriGoc + Vector3.up * lechY;
        }

        private void OnTriggerEnter(Collider other)
        {
            ThuNhat(other);
        }

        private void OnTriggerStay(Collider other)
        {
            ThuNhat(other);
        }

        private void ThuNhat(Collider other)
        {
            if (_daNhat || other == null) return;
            if (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != Models.TrangThaiGame.DangChoi)
                return;

            var soldier = other.GetComponentInParent<SoldierController>();
            if (soldier == null || soldier.Model.IsDead)
                return;

            if (!soldier.HoiMau(luongHoiMau))
                return;

            _daNhat = true;
            SoundManager.Instance?.PhatTiengHoiMau();
            PooledVFXManager.Instance?.HienThiHoiMau(transform.position + Vector3.up * 0.45f);
            OnDaNhat?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
