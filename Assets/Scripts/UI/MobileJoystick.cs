using UnityEngine;
using UnityEngine.EventSystems;

namespace MAMO.UI
{
    /// <summary>
    /// Smooth multi-touch virtual joystick tuned for Android landscape screens.
    /// Tracks individual pointerId so simultaneous aim + fire touches never conflict.
    /// </summary>
    public sealed class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 78f;
        [SerializeField] private float deadZone = 0.08f;

        public Vector2 Value { get; private set; }

        private int _activePointerId = -99;
        private Canvas _parentCanvas;

        private void Awake()
        {
            if (background == null) background = GetComponent<RectTransform>();
            _parentCanvas = GetComponentInParent<Canvas>();
            ResetJoystick();
        }

        public void Configure(RectTransform bg, RectTransform knob, float range = 78f)
        {
            background = bg;
            handle = knob;
            handleRange = range;
            ResetJoystick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -99) return;
            _activePointerId = eventData.pointerId;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || background == null) return;

            UnityEngine.Camera uiCam = _parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _parentCanvas.worldCamera
                : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, uiCam, out Vector2 localPoint))
            {
                Vector2 normalized = localPoint / Mathf.Max(1f, handleRange);
                if (normalized.magnitude > 1f) normalized.Normalize();

                Value = normalized.magnitude < deadZone ? Vector2.zero : normalized;
                if (handle != null)
                {
                    handle.anchoredPosition = Value * handleRange;
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            ResetJoystick();
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        private void ResetJoystick()
        {
            _activePointerId = -99;
            Value = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }
    }
}
