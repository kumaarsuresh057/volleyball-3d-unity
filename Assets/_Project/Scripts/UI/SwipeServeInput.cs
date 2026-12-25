using UnityEngine;
using UnityEngine.EventSystems;
using Volleyball3D.Core;
using Volleyball3D.Input;

namespace Volleyball3D.UI
{
    /// <summary>
    /// Detects touch swipes on the right-side action zone to aim serves with intuitive speed & direction.
    /// Upward swipe = deeper/faster serve; left/right tilt = cross-court or line placement.
    /// </summary>
    public class SwipeServeInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private MobileTouchController touchController;
        [SerializeField] private TeamSide controlledTeam = TeamSide.Home;
        [SerializeField] private float minSwipePixels = 36f;
        [SerializeField] private float maxSwipePixels = 260f;

        private Vector2 pointerStart;
        private bool tracking;

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerStart = eventData.position;
            tracking = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!tracking) return;
            tracking = false;

            if (matchManager == null || touchController == null) return;
            if (matchManager.Phase != MatchPhase.PreServe || matchManager.ServingTeam != controlledTeam)
                return;

            Vector2 delta = eventData.position - pointerStart;
            if (delta.magnitude < minSwipePixels || delta.y <= 10f)
                return;

            Vector2 normalized = new Vector2(
                Mathf.Clamp(delta.x / maxSwipePixels, -1f, 1f),
                Mathf.Clamp01(delta.y / maxSwipePixels)
            );
            touchController.ExecuteHumanServe(normalized);
        }
    }
}
