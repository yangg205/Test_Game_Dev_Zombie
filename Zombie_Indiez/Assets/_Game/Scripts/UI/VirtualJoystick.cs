using UnityEngine;
using UnityEngine.EventSystems;

namespace ZombieWar
{
    /// <summary>
    /// Multi-touch safe Virtual Joystick for uGUI + InputSystemUIInputModule.
    /// Tracks its own pointerId so firing/bombing with the right thumb never interrupts movement.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 75f;
        [SerializeField] private float deadZone = 0.08f;

        private int _activePointerId = int.MinValue;
        private Vector2 _inputVector;
        private Canvas _canvas;
        private Camera _uiCamera;

        public Vector2 Direction => _inputVector;
        public float Magnitude => _inputVector.magnitude;
        public bool IsPressed => _activePointerId != int.MinValue;

        private void Awake()
        {
            if (background == null)
                background = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                _uiCamera = _canvas.worldCamera;
        }

        public void Configure(RectTransform bg, RectTransform knob, float range = 75f)
        {
            background = bg;
            handle = knob;
            handleRange = range;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != int.MinValue)
                return;
            _activePointerId = eventData.pointerId;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
                return;
            UpdateFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
                return;
            ResetJoystick();
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void ResetJoystick()
        {
            _activePointerId = int.MinValue;
            _inputVector = Vector2.zero;
            if (handle != null)
                handle.anchoredPosition = Vector2.zero;
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (background == null)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, _uiCamera, out Vector2 localPoint))
                return;

            float radius = Mathf.Max(10f, handleRange);
            Vector2 normalized = localPoint / radius;
            float mag = normalized.magnitude;

            if (mag < deadZone)
            {
                _inputVector = Vector2.zero;
            }
            else
            {
                if (mag > 1f)
                    normalized /= mag;
                _inputVector = normalized;
            }

            if (handle != null)
                handle.anchoredPosition = _inputVector * radius;
        }
    }
}
