using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZombieWar.Views
{
    /// <summary>
    /// Cần điều khiển ảo tối ưu cho điện thoại (iOS/Android):
    /// - Khắc phục hoàn toàn lỗi lệch tâm tự chạy lên trên: dùng tâm chạm thực tế (Dynamic Floating Center) tại điểm đặt ngón tay.
    /// - Phóng lớn & tự động scale theo kích thước vật lý / DPI / tỷ lệ khung hình từng dòng điện thoại & máy tính bảng.
    /// - Làm mượt vector đầu vào (smooth deadzone + khử rung cảm ứng) giúp xoay 360° cực êm.
    /// - Hỗ trợ cơ chế Chạy nhanh kép: kéo joystick đủ xa (>= 80% bán kính) tự động kích hoạt chạy nhanh (cùng phản hồi màu núm).
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Cấu hình cần điều khiển ảo")]
        [Tooltip("Vòng nền của Joystick (pivot chuẩn 0.5, 0.5)")]
        [SerializeField] private RectTransform vongNen;

        [Tooltip("Núm tròn di chuyển theo ngón tay")]
        [SerializeField] private RectTransform numDieuKhien;

        [Tooltip("Bán kính kéo tối đa của núm (pixel theo canvas 1080p)")]
        [SerializeField] private float banKinhKeo = 112f;

        [Tooltip("Vùng chết nhỏ ở tâm tránh trôi nhân vật")]
        [SerializeField] private float vungChet = 0.10f;

        [Header("Chạy nhanh khi kéo xa & Làm mượt cảm ứng")]
        [Tooltip("Tỷ lệ kéo (0..1) để tự động chuyển từ đi bộ sang chạy nhanh khi không bấm nút CHẠY")]
        [Range(0.65f, 0.96f)]
        [SerializeField] private float nguongKeoChay = 0.80f;

        [Tooltip("Tốc độ làm mượt hướng di chuyển (khử rung màn hình cảm ứng mà vẫn phản hồi tức thì)")]
        [SerializeField] private float tocDoLamMuot = 26f;

        [Tooltip("Tắt (mặc định) để Joystick CỐ ĐỊNH vị trí, không tự nhích vào trong khi chạm")]
        [SerializeField] private bool tuDongCanTamTheoNgonTay = false;

        [Tooltip("Biên độ tối đa vòng nền được dịch chuyển (chỉ dùng khi bật tuDongCanTamTheoNgonTay)")]
        [SerializeField] private float bienDoDichTam = 68f;

        [Header("Tự động scale theo từng kích thước điện thoại")]
        [SerializeField] private bool tuDongScaleTheoManHinh = true;
        [SerializeField] private float scaleToiThieu = 0.85f;
        [SerializeField] private float scaleToiDa = 1.18f;

        private int _pointerIdDangGiu = int.MinValue;
        private Vector2 _huongMucTieu;
        private Vector2 _huongMuot;
        private float _tiLeKeoThucTe;
        private bool _dangKeoChayNhanh;

        private Canvas _canvas;
        private Camera _cameraUi;
        private RectTransform _parentRect;
        private Vector2 _viTriNghi;
        private Vector2 _tamChamTrongParent;
        private bool _daLuuViTriNghi;
        private Vector2Int _kichThuocManHinhCu;
        private float _tiLeManHinhHienTai = 1f;

        private UnityEngine.UI.Image _anhNum;
        private Color _mauNumGoc = Color.white;
        private readonly Color _mauNumChay = new Color(1.00f, 0.78f, 0.28f, 1f);

        public Vector2 HuongDiChuyen => _huongMuot;
        public float DoLon => _huongMuot.magnitude;
        public float TiLeKeo01 => _tiLeKeoThucTe;
        public bool DangNhan => _pointerIdDangGiu != int.MinValue;
        public bool DangKeoChayNhanh => _dangKeoChayNhanh;
        public bool TuDongCanTamTheoNgonTay => tuDongCanTamTheoNgonTay;
        public float TiLeManHinhHienTai => _tiLeManHinhHienTai;
        public float NguongKeoChay => nguongKeoChay;

        private void Awake()
        {
            if (vongNen == null)
                vongNen = GetComponent<RectTransform>();

            DamBaoPivotTamVaVungChamMoRong();

            _parentRect = vongNen != null ? vongNen.parent as RectTransform : null;
            if (vongNen != null && !_daLuuViTriNghi)
            {
                _viTriNghi = vongNen.anchoredPosition;
                _daLuuViTriNghi = true;
            }

            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                _cameraUi = _canvas.worldCamera;

            if (numDieuKhien != null)
            {
                _anhNum = numDieuKhien.GetComponent<UnityEngine.UI.Image>();
                if (_anhNum != null)
                    _mauNumGoc = _anhNum.color;
            }

            CapNhatTiLeTheoManHinh();
        }

        private void Update()
        {
            if (tuDongScaleTheoManHinh && (_kichThuocManHinhCu.x != Screen.width || _kichThuocManHinhCu.y != Screen.height))
                CapNhatTiLeTheoManHinh();

            if (_pointerIdDangGiu != int.MinValue)
            {
                float dt = Time.unscaledDeltaTime;
                float k = 1f - Mathf.Exp(-tocDoLamMuot * Mathf.Max(0.0001f, dt));
                _huongMuot = Vector2.Lerp(_huongMuot, _huongMucTieu, k);
            }
            else if (_huongMuot.sqrMagnitude > 0.0001f)
            {
                _huongMuot = Vector2.zero;
            }
        }

        public void CauHinh(RectTransform nen, RectTransform num, float banKinh = 114f)
        {
            vongNen = nen;
            numDieuKhien = num;
            banKinhKeo = banKinh;
            DamBaoPivotTamVaVungChamMoRong();
            if (vongNen != null)
            {
                _viTriNghi = vongNen.anchoredPosition;
                _daLuuViTriNghi = true;
            }
        }

        /// <summary>
        /// Đảm bảo pivot của vòng nền luôn ở đúng tâm (0.5, 0.5) (tránh tuyệt đối lỗi lệch tọa độ tự chạy lên trên)
        /// và tự sinh thêm vùng nhận chạm mở rộng trong suốt xung quanh để ngón cái chạm cực nhạy.
        /// </summary>
        private void DamBaoPivotTamVaVungChamMoRong()
        {
            if (vongNen == null) return;

            if ((vongNen.pivot - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.001f)
            {
                Vector2 deltaPivot = new Vector2(0.5f, 0.5f) - vongNen.pivot;
                Vector2 buViTri = new Vector2(deltaPivot.x * vongNen.rect.width, deltaPivot.y * vongNen.rect.height);
                vongNen.pivot = new Vector2(0.5f, 0.5f);
                vongNen.anchoredPosition += buViTri;
            }

            if (vongNen.Find("VungChamMoRong") == null)
            {
                var padGo = new GameObject("VungChamMoRong", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                padGo.transform.SetParent(vongNen, false);
                padGo.transform.SetAsFirstSibling();
                var padRt = padGo.GetComponent<RectTransform>();
                padRt.anchorMin = new Vector2(0.5f, 0.5f);
                padRt.anchorMax = new Vector2(0.5f, 0.5f);
                padRt.pivot = new Vector2(0.5f, 0.5f);
                padRt.anchoredPosition = new Vector2(24f, 18f);
                padRt.sizeDelta = new Vector2(vongNen.sizeDelta.x + 150f, vongNen.sizeDelta.y + 130f);

                var padImg = padGo.GetComponent<UnityEngine.UI.Image>();
                padImg.color = new Color(0f, 0f, 0f, 0f);
                padImg.raycastTarget = true;
            }
        }

        /// <summary>
        /// Tự động tính hệ số scale tối ưu theo kích thước vật lý (DPI) và tỷ lệ màn hình của từng dòng iPhone / Android / Tablet.
        /// </summary>
        public void CapNhatTiLeTheoManHinh()
        {
            _kichThuocManHinhCu = new Vector2Int(Screen.width, Screen.height);
            if (!tuDongScaleTheoManHinh || vongNen == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            float aspect = Mathf.Max(Screen.width, Screen.height) / (float)Mathf.Min(Screen.width, Screen.height);
            // Màn hình dài (19.5:9 iPhone 15 Plus, 20:9 Android) cần bù nhẹ để nút luôn to thoải mái
            float heSoAspect = aspect >= 1.95f ? 1.12f : (aspect <= 1.50f ? 0.90f : 1.04f);

            float heSoDpi = 1.0f;
            float dpi = Screen.dpi;
            if (dpi >= 72f && dpi <= 800f)
            {
                // Tính chiều cao vật lý (inch) theo cạnh ngắn màn hình ngang:
                // Điện thoại nhỏ ~2.4" -> phóng lớn hơn (~1.16x); điện thoại lớn 6.7" ~2.85" -> ~1.06x; iPad/Tablet >= 5.5" -> ~0.88x
                float canhNganInch = Mathf.Min(Screen.width, Screen.height) / dpi;
                if (canhNganInch < 2.65f)
                    heSoDpi = Mathf.Lerp(1.18f, 1.08f, Mathf.InverseLerp(2.1f, 2.65f, canhNganInch));
                else if (canhNganInch <= 3.60f)
                    heSoDpi = Mathf.Lerp(1.08f, 1.00f, Mathf.InverseLerp(2.65f, 3.60f, canhNganInch));
                else
                    heSoDpi = Mathf.Lerp(0.98f, 0.86f, Mathf.InverseLerp(3.60f, 6.50f, canhNganInch));
            }

            _tiLeManHinhHienTai = Mathf.Clamp(heSoAspect * heSoDpi, scaleToiThieu, scaleToiDa);
            vongNen.localScale = Vector3.one * _tiLeManHinhHienTai;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerIdDangGiu != int.MinValue || vongNen == null)
                return;

            _pointerIdDangGiu = eventData.pointerId;
            if (_parentRect == null)
                _parentRect = vongNen.parent as RectTransform;

            if (tuDongCanTamTheoNgonTay && _parentRect != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_parentRect, eventData.position, _cameraUi, out Vector2 diemChamParent))
            {
                // Căn tâm joystick về đúng điểm ngón tay vừa đặt (kẹp trong vùng góc dưới-trái) -> chạm vào KHÔNG bao giờ tự nhảy lên trên!
                Vector2 buLech = Vector2.ClampMagnitude(diemChamParent - _viTriNghi, bienDoDichTam * _tiLeManHinhHienTai);
                vongNen.anchoredPosition = _viTriNghi + buLech;
                _tamChamTrongParent = vongNen.anchoredPosition;

                _huongMucTieu = Vector2.zero;
                _huongMuot = Vector2.zero;
                _tiLeKeoThucTe = 0f;
                CapNhatTrangThaiChay(false);
                if (numDieuKhien != null)
                    numDieuKhien.anchoredPosition = Vector2.zero;
                return;
            }

            CapNhatTuConTro(eventData);
            _huongMuot = _huongMucTieu;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerIdDangGiu)
                return;
            CapNhatTuConTro(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerIdDangGiu)
                return;
            DatLaiJoystick();
        }

        private void OnDisable()
        {
            DatLaiJoystick();
        }

        public void DatLaiJoystick()
        {
            _pointerIdDangGiu = int.MinValue;
            _huongMucTieu = Vector2.zero;
            _huongMuot = Vector2.zero;
            _tiLeKeoThucTe = 0f;
            CapNhatTrangThaiChay(false);

            if (vongNen != null && _daLuuViTriNghi)
                vongNen.anchoredPosition = _viTriNghi;
            if (numDieuKhien != null)
                numDieuKhien.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// Cập nhật vector kéo chuẩn 360° theo tâm thực của vòng nền (hỗ trợ cả kéo thực tế lẫn giả lập trong Unit Test).
        /// </summary>
        private void CapNhatTuConTro(PointerEventData eventData)
        {
            if (vongNen == null)
                return;

            Vector2 viTriCucBo;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(vongNen, eventData.position, _cameraUi, out viTriCucBo))
                return;

            // Luôn trừ đi rect.center để dù pivot bị đổi thế nào vẫn tính chuẩn từ TÂM hình tròn!
            viTriCucBo -= vongNen.rect.center;

            float r = Mathf.Max(16f, banKinhKeo);
            Vector2 chuanHoa = viTriCucBo / r;
            float doLonTho = chuanHoa.magnitude;

            if (doLonTho < vungChet)
            {
                _huongMucTieu = Vector2.zero;
                _tiLeKeoThucTe = 0f;
                CapNhatTrangThaiChay(false);
                if (numDieuKhien != null)
                    numDieuKhien.anchoredPosition = Vector2.zero;
                return;
            }

            Vector2 huongDonVi = chuanHoa / doLonTho;
            // Nội suy mượt từ 0 ngay mép vùng chết lên 1 tại rìa ngoài (không giật cục)
            float cuongDo = Mathf.Clamp01((doLonTho - vungChet) / Mathf.Max(0.05f, 1f - vungChet));
            // Đường cong phản hồi nhẹ giúp đi bộ tinh chỉnh chính xác & chạy nhanh dứt khoát
            float cuongDoMuot = Mathf.Lerp(cuongDo, cuongDo * cuongDo, 0.25f);

            _tiLeKeoThucTe = Mathf.Clamp01(doLonTho);
            _huongMucTieu = huongDonVi * cuongDoMuot;
            CapNhatTrangThaiChay(doLonTho >= nguongKeoChay);

            if (numDieuKhien != null)
                numDieuKhien.anchoredPosition = huongDonVi * (Mathf.Min(doLonTho, 1f) * r);
        }

        /// <summary>
        /// Hàm hỗ trợ Unit/PlayMode Test kiểm chứng chính xác hướng kéo 360° & ngưỡng kéo xa tự chạy nhanh.
        /// </summary>
        public void GiaLapKeoTest(Vector2 vectorChuanHoa)
        {
            float mag = vectorChuanHoa.magnitude;
            if (mag < vungChet)
            {
                DatLaiJoystick();
                return;
            }
            _pointerIdDangGiu = 777;
            Vector2 dir = vectorChuanHoa / mag;
            float cuongDo = Mathf.Clamp01((mag - vungChet) / Mathf.Max(0.05f, 1f - vungChet));
            _tiLeKeoThucTe = Mathf.Clamp01(mag);
            _huongMucTieu = dir * cuongDo;
            _huongMuot = _huongMucTieu;
            CapNhatTrangThaiChay(mag >= nguongKeoChay);
            if (numDieuKhien != null)
                numDieuKhien.anchoredPosition = dir * (Mathf.Min(mag, 1f) * banKinhKeo);
        }

        private void CapNhatTrangThaiChay(bool dangChay)
        {
            _dangKeoChayNhanh = dangChay;
            if (numDieuKhien != null)
                numDieuKhien.localScale = dangChay ? Vector3.one * 1.12f : Vector3.one;
            if (_anhNum != null)
                _anhNum.color = dangChay ? _mauNumChay : _mauNumGoc;
        }
    }
}
