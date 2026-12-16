using UnityEngine;
using UnityEngine.EventSystems;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW/INPUT] Nút bấm giữ liên tục (dùng cho nút BẮN song song đa chạm với VirtualJoystick).
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private int _pointerId = int.MinValue;
        private Vector3 _tiLeGoc = Vector3.one;

        public bool DangGiu => _pointerId != int.MinValue;

        private void Awake()
        {
            _tiLeGoc = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = eventData.pointerId;
            transform.localScale = _tiLeGoc * 0.92f;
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
        }
    }
}
