# 03 — Distinct World Visual Tokens, Super Admin IA & Mathematical `WorldGeometry`

## 1. Distinct Tactile World Identities (Zero Porcelain Sameness!)

| Surface / Token | Carrom Clash (`#021`) — Royal Arcade Tournament (*Carrom Pool* × *8 Ball Pool*) | InkClash Nonogram (`#001`) — Sunlit Kyoto Sumi & Washi Atelier | ESS Master Super Admin (`apps/ess-super-admin`) |
| :--- | :--- | :--- | :--- |
| **Canvas / Background** | `#09173D` → `#163880` Illuminated Royal Sapphire (`Backdrops/bg_royal_lobby.png`, `bg_tabletop_surround.png`, `bg_victory_sunburst.png`) | `#F5EFE2` Warm Kinari Washi Paper | `#F8FAFC` Warm Studio Slate |
| **Elevated Card / Frame** | `#1B3B85` → `#0E2152` Royal Cobalt Glass + `#FFD54F` Champion Gold Bezel | `#EAE0CC` Handmade Washi + `#C49A6C` Hinoki Cedar | `#FFFFFF` Pure Card / `#0F172A` Ink Sidebar |
| **Primary Hero CTA** | `#2EE66B` → `#0EA846` Candy-Glass Arcade Emerald (`#086B2B` Lip) | `#1E40AF` Indigo Aizome Sumi | `#1D4ED8` Studio Cobalt |
| **Secondary / Accent** | `#38BDF8` → `#1D6FE0` Arcade Sky Blue · `#FFE259` → `#F59E0B` Champion Gold | `#2D7A4F` Matcha Bamboo / `#D99B26` Kintsugi Gold | `#059669` Live Emerald / `#D97706` Pending Amber |
| **Highlight / Danger** | `#F43F5E` Ruby Crimson (Rival / Urgent Shot Clock) + Rarity Tiers (Common/Rare/Epic/Legendary) | `#D63344` Vermilion Hanko Seal | `#DC2626` Kill-Switch Crimson |
| **Primary Text** | `#FFFFFF` Crisp White · `#BFD4FF` Ice Periwinkle | `#161B26` Sumi Charcoal Ink | `#0F172A` Deep Slate Ink |
| **Typography** | `Outfit` · `Plus Jakarta Sans` · `JetBrains Mono` | `Outfit` · `Plus Jakarta Sans` · `JetBrains Mono` | `Outfit` · `Plus Jakarta Sans` · `JetBrains Mono` |
| **Bans** | ZERO raw Unicode emojis · ZERO flat clipart SVGs · ZERO gameplay banners | ZERO raw Unicode emojis · ZERO flat clipart SVGs · ZERO gameplay banners | ZERO hardcoded prod keys · ZERO dead KPIs |

---

## 2. Canonical Mathematical `WorldGeometry` — Carrom Clash (`#021`)

Single Source of Truth: `packages/ess-game-shared/src/geometry/carrom.geometry.ts` ↔ `unity/games/game_021_carrom_clash/Assets/Scripts/Core/CarromWorldGeometry.cs`.

| Constant | Micro-Unit (`SCALE = 1,000,000`) | ICF Millimeter (`740 × 740 mm`) | Unity 3D World Units | Invariant |
| :--- | :---: | :---: | :---: | :--- |
| `BOARD_SPAN` | `1,000,000` (`[-500k, +500k]`) | `740.0 mm` | `8.44` (inside `10.0` outer frame) | Center-anchored `(0.5, 0.5)` |
| `BOARD_CENTER` | `(0, 0)` | `(370.0, 370.0)` | `(0, 0, 0)` | Queen spawns at exact distance `0.00` |
| `PUCK_RADIUS` / `QUEEN_RADIUS` | `24,000` | `17.76 mm` | `0.20256` | `0` initial overlap across all 19 racked coins |
| `STRIKER_RADIUS` | `31,000` | `22.94 mm` | `0.26164` | Equal physics across ALL cosmetic strikers (`2.7:1` mass) |
| `BASELINES` (S / E / N / W) | `±345,000`, span `±285,000` | `114.7 mm` / `625.3 mm` | `±2.9118`, span `±2.4054` | Striker coordinate strictly locked to `activeBaseline` |
| `POCKETS[0..3]` | `(±456,000, ±456,000)` | `32.56 mm` from inner rail | `(±3.8486, ±3.8486)` | `captureRadius = 44,000`, `rimLipRadius = 56,000` |
| `POCKET_DROP_DURATION_MS` | `280 ms` | — | `0.28s` sink (`y: 0 -> -0.24`, scale `1 -> 0.52`) | 3-stage rim-lip → masked shadow drop → tray (NEVER 0ms vanish!) |

---

## 3. Canonical Mathematical `WorldGeometry` — InkClash Nonogram (`#001`)

Single Source of Truth: `packages/ess-game-shared/src/geometry/nonogram.geometry.ts` ↔ `unity/games/game_001_nonogram_duel_studio/Assets/Scripts/Core/NonogramWorldGeometry.cs`.

| Grid Size | Clue Gutter Ratio | 5×5 Major Dividers | Min Tap Target (`360×800`) | Alignment Invariant |
| :---: | :---: | :---: | :---: | :--- |
| `5 × 5` | `24%` of board square | Every `5` cells | `>= 48.0 px` | Every cell `(r,c)` center-anchored `(0.5, 0.5)`; row clue Y == cell center Y (`0.00px` error) |
| `10 × 10` | `26%` of board square | Index `5` | `>= 24.5 px` (auto-magnify/pan enabled) | Zero cell overlap; strictly bounded inside HUD safe window (`y: 0.24..0.82`) |
| `15 × 15` | `28%` of board square | Indices `5, 10` | Zoomable viewport | Clue column X == cell center X (`0.00px` error) |
| `20 × 20` | `30%` of board square | Indices `5, 10, 15` | Zoomable viewport | Zero overlap with top HUD, bottom tool bar, or corner `@ess/game-social-hud` pill |
