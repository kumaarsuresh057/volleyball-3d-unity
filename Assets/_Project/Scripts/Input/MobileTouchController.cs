using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;
using Volleyball3D.Players;

namespace Volleyball3D.Input
{
    /// <summary>
    /// Android-ready touch controller combining:
    /// - Left-side virtual joystick (plus optional auto-assist toward the ball landing spot)
    /// - Right-side context action hooks (Serve, Bump, Set, Spike, Block, Jump)
    /// - Automatic active-player switching to keep 6v6 fast and readable on phone screens
    /// Wire UI button / EventTrigger callbacks directly to the public methods below.
    /// </summary>
    public class MobileTouchController : MonoBehaviour
    {
        [Header("Team Binding")]
        [SerializeField] private TeamSide controlledTeam = TeamSide.Home;
        [SerializeField] private bool enableAutoMoveAssist = true;

        [Header("References")]
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private VolleyballPhysics ballPhysics;
        [SerializeField] private TeamRoster controlledRoster;

        public PlayerController ActivePlayer { get; private set; }
        public Vector2 JoystickInput { get; set; }

        private void Update()
        {
            if (matchManager == null || controlledRoster == null || ballPhysics == null)
                return;

            UpdateActivePlayerSelection();
            if (ActivePlayer == null) return;

            if (JoystickInput.sqrMagnitude > 0.04f)
            {
                ActivePlayer.MoveDirectional(JoystickInput);
            }
            else if (enableAutoMoveAssist && matchManager.Phase == MatchPhase.RallyInPlay)
            {
                Vector3 landing = ballPhysics.PredictedLandingPoint;
                bool onMySide = (controlledTeam == TeamSide.Home && landing.z < 0.2f)
                             || (controlledTeam == TeamSide.Away && landing.z > -0.2f);
                if (onMySide)
                    ActivePlayer.MoveTowards(landing, 0.9f);
            }

            // Keyboard fallback for testing inside the Unity Editor on PC
            #if UNITY_EDITOR
            Vector2 kb = new Vector2(UnityEngine.Input.GetAxisRaw("Horizontal"), UnityEngine.Input.GetAxisRaw("Vertical"));
            if (kb.sqrMagnitude > 0.01f) ActivePlayer.MoveDirectional(kb);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space)) OnActionButtonPressed();
            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftShift)) OnJumpButtonPressed();
            #endif
        }

        private void UpdateActivePlayerSelection()
        {
            PlayerController desired = null;

            if (matchManager.Phase == MatchPhase.PreServe && matchManager.ServingTeam == controlledTeam)
            {
                desired = controlledRoster.GetServer();
            }
            else if (matchManager.Phase == MatchPhase.RallyInPlay)
            {
                bool weTouched = matchManager.LastTouchTeam == controlledTeam;
                if (weTouched && matchManager.CurrentTouchCount == 1)
                    desired = controlledRoster.GetSetter();
                else
                    desired = controlledRoster.GetClosestTo(ballPhysics.PredictedLandingPoint, weTouched ? matchManager.LastTouchPlayerId : -1);
            }

            if (desired == null || desired == ActivePlayer) return;

            if (ActivePlayer != null)
            {
                ActivePlayer.IsHumanControlled = false;
                ActivePlayer.SetActiveIndicator(false);
            }

            ActivePlayer = desired;
            ActivePlayer.IsHumanControlled = true;
            ActivePlayer.SetActiveIndicator(true);
        }

        public void OnJumpButtonPressed()
        {
            ActivePlayer?.TryJump(1.0f);
        }

        /// <summary>
        /// Single smart context button (Serve -> Bump -> Set -> Spike/Block) plus optional aim vector.
        /// Can also be bound to distinct HUD buttons via specific touch types.
        /// </summary>
        public void OnActionButtonPressed()
        {
            if (ActivePlayer == null || matchManager == null || ballPhysics == null)
                return;

            if (matchManager.Phase == MatchPhase.PreServe && matchManager.ServingTeam == controlledTeam)
            {
                ExecuteHumanServe(new Vector2(JoystickInput.x, 0.5f));
                return;
            }

            if (!ActivePlayer.CanReachBall(ballPhysics.Position, 0.55f))
                return;

            bool ourPossession = matchManager.LastTouchTeam == controlledTeam;
            int touch = ourPossession ? matchManager.CurrentTouchCount : 0;

            if (touch == 0) SendTargetedHit(TouchType.Bump, 0f, 3.2f, -1.2f, 1.0f, Vector3.zero);
            else if (touch == 1) SendTargetedHit(TouchType.Set, Mathf.Clamp(JoystickInput.x * 3.2f, -3.2f, 3.2f), 3.3f, -0.9f, 0.92f, Vector3.zero);
            else
            {
                float oppZSign = controlledTeam == TeamSide.Home ? 1f : -1f;
                float aimX = Mathf.Clamp(JoystickInput.x * 3.6f, -3.8f, 3.8f);
                SendTargetedHit(TouchType.Spike, aimX, 0.12f, oppZSign * 6.2f, 0.55f, new Vector3(oppZSign * 22f, 0f, 0f), opponentSide: true);
            }
        }

        /// <summary>
        /// Call from a swipe gesture detector on Android screens to aim serves precisely.
        /// </summary>
        public void ExecuteHumanServe(Vector2 normalizedSwipe)
        {
            if (ActivePlayer == null || matchManager == null) return;

            float oppZSign = controlledTeam == TeamSide.Home ? 1f : -1f;
            float aimX = Mathf.Clamp(normalizedSwipe.x * 3.8f, -4.0f, 4.0f);
            float depth = Mathf.Lerp(3.8f, 8.3f, Mathf.Clamp01(normalizedSwipe.y));
            Vector3 startPos = ActivePlayer.transform.position + Vector3.up * 2.2f;
            Vector3 target = new Vector3(aimX, 0.2f, oppZSign * depth);
            float flightTime = Mathf.Lerp(1.25f, 0.78f, Mathf.Clamp01(normalizedSwipe.magnitude));

            ActivePlayer.TriggerContactCooldown();
            matchManager.TryRegisterContact(new BallContactEvent
            {
                Team = controlledTeam,
                PlayerId = ActivePlayer.PlayerId,
                TouchType = TouchType.Serve,
                HitPosition = startPos,
                LaunchVelocity = VolleyballPhysics.SolveArcVelocity(startPos, target, flightTime),
                Spin = new Vector3(oppZSign * 14f, 0f, 0f),
                ServerTime = Time.timeAsDouble
            });
        }

        private void SendTargetedHit(TouchType type, float targetX, float targetY, float homeRelativeZ, float flightTime, Vector3 spin, bool opponentSide = false)
        {
            float zSign = controlledTeam == TeamSide.Home ? 1f : -1f;
            float worldZ = opponentSide ? homeRelativeZ : zSign * homeRelativeZ;
            Vector3 startPos = ballPhysics.Position;
            Vector3 target = new Vector3(targetX, targetY, worldZ);

            ActivePlayer.TriggerContactCooldown();
            matchManager.TryRegisterContact(new BallContactEvent
            {
                Team = controlledTeam,
                PlayerId = ActivePlayer.PlayerId,
                TouchType = type,
                HitPosition = startPos,
                LaunchVelocity = VolleyballPhysics.SolveArcVelocity(startPos, target, flightTime),
                Spin = spin,
                ServerTime = Time.timeAsDouble
            });
        }
    }
}
