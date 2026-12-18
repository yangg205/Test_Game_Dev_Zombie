using UnityEngine;
using UnityEngine.InputSystem;
using ZombieWar.Models;
using ZombieWar.Services;
using ZombieWar.Views;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// Đọc Input (VirtualJoystick + HoldButton + Bàn phím),
    /// điều khiển di chuyển CharacterController (hỗ trợ leo dốc Màn 2), ngắm tự động, bắn 2 loại súng và ném bom parabol.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(SoldierView))]
    public class SoldierController : MonoBehaviour
    {
        [Header("Dữ liệu nhân vật")]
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
        [SerializeField] private HoldButton sprintButton;
        [SerializeField] private SoldierView view;

        private CharacterController _cc;
        private BombTrajectoryPreview _duBaoQuyDaoBom;
        private readonly Collider[] _bufferNoLan = new Collider[32];
        private readonly RaycastHit[] _bufferXuyenThau = new RaycastHit[10];
        private float _vanTocRoiDoc;
        private Vector3 _vanTocNgangHienTai;
        private float _thoiDiemBanKeTiep;
        private float _thoiGianGiuTuTheBan;
        private bool _dangTrongVungBomNo;
        private float _thoiGianBomNguyHiemCuoi = -1f;
        private int _lopVatCanChanDan;

        public event System.Action<bool, float> OnCanhBaoVungBomThayDoi;
        public event System.Action<int, WeaponConfig[]> OnKhoTrangBiThayDoi;
        public event System.Action<bool> OnCheDoTuNgamThayDoi;

        public SoldierModel Model => model;
        public bool CheDoTuDongNgam { get; private set; } = true;
        public ZombieController MucTieuTuNgamHienTai { get; private set; }
        public bool DangTrongVungBomNo => _dangTrongVungBomNo;
        public BombTrajectoryPreview DuBaoQuyDaoBom => _duBaoQuyDaoBom;
        public WeaponConfig[] DanhSachSungTrangBi => danhSachSung;
        public WeaponConfig SungDangCam => (danhSachSung != null && danhSachSung.Length > 0)
            ? danhSachSung[model.ChiSoSungHienTai]
            : null;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (view == null)
                view = GetComponent<SoldierView>();

            model.KhoiTao(danhSachSung);
            view?.KhoiTaoMoHinhSung(danhSachSung);

            // Đảm bảo raycast đạn luôn dính layer Obstacle & Ground và không bao giờ tự bắn vào Player / Bom
            int lopPlayer = LayerMask.NameToLayer("Player");
            int lopBom = LayerMask.NameToLayer("Bomb");
            int lopIgnore = LayerMask.NameToLayer("Ignore Raycast");
            int lopObstacle = LayerMask.NameToLayer("Obstacle");
            int lopGround = LayerMask.NameToLayer("Ground");

            if (lopObstacle >= 0) lopDanTrung |= (1 << lopObstacle);
            if (lopGround >= 0) lopDanTrung |= (1 << lopGround);
            if (lopPlayer >= 0) lopDanTrung &= ~(1 << lopPlayer);
            if (lopBom >= 0) lopDanTrung &= ~(1 << lopBom);
            if (lopIgnore >= 0) lopDanTrung &= ~(1 << lopIgnore);

            _lopVatCanChanDan = 0;
            if (lopObstacle >= 0) _lopVatCanChanDan |= (1 << lopObstacle);
            if (lopGround >= 0) _lopVatCanChanDan |= (1 << lopGround);
            if (_lopVatCanChanDan == 0) _lopVatCanChanDan = lopDanTrung;

            _duBaoQuyDaoBom = GetComponentInChildren<BombTrajectoryPreview>(true);
            if (_duBaoQuyDaoBom == null)
            {
                var previewGo = new GameObject("DuBaoQuyDaoBom");
                previewGo.transform.SetParent(transform, false);
                _duBaoQuyDaoBom = previewGo.AddComponent<BombTrajectoryPreview>();
            }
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
            SoldierView soldierView,
            HoldButton nutChay = null)
        {
            joystick = joy;
            fireButton = nutBan;
            sprintButton = nutChay;
            danhSachSung = mangSung;
            prefabBom = bomPrefab;
            view = soldierView;
        }

        public void GanDieuKhienUI(VirtualJoystick joy, HoldButton nutBan, HoldButton nutChay = null)
        {
            joystick = joy;
            fireButton = nutBan;
            sprintButton = nutChay;
        }

        /// <summary>
        /// Nhả toàn bộ nút cảm ứng đang giữ khi Tạm dừng để tránh kẹt bắn / kẹt chạy lúc Tiếp tục.
        /// </summary>
        public void DatLaiDieuKhienCamUng()
        {
            joystick?.DatLaiJoystick();
            fireButton?.ThaNut();
            sprintButton?.ThaNut();
            _duBaoQuyDaoBom?.AnDuBao();
            _thoiGianGiuTuTheBan = 0f;
            _vanTocNgangHienTai = Vector3.zero;
        }

        public bool BatTatTuDongNgam()
        {
            DatCheDoTuDongNgam(!CheDoTuDongNgam);
            return CheDoTuDongNgam;
        }

        public void DatCheDoTuDongNgam(bool bat)
        {
            CheDoTuDongNgam = bat;
            OnCheDoTuNgamThayDoi?.Invoke(CheDoTuDongNgam);
        }

        private void Update()
        {
            view?.CapNhatHieuUngMoiFrame();
            model.CapNhatHoiBom(Time.deltaTime);

            if (model.CapNhatNapDan(Time.deltaTime))
                SoundManager.Instance?.PhatTiengNapDan(SungDangCam, true);

            TrangThaiGame trangThai = GameManager.Instance != null ? GameManager.Instance.TrangThaiHienTai : TrangThaiGame.DangChoi;
            bool choPhepDieuKhien = trangThai == TrangThaiGame.DangChoi || trangThai == TrangThaiGame.ChuanBi;
            if (!choPhepDieuKhien)
            {
                MucTieuTuNgamHienTai = null;
                _duBaoQuyDaoBom?.AnDuBao();
                CapNhatCanhBaoVungBomNo(false);
                model.CapNhatChayVaTheLuc(false, false, Time.deltaTime);
                view?.CapNhatAnimator(Vector3.zero, transform.forward, false, false);
                return;
            }

            CapNhatCanhBaoVungBomNo(true);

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
                if (kb.rKey.wasPressedThisFrame) NapDanThuCong();
                if (kb.eKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame) NemBom();
            }

            Vector3 diChuyenTheGioi = new Vector3(huongInput.x, 0f, huongInput.y);
            if (diChuyenTheGioi.magnitude > 1f)
                diChuyenTheGioi.Normalize();

            bool dangDiChuyen = diChuyenTheGioi.sqrMagnitude > 0.01f;

            // 2. Cơ chế chạy nhanh (2 cách trên điện thoại: giữ nút CHẠY hoặc kéo Joystick đủ xa >= 80% + Shift trên PC)
            bool muonChay = (sprintButton != null && sprintButton.DangGiu)
                         || (joystick != null && joystick.DangKeoChayNhanh)
                         || (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed));
            bool dangChayNhanh = model.CapNhatChayVaTheLuc(muonChay, dangDiChuyen, Time.deltaTime);

            // 3. Kiểm tra nút bắn
            bool muonBan = (fireButton != null && fireButton.DangGiu)
                        || (kb != null && kb.spaceKey.isPressed);
            bool dangTuTheBan = muonBan || _thoiGianGiuTuTheBan > 0f;

            // 4. Di chuyển vật lý CharacterController (làm mượt gia tốc + áp dụng lực hãm khối lượng khẩu súng)
            if (_cc.isGrounded && _vanTocRoiDoc < 0f)
                _vanTocRoiDoc = -3.2f;
            _vanTocRoiDoc += model.trongLucRoi * Time.deltaTime;

            float tocDoHienTai = dangChayNhanh ? model.speed : model.tocDoDiBo;
            if (SungDangCam != null)
                tocDoHienTai *= SungDangCam.HeSoTocDoDiChuyen;
            if (dangTuTheBan)
                tocDoHienTai *= model.heSoTocDoKhiBan;

            Vector3 vanTocNgangDich = diChuyenTheGioi * tocDoHienTai;
            float heSoMuot = 1f - Mathf.Exp(-(dangDiChuyen ? 18f : 24f) * Time.deltaTime);
            _vanTocNgangHienTai = Vector3.Lerp(_vanTocNgangHienTai, vanTocNgangDich, heSoMuot);
            if (!dangDiChuyen && _vanTocNgangHienTai.sqrMagnitude < 0.002f)
                _vanTocNgangHienTai = Vector3.zero;

            Vector3 vanToc = _vanTocNgangHienTai + Vector3.up * _vanTocRoiDoc;
            _cc.Move(vanToc * Time.deltaTime);

            // 5. Chế độ Ngắm Zombie (BẬT: khóa 360° mọi zombie trong tầm không bị che khuất & tự xoay nhanh quay lại bắn | TẮT: hướng mặt & bắn theo hướng di chuyển)
            ZombieController mucTieuGanNhat = null;
            Vector3 huongMatMongMuon = transform.forward;
            bool dangKhoaDeBan = false;

            if (CheDoTuDongNgam)
            {
                float tamTuNgam = SungDangCam != null
                    ? Mathf.Min(model.banKinhTuNgam, SungDangCam.tamBan)
                    : model.banKinhTuNgam;
                float banKinhTim = dangTuTheBan ? tamTuNgam : tamTuNgam * 0.85f;
                mucTieuGanNhat = TimZombieTuDong360(banKinhTim);

                if (dangDiChuyen)
                {
                    if (dangTuTheBan && mucTieuGanNhat != null)
                    {
                        Vector3 toiMucTieu = mucTieuGanNhat.transform.position - transform.position;
                        toiMucTieu.y = 0f;
                        if (toiMucTieu.sqrMagnitude > 0.001f)
                        {
                            huongMatMongMuon = toiMucTieu.normalized;
                            dangKhoaDeBan = true;
                        }
                    }
                    else
                    {
                        huongMatMongMuon = diChuyenTheGioi.normalized;
                    }
                }
                else if (mucTieuGanNhat != null)
                {
                    Vector3 toiMucTieu = mucTieuGanNhat.transform.position - transform.position;
                    toiMucTieu.y = 0f;
                    if (toiMucTieu.sqrMagnitude > 0.001f)
                    {
                        huongMatMongMuon = toiMucTieu.normalized;
                        dangKhoaDeBan = dangTuTheBan;
                    }
                }
            }
            else if (dangDiChuyen)
            {
                // Chế độ thủ công (TẮT tự ngắm): nhân vật xoay và bắn thẳng theo đúng hướng di chuyển
                huongMatMongMuon = diChuyenTheGioi.normalized;
            }

            MucTieuTuNgamHienTai = mucTieuGanNhat;

            if (huongMatMongMuon.sqrMagnitude > 0.001f)
            {
                Quaternion gocDich = Quaternion.LookRotation(huongMatMongMuon);
                if (dangKhoaDeBan)
                {
                    // Xoay nhanh (1080°/s -> quay 180° chỉ ~0.16s) để vừa chạy tiến vừa quay lại bắn mượt zombie phía sau từ đầu nòng
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, gocDich, 1080f * Time.deltaTime);
                }
                else
                {
                    float tocXoayThucTe = dangDiChuyen ? Mathf.Min(model.tocDoXoay, 11f) : model.tocDoXoay;
                    float tXoay = 1f - Mathf.Exp(-tocXoayThucTe * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, gocDich, tXoay);
                }
            }

            // 6. Khai hỏa (rút súng lên tay xong & đầu nòng đã xoay khớp mục tiêu mới nhả đạn -> đạn luôn bay chuẩn từ đầu nòng!)
            if (muonBan)
            {
                _thoiGianGiuTuTheBan = 0.28f;
                if (!model.DangNapDan)
                {
                    if (model.CoTheBanDan())
                    {
                        bool daXoayKhopMucTieu = true;
                        if (CheDoTuDongNgam && mucTieuGanNhat != null)
                        {
                            Vector3 toiMucTieuPhang = mucTieuGanNhat.transform.position - transform.position;
                            toiMucTieuPhang.y = 0f;
                            if (toiMucTieuPhang.sqrMagnitude > 0.01f)
                                daXoayKhopMucTieu = Vector3.Angle(transform.forward, toiMucTieuPhang) <= 24f;
                        }

                        if ((view == null || view.SanSangKhaiHoa) && daXoayKhopMucTieu)
                            ThuBan(mucTieuGanNhat);
                    }
                    else
                    {
                        NapDanThuCong();
                    }
                }
            }
            else if (_thoiGianGiuTuTheBan > 0f)
            {
                _thoiGianGiuTuTheBan -= Time.deltaTime;
            }

            // 7. Gửi trạng thái sang SoldierView cập nhật Blend Tree + animation rút/cất súng từ lưng ra tay
            view?.CapNhatAnimator(diChuyenTheGioi, transform.forward, dangChayNhanh, _thoiGianGiuTuTheBan > 0f);
        }

        public void NapDanThuCong()
        {
            if (SungDangCam == null) return;
            if (model.BatDauNapDan(SungDangCam))
                SoundManager.Instance?.PhatTiengNapDan(SungDangCam, false);
        }

        public void DoiVuKhi()
        {
            if (danhSachSung == null || danhSachSung.Length < 2) return;
            int keTiep = (model.ChiSoSungHienTai + 1) % danhSachSung.Length;
            ChonVuKhi(keTiep, true);
        }

        /// <summary>
        /// Trang bị khẩu súng mới từ Bàn Vũ Khí / Kho Inventory vào ô 0 hoặc ô 1, tự động scale 3D khớp tay và kích hoạt luôn.
        /// </summary>
        public void TrangBiVuKhiVaoO(int oInventory, WeaponConfig vuKhiMoi)
        {
            if (vuKhiMoi == null || danhSachSung == null || danhSachSung.Length == 0)
                return;

            int oHopLe = Mathf.Clamp(oInventory, 0, danhSachSung.Length - 1);

            // Nếu khẩu súng này đã nằm sẵn ở ô còn lại, đổi chỗ hai ô để không bị trùng súng
            for (int i = 0; i < danhSachSung.Length; i++)
            {
                if (i != oHopLe && danhSachSung[i] == vuKhiMoi)
                {
                    WeaponConfig sungCu = danhSachSung[oHopLe];
                    danhSachSung[i] = sungCu;
                    view?.CapNhatMoHinhSungTaiO(i, sungCu);
                    model.CapNhatSungTaiO(i, sungCu);
                    break;
                }
            }

            danhSachSung[oHopLe] = vuKhiMoi;
            view?.CapNhatMoHinhSungTaiO(oHopLe, vuKhiMoi);
            model.CapNhatSungTaiO(oHopLe, vuKhiMoi);
            ChonVuKhi(oHopLe, true);
            SoundManager.Instance?.PhatTiengNapDan(vuKhiMoi, true);
            OnKhoTrangBiThayDoi?.Invoke(model.ChiSoSungHienTai, danhSachSung);
        }

        public void ChonVuKhi(int chiSo, bool phatAmThanh)
        {
            if (danhSachSung == null || danhSachSung.Length == 0) return;
            int hopLe = Mathf.Clamp(chiSo, 0, danhSachSung.Length - 1);

            view?.HienThiSung(hopLe);
            if (phatAmThanh)
            {
                view?.KichHoatRutLaiSung();
                SoundManager.Instance?.PhatTiengDoiSung();
            }

            model.DatSungHienTai(hopLe, danhSachSung[hopLe]);
        }

        public void BanThuMotPhat()
        {
            _thoiGianGiuTuTheBan = 0.30f;
            _thoiDiemBanKeTiep = 0f;
            ThuBan(CheDoTuDongNgam ? TimZombieGanNhat(model.banKinhTuNgam) : null);
        }

        private void ThuBan(ZombieController mucTieu)
        {
            WeaponConfig vuKhi = SungDangCam;
            if (vuKhi == null || Time.time < _thoiDiemBanKeTiep)
                return;

            if (!model.TieuThuMotVienDan())
            {
                NapDanThuCong();
                return;
            }

            _thoiDiemBanKeTiep = Time.time + (1f / Mathf.Max(0.2f, vuKhi.tocDoBan));

            Transform dauNong = view != null ? view.LayDiemDauNong(model.ChiSoSungHienTai) : transform;
            Vector3 diemBan = dauNong.position;
            Vector3 diemNguc = transform.position + Vector3.up * 1.15f;
            Vector3 diemXuatPhatTia = diemBan;
            Vector3 huongChinh = transform.forward;

            if (mucTieu != null)
            {
                Vector3 diemNgam = mucTieu.transform.position + Vector3.up * 1.15f;
                bool mucTieuApSat = Vector3.Distance(diemNguc, diemNgam) < 1.85f;
                if (mucTieuApSat)
                    diemXuatPhatTia = diemNguc;

                Vector3 toiDiemNgam = diemNgam - diemXuatPhatTia;
                toiDiemNgam.y = Mathf.Clamp(toiDiemNgam.y, -2.5f, 2.5f);
                if (toiDiemNgam.sqrMagnitude > 0.01f)
                {
                    // Tinh chỉnh đường đạn trong nón ±26° quanh hướng nòng súng -> khớp chính xác tâm zombie khi nhân vật đã xoay về phía mục tiêu!
                    Vector3 huongMongMuon = toiDiemNgam.normalized;
                    huongChinh = Vector3.RotateTowards(transform.forward, huongMongMuon, 26f * Mathf.Deg2Rad, 0f).normalized;
                }
            }

            // Chống đạn xuyên vật cản khi đầu nòng súng áp sát / lọt vào mặt tường/hòm (layer Obstacle/Ground)
            bool biChanNgayTruocNong = Physics.Linecast(diemNguc, diemBan, out RaycastHit hitChanNong, _lopVatCanChanDan, QueryTriggerInteraction.Ignore);

            int soVien = Mathf.Max(1, vuKhi.soVienDanToa);
            int soXuyen = Mathf.Max(1, vuKhi.soXuyenThau);

            for (int p = 0; p < soVien; p++)
            {
                if (biChanNgayTruocNong)
                {
                    PooledVFXManager.Instance?.HienThiDanTrungVatCan(hitChanNong.point, hitChanNong.normal);
                    LoaiBeMatVaCham beMatChan = SurfaceImpactClassifier.XacDinhBeMat(hitChanNong.collider);
                    SoundManager.Instance?.PhatAmThanhTrungBeMat(beMatChan, hitChanNong.point);
                    PooledVFXManager.Instance?.HienThiTiaDan(diemNguc, hitChanNong.point, vuKhi.doRongTiaDan);
                    continue;
                }

                float lechNgang = Random.Range(-vuKhi.gocTanDan, vuKhi.gocTanDan);
                float lechDoc = Random.Range(-vuKhi.gocTanDan * 0.25f, vuKhi.gocTanDan * 0.25f);
                Vector3 huongDan = Quaternion.Euler(lechDoc, lechNgang, 0f) * huongChinh;

                Vector3 diemCuoi = diemXuatPhatTia + huongDan * vuKhi.tamBan;
                if (soXuyen > 1)
                {
                    int soTrung = Physics.RaycastNonAlloc(diemXuatPhatTia, huongDan, _bufferXuyenThau, vuKhi.tamBan, lopDanTrung, QueryTriggerInteraction.Ignore);
                    if (soTrung > 0)
                    {
                        for (int a = 1; a < soTrung; a++)
                        {
                            RaycastHit key = _bufferXuyenThau[a];
                            int b = a - 1;
                            while (b >= 0 && _bufferXuyenThau[b].distance > key.distance)
                            {
                                _bufferXuyenThau[b + 1] = _bufferXuyenThau[b];
                                b--;
                            }
                            _bufferXuyenThau[b + 1] = key;
                        }

                        int daXuyen = 0;
                        for (int h = 0; h < soTrung; h++)
                        {
                            RaycastHit hit = _bufferXuyenThau[h];
                            diemCuoi = hit.point;

                            // Đụng layer Vật cản / Mặt đất -> đạn biến mất ngay lập tức, tuyệt đối không xuyên qua!
                            bool laVatCan = ((1 << hit.collider.gameObject.layer) & _lopVatCanChanDan) != 0;
                            var zombie = laVatCan ? null : hit.collider.GetComponentInParent<ZombieController>();
                            if (zombie != null)
                            {
                                zombie.NhanSatThuongDan(vuKhi.damage, hit.point, hit.normal, huongDan, vuKhi.lucDayLui);
                                if (vuKhi.coDanNoLan && vuKhi.banKinhNoLan > 0.1f)
                                    KichHoatNoLanNho(hit.point, vuKhi.banKinhNoLan, vuKhi.damage * 0.65f);
                                daXuyen++;
                                if (daXuyen >= soXuyen) break;
                            }
                            else
                            {
                                PooledVFXManager.Instance?.HienThiDanTrungVatCan(hit.point, hit.normal);
                                LoaiBeMatVaCham beMat = SurfaceImpactClassifier.XacDinhBeMat(hit.collider);
                                SoundManager.Instance?.PhatAmThanhTrungBeMat(beMat, hit.point);
                                break;
                            }
                        }
                    }
                }
                else if (Physics.Raycast(diemXuatPhatTia, huongDan, out RaycastHit hit, vuKhi.tamBan, lopDanTrung, QueryTriggerInteraction.Ignore))
                {
                    diemCuoi = hit.point;
                    bool laVatCan = ((1 << hit.collider.gameObject.layer) & _lopVatCanChanDan) != 0;
                    var zombie = laVatCan ? null : hit.collider.GetComponentInParent<ZombieController>();
                    if (zombie != null)
                    {
                        zombie.NhanSatThuongDan(vuKhi.damage, hit.point, hit.normal, huongDan, vuKhi.lucDayLui);
                        if (vuKhi.coDanNoLan && vuKhi.banKinhNoLan > 0.1f)
                            KichHoatNoLanNho(hit.point, vuKhi.banKinhNoLan, vuKhi.damage * 0.65f);
                    }
                    else
                    {
                        PooledVFXManager.Instance?.HienThiDanTrungVatCan(hit.point, hit.normal);
                        LoaiBeMatVaCham beMat = SurfaceImpactClassifier.XacDinhBeMat(hit.collider);
                        SoundManager.Instance?.PhatAmThanhTrungBeMat(beMat, hit.point);
                    }
                }

                PooledVFXManager.Instance?.HienThiTiaDan(diemBan, diemCuoi, vuKhi.doRongTiaDan);
            }

            PooledVFXManager.Instance?.HienThiTiaLuaSung(diemBan, Quaternion.LookRotation(huongChinh), vuKhi.tiLeTiaLua);
            SoundManager.Instance?.PhatTiengBanSung(vuKhi);
            view?.KichHoatHieuUngBan(vuKhi);

            // Tự động nạp đạn ngay khi bắn hết viên cuối cùng trong băng
            if (model.DanHienTai <= 0)
                NapDanThuCong();
        }

        private void KichHoatNoLanNho(Vector3 tam, float banKinh, float satThuongLan)
        {
            PooledVFXManager.Instance?.HienThiDanTrungVatCan(tam, Vector3.up);

            int soTrung = Physics.OverlapSphereNonAlloc(tam, banKinh, _bufferNoLan, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < soTrung; i++)
            {
                var z = _bufferNoLan[i].GetComponentInParent<ZombieController>();
                if (z != null && !z.IsDead)
                {
                    Vector3 huongDay = (z.transform.position - tam).normalized;
                    z.NhanSatThuongDan(satThuongLan, z.transform.position + Vector3.up, Vector3.up, huongDay, 4.8f);
                }
            }
        }

        /// <summary>
        /// Trạng thái 1 (Bấm nhanh nút Bom / phím E): ném bom tới vị trí mặc định cách nhân vật 1.5f mét về phía trước.
        /// </summary>
        public bool NemBom()
        {
            Vector3 diemDichMacDinh = LayDiemMatDat(transform.position + transform.forward * model.khoangCachNemBomMacDinh);
            return NemBomTaiViTri(diemDichMacDinh);
        }

        /// <summary>
        /// Trạng thái 2 (Giữ & Kéo nút Bom): hiển thị đường bay parabol dự đoán (Raycast + Particle) theo hướng kéo 360°.
        /// </summary>
        public Vector3 CapNhatNgamNemBom(Vector2 huongManHinh, float tiLeLuc01)
        {
            if (prefabBom == null || !model.CoTheNemBom ||
                (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi))
            {
                _duBaoQuyDaoBom?.AnDuBao();
                return transform.position;
            }

            Vector3 diemDich = TinhDiemDichTuKeo(huongManHinh, tiLeLuc01, out Vector3 huongTheGioi);
            Vector3 viTriNem = transform.position + Vector3.up * 1.48f + huongTheGioi * 0.72f;
            Vector3 vanTocNem = TinhVanTocNemParabol(viTriNem, diemDich, model.doCaoQuyDaoBom);

            if (_duBaoQuyDaoBom != null)
                return _duBaoQuyDaoBom.CapNhatQuyDao(viTriNem, vanTocNem, prefabBom.BanKinhNo);
            return diemDich;
        }

        /// <summary>
        /// Thả tay sau khi kéo ngắm: tắt đường dự báo và ném bom chính xác theo điểm đã ngắm.
        /// </summary>
        public bool ThaNemBomTheoNgam(Vector2 huongManHinh, float tiLeLuc01)
        {
            Vector3 diemDich = TinhDiemDichTuKeo(huongManHinh, tiLeLuc01, out Vector3 huongTheGioi);
            if (_duBaoQuyDaoBom != null && _duBaoQuyDaoBom.DangHienThi)
                diemDich = _duBaoQuyDaoBom.DiemRoiCuoi;

            _duBaoQuyDaoBom?.AnDuBao();

            if (huongTheGioi.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(huongTheGioi);

            return NemBomTaiViTri(diemDich);
        }

        public void HuyNgamNemBom()
        {
            _duBaoQuyDaoBom?.AnDuBao();
        }

        public bool NemBomTaiViTri(Vector3 diemDich)
        {
            if (prefabBom == null || !model.CoTheNemBom)
                return false;
            if (GameManager.Instance != null && GameManager.Instance.TrangThaiHienTai != TrangThaiGame.DangChoi)
                return false;

            _duBaoQuyDaoBom?.AnDuBao();
            model.BatDauHoiBom();

            Vector3 huongPhang = diemDich - transform.position;
            huongPhang.y = 0f;
            Vector3 huongNem = huongPhang.sqrMagnitude > 0.001f ? huongPhang.normalized : transform.forward;

            Vector3 viTriNem = transform.position + Vector3.up * 1.48f + huongNem * 0.72f;
            Vector3 vanTocNem = TinhVanTocNemParabol(viTriNem, diemDich, model.doCaoQuyDaoBom);

            BombController bom = Instantiate(prefabBom, viTriNem, Quaternion.identity);
            bom.PhongBom(vanTocNem);

            SoundManager.Instance?.PhatTiengNemBom();
            return true;
        }

        private Vector3 TinhDiemDichTuKeo(Vector2 huongManHinh, float tiLeLuc01, out Vector3 huongTheGioi)
        {
            Vector3 camF = Vector3.forward;
            Vector3 camR = Vector3.right;
            Camera cam = Camera.main;
            if (cam != null)
            {
                camF = cam.transform.forward; camF.y = 0f;
                camR = cam.transform.right;   camR.y = 0f;
                if (camF.sqrMagnitude > 0.001f) camF.Normalize(); else camF = Vector3.forward;
                if (camR.sqrMagnitude > 0.001f) camR.Normalize(); else camR = Vector3.right;
            }

            Vector3 vec = camR * huongManHinh.x + camF * huongManHinh.y;
            huongTheGioi = vec.sqrMagnitude > 0.001f ? vec.normalized : transform.forward;
            float khoangCach = Mathf.Lerp(model.khoangCachNemBomMacDinh, model.tamNemBom, Mathf.Clamp01(tiLeLuc01));
            return LayDiemMatDat(transform.position + huongTheGioi * khoangCach);
        }

        private Vector3 LayDiemMatDat(Vector3 viTri)
        {
            if (Physics.Raycast(viTri + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 20f, lopDanTrung, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(viTri.x, transform.position.y, viTri.z);
        }

        private void CapNhatCanhBaoVungBomNo(bool kiemTra)
        {
            bool trongVung = false;
            float thoiGianNganNhat = 99f;

            if (kiemTra && !model.IsDead)
            {
                var bomList = BombController.ActiveBombs;
                for (int i = 0; i < bomList.Count; i++)
                {
                    var bom = bomList[i];
                    if (bom == null || bom.DaNo) continue;
                    if (bom.CoNguoiChoiTrongVungNo(transform.position))
                    {
                        trongVung = true;
                        if (bom.ThoiGianConLai < thoiGianNganNhat)
                            thoiGianNganNhat = bom.ThoiGianConLai;
                    }
                }
            }

            float thoiGianHienThi = trongVung ? Mathf.Round(thoiGianNganNhat * 10f) * 0.1f : -1f;
            if (trongVung != _dangTrongVungBomNo || (trongVung && Mathf.Abs(thoiGianHienThi - _thoiGianBomNguyHiemCuoi) >= 0.09f))
            {
                _dangTrongVungBomNo = trongVung;
                _thoiGianBomNguyHiemCuoi = thoiGianHienThi;
                OnCanhBaoVungBomThayDoi?.Invoke(trongVung, trongVung ? thoiGianNganNhat : 0f);
            }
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

        public bool HoiMau(float luongHoi)
        {
            float daHoi = model.HoiMau(luongHoi);
            if (daHoi <= 0.01f)
                return false;

            view?.KichHoatNhayHoiMau();
            return true;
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
                (transform.position - viTriKeTanCong).normalized,
                0.8f);
            SoundManager.Instance?.PhatPlayerBiDanh();

            if (model.IsDead)
                GameManager.Instance?.KetThucThua();
        }

        public int LopVatCanChanDan => _lopVatCanChanDan;

        /// <summary>
        /// Tự động tìm mục tiêu zombie 360° quanh người chơi (cả phía trước, hai bên lẫn phía sau lưng)
        /// trong bán kính tự ngắm và KHÔNG bị tường/vật cản (layer Obstacle) che khuất tầm bắn.
        /// </summary>
        public ZombieController TimZombieTuDong360(float banKinhToiDa)
        {
            var danhSach = ZombieController.ActiveZombies;
            ZombieController totNhat = null;
            float diemTotNhat = float.MaxValue;
            Vector3 viTriMinh = transform.position;
            Vector3 ngucMinh = viTriMinh + Vector3.up * 1.15f;
            Vector3 huongMatHienTai = transform.forward;
            float binhPhuongToiDa = banKinhToiDa * banKinhToiDa;

            for (int i = 0; i < danhSach.Count; i++)
            {
                var z = danhSach[i];
                if (z == null || z.IsDead) continue;

                Vector3 delta = z.transform.position - viTriMinh;
                delta.y = 0f;
                float d2 = delta.sqrMagnitude;
                if (d2 >= binhPhuongToiDa) continue;

                // Bỏ qua zombie bị tường/vật cản (layer Obstacle) che hoàn toàn đường đạn
                Vector3 ngucZ = z.transform.position + Vector3.up * 1.1f;
                if (Physics.Linecast(ngucMinh, ngucZ, _lopVatCanChanDan, QueryTriggerInteraction.Ignore))
                    continue;

                // Quét toàn vòng 360°: ưu tiên mục tiêu gần nhất, phạt góc nhỏ để tránh giật khi 2 zombie cách bằng nhau
                Vector3 dir = d2 > 0.0001f ? delta / Mathf.Sqrt(d2) : huongMatHienTai;
                float dot = Vector3.Dot(huongMatHienTai, dir);
                float phatGocNhe = (1f - Mathf.Clamp(dot, -1f, 1f)) * 1.2f;
                float diem = d2 + phatGocNhe;
                if (diem < diemTotNhat)
                {
                    diemTotNhat = diem;
                    totNhat = z;
                }
            }
            return totNhat;
        }

        private ZombieController TimZombieGanNhat(float banKinhToiDa)
        {
            var danhSach = ZombieController.ActiveZombies;
            ZombieController ganNhat = null;
            float binhPhuongGanNhat = banKinhToiDa * banKinhToiDa;
            Vector3 viTriMinh = transform.position;

            for (int i = 0; i < danhSach.Count; i++)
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
