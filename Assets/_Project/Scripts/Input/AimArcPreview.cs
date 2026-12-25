using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;
using Volleyball3D.Players;

namespace Volleyball3D.Input
{
    /// <summary>
    /// Renders a live 3D dotted parabola arc during PreServe showing where your aimed serve
    /// will travel over the net and land on the opponent's court.
    /// </summary>
    public class AimArcPreview : MonoBehaviour
    {
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private MobileTouchController touchController;
        [SerializeField] private TeamSide controlledTeam = TeamSide.Home;
        [SerializeField] private int dotCount = 14;

        private Transform[] dots;

        public void Configure(MatchStateManager mgr, MobileTouchController touch)
        {
            matchManager = mgr;
            touchController = touch;
        }

        private void Awake()
        {
            dots = new Transform[dotCount];
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            Material mat = new Material(s) { color = new Color(1f, 0.90f, 0.25f, 0.85f) };
            for (int i = 0; i < dotCount; i++)
            {
                GameObject d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                d.name = $"ArcDot_{i}";
                d.transform.SetParent(transform, false);
                d.transform.localScale = Vector3.one * Mathf.Lerp(0.14f, 0.08f, i / (float)dotCount);
                DestroyImmediate(d.GetComponent<Collider>());
                d.GetComponent<Renderer>().sharedMaterial = mat;
                d.SetActive(false);
                dots[i] = d.transform;
            }
        }

        private void LateUpdate()
        {
            bool show = matchManager != null
                     && touchController != null
                     && matchManager.Phase == MatchPhase.PreServe
                     && matchManager.ServingTeam == controlledTeam
                     && touchController.ActivePlayer != null;

            if (!show)
            {
                for (int i = 0; i < dots.Length; i++) dots[i].gameObject.SetActive(false);
                return;
            }

            PlayerController server = touchController.ActivePlayer;
            Vector2 joy = touchController.JoystickInput;
            float oppZSign = controlledTeam == TeamSide.Home ? 1f : -1f;
            Vector3 start = server.transform.position + Vector3.up * 2.2f;
            float aimX = Mathf.Clamp(joy.x * 3.8f, -4.0f, 4.0f);
            float depth = Mathf.Lerp(5.8f, 8.2f, Mathf.Clamp01(joy.y * 0.5f + 0.5f));
            Vector3 target = new Vector3(aimX, 0.2f, oppZSign * depth);
            float flightTime = 0.95f;
            Vector3 vel = VolleyballPhysics.SolveArcVelocity(start, target, flightTime);

            for (int i = 0; i < dots.Length; i++)
            {
                float t = (i + 1) / (float)(dots.Length + 1) * flightTime;
                Vector3 pos = start + vel * t + Vector3.up * (0.5f * VolleyballConstants.Gravity * t * t);
                pos.y = Mathf.Max(0.08f, pos.y);
                dots[i].position = pos;
                dots[i].gameObject.SetActive(true);
            }
        }
    }
}
