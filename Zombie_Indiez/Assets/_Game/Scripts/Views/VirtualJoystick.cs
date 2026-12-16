using UnityEngine;
using UnityEngine.EventSystems;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW/INPUT] Cần điều khiển ảo hỗ trợ đa chạm (khóa theo pointerId) cho màn hình cảm ứng Mobile.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Cấu hình cần điều khiển ảo")]
        [Tooltip("Vòng nền cố định của Joystick")]
        [SerializeField] private RectTransform vongNen;
        [Tooltip("Núm tròn di chuyển theo ngón tay")]
        [SerializeField] private RectTransform numDieuKhien;
        [Tooltip("Bán kính kéo tối đa của núm (pixel)")]
        [SerializeField] private float banKinhKeo = 78f;
        [Tooltip("Vùng chết nhỏ ở tâm tránh trôi nhân vật")]
        [SerializeField] private float vungChet = 0.08f;

        private int _pointerIdDangGiu = int.MinValue;
        private Vector2 _huongDiChuyen;
        private Canvas _canvas;
        private Camera _cameraUi;

        public Vector2 HuongDiChuyen => _huongDiChuyen;
        public float DoLon => _huongDiChuyen.magnitude;
        public bool DangNhan => _pointerIdDangGiu != int.MinValue;

        private void Awake()
        {
            if (vongNen == null)
                vongNen = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                _cameraUi = _canvas.worldCamera;
        }

        public void CauHinh(RectTransform nen, RectTransform num, float banKinh = 78f)
        {
            vongNen = nen;
            numDieuKhien = num;
            banKinhKeo = banKinh;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerIdDangGiu != int.MinValue)
                return;
            _pointerIdDangGiu = eventData.pointerId;
            CapNhatTuConTro(eventData);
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
            _huongDiChuyen = Vector2.zero;
            if (numDieuKhien != null)
                numDieuKhien.anchoredPosition = Vector2.zero;
        }

        private void CapNhatTuConTro(PointerEventData eventData)
        {
            if (vongNen == null)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(vongNen, eventData.position, _cameraUi, out Vector2 viTriCucBo))
                return;

            float r = Mathf.Max(10f, banKinhKeo);
            Vector2 chuanHoa = viTriCucBo / r;
            float doLon = chuanHoa.magnitude;

            if (doLon < vungChet)
            {
                _huongDiChuyen = Vector2.zero;
            }
            else
            {
                if (doLon > 1f)
                    chuanHoa /= doLon;
                _huongDiChuyen = chuanHoa;
            }

            if (numDieuKhien != null)
                numDieuKhien.anchoredPosition = _huongDiChuyen * r;
        }
    }
}
