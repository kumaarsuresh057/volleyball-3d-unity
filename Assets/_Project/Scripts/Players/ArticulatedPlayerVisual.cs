using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.Players
{
    /// <summary>
    /// Builds a stylized articulated 3D human athlete rig (head, hair/headband, torso jersey,
    /// shorts, pivoted upper/forearms, legs, knee pads, sneakers) with procedural animations:
    /// idle crouch, sprint stride, jump tuck, bump platform, overhead set, spike whip,
    /// two-hand block wall, diving sprawl, and celebrate pump.
    /// Automatically swaps jersey color when LiberoSwapController changes the player's role!
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class ArticulatedPlayerVisual : MonoBehaviour
    {
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private Color jerseyColor = new Color(0.14f, 0.45f, 0.95f);
        [SerializeField] private Color liberoColor = new Color(0.98f, 0.78f, 0.14f);
        [SerializeField] private Color shortsColor = new Color(0.10f, 0.14f, 0.22f);
        [SerializeField] private Color skinColor = new Color(0.86f, 0.66f, 0.50f);

        private PlayerController controller;
        private Transform visualRoot, torso, headPivot;
        private Transform leftArmPivot, rightArmPivot, leftLegPivot, rightLegPivot;
        private Material jerseyMat;

        private Vector3 lastPos;
        private float animTime;
        private float actionTimer;
        private TouchType activeAction = TouchType.None;
        private bool celebrating;

        public void Configure(MatchStateManager mgr, Color teamJersey, Color teamLibero, Color skin)
        {
            matchManager = mgr;
            jerseyColor = teamJersey;
            liberoColor = teamLibero;
            skinColor = skin;
            if (jerseyMat != null)
            {
                Color c = controller != null && controller.Role == PlayerRole.Libero ? liberoColor : jerseyColor;
                SetMatColor(jerseyMat, c);
            }
        }

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            BuildRig();
            lastPos = transform.position;
        }

        private void OnEnable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact += HandleContact;
            matchManager.OnPointScored += HandlePointScored;
        }

        private void OnDisable()
        {
            if (matchManager == null) return;
            matchManager.OnValidContact -= HandleContact;
            matchManager.OnPointScored -= HandlePointScored;
        }

        private void BuildRig()
        {
            // Clear any old placeholder rig
            Transform existing = transform.Find("ArticulatedBody");
            if (existing != null) DestroyImmediate(existing.gameObject);

            visualRoot = new GameObject("ArticulatedBody").transform;
            visualRoot.SetParent(transform, false);

            jerseyMat = MakeMat(jerseyColor, 0.25f);
            Material shortsMat = MakeMat(shortsColor, 0.2f);
            Material skinMat = MakeMat(skinColor, 0.35f);
            Material shoeMat = MakeMat(Color.white, 0.4f);
            Material padMat = MakeMat(new Color(0.12f, 0.12f, 0.14f), 0.15f);
            Material hairMat = MakeMat(new Color(0.14f, 0.10f, 0.08f), 0.2f);

            // Legs pivoted at hip (Y = 0.88m)
            leftLegPivot = CreateLeg("LeftLeg", new Vector3(-0.12f, 0.88f, 0f), shortsMat, skinMat, padMat, shoeMat);
            rightLegPivot = CreateLeg("RightLeg", new Vector3(0.12f, 0.88f, 0f), shortsMat, skinMat, padMat, shoeMat);

            // Torso / Jersey / Shorts
            torso = new GameObject("Torso").transform;
            torso.SetParent(visualRoot, false);
            torso.localPosition = new Vector3(0f, 1.18f, 0f);
            Part("Jersey", PrimitiveType.Cube, torso, new Vector3(0f, 0.06f, 0f), new Vector3(0.42f, 0.50f, 0.24f), jerseyMat);
            Part("Shorts", PrimitiveType.Cube, torso, new Vector3(0f, -0.24f, 0f), new Vector3(0.40f, 0.22f, 0.23f), shortsMat);

            // Head & Hair
            headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(torso, false);
            headPivot.localPosition = new Vector3(0f, 0.44f, 0f);
            Part("Neck", PrimitiveType.Cylinder, headPivot, new Vector3(0f, -0.07f, 0f), new Vector3(0.12f, 0.07f, 0.12f), skinMat);
            Part("Head", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.07f, 0f), new Vector3(0.24f, 0.26f, 0.24f), skinMat);
            Part("Hair", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.13f, -0.02f), new Vector3(0.25f, 0.16f, 0.24f), hairMat);

            // Arms pivoted at shoulders
            leftArmPivot = CreateArm("LeftArm", new Vector3(-0.27f, 0.24f, 0f), jerseyMat, skinMat);
            rightArmPivot = CreateArm("RightArm", new Vector3(0.27f, 0.24f, 0f), jerseyMat, skinMat);
        }

        private Transform CreateLeg(string name, Vector3 hipPos, Material shortsMat, Material skinMat, Material padMat, Material shoeMat)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(visualRoot, false);
            pivot.localPosition = hipPos;
            Part("Thigh", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.22f, 0f), new Vector3(0.15f, 0.22f, 0.15f), shortsMat);
            Part("Shin", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.58f, 0f), new Vector3(0.12f, 0.24f, 0.12f), skinMat);
            Part("KneePad", PrimitiveType.Sphere, pivot, new Vector3(0f, -0.42f, 0.05f), new Vector3(0.13f, 0.12f, 0.10f), padMat);
            Part("Shoe", PrimitiveType.Cube, pivot, new Vector3(0f, -0.82f, 0.06f), new Vector3(0.14f, 0.10f, 0.28f), shoeMat);
            return pivot;
        }

        private Transform CreateArm(string name, Vector3 shoulderPos, Material jerseyMat, Material skinMat)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(torso, false);
            pivot.localPosition = shoulderPos;
            Part("Sleeve", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.10f, 0f), new Vector3(0.12f, 0.12f, 0.12f), jerseyMat);
            Part("Forearm", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.34f, 0f), new Vector3(0.095f, 0.22f, 0.095f), skinMat);
            Part("Hand", PrimitiveType.Sphere, pivot, new Vector3(0f, -0.56f, 0f), new Vector3(0.10f, 0.12f, 0.09f), skinMat);
            return pivot;
        }

        private void HandleContact(BallContactEvent contact)
        {
            if (controller == null || contact.PlayerId != controller.PlayerId) return;
            activeAction = contact.TouchType;
            actionTimer = 0.42f;
            celebrating = false;
        }

        private void HandlePointScored(TeamSide winner, FaultReason reason)
        {
            if (controller == null) return;
            celebrating = winner == controller.Team;
            actionTimer = 1.35f;
            activeAction = TouchType.None;
        }

        private void Update()
        {
            if (visualRoot == null || controller == null) return;

            // Auto-sync jersey color with Libero swaps
            SetMatColor(jerseyMat, controller.Role == PlayerRole.Libero ? liberoColor : jerseyColor);

            Vector3 delta = transform.position - lastPos;
            delta.y = 0f;
            float speed = Time.deltaTime > 0.0001f ? delta.magnitude / Time.deltaTime : 0f;
            lastPos = transform.position;

            float moveNorm = Mathf.Clamp01(speed / Mathf.Max(0.1f, controller.Stats.MoveSpeed));
            animTime += Time.deltaTime * (1.8f + moveNorm * 10.5f);

            // Face movement direction when sprinting, otherwise face the net
            float netZ = controller.Team == TeamSide.Home ? 1f : -1f;
            Vector3 desiredLook = speed > 0.6f ? delta.normalized : new Vector3(0f, 0f, netZ);
            visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, Quaternion.LookRotation(desiredLook, Vector3.up), Time.deltaTime * 10f);

            if (actionTimer > 0f) actionTimer -= Time.deltaTime;

            // Default athletic locomotion pose
            float legSwing = Mathf.Sin(animTime) * moveNorm * 38f;
            float armSwing = -legSwing * 0.85f;
            float crouch = controller.IsFrontRow ? 0.0f : -0.06f * (1f - moveNorm);

            float lArmX = armSwing, rArmX = -armSwing;
            float lArmZ = 14f, rArmZ = -14f;
            float torsoTilt = moveNorm * 14f;
            float lLegX = legSwing, rLegX = -legSwing;

            if (!controller.IsGrounded)
            {
                lLegX = 22f; rLegX = -16f;
                lArmX = -145f; rArmX = -145f;
                torsoTilt = -8f;
            }
            else if (controller.IsFrontRow && moveNorm < 0.25f)
            {
                lArmX = -75f; rArmX = -75f; // Ready hands near net
            }

            // Override with expressive volleyball hit pose
            if (actionTimer > 0f)
            {
                if (celebrating)
                {
                    float bounce = Mathf.Abs(Mathf.Sin(animTime * 2f)) * 20f;
                    lArmX = -165f + bounce; rArmX = -165f + bounce;
                    lArmZ = -15f; rArmZ = 15f;
                }
                else
                {
                    switch (activeAction)
                    {
                        case TouchType.Spike:
                        case TouchType.Serve:
                            lArmX = -135f; rArmX = Mathf.Lerp(-215f, -45f, 1f - actionTimer / 0.42f);
                            torsoTilt = 22f;
                            break;
                        case TouchType.Bump:
                            lArmX = -52f; rArmX = -52f; lArmZ = -18f; rArmZ = 18f; torsoTilt = 28f;
                            break;
                        case TouchType.Set:
                            lArmX = -138f; rArmX = -138f; lArmZ = -12f; rArmZ = 12f; torsoTilt = -10f;
                            break;
                        case TouchType.Block:
                            lArmX = -175f; rArmX = -175f; lArmZ = -6f; rArmZ = 6f; torsoTilt = 0f;
                            break;
                        case TouchType.Dive:
                            torsoTilt = 68f; lArmX = -150f; rArmX = -150f; lLegX = -45f; rLegX = -35f;
                            break;
                    }
                }
            }

            torso.localPosition = Vector3.Lerp(torso.localPosition, new Vector3(0f, 1.18f + crouch, 0f), Time.deltaTime * 14f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(torsoTilt, 0f, 0f), Time.deltaTime * 18f);
            leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.Euler(lArmX, 0f, lArmZ), Time.deltaTime * 22f);
            rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(rArmX, 0f, rArmZ), Time.deltaTime * 22f);
            leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.Euler(lLegX, 0f, 0f), Time.deltaTime * 18f);
            rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.Euler(rLegX, 0f, 0f), Time.deltaTime * 18f);
        }

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material MakeMat(Color color, float smoothness)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            SetMatColor(m, color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static void SetMatColor(Material m, Color color)
        {
            if (m == null) return;
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        }
    }
}
