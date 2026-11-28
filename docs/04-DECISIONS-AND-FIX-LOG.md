# 04 — Architecture Decision Records & Anti-Loophole Fix Ledger

## Active Architecture Decisions (ADRs)

- **ADR-001 (`2026-11-28`): ONE AWS Master Super Admin + Platform Core API with Fault-Isolated Game Pods**
  - *Decision:* Consolidate `apps/inkclash-admin` and all duplicated auth/wallet/liveops/moderation code from `services/nonogram-aws-api` and `services/carrom-aws-api` into `apps/ess-super-admin` (`:3300`) and `services/ess-platform-core-api` (`:4250`), while keeping `carrom-aws-api` (`:4201`) and `nonogram-aws-api` (`:4200`) as lean isolated real-time WebSocket game pods.
  - *Why:* Eliminates 100× admin/backend duplication while ensuring a Carrom physics/WS traffic surge never degrades Nonogram or the other 98 portfolio apps.
- **ADR-002 (`2026-11-28`): Distinct Tactile World Identities per Game (Zero Porcelain Sameness)**
  - *Decision:* Lock Carrom Clash (`#021`) to **Dark Warm Heritage Club Lounge** (`#120A06` Espresso Walnut / Rosewood / Emerald Baize / Antique Brass) and upgrade InkClash Nonogram (`#001`) from generic `#F6F7FA` Porcelain to **Sunlit Kyoto Sumi & Washi Paper Atelier** (`#F5EFE2` Kinari Washi / `#161B26` Sumi Ink / `#1E40AF` Indigo Aizome / `#D63344` Vermilion Hanko / `#C49A6C` Hinoki Cedar).
- **ADR-003 (`2026-11-28`): Strict Offline vs. Online Anti-Cheat Economy Split**
  - *Decision:* Offline `Pass & Play` (`1v1`/`2v2`) and `vs Bot` work 100% without Wi-Fi and award daily-capped Practice XP only (`100/day` Pass & Play, `75/day` Bot); online `1v1`/`2v2` exclusively governs server-authoritative Coins, Gems, Trophies, Golden Keys, and 4-Slot Win Chests.
- **ADR-004 (`2026-11-28`): Single-Source `WorldGeometry` Contract Mirrored TS ↔ Unity C#**
  - *Decision:* Both Carrom and Nonogram define canonical coordinates, centers, baselines/gutters, and screen transforms in `packages/ess-game-shared/src/geometry/` mirrored 1:1 in Unity C# (`CarromWorldGeometry.cs`, `NonogramWorldGeometry.cs`) with automated unit assertions and `?debugGeometry=1` live visual verification.
- **ADR-005 (`2026-11-28`): Non-Breaking Registry Overlays (`registry/games/*.manifest.json`)**
  - *Decision:* Keep `registry/apps/001..100_*.json` intact for `pnpm run validate`, and overlay Unity multiplayer flagship metadata (`capabilities[]`, `podUrl`, `worldTheme`, `defaultBible`) via `registry/games/*.manifest.json` consumed by `ess-platform-core-api` and `ess-super-admin`.

---

## Resolved Tricky Bugs (Anti-Loophole Ledger — NEVER Re-Introduce!)

| Date | Game / Service | Symptom | Root Cause | Single Source Fix | Regression Test |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `2026-11-27` | Carrom `#021` | Mobile WebGL audio silent on iPhone Safari | iOS Silent Switch mutes default WebAudio `ambient` session & first touch didn't resume context | Set `navigator.audioSession.type = "playback"` + silent `<audio playsinline>` WAV unlock + direct `CarromPlayWebSfx` | Live CDP `verify_mobile_live.mjs` (`ctxStates: ["running","running"]`) |
| `2026-11-27` | Carrom `#021` | Bottom of Carrom board hidden behind baseline rail on `390×664` | `AspectRatioFitter.FitInParent` on direct screen child ignored anchors | Replaced with `CarromTabletop3D` analytical `22°` FOV framing inside `0.255..0.835` transparent HUD window | Live CDP `390×664` + `CarromWorldGeometryTests` |
| `2026-11-28` | Carrom `#021` | 43 WebGL console errors `MeshCollider doesn't exist` | `GameObject.CreatePrimitive` attaches `PhysicsModule` colliders stripped by `stripEngineCode` | Replaced all `CreatePrimitive` with collider-free cached `BuildQuadMesh()` / `BuildBoxMesh()` | Live CDP `ERRORS_COUNT=0` + NUnit zero-collider check |
| `2026-11-28` | Carrom `#021` | 3D board disappeared on `393×852` & `360×800` resize | Narrow-aspect `distWidth` reached `63–65` units, exceeding `_cam.farClipPlane = 60f` | Raised `farClipPlane = 200f` & oversized surround quad (`36×64`) | Live CDP `393×852` & `360×800` + `CarromWorldGeometryTests` |
| `2026-11-28` | Carrom `#021` | Golden cut deflection arrow occluded inside coin rack | Aim overlay rendered at `y = 0.09f`, below `0.135f` coin & `0.165f` striker height | Raised 3D aim overlay to `y = 0.21f` above all 3D meshes | Live CDP `v5_390x664_ghost_aim.png` |
| `2026-11-27` | Nonogram `#001` | 36,000+ URP Lit shader variants bloated WebGL & APK build | Default `Universal Render Pipeline/Lit` on 3D turntable | Custom 1-variant `Emperor/3D/StudioTurntableLit` shader | `True3DWorldTests` + APK 16KB `zipalign` |
