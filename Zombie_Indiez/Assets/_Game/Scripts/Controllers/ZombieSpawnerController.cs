using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;
using ZombieWar.Models;
using ZombieWar.Services;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// Sinh zombie từ 6 hướng trên lưới NavMesh với nhịp độ tăng dần trong 3 phút,
    /// sử dụng ObjectPool cho cả 3 chủng Zombie để loại bỏ Instantiate/Destroy giật khung hình trên iOS & Android.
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

        private ObjectPool<ZombieController> _poolThuong;
        private ObjectPool<ZombieController> _poolChayNhanh;
        private ObjectPool<ZombieController> _poolBoss;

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

        private void Awake()
        {
            _poolThuong = TaoPoolZombie(prefabZombieThuong, 14, 36);
            _poolChayNhanh = TaoPoolZombie(prefabZombieChayNhanh, 10, 28);
            _poolBoss = TaoPoolZombie(prefabBossKhongLo, 1, 4);
        }

        private ObjectPool<ZombieController> TaoPoolZombie(ZombieController prefab, int sucChua, int toiDa)
        {
            if (prefab == null) return null;
            ObjectPool<ZombieController> pool = null;
            pool = new ObjectPool<ZombieController>(
                createFunc: () =>
                {
                    var z = Instantiate(prefab, transform);
                    z.DatThuocPool(true);
                    z.OnSanSangThuHoi += inst => pool?.Release(inst);
                    z.gameObject.SetActive(false);
                    return z;
                },
                actionOnGet: z => z.gameObject.SetActive(true),
                actionOnRelease: z => z.gameObject.SetActive(false),
                actionOnDestroy: z => { if (z != null) Destroy(z.gameObject); },
                collectionCheck: false,
                defaultCapacity: sucChua,
                maxSize: toiDa);
            return pool;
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
            _poolThuong?.Clear();
            _poolChayNhanh?.Clear();
            _poolBoss?.Clear();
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
                        bool laRunner = (i % 3 == 0 && _poolChayNhanh != null);
                        SinhTaiDiem(danhSachDiemSpawn[i], laRunner ? _poolChayNhanh : _poolThuong, 0f);
                    }
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
                return;

            float cuongDo = GameManager.Instance.Model.CuongDo01;
            float cuongDoDem = DayNightCycleController.Instance != null ? DayNightCycleController.Instance.HeSoCuongDoDem : 0f;

            // Khi đêm xuống: zombie đông hơn (+48% giới hạn trên sân), spawn dồn dập nhanh hơn (-42% thời gian nghỉ) & ra nhiều Runner hơn!
            int soToiDa = Mathf.RoundToInt(Mathf.Lerp(soZombieToiDaBanDau, soZombieToiDaCaoTrao, cuongDo) * Mathf.Lerp(1f, 1.48f, cuongDoDem));
            float khoangNghi = Mathf.Lerp(thoiGianSpawnBanDau, thoiGianSpawnCaoTrao, cuongDo) * Mathf.Lerp(1f, 0.58f, cuongDoDem);

            _boDemSpawn -= Time.deltaTime;
            if (_boDemSpawn <= 0f)
            {
                _boDemSpawn = khoangNghi;
                int dangSong = DemZombieDangSong();
                if (dangSong < soToiDa)
                {
                    int soLuongMoiLan = cuongDoDem > 0.55f ? 3 : ((cuongDo > 0.65f || cuongDoDem > 0.25f) ? 2 : 1);
                    for (int b = 0; b < soLuongMoiLan && dangSong + b < soToiDa; b++)
                        SinhZombieThuong(cuongDo, cuongDoDem);
                }
            }

            if (batBossKhongLo && _poolBoss != null)
            {
                _boDemBoss -= Time.deltaTime;
                if (_boDemBoss <= 0f)
                {
                    _boDemBoss = chuKyBossGiay;
                    SinhBossKhongLo(cuongDo);
                }
            }
        }

        private void SinhZombieThuong(float cuongDo, float cuongDoDem = 0f)
        {
            if (danhSachDiemSpawn == null || danhSachDiemSpawn.Length == 0) return;
            Transform diem = danhSachDiemSpawn[UnityEngine.Random.Range(0, danhSachDiemSpawn.Length)];
            float tyLeChayNhanh = Mathf.Clamp01(Mathf.Lerp(0.22f, 0.55f, cuongDo) + cuongDoDem * 0.16f);
            var pool = (_poolChayNhanh != null && UnityEngine.Random.value < tyLeChayNhanh)
                ? _poolChayNhanh
                : _poolThuong;
            SinhTaiDiem(diem, pool, cuongDo);
        }

        public ZombieController SinhBossKhongLo(float cuongDo)
        {
            if (_poolBoss == null || danhSachDiemSpawn == null || danhSachDiemSpawn.Length == 0)
                return null;

            Transform diem = danhSachDiemSpawn[UnityEngine.Random.Range(0, danhSachDiemSpawn.Length)];
            ZombieController boss = SinhTaiDiem(diem, _poolBoss, cuongDo);
            if (boss != null)
            {
                OnBossXuatHien?.Invoke("CẢNH BÁO: ZOMBIE KHỔNG LỒ XUẤT HIỆN!");
                SoundManager.Instance?.PhatZombieTanCong();
            }
            return boss;
        }

        private ZombieController SinhTaiDiem(Transform diem, ObjectPool<ZombieController> pool, float cuongDo)
        {
            if (diem == null || pool == null) return null;

            Vector3 doLech = new Vector3(UnityEngine.Random.Range(-2.2f, 2.2f), 0f, UnityEngine.Random.Range(-2.2f, 2.2f));
            Vector3 viTri = diem.position + doLech;

            if (NavMesh.SamplePosition(viTri, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                viTri = hit.position;

            ZombieController banSao = pool.Get();
            banSao.TaiSuDungTai(viTri, cuongDo);
            return banSao;
        }

        private static int DemZombieDangSong()
        {
            var danhSach = ZombieController.ActiveZombies;
            int dem = 0;
            for (int i = 0; i < danhSach.Count; i++)
            {
                var z = danhSach[i];
                if (z != null && !z.IsDead)
                    dem++;
            }
            return dem;
        }
    }
}
