using System;
using UnityEngine;
using Volleyball3D.Core;

namespace Volleyball3D.Players
{
    [Serializable]
    public struct PlayerStats
    {
        public float MoveSpeed;
        public float JumpHeight;
        public float ReachRadius;
        public float SpikePower;
        public float ServePower;

        public static PlayerStats DefaultForRole(PlayerRole role)
        {
            return role switch
            {
                PlayerRole.MiddleBlocker1 or PlayerRole.MiddleBlocker2 => new PlayerStats
                {
                    MoveSpeed = 5.4f, JumpHeight = 1.05f, ReachRadius = 1.45f, SpikePower = 1.05f, ServePower = 0.90f
                },
                PlayerRole.Opposite or PlayerRole.OutsideHitter1 or PlayerRole.OutsideHitter2 => new PlayerStats
                {
                    MoveSpeed = 5.8f, JumpHeight = 1.00f, ReachRadius = 1.35f, SpikePower = 1.15f, ServePower = 1.10f
                },
                PlayerRole.Setter => new PlayerStats
                {
                    MoveSpeed = 6.0f, JumpHeight = 0.85f, ReachRadius = 1.35f, SpikePower = 0.85f, ServePower = 0.95f
                },
                _ => new PlayerStats // Libero / balanced
                {
                    MoveSpeed = 6.4f, JumpHeight = 0.75f, ReachRadius = 1.50f, SpikePower = 0.80f, ServePower = 0.90f
                }
            };
        }
    }

    /// <summary>
    /// Individual 3D player unit in a 6v6 team.
    /// Driven either by MobileTouchController (human) or TeamAIController (AI).
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private int playerId;
        [SerializeField] private TeamSide teamSide;
        [SerializeField] private PlayerRole role;
        [SerializeField] private CourtZone currentZone = CourtZone.Zone1_BackRight;
        [SerializeField] private float standingHeight = 1.85f;
        [SerializeField] private GameObject activeIndicatorRing;

        public int PlayerId => playerId;
        public TeamSide Team => teamSide;
        public PlayerRole Role => role;
        public CourtZone CurrentZone => currentZone;
        public PlayerStats Stats { get; private set; }
        public bool IsGrounded => transform.position.y <= 0.01f;
        public bool IsHumanControlled { get; set; }
        public bool IsFrontRow => currentZone == CourtZone.Zone2_FrontRight
                               || currentZone == CourtZone.Zone3_FrontCenter
                               || currentZone == CourtZone.Zone4_FrontLeft;

        public Vector3 ReachOrigin => transform.position + Vector3.up * (standingHeight * 0.85f);

        private float verticalVelocity;
        private Vector3 moveTarget;
        private bool hasMoveTarget;
        private float contactCooldown;

        public void Configure(int id, TeamSide side, PlayerRole playerRole, CourtZone zone)
        {
            playerId = id;
            teamSide = side;
            role = playerRole;
            currentZone = zone;
            Stats = PlayerStats.DefaultForRole(playerRole);
            SetActiveIndicator(false);
        }

        public void SetZone(CourtZone zone) => currentZone = zone;

        public void SetActiveIndicator(bool visible)
        {
            if (activeIndicatorRing != null)
                activeIndicatorRing.SetActive(visible);
        }

        public void SnapTo(Vector3 courtPos)
        {
            transform.position = new Vector3(courtPos.x, 0f, courtPos.z);
            verticalVelocity = 0f;
            hasMoveTarget = false;
            float lookZ = teamSide == TeamSide.Home ? 1f : -1f;
            transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, lookZ), Vector3.up);
        }

        public void MoveDirectional(Vector2 inputDir)
        {
            hasMoveTarget = false;
            if (inputDir.sqrMagnitude < 0.001f) return;

            Vector3 delta = new Vector3(inputDir.x, 0f, inputDir.y).normalized * (Stats.MoveSpeed * Time.deltaTime);
            ApplyHorizontalPosition(transform.position + delta);
        }

        public void MoveTowards(Vector3 worldPos, float speedMultiplier = 1f)
        {
            moveTarget = new Vector3(worldPos.x, 0f, worldPos.z);
            hasMoveTarget = true;

            Vector3 diff = moveTarget - new Vector3(transform.position.x, 0f, transform.position.z);
            float dist = diff.magnitude;
            if (dist < 0.08f) return;

            float step = Mathf.Min(dist, Stats.MoveSpeed * speedMultiplier * Time.deltaTime);
            ApplyHorizontalPosition(transform.position + (diff / dist) * step);
        }

        public void TryJump(float heightScale = 1f)
        {
            if (!IsGrounded) return;
            float targetH = Stats.JumpHeight * Mathf.Clamp(heightScale, 0.5f, 1.15f);
            verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(VolleyballConstants.Gravity) * targetH);
        }

        public bool CanReachBall(Vector3 ballPos, float extraBonus = 0f)
        {
            if (contactCooldown > 0f) return false;
            float dist = Vector3.Distance(ReachOrigin, ballPos);
            return dist <= Stats.ReachRadius + extraBonus;
        }

        public void TriggerContactCooldown(float seconds = 0.28f)
        {
            contactCooldown = seconds;
        }

        private void Update()
        {
            if (contactCooldown > 0f)
                contactCooldown -= Time.deltaTime;

            if (hasMoveTarget && IsGrounded)
                MoveTowards(moveTarget);

            // Vertical jump arc
            if (!IsGrounded || verticalVelocity > 0f)
            {
                verticalVelocity += VolleyballConstants.Gravity * Time.deltaTime;
                Vector3 pos = transform.position;
                pos.y += verticalVelocity * Time.deltaTime;
                if (pos.y <= 0f)
                {
                    pos.y = 0f;
                    verticalVelocity = 0f;
                }
                transform.position = pos;
            }
        }

        private void ApplyHorizontalPosition(Vector3 desired)
        {
            // Keep players on their own side of the net (slight padding from net and outer court boundary)
            float minX = -VolleyballConstants.HalfCourtWidth - 1.2f;
            float maxX = VolleyballConstants.HalfCourtWidth + 1.2f;
            float minZ = teamSide == TeamSide.Home ? -VolleyballConstants.HalfCourtLength - 2.2f : 0.35f;
            float maxZ = teamSide == TeamSide.Home ? -0.35f : VolleyballConstants.HalfCourtLength + 2.2f;

            desired.x = Mathf.Clamp(desired.x, minX, maxX);
            desired.z = Mathf.Clamp(desired.z, minZ, maxZ);
            desired.y = transform.position.y;
            transform.position = desired;
        }
    }
}
