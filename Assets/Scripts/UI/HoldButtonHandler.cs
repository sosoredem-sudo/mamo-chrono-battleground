using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MAMO.UI
{
    /// <summary>
    /// Press-and-hold touch button handler used for Android FIRE and AIM controls.
    /// </summary>
    public sealed class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsPressed { get; private set; }
        public event Action<bool> OnPressedChanged;

        public void OnPointerDown(PointerEventData eventData)
        {
            SetState(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            SetState(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Keep firing/aiming only while pointer stays active on screen? Release on exit prevents stuck fire.
            SetState(false);
        }

        private void OnDisable()
        {
            SetState(false);
        }

        private void SetState(bool pressed)
        {
            if (IsPressed == pressed) return;
            IsPressed = pressed;
            OnPressedChanged?.Invoke(pressed);
        }
    }
}
