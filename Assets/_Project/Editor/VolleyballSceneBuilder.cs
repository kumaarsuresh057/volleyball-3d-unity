#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Volleyball3D.AI;
using Volleyball3D.Audio;
using Volleyball3D.Ball;
using Volleyball3D.Core;
using Volleyball3D.Court;
using Volleyball3D.Input;
using Volleyball3D.Networking;
using Volleyball3D.Players;
using Volleyball3D.UI;

namespace Volleyball3D.Editor
{
    /// <summary>
    /// One-click greybox scene generator:
    /// Menu: Volleyball3D -> Build Greybox 6v6 Scene
    /// Spawns and wires the court, 12 capsule players, ball + landing marker, camera rig,
    /// match manager, AI, touch joystick/buttons, HUD, audio, and networking stubs.
    /// </summary>
    public static class VolleyballSceneBuilder
    {
        [MenuItem("Volleyball3D/Build 3D Stadium 6v6 Scene")]
        public static void BuildScene()
        {
            // 1. Indoor 3D Stadium (hardwood texture, woven net, bleachers, crowd, floodlights, LED boards)
            GameObject courtGo = new GameObject("StadiumArena");
            ArenaBuilder arena = courtGo.AddComponent<ArenaBuilder>();
            arena.BuildStadium();

            // 2. Match Manager & Bootstrap (created early so VFX/Audio/Players can subscribe)
            GameObject mgrGo = new GameObject("MatchManager");
            MatchStateManager matchManager = mgrGo.AddComponent<MatchStateManager>();
            NetcodeMatchAdapter netcode = mgrGo.AddComponent<NetcodeMatchAdapter>();
            mgrGo.AddComponent<RelayLobbyManager>();
            GameBootstrap bootstrap = mgrGo.AddComponent<GameBootstrap>();
            ProceduralSFXFactory sfx = mgrGo.AddComponent<ProceduralSFXFactory>();
            sfx.SetMatchManager(matchManager);

            // 3. Ball with panel texture, TrailRenderer, particle burst, hit-stop & Landing Marker
            GameObject landingGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            landingGo.name = "LandingMarker";
            landingGo.transform.localScale = new Vector3(0.95f, 0.01f, 0.95f);
            Object.DestroyImmediate(landingGo.GetComponent<Collider>());
            ApplyColor(landingGo, new Color(1f, 0.85f, 0.1f, 0.85f));

            GameObject ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballGo.name = "Volleyball";
            ballGo.transform.localScale = Vector3.one * (VolleyballConstants.BallRadius * 2f);
            Object.DestroyImmediate(ballGo.GetComponent<Collider>());
            VolleyballPhysics ballPhysics = ballGo.AddComponent<VolleyballPhysics>();
            SetField(ballPhysics, "landingMarker", landingGo.transform);
            BallVisualEffects ballVfx = ballGo.AddComponent<BallVisualEffects>();
            ballVfx.SetMatchManager(matchManager);

            // 4. Rosters (6 Home + 6 Away) with articulated 3D humanoid rigs
            Color homeBlue = new Color(0.14f, 0.45f, 0.95f);
            Color homeLibero = new Color(0.98f, 0.78f, 0.14f);
            Color awayRed = new Color(0.92f, 0.25f, 0.22f);
            Color awayLibero = new Color(0.15f, 0.85f, 0.82f);

            TeamRoster homeRoster = BuildRoster("HomeRoster", TeamSide.Home, matchManager, homeBlue, homeLibero);
            TeamRoster awayRoster = BuildRoster("AwayRoster", TeamSide.Away, matchManager, awayRed, awayLibero);

            SetField(matchManager, "ballPhysics", ballPhysics);
            SetField(matchManager, "homeRoster", homeRoster);
            SetField(matchManager, "awayRoster", awayRoster);
            SetField(netcode, "matchManager", matchManager);
            SetField(bootstrap, "matchManager", matchManager);
            SetField(bootstrap, "netcodeAdapter", netcode);

            // Auto Libero back-row swap controllers
            LiberoSwapController homeLiberoCtrl = homeRoster.gameObject.AddComponent<LiberoSwapController>();
            SetField(homeLiberoCtrl, "roster", homeRoster);
            SetField(homeLiberoCtrl, "matchManager", matchManager);
            homeLiberoCtrl.ConfigureColors(homeBlue, homeLibero);

            LiberoSwapController awayLiberoCtrl = awayRoster.gameObject.AddComponent<LiberoSwapController>();
            SetField(awayLiberoCtrl, "roster", awayRoster);
            SetField(awayLiberoCtrl, "matchManager", matchManager);
            awayLiberoCtrl.ConfigureColors(awayRed, awayLibero);

            // 5. AI Controllers (Home supports 5 AI teammates; Away runs 6 AI opponents)
            TeamAIController homeAI = BuildAI("HomeAI", TeamSide.Home, matchManager, ballPhysics, homeRoster);
            TeamAIController awayAI = BuildAI("AwayAI", TeamSide.Away, matchManager, ballPhysics, awayRoster);
            SetField(bootstrap, "awayAI", awayAI);
            _ = homeAI;

            // 6. Touch Controller + 3D Serve Aim Arc Preview
            GameObject inputGo = new GameObject("TouchInput");
            MobileTouchController touch = inputGo.AddComponent<MobileTouchController>();
            SetField(touch, "controlledTeam", TeamSide.Home);
            SetField(touch, "matchManager", matchManager);
            SetField(touch, "ballPhysics", ballPhysics);
            SetField(touch, "controlledRoster", homeRoster);

            GameObject arcGo = new GameObject("ServeAimArc");
            AimArcPreview arc = arcGo.AddComponent<AimArcPreview>();
            arc.Configure(matchManager, touch);

            // 7. Broadcast Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            BroadcastCameraRig camRig = cam.gameObject.GetComponent<BroadcastCameraRig>() ?? cam.gameObject.AddComponent<BroadcastCameraRig>();
            SetField(camRig, "ballPhysics", ballPhysics);
            SetField(camRig, "matchManager", matchManager);

            // 8. Canvas + Scoreboard HUD + Android Controls
            BuildUI(matchManager, touch);

            Selection.activeGameObject = mgrGo;
            Debug.Log("[VolleyballSceneBuilder] 3D Stadium 6v6 scene ready! Press Play and use WASD + Space + Left Shift (or on-screen touch controls).");
        }

        private static TeamRoster BuildRoster(string name, TeamSide side, MatchStateManager mgr, Color jerseyColor, Color liberoColor)
        {
            GameObject root = new GameObject(name);
            TeamRoster roster = root.AddComponent<TeamRoster>();
            SetField(roster, "teamSide", side);

            Color[] skinTones =
            {
                new Color(0.92f, 0.76f, 0.62f),
                new Color(0.84f, 0.64f, 0.48f),
                new Color(0.70f, 0.50f, 0.36f),
                new Color(0.55f, 0.38f, 0.27f)
            };

            var list = new List<PlayerController>(VolleyballConstants.PlayersPerTeam);
            for (int i = 0; i < VolleyballConstants.PlayersPerTeam; i++)
            {
                GameObject playerGo = new GameObject($"{side}_P{i + 1}");
                playerGo.transform.SetParent(root.transform, false);

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "ActiveIndicatorRing";
                ring.transform.SetParent(playerGo.transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                ring.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
                Object.DestroyImmediate(ring.GetComponent<Collider>());
                ApplyColor(ring, new Color(0.2f, 1f, 0.45f));
                ring.SetActive(false);

                PlayerController pc = playerGo.AddComponent<PlayerController>();
                SetField(pc, "activeIndicatorRing", ring);

                // Articulated 3D athlete rig (replaces greybox capsule)
                ArticulatedPlayerVisual visual = playerGo.AddComponent<ArticulatedPlayerVisual>();
                visual.Configure(mgr, jerseyColor, liberoColor, skinTones[i % skinTones.Length]);
                list.Add(pc);
            }

            SerializedObject so = new SerializedObject(roster);
            SerializedProperty prop = so.FindProperty("players");
            prop.ClearArray();
            for (int i = 0; i < list.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            roster.EnsureInitialized();
            roster.PlacePlayersInFormation(side == TeamSide.Home);
            return roster;
        }

        private static TeamAIController BuildAI(string name, TeamSide side, MatchStateManager mgr, VolleyballPhysics ball, TeamRoster roster)
        {
            GameObject go = new GameObject(name);
            TeamAIController ai = go.AddComponent<TeamAIController>();
            SetField(ai, "teamSide", side);
            SetField(ai, "matchManager", mgr);
            SetField(ai, "ballPhysics", ball);
            SetField(ai, "roster", roster);
            return ai;
        }

        private static void BuildUI(MatchStateManager mgr, MobileTouchController touch)
        {
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasGo = new GameObject("MatchCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Text homeScore = CreateLabel(canvasGo.transform, "HomeScore", "00", new Vector2(0.5f, 1f), new Vector2(-110f, -55f), 46, font, new Color(0.3f, 0.7f, 1f));
            Text awayScore = CreateLabel(canvasGo.transform, "AwayScore", "00", new Vector2(0.5f, 1f), new Vector2(110f, -55f), 46, font, new Color(1f, 0.4f, 0.35f));
            Text setsText = CreateLabel(canvasGo.transform, "SetsText", "SETS 0 - 0", new Vector2(0.5f, 1f), new Vector2(0f, -95f), 24, font, Color.white);
            Text serveText = CreateLabel(canvasGo.transform, "ServeText", "SERVE: HOME", new Vector2(0f, 1f), new Vector2(160f, -50f), 24, font, Color.yellow);
            Text touchText = CreateLabel(canvasGo.transform, "TouchText", "TOUCH 0/3", new Vector2(1f, 1f), new Vector2(-160f, -50f), 24, font, Color.white);
            Text callout = CreateLabel(canvasGo.transform, "CalloutText", "", new Vector2(0.5f, 0.78f), Vector2.zero, 42, font, Color.yellow);

            // Virtual Joystick (Bottom-Left)
            GameObject joyBg = CreatePanel(canvasGo.transform, "JoystickBG", new Vector2(0f, 0f), new Vector2(180f, 180f), new Vector2(220f, 220f), new Color(1f, 1f, 1f, 0.18f));
            GameObject joyHandle = CreatePanel(joyBg.transform, "JoystickHandle", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f), new Color(1f, 1f, 1f, 0.55f));
            VirtualJoystick joystick = joyBg.AddComponent<VirtualJoystick>();
            SetField(joystick, "background", joyBg.GetComponent<RectTransform>());
            SetField(joystick, "handle", joyHandle.GetComponent<RectTransform>());
            SetField(joystick, "touchController", touch);

            // Action & Jump Buttons (Bottom-Right)
            Button hitBtn = CreateButton(canvasGo.transform, "HitButton", "HIT", new Vector2(1f, 0f), new Vector2(-180f, 190f), new Vector2(170f, 170f), font, new Color(0.16f, 0.65f, 0.35f, 0.85f));
            hitBtn.onClick.AddListener(touch.OnActionButtonPressed);
            Button jumpBtn = CreateButton(canvasGo.transform, "JumpButton", "JUMP", new Vector2(1f, 0f), new Vector2(-360f, 150f), new Vector2(130f, 130f), font, new Color(0.18f, 0.45f, 0.88f, 0.85f));
            jumpBtn.onClick.AddListener(touch.OnJumpButtonPressed);

            MatchHUDController hud = canvasGo.AddComponent<MatchHUDController>();
            SetField(hud, "matchManager", mgr);
            SetField(hud, "homeScoreText", homeScore);
            SetField(hud, "awayScoreText", awayScore);
            SetField(hud, "setScoreText", setsText);
            SetField(hud, "serveIndicatorText", serveText);
            SetField(hud, "touchCounterText", touchText);
            SetField(hud, "calloutText", callout);
        }

        private static Text CreateLabel(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, int size, Font font, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(460f, 80f);
            Text t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            return t;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Font font, Color color)
        {
            GameObject go = CreatePanel(parent, name, anchor, pos, size, color);
            Button btn = go.AddComponent<Button>();
            CreateLabel(go.transform, "Label", label, new Vector2(0.5f, 0.5f), Vector2.zero, 30, font, Color.white);
            return btn;
        }

        private static void ApplyColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            Shader s = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
            r.sharedMaterial = new Material(s) { color = color };
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null) return;
            if (value is Object obj) prop.objectReferenceValue = obj;
            else if (value is int i) prop.intValue = i;
            else if (value is System.Enum e) prop.enumValueIndex = System.Convert.ToInt32(e);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
