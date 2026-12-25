using System.Collections;
using UnityEngine;
using Volleyball3D.Core;

namespace Volleyball3D.Ball
{
    /// <summary>
    /// Upgrades the volleyball sphere with:
    /// - Procedural blue/yellow/cream volleyball panel texture
    /// - Glowing TrailRenderer ribbon (white -> gold on Spike -> cyan on Block)
    /// - ParticleSystem impact bursts
    /// - Micro hit-stop slow-motion (0.045s) on hard spikes for juicy mobile feel
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class BallVisualEffects : MonoBehaviour
    {
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private bool enableHitStop = true;

        private TrailRenderer trail;
        private ParticleSystem burst;
        private Coroutine hitStopRoutine;

        public void SetMatchManager(MatchStateManager mgr) => matchManager = mgr;

        private void Awake()
        {
            ApplyVolleyballTexture();
            SetupTrail();
            SetupParticles();
        }

        private void OnEnable()
        {
            if (matchManager != null)
                matchManager.OnValidContact += HandleContact;
        }

        private void OnDisable()
        {
            if (matchManager != null)
                matchManager.OnValidContact -= HandleContact;
            Time.timeScale = 1f;
        }

        private void ApplyVolleyballTexture()
        {
            int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float wave = Mathf.Sin(u * Mathf.PI * 6f + v * 3.5f);
                    bool seam = Mathf.Abs(wave) < 0.08f || Mathf.Abs(Mathf.Sin(v * Mathf.PI * 3f)) < 0.05f;
                    Color c;
                    if (seam) c = new Color(0.10f, 0.14f, 0.24f);
                    else if (wave > 0.35f) c = new Color(0.98f, 0.80f, 0.10f);  // yellow panel
                    else if (wave < -0.35f) c = new Color(0.10f, 0.38f, 0.88f); // blue panel
                    else c = new Color(0.99f, 0.97f, 0.90f);                    // cream panel
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            var r = GetComponent<Renderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s) { mainTexture = tex };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.45f);
            r.sharedMaterial = m;
        }

        private void SetupTrail()
        {
            trail = GetComponent<TrailRenderer>() ?? gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.32f;
            trail.startWidth = 0.19f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.05f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            trail.material = new Material(s);
            SetTrailColor(new Color(1f, 0.98f, 0.86f, 0.72f));
        }

        private void SetupParticles()
        {
            GameObject psGo = new GameObject("ImpactBurst");
            psGo.transform.SetParent(transform, false);
            burst = psGo.AddComponent<ParticleSystem>();
            var main = burst.main;
            main.playOnAwake = false;
            main.startLifetime = 0.32f;
            main.startSpeed = 4.2f;
            main.startSize = 0.12f;
            main.maxParticles = 32;
            var emission = burst.emission;
            emission.enabled = false;
            var shape = burst.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;
            var psr = psGo.GetComponent<ParticleSystemRenderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            psr.sharedMaterial = new Material(s);
        }

        private void HandleContact(BallContactEvent contact)
        {
            switch (contact.TouchType)
            {
                case TouchType.Spike:
                    SetTrailColor(new Color(1f, 0.82f, 0.12f, 0.95f));
                    EmitBurst(new Color(1f, 0.85f, 0.2f), 16);
                    if (enableHitStop) TriggerHitStop(0.045f);
                    break;
                case TouchType.Serve:
                    SetTrailColor(new Color(1f, 0.55f, 0.18f, 0.9f));
                    EmitBurst(new Color(1f, 0.72f, 0.3f), 10);
                    break;
                case TouchType.Block:
                    SetTrailColor(new Color(0.22f, 0.78f, 1f, 0.95f));
                    EmitBurst(new Color(0.30f, 0.84f, 1f), 14);
                    if (enableHitStop) TriggerHitStop(0.035f);
                    break;
                default:
                    SetTrailColor(new Color(1f, 0.98f, 0.86f, 0.65f));
                    break;
            }
        }

        private void SetTrailColor(Color startColor)
        {
            if (trail == null) return;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startColor, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(startColor.a, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = grad;
        }

        private void EmitBurst(Color color, int count)
        {
            if (burst == null) return;
            var main = burst.main;
            main.startColor = color;
            burst.Emit(count);
        }

        private void TriggerHitStop(float seconds)
        {
            if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
            hitStopRoutine = StartCoroutine(HitStopCoroutine(seconds));
        }

        private IEnumerator HitStopCoroutine(float seconds)
        {
            Time.timeScale = 0.22f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
            hitStopRoutine = null;
        }
    }
}
