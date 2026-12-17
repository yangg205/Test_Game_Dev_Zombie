using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW/INPUT] Nút bấm giữ liên tục đa chạm (dùng cho nút BẮN và nút CHẠY song song với VirtualJoystick).
    /// Có phản hồi nhấn mượt (thu nhẹ & đổi màu nền/viền khi giữ).
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private UnityEngine.UI.Image anhNen;
        [SerializeField] private Color mauThuong = Color.clear;
        [SerializeField] private Color mauKhiGiu = Color.clear;

        private int _pointerId = int.MinValue;
        private Vector3 _tiLeGoc = Vector3.one;
        private bool _coMauTuyChinh;

        public bool DangGiu => _pointerId != int.MinValue;

        private void Awake()
        {
            _tiLeGoc = transform.localScale;
            if (anhNen == null)
                anhNen = GetComponent<UnityEngine.UI.Image>();
            _coMauTuyChinh = mauThuong.a > 0.001f || mauKhiGiu.a > 0.001f;
            if (!_coMauTuyChinh && anhNen != null)
            {
                mauThuong = anhNen.color;
                mauKhiGiu = new Color(
                    Mathf.Min(1f, mauThuong.r + 0.16f),
                    Mathf.Min(1f, mauThuong.g + 0.16f),
                    Mathf.Min(1f, mauThuong.b + 0.16f),
                    Mathf.Min(1f, mauThuong.a + 0.15f));
                _coMauTuyChinh = true;
            }
        }

        public void CauHinhMau(UnityEngine.UI.Image nen, Color thuong, Color khiGiu)
        {
            anhNen = nen;
            mauThuong = thuong;
            mauKhiGiu = khiGiu;
            _coMauTuyChinh = true;
            if (anhNen != null)
                anhNen.color = thuong;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = eventData.pointerId;
            transform.localScale = _tiLeGoc * 0.93f;
            if (_coMauTuyChinh && anhNen != null)
                anhNen.color = mauKhiGiu;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            ThaNut();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            ThaNut();
        }

        private void OnDisable()
        {
            ThaNut();
        }

        public void ThaNut()
        {
            _pointerId = int.MinValue;
            transform.localScale = _tiLeGoc;
            if (_coMauTuyChinh && anhNen != null)
                anhNen.color = mauThuong;
        }
    }
}
