using UnityEngine;
using UnityEngine.EventSystems;
using Volleyball3D.Input;

namespace Volleyball3D.UI
{
    /// <summary>
    /// Lightweight Android virtual thumbstick feeding MobileTouchController.JoystickInput.
    /// Attach to a transparent left-side touch panel with a Background circle and Handle circle.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 64f;
        [SerializeField] private float deadZone = 0.08f;
        [SerializeField] private MobileTouchController touchController;

        public Vector2 Value { get; private set; }

        private Vector2 startPos;

        private void Awake()
        {
            if (background != null)
                startPos = background.anchoredPosition;
            ResetHandle();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null || handle == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return;
            }

            Vector2 clamped = Vector2.ClampMagnitude(localPoint, handleRange);
            handle.anchoredPosition = clamped;

            Vector2 normalized = clamped / Mathf.Max(1f, handleRange);
            Value = normalized.magnitude < deadZone ? Vector2.zero : normalized;

            if (touchController != null)
                touchController.JoystickInput = Value;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetHandle();
        }

        private void ResetHandle()
        {
            Value = Vector2.zero;
            if (handle != null)
                handle.anchoredPosition = Vector2.zero;
            if (touchController != null)
                touchController.JoystickInput = Vector2.zero;
        }
    }
}
