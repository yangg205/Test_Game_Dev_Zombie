using System.Collections.Generic;
using UnityEngine;
using ZombieWar.Models;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER] Quản lý sinh hộp cấp cứu định kỳ trên bản đồ và rơi hộp cấp cứu từ zombie bị hạ gục.
    /// </summary>
    public class MedkitSpawnerController : MonoBehaviour
    {
        public static MedkitSpawnerController Instance { get; private set; }

        [Header("Cấu hình Hộp Cấp Cứu")]
        [SerializeField] private MedkitPickup prefabHopCapCuu;
        [SerializeField] private Transform[] cacDiemSpawn;
        [SerializeField] private int soLuongBanDau = 2;
        [SerializeField] private int soLuongToiDa = 4;
        [SerializeField] private float chuKySpawnGiay = 22f;
        [Range(0f, 1f)]
        [SerializeField] private float tiLeRoiTuZombie = 0.14f;

        private readonly List<MedkitPickup> _dangHoatDong = new List<MedkitPickup>();
        private readonly Dictionary<MedkitPickup, int> _slotCuaPickup = new Dictionary<MedkitPickup, int>();
        private float _boDemSpawn;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void CauHinh(MedkitPickup prefab, Transform[] diemSpawn, int banDau = 2, int toiDa = 4)
        {
            prefabHopCapCuu = prefab;
            cacDiemSpawn = diemSpawn;
            soLuongBanDau = banDau;
            soLuongToiDa = toiDa;
        }

        private void Start()
        {
            _boDemSpawn = chuKySpawnGiay * 0.65f;
            int soTao = Mathf.Min(soLuongBanDau, cacDiemSpawn != null ? cacDiemSpawn.Length : 0);
            for (int i = 0; i < soTao; i++)
                SinhTaiSlotTrong();
        }

        private void Update()
        {
            if (prefabHopCapCuu == null || cacDiemSpawn == null || cacDiemSpawn.Length == 0)
                return;
            if (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
                return;

            DonDepDanhSach();
            if (_dangHoatDong.Count >= soLuongToiDa)
                return;

            _boDemSpawn -= Time.deltaTime;
            if (_boDemSpawn <= 0f)
            {
                _boDemSpawn = chuKySpawnGiay;
                SinhTaiSlotTrong();
            }
        }

        public void ThuRoiHopCapCuuTai(Vector3 viTri, bool batBuoc = false)
        {
            if (prefabHopCapCuu == null) return;
            DonDepDanhSach();
            if (!batBuoc && (_dangHoatDong.Count >= soLuongToiDa + 1 || Random.value > tiLeRoiTuZombie))
                return;

            Vector3 viTriDat = LayViTriTrenMatDat(viTri);
            TaoMedkit(viTriDat, -1);
        }

        private void SinhTaiSlotTrong()
        {
            if (prefabHopCapCuu == null || cacDiemSpawn == null || cacDiemSpawn.Length == 0)
                return;

            DonDepDanhSach();
            var slotTrong = new List<int>();
            for (int i = 0; i < cacDiemSpawn.Length; i++)
            {
                if (cacDiemSpawn[i] == null) continue;
                if (!_slotCuaPickup.ContainsValue(i))
                    slotTrong.Add(i);
            }

            if (slotTrong.Count == 0) return;

            int slotChon = slotTrong[Random.Range(0, slotTrong.Count)];
            Vector3 pos = LayViTriTrenMatDat(cacDiemSpawn[slotChon].position);
            TaoMedkit(pos, slotChon);
        }

        private void TaoMedkit(Vector3 pos, int slotIndex)
        {
            var inst = Instantiate(prefabHopCapCuu, pos, Quaternion.identity, transform);
            inst.DatViTriGoc(pos);
            inst.OnDaNhat += XuLyPickupDaNhat;
            _dangHoatDong.Add(inst);
            if (slotIndex >= 0)
                _slotCuaPickup[inst] = slotIndex;
        }

        private void XuLyPickupDaNhat(MedkitPickup pickup)
        {
            if (pickup == null) return;
            pickup.OnDaNhat -= XuLyPickupDaNhat;
            _dangHoatDong.Remove(pickup);
            _slotCuaPickup.Remove(pickup);
        }

        private void DonDepDanhSach()
        {
            for (int i = _dangHoatDong.Count - 1; i >= 0; i--)
            {
                if (_dangHoatDong[i] == null)
                    _dangHoatDong.RemoveAt(i);
            }
        }

        private static Vector3 LayViTriTrenMatDat(Vector3 viTri)
        {
            Vector3 goc = new Vector3(viTri.x, viTri.y + 4f, viTri.z);
            int groundMask = LayerMask.GetMask("Ground");
            if (groundMask == 0) groundMask = ~0;
            if (Physics.Raycast(goc, Vector3.down, out RaycastHit hit, 12f, groundMask, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.42f;

            if (Terrain.activeTerrain != null)
            {
                float y = Terrain.activeTerrain.SampleHeight(viTri) + Terrain.activeTerrain.transform.position.y;
                return new Vector3(viTri.x, y + 0.42f, viTri.z);
            }

            return new Vector3(viTri.x, Mathf.Max(0.42f, viTri.y + 0.42f), viTri.z);
        }
    }
}
