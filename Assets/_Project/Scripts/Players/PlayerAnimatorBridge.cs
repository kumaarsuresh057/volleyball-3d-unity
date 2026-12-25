using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.Players
{
    /// <summary>
    /// Connects PlayerController & MatchStateManager events to a Unity Humanoid Animator Controller.
    /// Safe no-op if no Animator is assigned (e.g., during capsule greybox prototyping).
    /// Matches parameter names documented in docs/HUMANOID_ANIMATION_SPEC.md.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimatorBridge : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private float speedDampTime = 0.1f;

        private PlayerController controller;
        private Vector3 lastPosition;

        // Pre-hashed parameter IDs for zero-allocation 60 FPS Android updates
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsFrontRowHash = Animator.StringToHash("IsFrontRow");
        private static readonly int ServeTrigger = Animator.StringToHash("Serve");
        private static readonly int BumpTrigger = Animator.StringToHash("Bump");
        private static readonly int DiveTrigger = Animator.StringToHash("Dive");
        private static readonly int SetTrigger = Animator.StringToHash("Set");
        private static readonly int SpikeTrigger = Animator.StringToHash("Spike");
        private static readonly int TipTrigger = Animator.StringToHash("Tip");
        private static readonly int BlockTrigger = Animator.StringToHash("Block");
        private static readonly int CelebrateTrigger = Animator.StringToHash("Celebrate");
        private static readonly int DisappointTrigger = Animator.StringToHash("Disappoint");

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            lastPosition = transform.position;
        }

        private void OnEnable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact += HandleValidContact;
            matchManager.OnPointScored += HandlePointScored;
        }

        private void OnDisable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact -= HandleValidContact;
            matchManager.OnPointScored -= HandlePointScored;
        }

        private void Update()
        {
            if (animator == null || controller == null) return;

            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            float speed = Time.deltaTime > 0.0001f ? delta.magnitude / Time.deltaTime : 0f;
            float normalizedSpeed = Mathf.Clamp01(speed / Mathf.Max(0.1f, controller.Stats.MoveSpeed));
            lastPosition = transform.position;

            animator.SetFloat(MoveSpeedHash, normalizedSpeed, speedDampTime, Time.deltaTime);
            animator.SetBool(IsGroundedHash, controller.IsGrounded);
            animator.SetBool(IsFrontRowHash, controller.IsFrontRow);
        }

        private void HandleValidContact(BallContactEvent contact)
        {
            if (animator == null || controller == null) return;
            if (contact.PlayerId != controller.PlayerId) return;

            switch (contact.TouchType)
            {
                case TouchType.Serve: animator.SetTrigger(ServeTrigger); break;
                case TouchType.Bump:  animator.SetTrigger(BumpTrigger);  break;
                case TouchType.Dive:  animator.SetTrigger(DiveTrigger);  break;
                case TouchType.Set:   animator.SetTrigger(SetTrigger);   break;
                case TouchType.Spike: animator.SetTrigger(SpikeTrigger); break;
                case TouchType.Tip:   animator.SetTrigger(TipTrigger);   break;
                case TouchType.Block: animator.SetTrigger(BlockTrigger); break;
            }
        }

        private void HandlePointScored(TeamSide winner, FaultReason reason)
        {
            if (animator == null || controller == null) return;
            animator.SetTrigger(winner == controller.Team ? CelebrateTrigger : DisappointTrigger);
        }

        public void TriggerDive()
        {
            if (animator != null)
                animator.SetTrigger(DiveTrigger);
        }
    }
}
