using System;
using UnityEngine;
using UnityEngine.AI;
using ZombieWar.Models;
using ZombieWar.Services;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER SPAWNER] Sinh zombie từ 4 hướng trên lưới NavMesh với nhịp độ tăng dần trong 3 phút,
    /// hỗ trợ gọi Boss Khổng Lồ theo chu kỳ ở Màn 2.
    /// </summary>
    public class ZombieSpawnerController : MonoBehaviour
    {
        [Header("Danh sách Prefab Zombie")]
        [Tooltip("Prefab Zombie Thường")]
        [SerializeField] private ZombieController prefabZombieThuong;
        [Tooltip("Prefab Zombie Chạy Nhanh (Runner)")]
        [SerializeField] private ZombieController prefabZombieChayNhanh;
        [Tooltip("Prefab Boss Khổng Lồ (xuất hiện ở Màn 2)")]
        [SerializeField] private ZombieController prefabBossKhongLo;

        [Header("Các điểm sinh Zombie 4 phía")]
        [SerializeField] private Transform[] danhSachDiemSpawn;

        [Header("Nhịp độ tăng dần trong 3 phút")]
        [Tooltip("Khoảng thời gian giữa 2 lần spawn lúc đầu trận (giây)")]
        [SerializeField] private float thoiGianSpawnBanDau = 2.2f;
        [Tooltip("Khoảng thời gian giữa 2 lần spawn lúc cao trào cuối trận (giây)")]
        [SerializeField] private float thoiGianSpawnCaoTrao = 0.72f;
        [Tooltip("Số lượng zombie tối đa trên sân đầu trận")]
        [SerializeField] private int soZombieToiDaBanDau = 12;
        [Tooltip("Số lượng zombie tối đa trên sân cuối trận")]
        [SerializeField] private int soZombieToiDaCaoTrao = 34;

        [Header("Cấu hình Boss Khổng Lồ")]
        [Tooltip("Bật cho phép gọi Giant Boss ở màn chơi này")]
        [SerializeField] private bool batBossKhongLo = false;
        [Tooltip("Chu kỳ xuất hiện của Giant Boss (giây)")]
        [SerializeField] private float chuKyBossGiay = 50f;

        public event Action<string> OnBossXuatHien;

        private float _boDemSpawn;
        private float _boDemBoss;
        private bool _daSinhDotDau;

        public void CauHinh(
            ZombieController thuong,
            ZombieController chayNhanh,
            ZombieController boss,
            Transform[] diemSpawn,
            bool choPhepBoss)
        {
            prefabZombieThuong = thuong;
            prefabZombieChayNhanh = chayNhanh;
            prefabBossKhongLo = boss;
            danhSachDiemSpawn = diemSpawn;
            batBossKhongLo = choPhepBoss;
        }

        private void Start()
        {
            _boDemBoss = 30f;
            if (GameManager.Instance != null)
                GameManager.Instance.Model.OnTrangThaiThayDoi += XuLyTrangThaiGame;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.Model.OnTrangThaiThayDoi -= XuLyTrangThaiGame;
        }

        private void XuLyTrangThaiGame(TrangThaiGame trangThai)
        {
            if (trangThai == TrangThaiGame.DangChoi && !_daSinhDotDau)
            {
                _daSinhDotDau = true;
                if (danhSachDiemSpawn != null)
                {
                    for (int i = 0; i < danhSachDiemSpawn.Length; i++)
                    {
                        var prefab = (i % 3 == 0 && prefabZombieChayNhanh != null) ? prefabZombieChayNhanh : prefabZombieThuong;
                        SinhTaiDiem(danhSachDiemSpawn[i], prefab, 0f);
                    }
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
                return;

            float cuongDo = GameManager.Instance.Model.CuongDo01;
            int soToiDa = Mathf.RoundToInt(Mathf.Lerp(soZombieToiDaBanDau, soZombieToiDaCaoTrao, cuongDo));
            float khoangNghi = Mathf.Lerp(thoiGianSpawnBanDau, thoiGianSpawnCaoTrao, cuongDo);

            _boDemSpawn -= Time.deltaTime;
            if (_boDemSpawn <= 0f)
            {
                _boDemSpawn = khoangNghi;
                int dangSong = DemZombieDangSong();
                if (dangSong < soToiDa)
                {
                    int soLuongMoiLan = cuongDo > 0.65f ? 2 : 1;
                    for (int b = 0; b < soLuongMoiLan && dangSong + b < soToiDa; b++)
                        SinhZombieThuong(cuongDo);
                }
            }

            if (batBossKhongLo && prefabBossKhongLo != null)
            {
                _boDemBoss -= Time.deltaTime;
                if (_boDemBoss <= 0f)
                {
                    _boDemBoss = chuKyBossGiay;
                    SinhBossKhongLo(cuongDo);
                }
            }
        }

        private void SinhZombieThuong(float cuongDo)
        {
            if (danhSachDiemSpawn == null || danhSachDiemSpawn.Length == 0) return;
            Transform diem = danhSachDiemSpawn[UnityEngine.Random.Range(0, danhSachDiemSpawn.Length)];
            float tyLeChayNhanh = Mathf.Lerp(0.22f, 0.55f, cuongDo);
            ZombieController prefab = (prefabZombieChayNhanh != null && UnityEngine.Random.value < tyLeChayNhanh)
                ? prefabZombieChayNhanh
                : prefabZombieThuong;
            SinhTaiDiem(diem, prefab, cuongDo);
        }

        public ZombieController SinhBossKhongLo(float cuongDo)
        {
            if (prefabBossKhongLo == null || danhSachDiemSpawn == null || danhSachDiemSpawn.Length == 0)
                return null;

            Transform diem = danhSachDiemSpawn[UnityEngine.Random.Range(0, danhSachDiemSpawn.Length)];
            ZombieController boss = SinhTaiDiem(diem, prefabBossKhongLo, cuongDo);
            if (boss != null)
            {
                OnBossXuatHien?.Invoke("CẢNH BÁO: ZOMBIE KHỔNG LỒ XUẤT HIỆN!");
                SoundManager.Instance?.PhatZombieTanCong();
            }
            return boss;
        }

        private ZombieController SinhTaiDiem(Transform diem, ZombieController prefab, float cuongDo)
        {
            if (diem == null || prefab == null) return null;

            Vector3 doLech = new Vector3(UnityEngine.Random.Range(-2.2f, 2.2f), 0f, UnityEngine.Random.Range(-2.2f, 2.2f));
            Vector3 viTri = diem.position + doLech;

            if (NavMesh.SamplePosition(viTri, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                viTri = hit.position;

            ZombieController banSao = Instantiate(prefab, viTri, Quaternion.identity);
            var rb = banSao.GetComponent<Rigidbody>();
            if (rb != null) rb.position = viTri;
            var agent = banSao.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
                agent.Warp(viTri);

            banSao.TangDoKhoTheoThoiGian(cuongDo);
            return banSao;
        }

        private static int DemZombieDangSong()
        {
            var tatCa = FindObjectsByType<ZombieController>();
            int dem = 0;
            for (int i = 0; i < tatCa.Length; i++)
            {
                if (tatCa[i] != null && !tatCa[i].IsDead)
                    dem++;
            }
            return dem;
        }
    }
}
