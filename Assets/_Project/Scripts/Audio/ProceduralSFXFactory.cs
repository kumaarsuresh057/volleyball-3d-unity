using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.Audio
{
    /// <summary>
    /// Generates realistic punchy volleyball sound effects procedurally at runtime
    /// (bump thud, spike crack, block slam, net rattle, whistle, crowd cheer) so the
    /// Unity project has crisp audio out-of-the-box without requiring external MP3/WAV files.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralSFXFactory : MonoBehaviour
    {
        [SerializeField] private MatchStateManager matchManager;

        private AudioSource source;
        private AudioClip bumpClip, spikeClip, blockClip, netClip, whistleClip, cheerClip;
        private const int SampleRate = 44100;

        public void SetMatchManager(MatchStateManager mgr) => matchManager = mgr;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;

            bumpClip = CreateHitClip("VB_Bump", 0.11f, 165f, 70f, 0.35f, 0.45f);
            spikeClip = CreateHitClip("VB_Spike", 0.16f, 290f, 52f, 0.85f, 0.90f);
            blockClip = CreateHitClip("VB_Block", 0.13f, 190f, 45f, 0.65f, 0.72f);
            netClip = CreateHitClip("VB_Net", 0.18f, 120f, 80f, 0.55f, 0.40f);
            whistleClip = CreateWhistleClip("VB_Whistle", 0.34f);
            cheerClip = CreateCheerClip("VB_Cheer", 0.95f);
        }

        private void OnEnable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact += HandleContact;
            matchManager.OnPointScored += HandlePoint;
            matchManager.OnPhaseChanged += HandlePhase;
        }

        private void OnDisable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact -= HandleContact;
            matchManager.OnPointScored -= HandlePoint;
            matchManager.OnPhaseChanged -= HandlePhase;
        }

        private void HandleContact(BallContactEvent c)
        {
            if (c.TouchType == TouchType.Spike || c.TouchType == TouchType.Serve)
                Play(spikeClip, 0.95f, Random.Range(0.95f, 1.07f));
            else if (c.TouchType == TouchType.Block)
                Play(blockClip, 0.90f, Random.Range(0.92f, 1.05f));
            else
                Play(bumpClip, 0.72f, Random.Range(0.95f, 1.08f));
        }

        private void HandlePoint(TeamSide winner, FaultReason reason)
        {
            if (reason == FaultReason.NetFault) Play(netClip, 0.8f, 1f);
            Play(whistleClip, 0.55f, 1f);
            if (winner == TeamSide.Home) Play(cheerClip, 0.45f, 1f);
        }

        private void HandlePhase(MatchPhase phase)
        {
            if (phase == MatchPhase.PreServe) Play(whistleClip, 0.35f, 1.08f);
        }

        private void Play(AudioClip clip, float vol, float pitch)
        {
            if (clip == null || source == null) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, vol);
        }

        private static AudioClip CreateHitClip(string name, float duration, float startHz, float endHz, float noiseMix, float gain)
        {
            int len = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Pow(1f - t, 2.8f);
                float hz = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * hz) / SampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (Random.value * 2f - 1f) * Mathf.Pow(1f - t, 5f);
                data[i] = Mathf.Clamp((tone * (1f - noiseMix * 0.5f) + noise * noiseMix) * env * gain, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateWhistleClip(string name, float duration)
        {
            int len = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(Mathf.Clamp01(t * 10f) * Mathf.PI * 0.5f) * Mathf.Clamp01((1f - t) * 8f);
                float trill = Mathf.Sin(t * Mathf.PI * 2f * 28f) * 180f;
                float hz = 2720f + trill;
                phase += (2f * Mathf.PI * hz) / SampleRate;
                data[i] = Mathf.Sin(phase) * env * 0.32f;
            }
            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCheerClip(string name, float duration)
        {
            int len = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[len];
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(t * Mathf.PI) * 0.35f;
                float raw = Random.value * 2f - 1f;
                prev = Mathf.Lerp(prev, raw, 0.14f); // Warm band-limited crowd roar
                data[i] = prev * env;
            }
            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
