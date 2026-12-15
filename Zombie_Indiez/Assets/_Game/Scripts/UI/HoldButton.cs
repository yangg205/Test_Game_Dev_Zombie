using UnityEngine;
using UnityEngine.EventSystems;

namespace ZombieWar
{
    /// <summary>
    /// Press-and-hold UI button (used for mobile Fire button alongside VirtualJoystick multi-touch).
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private int _pointerId = int.MinValue;
        private Vector3 _baseScale = Vector3.one;

        public bool IsHeld => _pointerId != int.MinValue;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = eventData.pointerId;
            transform.localScale = _baseScale * 0.92f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            Release();
        }

        private void OnDisable()
        {
            Release();
        }

        public void Release()
        {
            _pointerId = int.MinValue;
            transform.localScale = _baseScale;
        }
    }
}
