# Volleyball 3D (6v6) — Unity Android Starter Project

A modular starter codebase for a **3D 6v6 indoor volleyball mobile game** built in **Unity (URP)** for **Android**, supporting both **offline AI** and **realtime multiplayer** (`Unity Netcode for GameObjects + Relay/Lobby`), plus **Firebase Auth & Firestore** profiles/leaderboards.

## Highlights
- **Official 6v6 Rules:** 18m × 9m court, 2.43m net, clockwise rotations (Zones 1–6), 3-touch rule, double-contact checks, and **automatic Libero back-row swaps**.
- **Deterministic Ball Physics:** Fixed sub-step ballistic integrator with air drag, Magnus topspin, interpolated net crossing, and floor landing solver (zero tunneling, low-bandwidth event sync).
- **One-Click Greybox Scene:** Open Unity and click **`Volleyball3D → Build Greybox 6v6 Scene`**.
- **Ready-to-Wire Online Stack:** `UNITY_NETCODE` activates `NetcodeMatchAdapter` & `RelayLobbyManager`; `FIREBASE_ENABLED` activates `FirebasePlayerService`.

See [SETUP_AND_ANDROID_BUILD.md](SETUP_AND_ANDROID_BUILD.md) for setup, multiplayer activation, and Google Play `.aab` build instructions.
