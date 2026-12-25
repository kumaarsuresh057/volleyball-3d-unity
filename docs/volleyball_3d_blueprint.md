# Volleyball 3D (6v6) — Technical Blueprint & Design Doc

**Specs:** 3D View • 6v6 Indoor Volleyball • Unity (URP) • Offline AI + Realtime Multiplayer • Android

---

## 1. Recommended Tech Stack

| Layer | Recommended Choice | Why |
| :--- | :--- | :--- |
| **Engine** | **Unity 6 LTS** (or 2022.3 LTS) | Stable Android IL2CPP toolchain, URP mobile performance |
| **Rendering** | **Universal Render Pipeline (URP)** | Smooth 60 FPS on mid-range Android with 12 animated players |
| **Ball Physics** | **Custom Deterministic Ballistics** (not raw Rigidbody) | Predictable arcs, exact landing prediction for AI/multiplayer, zero tunneling through the net |
| **Realtime Multiplayer** | **Photon Fusion 2** *(best feel)* or **Unity Netcode for GameObjects (NGO) + Relay & Lobby** *(free starter tier)* | Server/host-authoritative ball & scoring with lag compensation; 1v1 human (controlling active player + 5 AI) first, 2v2–6v6 later |
| **Accounts, Leaderboards & Save** | **Firebase** (Auth, Firestore, Analytics) | Cross-device progress, MMR ranking, skins/jerseys, match history |
| **Input** | **Unity Input System** + custom touch HUD | Reliable multi-touch (move thumb + action/swipe thumb) |
| **Audio** | Unity AudioMixer + FMOD (optional later) | Crisp pass/set/spike hits, net rattle, whistle, crowd reactions |

> [!TIP]
> **Smart Multiplayer Strategy for 6v6:**
> Start online matches as **1v1 Human (each controls their team's active player + 5 smart AI teammates)** before adding full 6v6 co-op rooms. It keeps matchmaking fast, bandwidth low, and eliminates the chaos of finding 12 simultaneous Android players. Because the architecture below uses a single `IMatchNetworkTransport` abstraction, scaling from `1v1 (+AI)` → `2v2 (+AI)` → `6v6` requires no physics rewrite.

---

## 2. System Architecture

```mermaid
flowchart TD
    Input["MobileTouchController (Android)"] --> ActivePlayer["PlayerController (Active Human)"]
    AI["TeamAIController (5 or 6 AI slots)"] --> Teammates["PlayerController (AI Units)"]
    Net["INetworkMatchService (Offline / NGO / Photon)"] --> Sim["MatchStateManager + VolleyballPhysics"]
    ActivePlayer -->|"Hit / Jump / Move Intent"| Sim
    Teammates -->|"Hit / Jump / Move Intent"| Sim
    Sim -->|"State Snapshot / Events"| Court["CourtVisualizer & Camera Rig"]
    Sim -->|"State Snapshot / Events"| UI["HUD & Match Flow UI"]
    Sim -->|"Trajectory Prediction"| AI
    Sim -->|"Landing Marker"| Court
```

### Folder Structure Created in `/home/antigravity/Volleyball3D/`
```text
Volleyball3D/
├── SETUP_AND_ANDROID_BUILD.md
└── Assets/
    └── _Project/
        └── Scripts/
            ├── Core/
            │   ├── VolleyballConstants.cs   # Official 18m x 9m court, 2.43m net, zones 1–6
            │   ├── MatchEnums.cs            # Teams, roles, phases, touch types, game modes
            │   └── MatchStateManager.cs     # Rally loop, 3-touch rule, rotations, scoring
            ├── Ball/
            │   └── VolleyballPhysics.cs     # Custom gravity + drag + topspin + landing solver
            ├── Players/
            │   ├── TeamRoster.cs            # 6v6 formation slots, libero swap hooks, stats
            │   └── PlayerController.cs      # Movement, jump, bump/set/spike/block/serve
            ├── AI/
            │   └── TeamAIController.cs      # Role-based 6v6 AI (receive, set, hit, block)
            ├── Input/
            │   └── MobileTouchController.cs # Touch joystick + swipe aim + context buttons
            ├── Networking/
            │   ├── INetworkMatchService.cs  # Mode-agnostic sync contract
            │   ├── OfflineMatchService.cs   # Zero-latency local AI mode
            │   └── NetcodeMatchAdapter.cs   # Ready-to-wire Unity NGO / Relay adapter
            └── Court/
                └── CourtVisualizer.cs       # Procedural greybox court, net, antennas & shadow
```

---

## 3. Core 6v6 Match Loop & Rules

```mermaid
stateDiagram-v2
    [*] --> PreServe
    PreServe --> Serving: "Server executes serve"
    Serving --> RallyInPlay: "Ball crosses net / first contact"
    RallyInPlay --> RallyInPlay: "Bump / Set / Block / Attack (max 3 touches)"
    RallyInPlay --> PointScored: "Floor hit / Out / Net fault / 4th touch / Double"
    Serving --> PointScored: "Service fault (out / net)"
    PointScored --> Rotating: "Side-out (receiving team won)"
    PointScored --> PreServe: "Serving team won"
    Rotating --> PreServe: "All 6 players rotate clockwise"
    PointScored --> SetOver: "25 pts (lead by 2) or 15 in Set 5"
    SetOver --> PreServe: "Next set"
    SetOver --> MatchOver: "Best of 3 / Best of 5 won"
```

### Real 6v6 Court Dimensions (`VolleyballConstants.cs`)
- **Court:** `18.0 m` long (`Z: -9` to `+9`) × `9.0 m` wide (`X: -4.5` to `+4.5`)
- **Net:** Centered at `Z = 0`, height **`2.43 m`** (Men's) / **`2.24 m`** (Women's toggle)
- **Attack Line:** `3.0 m` from the net on each side (`Z = ±3.0`)
- **Zones (1–6):** Counter-clockwise positions starting at back-right (server = **Zone 1**). On side-out, players rotate clockwise (`1 → 6 → 5 → 4 → 3 → 2 → 1`).

---

## 4. Controls & Camera Design for Android

- **Camera:** Behind-your-team elevated 3D broadcast angle (slightly angled down, subtle follow on `X/Z`, zooms slightly during spike jump). Gives full readability of all 6 players + the ball landing marker.
- **Left Thumb:** Floating virtual joystick to steer the active player (plus an **Auto-Assist** toggle so casual players only steer slightly while timing hits).
- **Right Thumb (Context-Sensitive):**
  - *When Serving:* **Swipe up/across** on the ball area to aim serve trajectory & power (float vs. topspin jump serve).
  - *On Defense/Receive:* **BUMP** / **DIVE** button.
  - *As Setter:* **SET** button + directional tilt (outside, middle quick, opposite, pipe).
  - *As Spiker:* **JUMP** then **SPIKE / TIP** (timing meter arc above player for crisp power/accuracy).
  - *At Net:* **BLOCK** button (times jump opposite the opponent's setter target).
- **Auto-Switch Active Player:** Automatically transfers control to the player best positioned to take the next touch (receiver → setter → chosen hitter), while keeping a small indicator ring under their feet.

---

## 5. Android Performance & Production Checklist

| Target | Specification |
| :--- | :--- |
| **Frame Rate** | Locked `60 FPS` on mid-range Snapdragon 6xx/7xx devices |
| **Build Backend** | `IL2CPP` + `ARM64` (required by Google Play) |
| **Graphics API** | `Vulkan` primary, `OpenGLES3` fallback |
| **Textures** | `ASTC 6x6` compression |
| **Shaders** | URP `Simple Lit` / baked court lighting + blob shadows (avoid 12 dynamic shadow casters on low tier) |
| **Character Meshes** | ~3k–6k tris each with LOD1 (~1.5k tris); shared atlas across 6 teammates |
| **Animator** | Shared humanoid avatar + single optimized state machine; disable IK on distant/idle players |
| **Network Bandwidth** | Sync ball launch parameters `(pos, vel, spin, serverTime)` on **each contact** instead of spamming 60 Hz physics positions |

> [!IMPORTANT]
> **Networking Tip for Bandwidth & Feel:**
> Sending the ball's exact **contact event** (`hitPos`, `launchVelocity`, `topSpin`, `touchType`, `serverTimestamp`) plus deterministic trajectory math means every client computes the *identical* smooth parabolic curve with **zero jitter** even on 4G/5G in India (`60–120 ms` ping).

---

## 6. Recommended Development Milestones

1. **Milestone 1 — Playable Greybox (Week 1–2):** Import the generated scripts into Unity, attach `CourtVisualizer` + `MatchStateManager` + `VolleyballPhysics`, test full 6v6 rally loop vs AI using capsule players.
2. **Milestone 2 — Game Feel & Controls (Week 3–4):** Tune serve/set/spike timing windows, ball landing ring, hit-stop, camera shake, floating joystick, swipe-to-serve, and SFX.
3. **Milestone 3 — 3D Characters & Animations (Week 5–6):** Import rigged humanoid models (Mixamo / Blender / Asset Store) with Bump, Set, Approach, Spike, Block, Dive, Serve, and Celebrate clips.
4. **Milestone 4 — Realtime Multiplayer (Week 7–9):** Swap `OfflineMatchService` for `NetcodeMatchAdapter` (NGO + Unity Relay or Photon Fusion 2). Add matchmaking, reconnect grace window, and latency smoothing.
5. **Milestone 5 — Backend, Polish & Play Store Launch (Week 10–12):** Connect Firebase Auth/Firestore (profiles, trophies, leaderboards), add cosmetics/rewarded ads, test on 3+ Android devices, export signed `.aab` for Google Play Internal Testing.
