# 3D Humanoid Animation State-Machine Specification

Designed for **12 simultaneous animated players on Android (60 FPS, URP)** using a **single shared Humanoid Avatar** and `PlayerAnimatorBridge.cs`.

---

## 1. Animator Parameters (Exact Names)

| Parameter | Type | Source | Purpose |
| :--- | :--- | :--- | :--- |
| `MoveSpeed` | `Float` (0..1) | `PlayerAnimatorBridge` | Drives Locomotion Blend Tree (`Idle → ReadyJog → Sprint`) |
| `IsGrounded` | `Bool` | `PlayerController.IsGrounded` | Distinguishes jump / airborne transitions from ground |
| `IsFrontRow` | `Bool` | `PlayerController.IsFrontRow` | Switches idle stance (net-ready hands up vs back-row low receive) |
| `Serve` | `Trigger` | `MatchStateManager.OnValidContact` | Jump serve or float serve clip |
| `Bump` | `Trigger` | `MatchStateManager.OnValidContact` | Forearm platform dig/pass |
| `Dive` | `Trigger` | `OnValidContact` / `TriggerDive()` | Diving pancake/roll save |
| `Set` | `Trigger` | `MatchStateManager.OnValidContact` | Overhead finger set |
| `Spike` | `Trigger` | `MatchStateManager.OnValidContact` | Full airborne arm swing |
| `Tip` | `Trigger` | `MatchStateManager.OnValidContact` | Soft over-the-block dink |
| `Block` | `Trigger` | `MatchStateManager.OnValidContact` | Two-hand vertical net block |
| `Celebrate` | `Trigger` | `MatchStateManager.OnPointScored` | Team won rally (1.5s clip) |
| `Disappoint` | `Trigger` | `MatchStateManager.OnPointScored` | Team lost rally (1.2s clip) |

---

## 2. State Machine Diagram

```mermaid
stateDiagram-v2
    [*] --> Locomotion
    state Locomotion {
        IdleReady --> Jog: "MoveSpeed > 0.1"
        Jog --> Sprint: "MoveSpeed > 0.65"
        Sprint --> Jog: "MoveSpeed < 0.6"
        Jog --> IdleReady: "MoveSpeed < 0.08"
    }
    Locomotion --> Airborne: "!IsGrounded"
    Airborne --> SpikeSwing: "Spike trigger"
    Airborne --> BlockWall: "Block trigger"
    Airborne --> TipTouch: "Tip trigger"
    SpikeSwing --> Locomotion: "IsGrounded"
    BlockWall --> Locomotion: "IsGrounded"
    TipTouch --> Locomotion: "IsGrounded"
    Airborne --> Locomotion: "IsGrounded"

    Locomotion --> BumpPass: "Bump trigger"
    Locomotion --> OverheadSet: "Set trigger"
    Locomotion --> DiveSave: "Dive trigger"
    Locomotion --> ServeAction: "Serve trigger"
    BumpPass --> Locomotion: "Exit Time 0.85"
    OverheadSet --> Locomotion: "Exit Time 0.85"
    DiveSave --> Locomotion: "Exit Time 0.90"
    ServeAction --> Locomotion: "Exit Time 0.90"

    AnyState --> Celebrate: "Celebrate trigger"
    AnyState --> Disappoint: "Disappoint trigger"
    Celebrate --> Locomotion: "Exit Time 0.95"
    Disappoint --> Locomotion: "Exit Time 0.95"
```

---

## 3. Android Performance & Rig Optimization Budget
- **Rig:** Unity **Humanoid** (enables sharing 1 Animator Controller & all clips across all 12 players + future skins/jerseys).
- **Polygon Budget:** `3,500–5,500 tris` per player (`LOD0`), `~1,500 tris` (`LOD1` at distance > 18m).
- **Bone Count:** Max `50–55` bones (disable individual finger bones on mobile — keep fist/palm mittens for crisp silhouette and cheaper skinning).
- **Skin Weights:** `2 Bones` per vertex on Low/Medium Android tier, `4 Bones` on High tier.
- **Compression:** Set all animation clips to **Optimal** compression, `Root Motion = OFF` (code owns horizontal court clamping and jump height via `PlayerController`).
- **Animator Culling Mode:** `Always Animate` only for the active human player & front-row attackers; `Cull Update Transforms` for bench/off-screen cameras.
- **Materials:** Pack all 6 teammates onto **1 shared texture atlas** (swap hue/UV offset for Home vs Away vs Libero) to keep draw calls low.

---

## 4. Recommended Free/Starter Clip Mapping (Mixamo / Asset Store)
| State | Suggested Clip Source | Length | Notes |
| :--- | :--- | :--- | :--- |
| `IdleReady` | Athletic crouching idle (hands ready) | Loop | Use `IsFrontRow` blend to raise hands at net |
| `Jog` / `Sprint` | Standard athletic jog / run | Loop | Sync cycle speed to `MoveSpeed` |
| `Serve` | Overhand throw / volleyball jump serve | ~1.0s | Sync ball release event at frame ~45% |
| `Bump` | Low dig / forearm receive | ~0.55s | Quick exit time back to `Locomotion` |
| `Set` | Overhead push / chest pass upward | ~0.55s | Mirrorable left/right |
| `Spike` | Airborne overhead smash | ~0.65s | Trigger contact hit-stop on wrist apex |
| `Block` | Two-hand vertical jump reach | ~0.70s | Loop top hold frame while `!IsGrounded` |
| `Dive` | Forward sports dive + roll recover | ~0.85s | Pair with floor dust puff particle |
| `Celebrate` | Fist pump / clap | ~1.4s | Randomized offset across teammates |
| `Disappoint` | Hands on hips / head shake | ~1.2s | Transitions cleanly into `PreServe` |
