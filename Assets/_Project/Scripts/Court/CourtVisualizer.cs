using UnityEngine;
using Volleyball3D.Core;

namespace Volleyball3D.Court
{
    /// <summary>
    /// Builds a greybox 3D indoor volleyball court (18m x 9m), lines, net, poles, antennas,
    /// and a floor landing indicator so you can playtest 6v6 immediately without external art assets.
    /// </summary>
    public class CourtVisualizer : MonoBehaviour
    {
        [Header("Colors")]
        [SerializeField] private Color courtColor = new Color(0.87f, 0.58f, 0.31f);
        [SerializeField] private Color surroundColor = new Color(0.16f, 0.39f, 0.62f);
        [SerializeField] private Color lineColor = Color.white;
        [SerializeField] private Color netColor = new Color(0.95f, 0.95f, 0.95f, 0.65f);
        [SerializeField] private Color antennaColor = new Color(0.90f, 0.20f, 0.20f);
        [SerializeField] private bool buildOnAwake = true;

        private void Awake()
        {
            if (buildOnAwake)
                BuildCourt();
        }

        [ContextMenu("Rebuild Greybox Court")]
        public void BuildCourt()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            // Outer apron
            CreateBox("SurroundFloor", new Vector3(0f, -0.06f, 0f), new Vector3(17f, 0.1f, 26f), surroundColor);
            // Main indoor court (18m x 9m)
            CreateBox("CourtFloor", new Vector3(0f, -0.04f, 0f),
                new Vector3(VolleyballConstants.CourtWidth, 0.08f, VolleyballConstants.CourtLength), courtColor);

            // Boundary lines
            const float lw = 0.06f;
            CreateBox("BaselineHome", new Vector3(0f, 0.005f, -VolleyballConstants.HalfCourtLength), new Vector3(VolleyballConstants.CourtWidth + lw, 0.01f, lw), lineColor);
            CreateBox("BaselineAway", new Vector3(0f, 0.005f, VolleyballConstants.HalfCourtLength), new Vector3(VolleyballConstants.CourtWidth + lw, 0.01f, lw), lineColor);
            CreateBox("SidelineLeft", new Vector3(-VolleyballConstants.HalfCourtWidth, 0.005f, 0f), new Vector3(lw, 0.01f, VolleyballConstants.CourtLength), lineColor);
            CreateBox("SidelineRight", new Vector3(VolleyballConstants.HalfCourtWidth, 0.005f, 0f), new Vector3(lw, 0.01f, VolleyballConstants.CourtLength), lineColor);
            CreateBox("CenterLine", new Vector3(0f, 0.005f, 0f), new Vector3(VolleyballConstants.CourtWidth, 0.01f, lw), lineColor);
            CreateBox("AttackLineHome", new Vector3(0f, 0.005f, -VolleyballConstants.AttackLineOffset), new Vector3(VolleyballConstants.CourtWidth, 0.01f, lw), lineColor);
            CreateBox("AttackLineAway", new Vector3(0f, 0.005f, VolleyballConstants.AttackLineOffset), new Vector3(VolleyballConstants.CourtWidth, 0.01f, lw), lineColor);

            // Net & poles
            float netTop = VolleyballConstants.MensNetHeight;
            float netBottom = VolleyballConstants.NetBottomHeight;
            float netHeight = netTop - netBottom;
            CreateBox("NetMesh", new Vector3(0f, netBottom + netHeight * 0.5f, 0f), new Vector3(VolleyballConstants.NetWidth, netHeight, 0.03f), netColor);
            CreateBox("NetTopTape", new Vector3(0f, netTop, 0f), new Vector3(VolleyballConstants.NetWidth, 0.07f, 0.05f), lineColor);
            CreateCylinder("PoleLeft", new Vector3(-VolleyballConstants.HalfCourtWidth - 0.55f, netTop * 0.5f + 0.1f, 0f), 0.08f, netTop + 0.2f, Color.gray);
            CreateCylinder("PoleRight", new Vector3(VolleyballConstants.HalfCourtWidth + 0.55f, netTop * 0.5f + 0.1f, 0f), 0.08f, netTop + 0.2f, Color.gray);

            // Antennas above sidelines
            float antH = netHeight + VolleyballConstants.AntennaHeightAboveNet;
            CreateCylinder("AntennaLeft", new Vector3(-VolleyballConstants.HalfCourtWidth, netBottom + antH * 0.5f, 0f), 0.015f, antH, antennaColor);
            CreateCylinder("AntennaRight", new Vector3(VolleyballConstants.HalfCourtWidth, netBottom + antH * 0.5f, 0f), 0.015f, antH, antennaColor);
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            DestroyImmediate(go.GetComponent<Collider>());
            ApplyColor(go, color);
            return go;
        }

        private GameObject CreateCylinder(string name, Vector3 pos, float radius, float height, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            DestroyImmediate(go.GetComponent<Collider>());
            ApplyColor(go, color);
            return go;
        }

        private static void ApplyColor(GameObject go, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = color };
            renderer.sharedMaterial = mat;
        }
    }
}
