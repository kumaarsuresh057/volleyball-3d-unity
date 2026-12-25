using System;
using UnityEngine;
using Volleyball3D.Core;

namespace Volleyball3D.Ball
{
    [Serializable]
    public struct BallContactEvent
    {
        public TeamSide Team;
        public int PlayerId;
        public TouchType TouchType;
        public Vector3 HitPosition;
        public Vector3 LaunchVelocity;
        public Vector3 Spin;
        public double ServerTime;
    }

    /// <summary>
    /// Deterministic ballistic volleyball physics with air drag and Magnus topspin.
    /// Avoids Unity Rigidbody tunneling through the thin net and guarantees identical
    /// trajectories across Android clients in realtime multiplayer.
    /// </summary>
    public class VolleyballPhysics : MonoBehaviour
    {
        [Header("Tuning")]
        [SerializeField] private float netHeight = VolleyballConstants.MensNetHeight;
        [SerializeField] private float simulationStep = 1f / 120f; // Fixed sub-step for determinism
        [SerializeField] private Transform landingMarker;

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 Spin { get; private set; }
        public bool IsInPlay { get; private set; }
        public Vector3 PredictedLandingPoint { get; private set; }
        public float PredictedTimeToFloor { get; private set; }

        public event Action<Vector3> OnFloorHit;
        public event Action OnNetFault;

        private float accumulator;
        private double lastNetCrossCheckZ;

        public void SetNetHeight(float heightMeters)
        {
            netHeight = heightMeters;
        }

        public void HoldAt(Vector3 worldPos)
        {
            IsInPlay = false;
            Position = worldPos;
            Velocity = Vector3.zero;
            Spin = Vector3.zero;
            transform.position = worldPos;
            if (landingMarker != null)
                landingMarker.gameObject.SetActive(false);
        }

        public void Launch(Vector3 startPos, Vector3 initialVelocity, Vector3 spin, double eventTime = 0d)
        {
            Position = startPos;
            Velocity = initialVelocity;
            Spin = spin;
            IsInPlay = true;
            accumulator = 0f;
            lastNetCrossCheckZ = startPos.z;
            transform.position = startPos;

            RecalculateLandingPrediction();
        }

        private void Update()
        {
            if (!IsInPlay) return;

            accumulator += Time.deltaTime;
            while (accumulator >= simulationStep && IsInPlay)
            {
                StepSimulation(simulationStep);
                accumulator -= simulationStep;
            }

            transform.position = Position;
            if (Spin.sqrMagnitude > 0.01f)
            {
                transform.Rotate(Spin * (Mathf.Rad2Deg * Time.deltaTime), Space.World);
            }

            if (landingMarker != null)
            {
                landingMarker.gameObject.SetActive(true);
                landingMarker.position = new Vector3(PredictedLandingPoint.x, 0.02f, PredictedLandingPoint.z);
            }
        }

        private void StepSimulation(float dt)
        {
            Vector3 prevPos = Position;
            Velocity = IntegrateVelocity(Velocity, Spin, dt);
            Position += Velocity * dt;

            // Net plane crossing check (Z = 0)
            bool crossedNet = (prevPos.z < 0f && Position.z >= 0f) || (prevPos.z > 0f && Position.z <= 0f);
            if (crossedNet && Mathf.Abs(Position.x) <= VolleyballConstants.HalfCourtWidth + 0.25f)
            {
                float t = Mathf.Abs(prevPos.z) / Mathf.Max(0.0001f, Mathf.Abs(Position.z - prevPos.z));
                float crossY = Mathf.Lerp(prevPos.y, Position.y, t);

                if (crossY >= VolleyballConstants.NetBottomHeight && crossY <= netHeight + VolleyballConstants.BallRadius * 0.4f)
                {
                    // Ball clipped the net mesh or tape — simple bounce back fault for MVP
                    Velocity = new Vector3(Velocity.x * 0.35f, Mathf.Max(-1f, Velocity.y * 0.25f), -Velocity.z * 0.25f);
                    Position = new Vector3(Position.x, crossY, prevPos.z < 0f ? -0.06f : 0.06f);
                    RecalculateLandingPrediction();
                    OnNetFault?.Invoke();
                    return;
                }
            }

            // Floor collision check
            if (Position.y <= VolleyballConstants.BallRadius)
            {
                Position = new Vector3(Position.x, VolleyballConstants.BallRadius, Position.z);
                IsInPlay = false;
                if (landingMarker != null)
                    landingMarker.gameObject.SetActive(false);
                OnFloorHit?.Invoke(Position);
            }

            lastNetCrossCheckZ = Position.z;
        }

        private static Vector3 IntegrateVelocity(Vector3 vel, Vector3 spin, float dt)
        {
            Vector3 gravity = new Vector3(0f, VolleyballConstants.Gravity, 0f);
            Vector3 drag = -vel * VolleyballConstants.AirDrag;
            Vector3 magnus = Vector3.Cross(spin, vel) * VolleyballConstants.MagnusCoefficient;
            return vel + (gravity + drag + magnus) * dt;
        }

        /// <summary>
        /// Predicts where and when the ball will hit the floor (or a custom target height such as 2.2m for setting/spiking).
        /// </summary>
        public bool PredictPositionAtHeight(float targetHeight, out Vector3 hitPoint, out float timeToHit, float maxTime = 4.0f)
        {
            Vector3 simPos = Position;
            Vector3 simVel = Velocity;
            float dt = 1f / 60f;
            float elapsed = 0f;

            while (elapsed < maxTime)
            {
                Vector3 nextVel = IntegrateVelocity(simVel, Spin, dt);
                Vector3 nextPos = simPos + nextVel * dt;
                elapsed += dt;

                if (nextVel.y <= 0f && simPos.y >= targetHeight && nextPos.y <= targetHeight)
                {
                    float frac = (simPos.y - targetHeight) / Mathf.Max(0.0001f, simPos.y - nextPos.y);
                    hitPoint = Vector3.Lerp(simPos, nextPos, frac);
                    timeToHit = elapsed - dt * (1f - frac);
                    return true;
                }

                simPos = nextPos;
                simVel = nextVel;
            }

            hitPoint = simPos;
            timeToHit = maxTime;
            return false;
        }

        /// <summary>
        /// Solves an approximate launch velocity from start to target given desired flight time (ignores minor drag drift).
        /// Ideal for reliable passes, sets, and aimed spikes.
        /// </summary>
        public static Vector3 SolveArcVelocity(Vector3 start, Vector3 target, float flightTime)
        {
            float t = Mathf.Max(0.18f, flightTime);
            float dragComp = 1f + VolleyballConstants.AirDrag * t * 0.5f;
            float vx = ((target.x - start.x) / t) * dragComp;
            float vz = ((target.z - start.z) / t) * dragComp;
            float vy = ((target.y - start.y) - 0.5f * VolleyballConstants.Gravity * t * t) / t;
            return new Vector3(vx, vy * (1f + VolleyballConstants.AirDrag * t * 0.25f), vz);
        }

        private void RecalculateLandingPrediction()
        {
            if (PredictPositionAtHeight(VolleyballConstants.BallRadius, out Vector3 pt, out float t))
            {
                PredictedLandingPoint = pt;
                PredictedTimeToFloor = t;
            }
            else
            {
                PredictedLandingPoint = Position;
                PredictedTimeToFloor = 0f;
            }
        }
    }
}
