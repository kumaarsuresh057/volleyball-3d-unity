using UnityEngine;
using Volleyball3D.Core;

namespace Volleyball3D.Court
{
    /// <summary>
    /// Procedural indoor 3D volleyball stadium built with URP-ready materials and generated textures:
    /// - Polished maple hardwood planks court (18m x 9m) + deep-blue Taraflex outer apron
    /// - Crisp boundary, center, and 3m attack lines
    /// - Woven transparent net mesh texture, top/bottom tape, poles, padded guards, antennas
    /// - 3-tier arena bleachers/stands, stadium floodlights, referee stand, scoreboard screen, and benches
    /// </summary>
    public class ArenaBuilder : MonoBehaviour
    {
        [SerializeField] private bool buildOnAwake = true;

        private void Awake()
        {
            if (buildOnAwake)
                BuildStadium();
        }

        [ContextMenu("Rebuild 3D Indoor Arena")]
        public void BuildStadium()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            // Materials & procedural textures
            Texture2D woodTex = CreateHardwoodTexture(512, 512);
            Material woodMat = MakeLitMaterial(new Color(0.95f, 0.78f, 0.56f), 0.58f, 0.08f, woodTex, new Vector2(3f, 6f));
            Material apronMat = MakeLitMaterial(new Color(0.11f, 0.34f, 0.58f), 0.38f, 0.04f);
            Material lineMat = MakeLitMaterial(Color.white, 0.25f, 0f);
            Material darkMat = MakeLitMaterial(new Color(0.08f, 0.11f, 0.17f), 0.2f, 0.1f);
            Material standMat = MakeLitMaterial(new Color(0.13f, 0.18f, 0.27f), 0.15f, 0f);
            Material seatMat = MakeLitMaterial(new Color(0.19f, 0.29f, 0.44f), 0.25f, 0f);
            Material lightMat = MakeEmissiveMaterial(new Color(1f, 0.98f, 0.92f), 2.4f);
            Material ledBlueMat = MakeEmissiveMaterial(new Color(0.15f, 0.55f, 1f), 1.4f);
            Material ledRedMat = MakeEmissiveMaterial(new Color(1f, 0.24f, 0.22f), 1.4f);
            Material antennaMat = MakeLitMaterial(new Color(0.95f, 0.18f, 0.16f), 0.3f, 0f);
            Material padMat = MakeLitMaterial(new Color(0.10f, 0.26f, 0.52f), 0.3f, 0f);

            // 1. Arena subfloor & blue Taraflex apron
            Box("ArenaFloor", new Vector3(0f, -0.10f, 0f), new Vector3(36f, 0.12f, 44f), darkMat);
            Box("TaraflexApron", new Vector3(0f, -0.05f, 0f), new Vector3(17.5f, 0.08f, 27f), apronMat);

            // 2. Official 18m x 9m hardwood court
            Box("HardwoodCourt", new Vector3(0f, -0.015f, 0f),
                new Vector3(VolleyballConstants.CourtWidth, 0.03f, VolleyballConstants.CourtLength), woodMat);

            // 3. Painted court lines
            const float lw = 0.065f;
            Box("BaselineHome", new Vector3(0f, 0.006f, -VolleyballConstants.HalfCourtLength), new Vector3(VolleyballConstants.CourtWidth + lw, 0.01f, lw), lineMat);
            Box("BaselineAway", new Vector3(0f, 0.006f, VolleyballConstants.HalfCourtLength), new Vector3(VolleyballConstants.CourtWidth + lw, 0.01f, lw), lineMat);
            Box("SidelineLeft", new Vector3(-VolleyballConstants.HalfCourtWidth, 0.006f, 0f), new Vector3(lw, 0.01f, VolleyballConstants.CourtLength), lineMat);
            Box("SidelineRight", new Vector3(VolleyballConstants.HalfCourtWidth, 0.006f, 0f), new Vector3(lw, 0.01f, VolleyballConstants.CourtLength), lineMat);
            Box("CenterLine", new Vector3(0f, 0.006f, 0f), new Vector3(VolleyballConstants.CourtWidth, 0.01f, lw), lineMat);
            Box("AttackLineHome", new Vector3(0f, 0.006f, -VolleyballConstants.AttackLineOffset), new Vector3(VolleyballConstants.CourtWidth, 0.01f, lw), lineMat);
            Box("AttackLineAway", new Vector3(0f, 0.006f, VolleyballConstants.AttackLineOffset), new Vector3(VolleyballConstants.CourtWidth, 0.01f, lw), lineMat);

            // 4. Net with woven grid texture, top/bottom tape, padded poles & antennas
            float netTop = VolleyballConstants.MensNetHeight;
            float netBottom = VolleyballConstants.NetBottomHeight;
            float netH = netTop - netBottom;
            Material netMat = MakeNetMaterial();
            GameObject netMesh = Box("NetMesh", new Vector3(0f, netBottom + netH * 0.5f, 0f),
                new Vector3(VolleyballConstants.NetWidth, netH, 0.025f), netMat);
            netMesh.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Box("NetTopTape", new Vector3(0f, netTop, 0f), new Vector3(VolleyballConstants.NetWidth, 0.08f, 0.055f), lineMat);
            Box("NetBottomTape", new Vector3(0f, netBottom, 0f), new Vector3(VolleyballConstants.NetWidth, 0.055f, 0.045f), lineMat);

            Cyl("PoleLeft", new Vector3(-VolleyballConstants.HalfCourtWidth - 0.65f, netTop * 0.5f + 0.15f, 0f), 0.08f, netTop + 0.3f, lineMat);
            Cyl("PoleRight", new Vector3(VolleyballConstants.HalfCourtWidth + 0.65f, netTop * 0.5f + 0.15f, 0f), 0.08f, netTop + 0.3f, lineMat);
            Cyl("PadLeft", new Vector3(-VolleyballConstants.HalfCourtWidth - 0.65f, 0.9f, 0f), 0.14f, 1.8f, padMat);
            Cyl("PadRight", new Vector3(VolleyballConstants.HalfCourtWidth + 0.65f, 0.9f, 0f), 0.14f, 1.8f, padMat);

            float antH = netH + VolleyballConstants.AntennaHeightAboveNet;
            Cyl("AntennaLeft", new Vector3(-VolleyballConstants.HalfCourtWidth, netBottom + antH * 0.5f, 0f), 0.016f, antH, antennaMat);
            Cyl("AntennaRight", new Vector3(VolleyballConstants.HalfCourtWidth, netBottom + antH * 0.5f, 0f), 0.016f, antH, antennaMat);

            // Referee stand (right pole)
            Box("RefStandBase", new Vector3(VolleyballConstants.HalfCourtWidth + 1.25f, 0.65f, 0f), new Vector3(0.65f, 1.3f, 0.7f), standMat);
            Box("RefStandPlatform", new Vector3(VolleyballConstants.HalfCourtWidth + 1.25f, 1.32f, 0f), new Vector3(0.75f, 0.08f, 0.8f), lineMat);

            // 5. Perimeter LED boards
            Box("LedBoardHome", new Vector3(0f, 0.45f, -13.2f), new Vector3(17.5f, 0.85f, 0.2f), ledBlueMat);
            Box("LedBoardAway", new Vector3(0f, 0.45f, 13.2f), new Vector3(17.5f, 0.85f, 0.2f), ledRedMat);
            Box("LedBoardLeft", new Vector3(-9.0f, 0.45f, 0f), new Vector3(0.2f, 0.85f, 26.2f), ledBlueMat);
            Box("LedBoardRight", new Vector3(9.0f, 0.45f, 0f), new Vector3(0.2f, 0.85f, 26.2f), ledRedMat);

            // 6. 3-tier bleachers around far end and sidelines + stylized crowd silhouettes
            BuildBleacherSide("StandAway", new Vector3(0f, 0f, 14.5f), 20f, 1f, standMat, seatMat, true);
            BuildBleacherSide("StandLeft", new Vector3(-10.5f, 0f, 0f), 26f, -1f, standMat, seatMat, false);
            BuildBleacherSide("StandRight", new Vector3(10.5f, 0f, 0f), 26f, 1f, standMat, seatMat, false);

            // 7. Arena scoreboard backdrop & suspended floodlight rig
            Box("ScoreboardFrame", new Vector3(0f, 5.4f, 19.2f), new Vector3(9.5f, 2.8f, 0.45f), darkMat);
            Box("ScoreboardScreen", new Vector3(0f, 5.4f, 18.92f), new Vector3(8.8f, 2.2f, 0.1f), ledBlueMat);

            Box("LightBarLeft", new Vector3(-5.8f, 9.8f, 0f), new Vector3(0.35f, 0.25f, 18f), lightMat);
            Box("LightBarRight", new Vector3(5.8f, 9.8f, 0f), new Vector3(0.35f, 0.25f, 18f), lightMat);

            // Key directional stadium light (creates rich depth & crisp contact shadows)
            if (FindObjectOfType<Light>() == null)
            {
                GameObject sun = new GameObject("StadiumKeyLight");
                sun.transform.SetParent(transform, false);
                sun.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
                Light l = sun.AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = new Color(1f, 0.96f, 0.90f);
                l.intensity = 1.35f;
                l.shadows = LightShadows.Soft;
            }
        }

        private void BuildBleacherSide(string name, Vector3 origin, float span, float outDir, Material frameMat, Material seatMat, bool alongX)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(transform, false);
            for (int tier = 0; tier < 3; tier++)
            {
                float h = 1.0f + tier * 1.1f;
                float dist = tier * 1.45f;
                Vector3 pos = alongX
                    ? origin + new Vector3(0f, h * 0.5f, outDir * dist)
                    : origin + new Vector3(outDir * dist, h * 0.5f, 0f);
                Vector3 scale = alongX
                    ? new Vector3(span, h, 1.35f)
                    : new Vector3(1.35f, h, span);
                Box($"Tier_{tier}", pos, scale, tier % 2 == 0 ? seatMat : frameMat, group.transform);

                // Stylized crowd color blocks so the stadium feels alive
                int spectators = Mathf.FloorToInt(span / 1.55f);
                for (int s = 0; s < spectators; s++)
                {
                    if ((s + tier) % 3 == 0) continue; // natural seating gaps
                    float offset = -span * 0.45f + s * (span * 0.9f / Mathf.Max(1, spectators - 1));
                    Vector3 pPos = alongX
                        ? new Vector3(offset, h + 0.45f, origin.z + outDir * dist)
                        : new Vector3(origin.x + outDir * dist, h + 0.45f, offset);
                    Color shirt = Color.HSVToRGB(((s * 0.17f + tier * 0.31f) % 1f), 0.52f, 0.72f);
                    Box($"Fan_{tier}_{s}", pPos, new Vector3(0.45f, 0.78f, 0.35f), MakeLitMaterial(shirt, 0.2f, 0f), group.transform);
                }
            }
        }

        private GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private GameObject Cyl(string name, Vector3 pos, float radius, float height, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Texture2D CreateHardwoodTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            const int plankRows = 16;
            int rowH = h / plankRows;
            for (int y = 0; y < h; y++)
            {
                int row = y / rowH;
                bool seamH = (y % rowH) == 0;
                float rowShift = (row * 73) % w;
                for (int x = 0; x < w; x++)
                {
                    bool seamV = ((int)(x + rowShift) % 128) == 0;
                    float grain = Mathf.PerlinNoise(x * 0.04f, y * 0.25f) * 0.14f;
                    float tone = ((row * 37) % 10) * 0.014f;
                    Color c = new Color(0.84f + grain - tone, 0.61f + grain * 0.8f - tone, 0.34f + grain * 0.5f - tone);
                    if (seamH || seamV) c *= 0.72f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private static Material MakeNetMaterial()
        {
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool cord = (x % 8 < 1) || (y % 8 < 1);
                    tex.SetPixel(x, y, cord ? new Color(0.95f, 0.95f, 0.95f, 0.82f) : new Color(0f, 0f, 0f, 0.06f));
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();

            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent") ?? Shader.Find("Standard");
            Material m = new Material(s);
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(18f, 2.2f);
            m.color = new Color(1f, 1f, 1f, 0.65f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // URP Transparent
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            m.renderQueue = 3000;
            return m;
        }

        private static Material MakeLitMaterial(Color color, float smoothness, float metallic, Texture2D tex = null, Vector2? tiling = null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
            Material m = new Material(s) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (tex != null)
            {
                m.mainTexture = tex;
                if (tiling.HasValue) m.mainTextureScale = tiling.Value;
            }
            return m;
        }

        private static Material MakeEmissiveMaterial(Color color, float intensity)
        {
            Material m = MakeLitMaterial(color, 0.2f, 0f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * intensity);
            return m;
        }
    }
}
