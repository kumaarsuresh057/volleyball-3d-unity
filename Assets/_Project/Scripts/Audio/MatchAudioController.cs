using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.Audio
{
    /// <summary>
    /// Plays ball contact, net fault, whistle, and cheer audio clips.
    /// Assign real AudioClips in the Inspector; gracefully no-ops when unassigned.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MatchAudioController : MonoBehaviour
    {
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private AudioClip softTouchClip;
        [SerializeField] private AudioClip spikeClip;
        [SerializeField] private AudioClip blockClip;
        [SerializeField] private AudioClip whistleClip;
        [SerializeField] private AudioClip cheerClip;
        [SerializeField] private AudioClip netFaultClip;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
        }

        private void OnEnable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact += HandleContact;
            matchManager.OnPointScored += HandlePointScored;
            matchManager.OnPhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact -= HandleContact;
            matchManager.OnPointScored -= HandlePointScored;
            matchManager.OnPhaseChanged -= HandlePhaseChanged;
        }

        private void HandleContact(BallContactEvent contact)
        {
            switch (contact.TouchType)
            {
                case TouchType.Spike:
                case TouchType.Serve:
                    PlayClip(spikeClip, 0.95f, Random.Range(0.95f, 1.06f));
                    break;
                case TouchType.Block:
                    PlayClip(blockClip, 0.9f, Random.Range(0.92f, 1.04f));
                    break;
                default:
                    PlayClip(softTouchClip, 0.7f, Random.Range(0.95f, 1.08f));
                    break;
            }
        }

        private void HandlePointScored(TeamSide winner, FaultReason reason)
        {
            if (reason == FaultReason.NetFault)
                PlayClip(netFaultClip, 0.85f, 1f);
            PlayClip(whistleClip, 0.75f, 1f);
            if (winner == TeamSide.Home)
                PlayClip(cheerClip, 0.65f, 1f);
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.PreServe)
                PlayClip(whistleClip, 0.45f, 1.08f);
        }

        private void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || source == null) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }
    }
}
