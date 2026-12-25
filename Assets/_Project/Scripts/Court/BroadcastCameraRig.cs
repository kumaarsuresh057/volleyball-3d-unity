using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.Court
{
    /// <summary>
    /// Smooth behind-the-baseline 3D broadcast camera designed for 6v6 readability on Android landscape screens.
    /// Tracks ball lateral position gently, subtly zooms during hard rallies, and fires quick shake on spikes.
    /// </summary>
    public class BroadcastCameraRig : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VolleyballPhysics ballPhysics;
        [SerializeField] private MatchStateManager matchManager;

        [Header("Framing")]
        [SerializeField] private Vector3 basePosition = new Vector3(0f, 6.2f, -15.2f);
        [SerializeField] private Vector3 baseLookAt = new Vector3(0f, 1.35f, 0.8f);
        [SerializeField] private float followXFactor = 0.28f;
        [SerializeField] private float followZFactor = 0.14f;
        [SerializeField] private float smoothSpeed = 4.5f;

        private float shakeMagnitude;

        private void OnEnable()
        {
            if (matchManager != null)
                matchManager.OnValidContact += HandleContact;
        }

        private void OnDisable()
        {
            if (matchManager != null)
                matchManager.OnValidContact -= HandleContact;
        }

        private void HandleContact(BallContactEvent contact)
        {
            if (contact.TouchType == TouchType.Spike)
                shakeMagnitude = 0.18f;
            else if (contact.TouchType == TouchType.Block)
                shakeMagnitude = 0.12f;
        }

        private void LateUpdate()
        {
            Vector3 ballPos = ballPhysics != null ? ballPhysics.Position : Vector3.zero;
            Vector3 targetPos = basePosition + new Vector3(
                Mathf.Clamp(ballPos.x * followXFactor, -2.0f, 2.0f),
                Mathf.Clamp((ballPos.y - 2.0f) * 0.12f, -0.35f, 0.85f),
                Mathf.Clamp(ballPos.z * followZFactor, -1.6f, 1.6f)
            );

            Vector3 lookTarget = baseLookAt + new Vector3(ballPos.x * 0.24f, Mathf.Clamp(ballPos.y * 0.18f, 0f, 0.9f), ballPos.z * 0.18f);

            transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
            if (shakeMagnitude > 0.002f)
            {
                transform.position += Random.insideUnitSphere * shakeMagnitude;
                shakeMagnitude = Mathf.Lerp(shakeMagnitude, 0f, Time.deltaTime * 12f);
            }

            Quaternion desiredRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
        }
    }
}
