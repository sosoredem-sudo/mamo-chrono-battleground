using MAMO.CameraSystem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MAMO.UI
{
    /// <summary>
    /// Full right-side multi-touch drag surface feeding yaw/pitch deltas to SmoothFollowCamera.
    /// </summary>
    public sealed class TouchLookZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private SmoothFollowCamera followCamera;

        private int _activePointerId = -99;
        private Vector2 _lastPointerPos;

        public void SetCamera(SmoothFollowCamera cam)
        {
            followCamera = cam;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -99) return;
            _activePointerId = eventData.pointerId;
            _lastPointerPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            if (followCamera == null && UnityEngine.Camera.main != null)
            {
                followCamera = UnityEngine.Camera.main.GetComponent<SmoothFollowCamera>();
            }

            Vector2 delta = eventData.position - _lastPointerPos;
            _lastPointerPos = eventData.position;
            followCamera?.AddLookDelta(delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = -99;
        }

        private void OnDisable()
        {
            _activePointerId = -99;
        }
    }
}
