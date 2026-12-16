using UnityEngine;
using UnityEngine.InputSystem;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER NGƯỜI LÍNH] Đọc Input (VirtualJoystick + HoldButton + Bàn phím),
    /// điều khiển di chuyển CharacterController (hỗ trợ leo dốc Màn 2), ngắm tự động, bắn 2 loại súng và ném bom parabol.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(SoldierView))]
    public class SoldierController : MonoBehaviour
    {
        [Header("Dữ liệu nhân vật (MVC - Model)")]
        [Tooltip("Thông số máu, tốc độ, trọng lực và ném bom")]
        [SerializeField] private SoldierModel model = new SoldierModel();

        [Header("Kho vũ khí (2 súng đổi nhanh)")]
        [Tooltip("Danh sách cấu hình súng (WeaponConfig ScriptableObject)")]
        [SerializeField] private WeaponConfig[] danhSachSung;

        [Tooltip("Layer đạn có thể bắn trúng (tự động loại trừ lớp Player và Bomb)")]
        [SerializeField] private LayerMask lopDanTrung = ~0;

        [Header("Bom ném vật lý")]
        [Tooltip("Prefab quả bom ném parabol")]
        [SerializeField] private BombController prefabBom;

        [Header("Liên kết Input & View")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private HoldButton fireButton;
        [SerializeField] private SoldierView view;

        private CharacterController _cc;
        private float _vanTocRoiDoc;
        private float _thoiDiemBanKeTiep;
        private float _thoiGianGiuTuTheBan;

        public SoldierModel Model => model;
        public WeaponConfig SungDangCam => (danhSachSung != null && danhSachSung.Length > 0)
            ? danhSachSung[model.ChiSoSungHienTai]
            : null;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (view == null)
                view = GetComponent<SoldierView>();

            model.KhoiTao();
            view?.KhoiTaoMoHinhSung(danhSachSung);

            // Đảm bảo raycast đạn không bao giờ tự bắn vào Player hoặc quả Bom đang bay
            int lopPlayer = LayerMask.NameToLayer("Player");
            int lopBom = LayerMask.NameToLayer("Bomb");
            if (lopPlayer >= 0) lopDanTrung &= ~(1 << lopPlayer);
            if (lopBom >= 0) lopDanTrung &= ~(1 << lopBom);
        }

        private void Start()
        {
            ChonVuKhi(0, false);
            model.PhatTrangThaiBanDau(SungDangCam);
        }

        public void CauHinhRuntime(
            VirtualJoystick joy,
            HoldButton nutBan,
            WeaponConfig[] mangSung,
            BombController bomPrefab,
            SoldierView soldierView)
        {
            joystick = joy;
            fireButton = nutBan;
            danhSachSung = mangSung;
            prefabBom = bomPrefab;
            view = soldierView;
        }

        public void GanDieuKhienUI(VirtualJoystick joy, HoldButton nutBan)
        {
            joystick = joy;
            fireButton = nutBan;
        }

        private void Update()
        {
            view?.CapNhatHieuUngMoiFrame();
            model.CapNhatHoiBom(Time.deltaTime);

            if (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
            {
                view?.CapNhatAnimator(Vector3.zero, transform.forward, false);
                return;
            }

            // 1. Đọc điều khiển di chuyển (VirtualJoystick + phím WASD/Mũi tên trên máy tính)
            Vector2 huongInput = joystick != null ? joystick.HuongDiChuyen : Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 phimVec = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) phimVec.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) phimVec.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) phimVec.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) phimVec.x -= 1f;
                if (phimVec.sqrMagnitude > 0.01f)
                    huongInput = Vector2.ClampMagnitude(phimVec, 1f);

                if (kb.qKey.wasPressedThisFrame) DoiVuKhi();
                if (kb.digit1Key.wasPressedThisFrame) ChonVuKhi(0, true);
                if (kb.digit2Key.wasPressedThisFrame) ChonVuKhi(1, true);
                if (kb.eKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame) NemBom();
            }

            Vector3 diChuyenTheGioi = new Vector3(huongInput.x, 0f, huongInput.y);
            if (diChuyenTheGioi.magnitude > 1f)
                diChuyenTheGioi.Normalize();

            // 2. Di chuyển vật lý CharacterController (bám dốc 21° mượt mà ở Màn 2)
            if (_cc.isGrounded && _vanTocRoiDoc < 0f)
                _vanTocRoiDoc = -3.2f;
            _vanTocRoiDoc += model.trongLucRoi * Time.deltaTime;

            Vector3 vanToc = diChuyenTheGioi * model.speed + Vector3.up * _vanTocRoiDoc;
            _cc.Move(vanToc * Time.deltaTime);

            // 3. Kiểm tra nút bắn
            bool muonBan = (fireButton != null && fireButton.DangGiu)
                        || (kb != null && kb.spaceKey.isPressed);

            // 4. Tự động khóa mục tiêu zombie gần nhất & xoay hướng mặt
            float tamTim = SungDangCam != null ? SungDangCam.tamBan : 28f;
            ZombieController mucTieuGanNhat = TimZombieGanNhat(tamTim);
            Vector3 huongMatMongMuon = transform.forward;

            if (mucTieuGanNhat != null && (muonBan || diChuyenTheGioi.sqrMagnitude < 0.04f))
            {
                Vector3 toiMucTieu = mucTieuGanNhat.transform.position - transform.position;
                toiMucTieu.y = 0f;
                if (toiMucTieu.sqrMagnitude > 0.001f)
                    huongMatMongMuon = toiMucTieu.normalized;
            }
            else if (diChuyenTheGioi.sqrMagnitude > 0.02f)
            {
                huongMatMongMuon = diChuyenTheGioi.normalized;
            }

            if (huongMatMongMuon.sqrMagnitude > 0.001f)
            {
                Quaternion gocDich = Quaternion.LookRotation(huongMatMongMuon);
                transform.rotation = Quaternion.Slerp(transform.rotation, gocDich, Time.deltaTime * model.tocDoXoay);
            }

            // 5. Khai hỏa
            if (muonBan)
            {
                _thoiGianGiuTuTheBan = 0.22f;
                ThuBan(mucTieuGanNhat);
            }
            else if (_thoiGianGiuTuTheBan > 0f)
            {
                _thoiGianGiuTuTheBan -= Time.deltaTime;
            }

            // 6. Gửi trạng thái sang SoldierView cập nhật Blend Tree + Layer 1
            view?.CapNhatAnimator(diChuyenTheGioi, transform.forward, _thoiGianGiuTuTheBan > 0f);
        }

        public void DoiVuKhi()
        {
            if (danhSachSung == null || danhSachSung.Length < 2) return;
            int keTiep = (model.ChiSoSungHienTai + 1) % danhSachSung.Length;
            ChonVuKhi(keTiep, true);
        }

        public void ChonVuKhi(int chiSo, bool phatAmThanh)
        {
            if (danhSachSung == null || danhSachSung.Length == 0) return;
            int hopLe = Mathf.Clamp(chiSo, 0, danhSachSung.Length - 1);

            view?.HienThiSung(hopLe);
            if (phatAmThanh)
                SoundManager.Instance?.PhatTiengDoiSung();

            model.DatSungHienTai(hopLe, danhSachSung[hopLe]);
        }

        public void BanThuMotPhat()
        {
            _thoiGianGiuTuTheBan = 0.25f;
            _thoiDiemBanKeTiep = 0f;
            ThuBan(TimZombieGanNhat(35f));
        }

        private void ThuBan(ZombieController mucTieu)
        {
            WeaponConfig vuKhi = SungDangCam;
            if (vuKhi == null || Time.time < _thoiDiemBanKeTiep)
                return;

            _thoiDiemBanKeTiep = Time.time + (1f / Mathf.Max(0.2f, vuKhi.tocDoBan));

            Transform dauNong = view != null ? view.LayDiemDauNong(model.ChiSoSungHienTai) : transform;
            Vector3 diemBan = dauNong.position;
            Vector3 huongChinh = transform.forward;

            if (mucTieu != null)
            {
                Vector3 diemNgam = mucTieu.transform.position + Vector3.up * 1.15f;
                Vector3 toiDiemNgam = diemNgam - diemBan;
                toiDiemNgam.y = Mathf.Clamp(toiDiemNgam.y, -2.5f, 2.5f);
                if (toiDiemNgam.sqrMagnitude > 0.01f)
                    huongChinh = toiDiemNgam.normalized;
            }

            int soVien = Mathf.Max(1, vuKhi.soVienDanToa);
            for (int p = 0; p < soVien; p++)
            {
                float lechNgang = Random.Range(-vuKhi.gocTanDan, vuKhi.gocTanDan);
                float lechDoc = Random.Range(-vuKhi.gocTanDan * 0.25f, vuKhi.gocTanDan * 0.25f);
                Vector3 huongDan = Quaternion.Euler(lechDoc, lechNgang, 0f) * huongChinh;

                Vector3 diemCuoi = diemBan + huongDan * vuKhi.tamBan;
                if (Physics.Raycast(diemBan, huongDan, out RaycastHit hit, vuKhi.tamBan, lopDanTrung, QueryTriggerInteraction.Ignore))
                {
                    diemCuoi = hit.point;
                    var zombie = hit.collider.GetComponentInParent<ZombieController>();
                    if (zombie != null)
                    {
                        zombie.NhanSatThuongDan(vuKhi.damage, hit.point, hit.normal, huongDan, vuKhi.lucDayLui);
                        if (vuKhi.coDanNoLan && vuKhi.banKinhNoLan > 0.1f)
                            KichHoatNoLanNho(hit.point, vuKhi.banKinhNoLan, vuKhi.damage * 0.65f);
                    }
                    else
                    {
                        PooledVFXManager.Instance?.HienThiDanTrungVatCan(hit.point, hit.normal);
                    }
                }

                PooledVFXManager.Instance?.HienThiTiaDan(diemBan, diemCuoi, vuKhi.doRongTiaDan);
            }

            PooledVFXManager.Instance?.HienThiTiaLuaSung(diemBan, Quaternion.LookRotation(huongChinh), vuKhi.tiLeTiaLua);
            SoundManager.Instance?.PhatTiengBanSung(vuKhi.chiSoAmThanh);
            view?.KichHoatHieuUngBan(vuKhi);
        }

        private void KichHoatNoLanNho(Vector3 tam, float banKinh, float satThuongLan)
        {
            PooledVFXManager.Instance?.HienThiDanTrungVatCan(tam, Vector3.up);

            Collider[] trung = Physics.OverlapSphere(tam, banKinh, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < trung.Length; i++)
            {
                var z = trung[i].GetComponentInParent<ZombieController>();
                if (z != null && !z.IsDead)
                {
                    Vector3 huongDay = (z.transform.position - tam).normalized;
                    z.NhanSatThuongDan(satThuongLan, z.transform.position + Vector3.up, Vector3.up, huongDay, 4.8f);
                }
            }
        }

        public bool NemBom()
        {
            if (prefabBom == null || !model.CoTheNemBom)
                return false;
            if (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
                return false;

            model.BatDauHoiBom();

            Vector3 viTriNem = transform.position + Vector3.up * 1.48f + transform.forward * 0.72f;
            Vector3 diemDich = transform.position + transform.forward * model.tamNemBom;

            ZombieController mucTieu = TimZombieGanNhat(model.tamNemBom + 6f);
            if (mucTieu != null)
                diemDich = mucTieu.transform.position;

            BombController bom = Instantiate(prefabBom, viTriNem, Quaternion.identity);
            Vector3 vanTocNem = TinhVanTocNemParabol(viTriNem, diemDich, model.doCaoQuyDaoBom);
            bom.PhongBom(vanTocNem);

            SoundManager.Instance?.PhatTiengNemBom();
            return true;
        }

        private static Vector3 TinhVanTocNemParabol(Vector3 diemDau, Vector3 diemDich, float doCaoDinh)
        {
            float g = Mathf.Abs(Physics.gravity.y);
            float dinhY = Mathf.Max(diemDau.y, diemDich.y) + doCaoDinh;
            float thoiGianLen = Mathf.Sqrt(2f * Mathf.Max(0.2f, dinhY - diemDau.y) / g);
            float thoiGianXuong = Mathf.Sqrt(2f * Mathf.Max(0.2f, dinhY - diemDich.y) / g);
            float tongThoiGian = Mathf.Max(0.35f, thoiGianLen + thoiGianXuong);

            Vector3 khoangCachPhang = new Vector3(diemDich.x - diemDau.x, 0f, diemDich.z - diemDau.z);
            Vector3 vanTocNgang = khoangCachPhang / tongThoiGian;
            float vanTocDoc = Mathf.Sqrt(2f * g * Mathf.Max(0.2f, dinhY - diemDau.y));
            return vanTocNgang + Vector3.up * vanTocDoc;
        }

        public void NhanSatThuong(float satThuong, Vector3 viTriKeTanCong)
        {
            if (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
                return;

            if (!model.NhanSatThuong(satThuong, Time.time))
                return;

            view?.KichHoatNhayBiThuong();
            PooledVFXManager.Instance?.HienThiMauZombie(
                transform.position + Vector3.up * 1.1f,
                (transform.position - viTriKeTanCong).normalized);
            SoundManager.Instance?.PhatPlayerBiDanh();

            if (model.IsDead)
                GameManager.Instance?.KetThucThua();
        }

        private ZombieController TimZombieGanNhat(float banKinhToiDa)
        {
            var danhSach = FindObjectsByType<ZombieController>();
            ZombieController ganNhat = null;
            float binhPhuongGanNhat = banKinhToiDa * banKinhToiDa;
            Vector3 viTriMinh = transform.position;

            for (int i = 0; i < danhSach.Length; i++)
            {
                var z = danhSach[i];
                if (z == null || z.IsDead) continue;
                float d2 = (z.transform.position - viTriMinh).sqrMagnitude;
                if (d2 < binhPhuongGanNhat)
                {
                    binhPhuongGanNhat = d2;
                    ganNhat = z;
                }
            }
            return ganNhat;
        }
    }
}
