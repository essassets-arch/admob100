---
name: emperor-global-ui-director
description: Mandatory global UI/UX art direction and visual quality constitution for all Emperor Smart Solutions consumer mobile games and apps. Enforces the Apple Arcade Tactile Studio standard, bans curly serifs and raw Unicode emojis in UI chrome, requires Figma visual sign-off before UI implementation, and enforces zero-banner active gameplay HUDs.
---

# Emperor Global UI Director — Apple Arcade Tactile Studio Standard

Every Emperor Smart Solutions flagship app or game MUST look like a top-grossing global Apple Arcade / App Store Award release — never a basic dark template, generic developer HUD, or AI-generated wireframe.

## 1. Non-Negotiable Bans (Hard Fail If Violated)
- **NO curly or editorial book serifs** (`Fraunces`, `Playfair Display`, `Georgia`, `Times`) in game or consumer app UI.
- **NO raw Unicode emojis** (`🪙`, `♛`, `🔥`, `🎁`, `⚙`, `⚔`, `💎`, `🏆`, `✨`) anywhere in buttons, headers, tabs, cards, or HUD pills. Every icon MUST be a custom vector SVG or high-resolution sculpted sprite asset.
- **NO flat 1px dark-bordered box layouts** with cramped stat soup.
- **NO banner ads during active gameplay** (`03_Live_1v1_Battle_Board` or Solo play). Adaptive banners belong strictly in Lobby, Leagues, and Customize tabs.

## 2. Mandatory Typography Hierarchy
| Role | Font Family | Weights | Usage |
| :--- | :--- | :--- | :--- |
| **Display & Impact** | `Outfit` | `Bold`, `ExtraBold`, `Black` | Screen titles, `VICTORY`, Arena names, `VS`, primary 3D CTA buttons, combo callouts |
| **Clean UI & Body** | `Plus Jakarta Sans` | `Regular`, `Medium`, `SemiBold`, `Bold` | Card subtitles, pills, segmented controls, navigation labels, hints |
| **Tabular Telemetry** | `JetBrains Mono` | `Medium`, `Bold` | Clocks (`00:42`), live scores (`1,840`), ELO deltas (`+28 ELO`), room codes (`ZEN-48K`), countdown timers (`2h 14m`) |

## 3. Core Visual Tokens (Porcelain Alabaster Studio)
- **Canvas:** `#F6F7FA` (Porcelain Alabaster)
- **Elevated Ceramic Surface:** `#FFFFFF` with crisp `#E2E8F0` hairline + soft dual ambient drop shadow (`rgba(15, 23, 42, 0.06)`)
- **Recessed Game Tray:** `#DFE6F1` / `#EAEFF7` with subtle inset depth
- **Primary Ink:** `#0F172A` · **Secondary Ink:** `#475569` · **Muted Ink:** `#64748B`
- **Primary 1v1 Action CTA:** Vivid Royal Cobalt gradient (`#3B82F6` → `#2563EB`) with physical 4–5px bottom press lip (`#1E40AF`) and top specular highlight strip (`rgba(255,255,255,0.28)`)
- **Opt-In Rewarded Action CTA:** Kyoto Emerald gradient (`#10B981` → `#059669`) with physical bottom lip (`#047857`)
- **Prestige / Win Chests:** Kintsugi Crown Gold (`#FCD34D` → `#F59E0B`, lip `#B45309`)
- **Combo / Attack Accent:** Flame Coral (`#F97316` / `#F43F5E`)

## 4. Sculpted 3D Tactile Material System
Game blocks and interactive buttons MUST have physical dimensionality:
1. Top-to-bottom material gradient (warm Hinoki cedar, glazed Kyoto jade, matte ivory + 24k gold Kintsugi vein, deep Obsidian sapphire, cracked Slate stone).
2. Crisp top-edge specular sheen (`2px–4px` soft white rim at `30–40%` opacity).
3. Physical bottom bevel lip (`3px–5px` darker shade) that visibly depresses on touch/press.

## 5. Layout Discipline & Phase 0 Sign-Off Gate
- **Maximum 2 header clusters** on any Lobby screen (Left: Avatar/Name/ELO; Right: Coins + Settings).
- **Mandatory Phase 0 Figma Gate:** Before implementing UI screens in Unity or React Native, create and inspect rendered screenshots of all core screens in Figma (verifying zero clipped text, zero icon overlap, balanced breathing room, and crisp typography).
