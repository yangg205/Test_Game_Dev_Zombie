using UnityEngine;
using ZombieWar.Models;

namespace ZombieWar.Services
{
    public enum CheDoNhac
    {
        Tat,
        Menu,
        ChienDau,
        DemCaoTrao,
        CaoTraoBoss,
        ChienThang,
        ThatBai
    }

    /// <summary>
    /// Trung tâm quản lý âm thanh: Nhạc nền thích ứng (crossfade 2 kênh Menu / Chiến đấu / Boss / Kết thúc),
    /// tiếng súng, tiếng bom, tiếng zombie và âm nền gió chiến trường.
    /// Hỗ trợ bật/tắt âm thanh tổng và bật/tắt nhạc nền độc lập, tự động hạ âm lượng nhạc khi Tạm dừng.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Header("Nhạc nền thích ứng (BGM)")]
        [Tooltip("Nhạc nền màn hình Menu chờ (loop)")]
        [SerializeField] private AudioClip nhacMenu;
        [Tooltip("Nhạc nền chiến đấu chính (loop)")]
        [SerializeField] private AudioClip nhacChienDau;
        [Tooltip("Nhạc nền cao trào đợt cuối / Boss Khổng Lồ (loop)")]
        [SerializeField] private AudioClip nhacCaoTraoBoss;
        [Tooltip("Nhạc hiệu chiến thắng (tùy chọn, sẽ dùng nhạc tổng hợp nếu để trống)")]
        [SerializeField] private AudioClip nhacChienThang;
        [Tooltip("Nhạc hiệu thất bại (tùy chọn, sẽ dùng nhạc tổng hợp nếu để trống)")]
        [SerializeField] private AudioClip nhacThatBai;

        [Header("Âm thanh vũ khí & Bom")]
        [Tooltip("Danh sách âm thanh súng trường (M4-Tactical)")]
        [SerializeField] private AudioClip[] amThanhSungTruong;
        [Tooltip("Danh sách âm thanh shotgun (JackHammer)")]
        [SerializeField] private AudioClip[] amThanhShotgun;
        [Tooltip("Danh sách âm thanh shotgun hạng nặng (Breacher-12)")]
        [SerializeField] private AudioClip[] amThanhShotgunNang;
        [Tooltip("Danh sách âm thanh tiểu liên SMG (Vector-SMG)")]
        [SerializeField] private AudioClip[] amThanhSmg;
        [Tooltip("Danh sách âm thanh súng bắn tỉa (Barrett-50)")]
        [SerializeField] private AudioClip[] amThanhSniper;
        [Tooltip("Âm thanh lên đạn khi đổi súng")]
        [SerializeField] private AudioClip amThanhDoiSung;
        [Tooltip("Âm thanh nổ chính của quả bom")]
        [SerializeField] private AudioClip amThanhNoBomChinh;
        [Tooltip("Âm thanh nổ trầm phụ tạo độ uy lực cho bom")]
        [SerializeField] private AudioClip amThanhNoBomPhu;

        [Header("Âm thanh va chạm đạn theo chất liệu đồ vật")]
        [SerializeField] private AudioClip[] amThanhTrungKimLoai;
        [SerializeField] private AudioClip[] amThanhTrungGo;
        [SerializeField] private AudioClip[] amThanhTrungBeTongDa;
        [SerializeField] private AudioClip[] amThanhTrungDatCat;

        [Header("Âm thanh Zombie")]
        [Tooltip("Tiếng gầm gừ rải rác của zombie")]
        [SerializeField] private AudioClip[] amThanhZombieGam;
        [Tooltip("Tiếng gào khi zombie vồ tấn công")]
        [SerializeField] private AudioClip[] amThanhZombieTanCong;
        [Tooltip("Tiếng chết của zombie")]
        [SerializeField] private AudioClip[] amThanhZombieChet;
        [Tooltip("Tiếng kêu khi zombie trúng đạn")]
        [SerializeField] private AudioClip[] amThanhZombieTrungDan;

        [Header("Âm thanh Giao diện & Còi báo động (UI / Alert)")]
        [Tooltip("Âm thanh bấm nút giao diện (Bloodlines Click Button SFX)")]
        [SerializeField] private AudioClip amThanhClickUi;
        [Tooltip("Tiếng còi báo động 3 giây khi zombie vào giai đoạn sinh trưởng mạnh / tràn đàn")]
        [SerializeField] private AudioClip amThanhCoiBaoDong;

        [Header("Âm lượng tổng (Gain Layer)")]
        [Tooltip("Âm lượng nhạc nền BGM (0 -> 1)")]
        [Range(0f, 1f)] public float amLuongNhac = 0.44f;
        [Tooltip("Âm lượng hiệu ứng chiến đấu & UI (0 -> 1)")]
        [Range(0f, 1f)] public float amLuongHieuUng = 0.85f;
        [Tooltip("Âm lượng nền gió chiến trường (0 -> 1)")]
        [Range(0f, 1f)] public float amLuongNen = 0.14f;
        [Tooltip("Thời gian chuyển mượt giữa 2 bản nhạc (giây)")]
        [SerializeField] private float thoiGianChuyenNhac = 1.15f;

        public bool DangTatTieng { get; private set; }
        public bool DangTatNhac { get; private set; }
        public CheDoNhac CheDoNhacHienTai { get; private set; } = CheDoNhac.Tat;
        public float ThoiLuongCoiBaoDong => amThanhCoiBaoDong != null ? amThanhCoiBaoDong.length : 0f;
        public bool DangPhatCoiBaoDong => _nguonCoiBaoDong != null && _nguonCoiBaoDong.isPlaying;

        private AudioSource _nguonSfx;
        private AudioSource _nguonCoiBaoDong;
        private AudioSource _nguonNen;
        private AudioSource _nguonNhacChinh;
        private AudioSource _nguonNhacPhu;

        private float _heSoChuyenNhac = 1f;
        private float _heSoGiamTamDung = 1f;
        private float _mucTieuGiamTamDung = 1f;
        private float _cuongDoNhacDem;
        private float _thoiDiemTrungBeMatCuoi;

        private AudioClip _clipClickUi;
        private AudioClip _clipPlayerBiDanh;
        private AudioClip _clipHoiMau;
        private AudioClip _clipChienThangWave;
        private AudioClip _clipNhacThangFallback;
        private AudioClip _clipNhacThuaFallback;
        private AudioClip _clipNenChienTruong;
        private float _thoiDiemGamCuoi;
        private float _thoiDiemTrungDanCuoi;

        private void Awake()
        {
            Instance = this;

            _nguonSfx = TaoNguon2D(false);
            _nguonCoiBaoDong = TaoNguon2D(false);
            _nguonNen = TaoNguon2D(true);
            _nguonNhacChinh = TaoNguon2D(true);
            _nguonNhacPhu = TaoNguon2D(true);

            TaoAmThanhTongHop();
        }

        private AudioSource TaoNguon2D(bool lapLai)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = lapLai;
            src.spatialBlend = 0f;
            return src;
        }

        private void Start()
        {
            if (_clipNenChienTruong != null)
            {
                _nguonNen.clip = _clipNenChienTruong;
                _nguonNen.volume = DangTatTieng ? 0f : amLuongNen;
                _nguonNen.Play();
            }

            if (CheDoNhacHienTai == CheDoNhac.Tat)
                ChuyenCheDoNhac(CheDoNhac.Menu, true);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Mượt hóa hệ số hạ âm khi Tạm dừng (Pause ducking)
            _heSoGiamTamDung = Mathf.MoveTowards(_heSoGiamTamDung, _mucTieuGiamTamDung, dt * 3.5f);

            // Crossfade giữa 2 kênh nhạc BGM
            if (_heSoChuyenNhac < 1f)
            {
                float speed = thoiGianChuyenNhac > 0.05f ? 1f / thoiGianChuyenNhac : 10f;
                _heSoChuyenNhac = Mathf.MoveTowards(_heSoChuyenNhac, 1f, dt * speed);
                if (_heSoChuyenNhac >= 1f && _nguonNhacPhu != null && _nguonNhacPhu.isPlaying)
                    _nguonNhacPhu.Stop();
            }

            CapNhatAmLuongNhacThucTe();
        }

        public void DungTatCaAmThanhTruocKhiChuyenScene()
        {
            DungVaGiaiPhongNguon(_nguonSfx);
            DungVaGiaiPhongNguon(_nguonCoiBaoDong);
            DungVaGiaiPhongNguon(_nguonNen);
            DungVaGiaiPhongNguon(_nguonNhacChinh);
            DungVaGiaiPhongNguon(_nguonNhacPhu);
        }

        private static void DungVaGiaiPhongNguon(AudioSource src)
        {
            if (src == null) return;
            src.Stop();
            src.clip = null;
        }

        private static void HuyClipTongHop(ref AudioClip clip)
        {
            if (clip != null)
            {
                Destroy(clip);
                clip = null;
            }
        }

        private void OnDestroy()
        {
            DungTatCaAmThanhTruocKhiChuyenScene();
            HuyClipTongHop(ref _clipClickUi);
            HuyClipTongHop(ref _clipPlayerBiDanh);
            HuyClipTongHop(ref _clipHoiMau);
            HuyClipTongHop(ref _clipChienThangWave);
            HuyClipTongHop(ref _clipNhacThangFallback);
            HuyClipTongHop(ref _clipNhacThuaFallback);
            HuyClipTongHop(ref _clipNenChienTruong);

            if (Instance == this)
                Instance = null;
        }

        public void GanNhacNen(
            AudioClip menu,
            AudioClip chienDau,
            AudioClip caoTraoBoss,
            AudioClip chienThang = null,
            AudioClip thatBai = null)
        {
            nhacMenu = menu;
            nhacChienDau = chienDau;
            nhacCaoTraoBoss = caoTraoBoss;
            nhacChienThang = chienThang;
            nhacThatBai = thatBai;
        }

        public void GanDanhSachAmThanh(
            AudioClip[] sungTruong,
            AudioClip[] shotgun,
            AudioClip doiSung,
            AudioClip noChinh,
            AudioClip noPhu,
            AudioClip[] gam,
            AudioClip[] tanCong,
            AudioClip[] chet,
            AudioClip[] trungDan,
            AudioClip clickUi = null)
        {
            amThanhSungTruong = sungTruong;
            amThanhShotgun = shotgun;
            amThanhDoiSung = doiSung;
            amThanhNoBomChinh = noChinh;
            amThanhNoBomPhu = noPhu;
            amThanhZombieGam = gam;
            amThanhZombieTanCong = tanCong;
            amThanhZombieChet = chet;
            amThanhZombieTrungDan = trungDan;
            if (clickUi != null)
                amThanhClickUi = clickUi;
        }

        public void GanAmThanhSungMoRong(
            AudioClip[] shotgunNang,
            AudioClip[] smg,
            AudioClip[] sniper)
        {
            amThanhShotgunNang = shotgunNang;
            amThanhSmg = smg;
            amThanhSniper = sniper;
        }

        public void GanAmThanhBeMat(
            AudioClip[] kimLoai,
            AudioClip[] go,
            AudioClip[] beTongDa,
            AudioClip[] datCat,
            AudioClip coiBaoDong = null)
        {
            amThanhTrungKimLoai = kimLoai;
            amThanhTrungGo = go;
            amThanhTrungBeTongDa = beTongDa;
            amThanhTrungDatCat = datCat;
            if (coiBaoDong != null)
                amThanhCoiBaoDong = coiBaoDong;
        }

        /// <summary>
        /// Phát tiếng còi báo động kéo dài 3 giây khi zombie bắt đầu giai đoạn tăng trưởng sinh mạnh.
        /// </summary>
        public void PhatCoiBaoDongDotTangTruong()
        {
            if (DangTatTieng || amThanhCoiBaoDong == null || _nguonCoiBaoDong == null)
                return;
            _nguonCoiBaoDong.Stop();
            _nguonCoiBaoDong.clip = amThanhCoiBaoDong;
            _nguonCoiBaoDong.pitch = 1.0f;
            _nguonCoiBaoDong.volume = 0.72f * amLuongHieuUng;
            _nguonCoiBaoDong.Play();
        }

        public void DatCuongDoNhacDem(float cuongDo01)
        {
            _cuongDoNhacDem = Mathf.Clamp01(cuongDo01);
            CapNhatAmLuongNhacThucTe();
        }

        public void ChuyenCheDoNhac(CheDoNhac cheDo, bool chuyenNgay = false)
        {
            if (CheDoNhacHienTai == cheDo && _nguonNhacChinh != null && _nguonNhacChinh.isPlaying)
                return;

            CheDoNhacHienTai = cheDo;

            AudioClip clipMoi = null;
            bool lapLai = true;
            switch (cheDo)
            {
                case CheDoNhac.Menu:
                    clipMoi = nhacMenu != null ? nhacMenu : nhacChienDau;
                    lapLai = true;
                    break;
                case CheDoNhac.ChienDau:
                    clipMoi = nhacChienDau != null ? nhacChienDau : nhacMenu;
                    lapLai = true;
                    break;
                case CheDoNhac.DemCaoTrao:
                case CheDoNhac.CaoTraoBoss:
                    clipMoi = nhacCaoTraoBoss != null ? nhacCaoTraoBoss : nhacChienDau;
                    lapLai = true;
                    break;
                case CheDoNhac.ChienThang:
                    clipMoi = nhacChienThang != null ? nhacChienThang : _clipNhacThangFallback;
                    lapLai = false;
                    break;
                case CheDoNhac.ThatBai:
                    clipMoi = nhacThatBai != null ? nhacThatBai : _clipNhacThuaFallback;
                    lapLai = false;
                    break;
            }

            if (_nguonNhacChinh == null || _nguonNhacPhu == null)
                return;

            if (clipMoi == null)
            {
                _nguonNhacChinh.Stop();
                _nguonNhacPhu.Stop();
                return;
            }

            // Nếu đang phát đúng clip đó thì giữ nguyên nhịp nhạc
            if (_nguonNhacChinh.clip == clipMoi && _nguonNhacChinh.isPlaying)
            {
                _nguonNhacChinh.loop = lapLai;
                CapNhatAmLuongNhacThucTe();
                return;
            }

            if (chuyenNgay || !_nguonNhacChinh.isPlaying)
            {
                _nguonNhacPhu.Stop();
                _nguonNhacChinh.clip = clipMoi;
                _nguonNhacChinh.loop = lapLai;
                _nguonNhacChinh.time = 0f;
                _heSoChuyenNhac = 1f;
                _nguonNhacChinh.Play();
            }
            else
            {
                // Đảo kênh để fade-out kênh cũ và fade-in kênh mới liền mạch
                (_nguonNhacChinh, _nguonNhacPhu) = (_nguonNhacPhu, _nguonNhacChinh);
                _nguonNhacChinh.clip = clipMoi;
                _nguonNhacChinh.loop = lapLai;
                _nguonNhacChinh.time = 0f;
                _nguonNhacChinh.volume = 0f;
                _nguonNhacChinh.Play();
                _heSoChuyenNhac = 0f;
            }

            CapNhatAmLuongNhacThucTe();
        }

        public void DatGiamAmTamDung(bool dangTamDung)
        {
            _mucTieuGiamTamDung = dangTamDung ? 0.30f : 1f;
        }

        public void DatAmLuongNhac(float giaTri01)
        {
            amLuongNhac = Mathf.Clamp01(giaTri01);
            CapNhatAmLuongNhacThucTe();
        }

        public void DatAmLuongHieuUng(float giaTri01)
        {
            amLuongHieuUng = Mathf.Clamp01(giaTri01);
        }

        public bool BatTatNhacNen()
        {
            DangTatNhac = !DangTatNhac;
            CapNhatAmLuongNhacThucTe();
            if (!DangTatTieng)
                PhatClickUI();
            return DangTatNhac;
        }

        public bool BatTatAmThanh()
        {
            DangTatTieng = !DangTatTieng;
            if (_nguonNen != null)
                _nguonNen.volume = DangTatTieng ? 0f : amLuongNen;
            if (DangTatTieng && _nguonCoiBaoDong != null)
                _nguonCoiBaoDong.Stop();
            CapNhatAmLuongNhacThucTe();
            if (!DangTatTieng)
                PhatClickUI();
            return DangTatTieng;
        }

        private void CapNhatAmLuongNhacThucTe()
        {
            float tangDem = (CheDoNhacHienTai == CheDoNhac.DemCaoTrao || CheDoNhacHienTai == CheDoNhac.CaoTraoBoss)
                ? (1f + _cuongDoNhacDem * 0.18f)
                : 1f;
            float tongNhac = (DangTatTieng || DangTatNhac) ? 0f : Mathf.Clamp01(amLuongNhac * tangDem) * _heSoGiamTamDung;
            float pitchNhac = (CheDoNhacHienTai == CheDoNhac.DemCaoTrao || CheDoNhacHienTai == CheDoNhac.CaoTraoBoss)
                ? Mathf.Lerp(1.0f, 1.06f, _cuongDoNhacDem)
                : 1.0f;

            if (_nguonNhacChinh != null)
            {
                _nguonNhacChinh.volume = tongNhac * _heSoChuyenNhac;
                _nguonNhacChinh.pitch = pitchNhac;
            }
            if (_nguonNhacPhu != null)
            {
                _nguonNhacPhu.volume = tongNhac * (1f - _heSoChuyenNhac);
            }
        }

        public void PhatTiengBanSung(WeaponConfig vuKhi)
        {
            if (DangTatTieng || vuKhi == null) return;
            AudioClip clip = ChonNgauNhien(vuKhi.amThanhBanRieng);
            if (clip == null)
                clip = ChonClipTheoNhomSung(vuKhi.chiSoAmThanh);
            if (clip == null) return;

            float basePitch = Mathf.Clamp(vuKhi.pitchAmThanh > 0.1f ? vuKhi.pitchAmThanh : 1f, 0.6f, 1.4f);
            float baseVol = Mathf.Clamp(vuKhi.amLuongBan > 0.05f ? vuKhi.amLuongBan : 0.65f, 0.2f, 1f);
            _nguonSfx.pitch = basePitch * Random.Range(0.95f, 1.05f);
            _nguonSfx.PlayOneShot(clip, baseVol * amLuongHieuUng);
        }

        public void PhatTiengBanSung(int chiSoVuKhi)
        {
            if (DangTatTieng) return;
            AudioClip clip = ChonClipTheoNhomSung(chiSoVuKhi);
            if (clip == null) return;
            float basePitch = chiSoVuKhi == 2 ? 0.84f : (chiSoVuKhi == 3 ? 1.12f : 1.0f);
            float baseVol = chiSoVuKhi == 0 ? 0.56f : (chiSoVuKhi == 3 ? 0.52f : (chiSoVuKhi == 4 ? 0.88f : 0.76f));
            _nguonSfx.pitch = basePitch * Random.Range(0.94f, 1.06f);
            _nguonSfx.PlayOneShot(clip, baseVol * amLuongHieuUng);
        }

        private AudioClip ChonClipTheoNhomSung(int chiSoVuKhi)
        {
            switch (chiSoVuKhi)
            {
                case 0: return ChonNgauNhien(amThanhSungTruong);
                case 1: return ChonNgauNhien(amThanhShotgun);
                case 2: return ChonNgauNhien(amThanhShotgunNang) ?? ChonNgauNhien(amThanhShotgun);
                case 3: return ChonNgauNhien(amThanhSmg) ?? ChonNgauNhien(amThanhSungTruong);
                case 4: return ChonNgauNhien(amThanhSniper) ?? amThanhNoBomChinh;
                default: return ChonNgauNhien(amThanhSungTruong);
            }
        }

        public void PhatTiengNapDan(WeaponConfig vuKhi, bool hoanTat = false)
        {
            if (DangTatTieng) return;
            AudioClip clip = (vuKhi != null && vuKhi.amThanhNapDanRieng != null) ? vuKhi.amThanhNapDanRieng : amThanhDoiSung;
            if (clip != null)
            {
                _nguonSfx.pitch = hoanTat ? 1.15f : 0.86f;
                _nguonSfx.PlayOneShot(clip, (hoanTat ? 0.65f : 0.48f) * amLuongHieuUng);
            }
            else if (_clipClickUi != null)
            {
                _nguonSfx.pitch = hoanTat ? 1.25f : 0.85f;
                _nguonSfx.PlayOneShot(_clipClickUi, 0.55f * amLuongHieuUng);
            }
        }

        public void PhatAmThanhTrungBeMat(LoaiBeMatVaCham beMat, Vector3 viTri)
        {
            if (DangTatTieng || beMat == LoaiBeMatVaCham.KhongXacDinh)
                return;
            if (Time.time - _thoiDiemTrungBeMatCuoi < 0.045f)
                return;
            _thoiDiemTrungBeMatCuoi = Time.time;

            AudioClip clip = null;
            float vol = 0.55f;
            switch (beMat)
            {
                case LoaiBeMatVaCham.KimLoai:
                    clip = ChonNgauNhien(amThanhTrungKimLoai);
                    vol = 0.64f;
                    break;
                case LoaiBeMatVaCham.Go:
                    clip = ChonNgauNhien(amThanhTrungGo);
                    vol = 0.58f;
                    break;
                case LoaiBeMatVaCham.BeTongDa:
                    clip = ChonNgauNhien(amThanhTrungBeTongDa);
                    vol = 0.54f;
                    break;
                case LoaiBeMatVaCham.DatCat:
                    clip = ChonNgauNhien(amThanhTrungDatCat);
                    vol = 0.46f;
                    break;
            }
            if (clip == null) return;

            _nguonSfx.pitch = Random.Range(0.90f, 1.12f);
            _nguonSfx.PlayOneShot(clip, vol * amLuongHieuUng);
        }

        public void PhatTiengDoiSung()
        {
            if (DangTatTieng || amThanhDoiSung == null) return;
            _nguonSfx.pitch = Random.Range(0.96f, 1.05f);
            _nguonSfx.PlayOneShot(amThanhDoiSung, 0.7f * amLuongHieuUng);
        }

        public void PhatTiengNapDan(bool hoanTat = false)
        {
            if (DangTatTieng) return;
            if (amThanhDoiSung != null)
            {
                _nguonSfx.pitch = hoanTat ? 1.15f : 0.85f;
                _nguonSfx.PlayOneShot(amThanhDoiSung, (hoanTat ? 0.65f : 0.48f) * amLuongHieuUng);
            }
            else if (_clipClickUi != null)
            {
                _nguonSfx.pitch = hoanTat ? 1.25f : 0.85f;
                _nguonSfx.PlayOneShot(_clipClickUi, 0.55f * amLuongHieuUng);
            }
        }

        public void PhatTiengHoiMau()
        {
            if (DangTatTieng || _clipHoiMau == null) return;
            _nguonSfx.pitch = Random.Range(0.97f, 1.04f);
            _nguonSfx.PlayOneShot(_clipHoiMau, 0.72f * amLuongHieuUng);
        }

        public void PhatTiengNemBom()
        {
            if (DangTatTieng || _clipClickUi == null) return;
            _nguonSfx.pitch = 0.72f;
            _nguonSfx.PlayOneShot(_clipClickUi, 0.75f * amLuongHieuUng);
        }

        public void PhatTiengNoBom(Vector3 viTri)
        {
            if (DangTatTieng) return;
            if (amThanhNoBomChinh != null)
            {
                _nguonSfx.pitch = Random.Range(0.75f, 0.88f);
                _nguonSfx.PlayOneShot(amThanhNoBomChinh, 0.95f * amLuongHieuUng);
            }
            if (amThanhNoBomPhu != null)
            {
                _nguonSfx.pitch = 0.65f;
                _nguonSfx.PlayOneShot(amThanhNoBomPhu, 0.65f * amLuongHieuUng);
            }
        }

        public void PhatZombieTrungDan()
        {
            if (DangTatTieng || Time.time - _thoiDiemTrungDanCuoi < 0.06f) return;
            _thoiDiemTrungDanCuoi = Time.time;
            AudioClip clip = ChonNgauNhien(amThanhZombieTrungDan);
            if (clip == null) return;
            _nguonSfx.pitch = Random.Range(0.9f, 1.15f);
            _nguonSfx.PlayOneShot(clip, 0.35f * amLuongHieuUng);
        }

        public void PhatZombieGam()
        {
            if (DangTatTieng || Time.time - _thoiDiemGamCuoi < 1.2f) return;
            _thoiDiemGamCuoi = Time.time;
            AudioClip clip = ChonNgauNhien(amThanhZombieGam);
            if (clip == null) return;
            _nguonSfx.pitch = Random.Range(0.88f, 1.08f);
            _nguonSfx.PlayOneShot(clip, 0.38f * amLuongHieuUng);
        }

        public void PhatZombieTanCong()
        {
            if (DangTatTieng) return;
            AudioClip clip = ChonNgauNhien(amThanhZombieTanCong);
            if (clip == null) return;
            _nguonSfx.pitch = Random.Range(0.9f, 1.1f);
            _nguonSfx.PlayOneShot(clip, 0.55f * amLuongHieuUng);
        }

        public void PhatZombieChet()
        {
            if (DangTatTieng) return;
            AudioClip clip = ChonNgauNhien(amThanhZombieChet);
            if (clip == null) return;
            _nguonSfx.pitch = Random.Range(0.85f, 1.08f);
            _nguonSfx.PlayOneShot(clip, 0.52f * amLuongHieuUng);
        }

        public void PhatPlayerBiDanh()
        {
            if (DangTatTieng || _clipPlayerBiDanh == null) return;
            _nguonSfx.pitch = Random.Range(0.92f, 1.06f);
            _nguonSfx.PlayOneShot(_clipPlayerBiDanh, 0.85f * amLuongHieuUng);
        }

        public void PhatClickUI()
        {
            AudioClip clip = amThanhClickUi != null ? amThanhClickUi : _clipClickUi;
            if (DangTatTieng || clip == null) return;
            _nguonSfx.pitch = Random.Range(0.96f, 1.04f);
            _nguonSfx.PlayOneShot(clip, 0.62f * amLuongHieuUng);
        }

        public void PhatAmThanhMocQuanTrong()
        {
            if (DangTatTieng || _clipChienThangWave == null) return;
            _nguonSfx.pitch = 1f;
            _nguonSfx.PlayOneShot(_clipChienThangWave, 0.68f * amLuongHieuUng);
        }

        private static AudioClip ChonNgauNhien(AudioClip[] mang)
        {
            if (mang == null || mang.Length == 0) return null;
            return mang[Random.Range(0, mang.Length)];
        }

        private void TaoAmThanhTongHop()
        {
            const int sr = 22050;

            // 1. Tiếng bấm nút UI sắc gọn (25ms, có 5ms fade tránh click)
            int clickLen = Mathf.RoundToInt(sr * 0.025f);
            float[] clickData = new float[clickLen];
            for (int i = 0; i < clickLen; i++)
            {
                float t = i / (float)clickLen;
                float fadeIn = Mathf.Clamp01(i / (sr * 0.005f));
                float fadeOut = Mathf.Clamp01((clickLen - i) / (sr * 0.005f));
                clickData[i] = Mathf.Sin(2f * Mathf.PI * (900f + 500f * (1f - t)) * (i / (float)sr)) * fadeIn * fadeOut * 0.55f;
            }
            _clipClickUi = AudioClip.Create("Synth_ClickUI", clickLen, 1, sr, false);
            _clipClickUi.SetData(clickData, 0);

            // 2. Tiếng trầm khi nhân vật trúng đòn (160ms)
            int hitLen = Mathf.RoundToInt(sr * 0.16f);
            float[] hitData = new float[hitLen];
            for (int i = 0; i < hitLen; i++)
            {
                float t = i / (float)hitLen;
                float freq = Mathf.Lerp(145f, 45f, t);
                float fadeIn = Mathf.Clamp01(i / (sr * 0.005f));
                float env = fadeIn * Mathf.Pow(1f - t, 1.8f);
                hitData[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sr)) * env * 0.85f;
            }
            _clipPlayerBiDanh = AudioClip.Create("Synth_PlayerBiDanh", hitLen, 1, sr, false);
            _clipPlayerBiDanh.SetData(hitData, 0);

            // 2b. Tiếng nhặt hộp cấp cứu hồi HP (2 nốt thanh trong sáng)
            int healLen = Mathf.RoundToInt(sr * 0.34f);
            float[] healData = new float[healLen];
            float[] healNotes = { 523.25f, 783.99f };
            for (int n = 0; n < healNotes.Length; n++)
            {
                int start = Mathf.RoundToInt(n * sr * 0.09f);
                int nLen = Mathf.RoundToInt(sr * 0.22f);
                for (int i = 0; i < nLen && start + i < healLen; i++)
                {
                    float t = i / (float)nLen;
                    float sec = i / (float)sr;
                    float env = Mathf.Clamp01(i / (sr * 0.008f)) * Mathf.Pow(1f - t, 1.5f);
                    float wave = Mathf.Sin(2f * Mathf.PI * healNotes[n] * sec) * 0.7f
                               + Mathf.Sin(2f * Mathf.PI * healNotes[n] * 2f * sec) * 0.2f;
                    healData[start + i] += wave * env * 0.42f;
                }
            }
            _clipHoiMau = AudioClip.Create("Synth_HoiMau", healLen, 1, sr, false);
            _clipHoiMau.SetData(healData, 0);

            // 3. Nhạc hiệu sang Wave (hợp âm 3 nốt đi lên)
            int msLen = Mathf.RoundToInt(sr * 0.48f);
            float[] msData = new float[msLen];
            float[] freqs = { 440f, 554.37f, 659.25f };
            for (int n = 0; n < freqs.Length; n++)
            {
                int start = Mathf.RoundToInt(n * sr * 0.11f);
                int noteLen = Mathf.RoundToInt(sr * 0.24f);
                for (int i = 0; i < noteLen && start + i < msLen; i++)
                {
                    float t = i / (float)noteLen;
                    float fadeIn = Mathf.Clamp01(i / (sr * 0.006f));
                    float env = fadeIn * (1f - t);
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[n] * (i / (float)sr));
                    msData[start + i] += s * env * 0.35f;
                }
            }
            _clipChienThangWave = AudioClip.Create("Synth_MocWave", msLen, 1, sr, false);
            _clipChienThangWave.SetData(msData, 0);

            // 4. Nhạc hiệu Chiến thắng (fanfare hùng tráng 2.4 giây)
            _clipNhacThangFallback = TaoNhacHieuChienThang(sr);

            // 5. Nhạc hiệu Thất bại (hợp âm trầm bi tráng 2.2 giây)
            _clipNhacThuaFallback = TaoNhacHieuThatBai(sr);

            // 6. Âm gió trầm hoàng hôn chiến trường (loop 4 giây liền mạch)
            int ambLen = sr * 4;
            float[] ambData = new float[ambLen];
            float brown = 0f;
            System.Random rng = new System.Random(1337);
            for (int i = 0; i < ambLen; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.03f, -0.6f, 0.6f);
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * (i / (float)sr)) * 0.10f;
                float crossFade = 1f;
                int edge = sr / 4;
                if (i < edge) crossFade = i / (float)edge;
                else if (i > ambLen - edge) crossFade = (ambLen - i) / (float)edge;
                ambData[i] = (brown * 0.50f + drone) * crossFade;
            }
            _clipNenChienTruong = AudioClip.Create("Synth_NenChienTruong", ambLen, 1, sr, false);
            _clipNenChienTruong.SetData(ambData, 0);
        }

        private static AudioClip TaoNhacHieuChienThang(int sr)
        {
            int len = Mathf.RoundToInt(sr * 2.4f);
            float[] data = new float[len];
            // Hợp âm trưởng D -> A -> D cao (hào hùng)
            float[] notes = { 293.66f, 369.99f, 440.00f, 587.33f };
            float[] starts = { 0.00f, 0.18f, 0.36f, 0.56f };
            float[] durs = { 0.55f, 0.55f, 0.65f, 1.75f };
            for (int n = 0; n < notes.Length; n++)
            {
                int sIdx = Mathf.RoundToInt(starts[n] * sr);
                int nLen = Mathf.RoundToInt(durs[n] * sr);
                for (int i = 0; i < nLen && sIdx + i < len; i++)
                {
                    float t = i / (float)nLen;
                    float sec = i / (float)sr;
                    float env = Mathf.Clamp01(i / (sr * 0.015f)) * Mathf.Pow(1f - t, 1.3f);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * sec) * 0.65f
                               + Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * sec) * 0.25f
                               + Mathf.Sin(2f * Mathf.PI * notes[n] * 0.5f * sec) * 0.20f;
                    data[sIdx + i] = Mathf.Clamp(data[sIdx + i] + wave * env * 0.26f, -0.95f, 0.95f);
                }
            }
            var clip = AudioClip.Create("Synth_FanfareChienThang", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip TaoNhacHieuThatBai(int sr)
        {
            int len = Mathf.RoundToInt(sr * 2.2f);
            float[] data = new float[len];
            // Hợp âm thứ đi xuống (Dm -> C -> Bb -> A)
            float[] notes = { 293.66f, 261.63f, 233.08f, 220.00f };
            float[] starts = { 0.00f, 0.32f, 0.66f, 1.02f };
            float[] durs = { 0.55f, 0.55f, 0.60f, 1.15f };
            for (int n = 0; n < notes.Length; n++)
            {
                int sIdx = Mathf.RoundToInt(starts[n] * sr);
                int nLen = Mathf.RoundToInt(durs[n] * sr);
                for (int i = 0; i < nLen && sIdx + i < len; i++)
                {
                    float t = i / (float)nLen;
                    float sec = i / (float)sr;
                    float env = Mathf.Clamp01(i / (sr * 0.02f)) * Mathf.Pow(1f - t, 1.4f);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * sec) * 0.70f
                               + Mathf.Sin(2f * Mathf.PI * notes[n] * 0.5f * sec) * 0.35f;
                    data[sIdx + i] = Mathf.Clamp(data[sIdx + i] + wave * env * 0.28f, -0.95f, 0.95f);
                }
            }
            var clip = AudioClip.Create("Synth_NhacThatBai", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
