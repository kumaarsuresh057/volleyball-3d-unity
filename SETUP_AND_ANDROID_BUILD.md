# Unity 6v6 3D Volleyball — Setup & Android Build Guide

## 1. Create the Unity Project & Import Scripts
1. Open **Unity Hub** → install **Unity 6 LTS** (or `2022.3 LTS`) with modules:
   - **Android Build Support**
   - **Android SDK & NDK Tools**
   - **OpenJDK**
2. Create a new project using the **3D (URP)** template named `Volleyball3D`.
3. Copy the entire `Assets/_Project/` folder from this directory into your Unity project's `Assets/` folder.

## 2. Assemble Your First Playable 6v6 Greybox Scene (One Click!)
1. Open a new empty scene in Unity.
2. Click the top menu: **`Volleyball3D → Build Greybox 6v6 Scene`**.
   - `VolleyballSceneBuilder.cs` automatically creates and wires the 18m × 9m court, net, poles, antennas, ball + landing marker, 12 capsule players (6 Home + 6 Away) with active rings, `BroadcastCameraRig`, `MatchStateManager`, `HomeAI` & `AwayAI`, `MatchAudioController`, `NetcodeMatchAdapter`, `RelayLobbyManager`, `MatchHUDController`, `VirtualJoystick`, and `HIT`/`JUMP` buttons.
3. Press **Play** and test immediately with **WASD / Arrow keys**, **Space** (Serve/Bump/Set/Spike), and **Left Shift** (Jump) — or drag/tap the on-screen Android controls.

*(Manual wiring notes if customizing prefabs later: keep `HomeRoster` & `AwayRoster` on `MatchStateManager`, `LandingMarker` on `VolleyballPhysics`, and `BroadcastCameraRig` on `Main Camera`.)*

## 3. Enable Realtime Multiplayer (Unity Netcode + Relay)
1. In Unity: **Window → Package Manager → Add package by name:**
   - `com.unity.netcode.gameobjects`
   - `com.unity.services.relay`
   - `com.unity.services.lobby`
   - `com.unity.services.authentication`
2. Go to **Project Settings → Player → Android → Script Compilation → Scripting Define Symbols** and add:
   ```
   UNITY_NETCODE
   ```
3. Attach `NetcodeMatchAdapter` + `NetworkObject` to your `MatchManager` object and wire it into `GameBootstrap`.
4. Recommended online rollout:
   - **Phase 1:** `1v1` Human vs Human (each controls 1 active player + 5 AI teammates on their side).
   - **Phase 2:** `2v2` / `3v3` co-op rooms.
   - **Phase 3:** Full `6v6` custom rooms (note: use dedicated servers or Photon Fusion 2 for competitive ranked 6v6).

## 4. Recommended Android Build Settings (Google Play Ready)
- **File → Build Settings → Android → Switch Platform**
- **Orientation:** Landscape Left / Auto-Rotation (Landscape only)
- **Texture Compression:** `ASTC`
- **Player Settings → Other Settings:**
  - `Scripting Backend`: **IL2CPP**
  - `Target Architectures`: **ARM64** (uncheck ARMv7 for smaller builds unless needed for old 32-bit devices)
  - `Minimum API Level`: **Android 7.0 (API 24)** or higher
  - `Target API Level`: **Highest Installed / Google Play required API**
  - `Graphics APIs`: **Vulkan** (first), **OpenGLES3** (fallback)
- **Build:** Check **Build App Bundle (Google Play)** to produce a `.aab` file.

## 5. Firebase Integration (Optional Backend)
Add the Firebase Unity SDK (`FirebaseAuth`, `FirebaseFirestore`) for:
- Anonymous + Google Sign-In
- Player profiles, MMR trophies, and win/loss history
- Leaderboards and unlocked jerseys/balls/courts
