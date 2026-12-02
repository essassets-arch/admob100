---
name: emperor-global-ui-director
description: Mandatory global UI/UX art direction, photorealistic 3D studio asset pipeline, and visual quality constitution for all Emperor Smart Solutions consumer mobile games and apps. Enforces the Apple Arcade Tactile Studio standard (Nonogram #001 InkClash benchmark), hard-bans raw Unicode emojis AND flat emoji-style clipart SVGs for game art, mandates real 3D PBR transparent PNG assets before Phase 0 sign-off, requires custom URP SDF bevel/sheen shaders, and enforces zero-banner active gameplay HUDs.
---

# Emperor Global UI Director — Apple Arcade Tactile Studio Standard

Every Emperor Smart Solutions flagship app or game MUST look and feel like a top-grossing global Apple Arcade / App Store Award physical-craft release (benchmark: **InkClash / Nonogram `#001`**) — never a flat vector mockup, developer HUD, emoji-filled template, or AI wireframe.

> **Mandatory Reference:** Before generating icons, boards, tiles, pieces, characters, Phase 0 design boards, or Unity/mobile UI screens, also read [references/realistic-3d-asset-pipeline.md](references/realistic-3d-asset-pipeline.md).

## 1. Non-Negotiable Bans (Hard Fail If Violated)
- **NO raw Unicode emojis** (`🪙`, `♛`, `🔥`, `🎁`, `⚙`, `⚔`, `💎`, `🏆`, `✨`, `🎯`, `⚡`, `👏`, etc.) anywhere in buttons, headers, tabs, cards, emotes, HUD pills, code, or design boards.
- **NO flat 2D clipart or emoji-style SVGs for game-world art:** NEVER use flat colored SVGs, cartoon vectors, or solid uGUI primitive shapes/circles for coins, chests, trophies, flames, crowns, powerups, reaction emotes, avatars, characters, boards, tiles, pucks, strikers, dice, or playing pieces. Every game-world object and reward MUST be a **photorealistic, studio-lit 3D PBR transparent PNG asset** (see Section 5).
- **Strict Scope of Monochrome Vector SVGs (Utility Chrome Only):** Clean monochrome `1.75–2px` stroke line SVGs are allowed **ONLY** for minimal system utility chrome: back arrow, close `X`, settings gear, sound on/off, share/copy icon, lock outline, and simple bottom-navigation tab outlines. Never use colored SVG illustrations or clipart anywhere.
- **NO curly or editorial book serifs** (`Fraunces`, `Playfair Display`, `Georgia`, `Times`) in game or consumer app UI.
- **NO baked-in text inside generated 3D images:** Keep all 3D renders 100% text-free and render copy crisply with the approved typography stack.
- **NO developer jargon in consumer UI:** Never display engine names, shader names, font technicalities, or debug terminology on player-facing screens or share cards.
- **NO flat 1px dark-bordered box layouts** with cramped stat soup.
- **NO banner ads during active gameplay** (Live PvP or Solo play). Adaptive banners belong strictly in Lobby, Leagues, and Customize tabs.

## 2. Mandatory Typography Hierarchy
| Role | Font Family | Weights | Usage |
| :--- | :--- | :--- | :--- |
| **Display & Impact** | `Outfit` | `Bold`, `ExtraBold`, `Black` | Screen titles, `VICTORY`, Arena names, `VS`, primary 3D CTA buttons, combo callouts |
| **Clean UI & Body** | `Plus Jakarta Sans` | `Regular`, `Medium`, `SemiBold`, `Bold` | Card subtitles, pills, segmented controls, navigation labels, hints |
| **Tabular Telemetry** | `JetBrains Mono` | `Medium`, `Bold` | Clocks (`00:42`), live scores (`1,840`), ELO deltas (`+28 ELO`), room codes (`CAR-79ZX`), countdown timers (`2h 14m`) |

## 3. Core Visual Tokens (Example Light Atelier Palette — Always Pick a Distinct World Palette Per Game!)
- **Note:** Never reuse the same palette across unrelated games (e.g., Carrom Clash `#021` uses **Luxury Dark Walnut & Obsidian Club** `#0B0D12` / `#201E1F` / `#D4AF63`; Nonogram `#001` uses **Sunlit Kyoto Washi Atelier** `#F5EFE2`). Below is the baseline light tactile reference:
- **Canvas:** `#F6F7FA` (Porcelain Alabaster)
- **Elevated Ceramic Surface:** `#FFFFFF` with crisp `#E2E8F0` hairline + soft dual ambient drop shadow (`rgba(15, 23, 42, 0.06)`)
- **Recessed Game Tray:** `#DFE6F1` / `#EAEFF7` with subtle inset depth
- **Primary Ink:** `#0F172A` · **Secondary Ink:** `#475569` · **Muted Ink:** `#64748B`
- **Primary 1v1 Action CTA:** Vivid Royal Cobalt gradient (`#3B82F6` → `#2563EB`) with physical 4–5px bottom press lip (`#1E40AF`) and top specular highlight strip (`rgba(255,255,255,0.28)`)
- **Opt-In Rewarded Action CTA:** Kyoto Emerald gradient (`#10B981` → `#059669`) with physical bottom lip (`#047857`)
- **Prestige / Win Chests:** Kintsugi Crown Gold (`#FCD34D` → `#F59E0B`, lip `#B45309`)
- **Combo / Attack Accent:** Flame Coral (`#F97316` / `#F43F5E`)

## 4. Sculpted 3D Tactile Material & Shader System
Game surfaces, pieces, and interactive buttons MUST have physical dimensionality:
1. **UI Surfaces (`Emperor/UI/StudioGradientCard`):** Use the custom URP SDF rounded-box shader (`EmperorUI_StudioCard.shader`) with vertical Apple Arcade surface gradient, crisp top-edge specular rim (`_Specular`), physical 3D bottom bevel lip (`_LipHeight`, `3–5px` darker lip color), optional animated diagonal gloss sweep (`_SheenSpeed`) on hero CTAs, and anti-aliased hairline border (`_BorderWidth`).
2. **Physical Press Feedback (`TactileBevelButton`):** Primary and secondary studio buttons physically depress on pointer-down (`-5px` Y-offset, `0.96` scale) and spring back with an `OutBack` release curve + mastered tactile foley audio.
3. **Real Physical Materials on Boards & Pieces:** Warm Hinoki cedar, hand-rubbed maple/walnut, glazed Kyoto jade, matte ivory + 24k gold Kintsugi vein, brushed brass, lacquered crimson enamel, deep Obsidian sapphire, and carved Slate stone — rendered as real studio-lit 3D textures/sprites with directional soft contact drop shadows, never flat solid-color uGUI rectangles or circles.

## 5. Mandatory 5-Stage Realistic 3D Studio Pipeline (All Games)
Every new game or UI redesign MUST execute these 5 stages in order (full scripts, prompts, and shader templates in [references/realistic-3d-asset-pipeline.md](references/realistic-3d-asset-pipeline.md)):

1. **Generate Real 3D PBR Studio Renders (`image-generator`):** Produce photorealistic, studio-lit 3D renders for all 4 categories — `icons_3d/` (coins, chests, trophies, flames, crowns, sculpted 3D reaction medallions), `boards_and_tiles_3d/` (orthographic top-down physical boards/tiles), `pieces_3d/` (sculpted pucks, strikers, tokens, cards), and `characters/` (sculpted vinyl/ceramic figurines on pedestals) — isolated on `#FFFFFF` (or flush top-down) with zero text.
2. **Automate Clean Alpha Cutouts (`process-3d-assets.ps1`):** Run the embedded C# `LockBits` processor (`ProcessIconToTransparentPng` 512px white flood-fill + anti-aliased fringe feathering; `ProcessTileFlushCropPng` seamless border auto-crop; `ProcessCharacterToCutoutPng` 512px Sobel edge-stop + center protection ellipse + bottom-pedestal alignment). Store masters in `assets_store/<id>_<slug>/` and mirror into Unity `Assets/Resources/Art/`.
3. **Phase 0 Design Board with REAL 3D Assets:** Build `design-board.html` (and optionally a local Figma Desktop Dev Plugin in `assets_store/<id>_<slug>/figma/` when Figma MCP Starter quota is exhausted) embedding the **actual processed 3D PNG assets**. NEVER submit Phase 0 mockups containing flat SVG placeholders for coins, chests, boards, pieces, emotes, or avatars.
4. **Implement Unity / Client with Tactile Shaders & 3D Sprites:** Bind the real processed 3D PNG sprites in Unity/client UI & gameplay, framed by `Emperor/UI/StudioGradientCard`, `StudioCardSurface`, `TactileBevelButton`, pooled particles, and mastered tactile foley audio.
5. **Visual Realism Self-Audit Gate:** Before showing any mockup or build to the user, inspect processed cutouts and rendered screenshots with `read_file`. **Hard-fail and regenerate** if ANY screen shows:
   - Raw Unicode emojis or emoji-like / flat clipart SVGs
   - Jagged white alpha fringes or halo artifacts on transparent PNGs
   - Baked-in gibberish text or watermarks
   - Clipped labels, overlapping elements, or flat unshaded game objects

## 6. Layout Discipline
- **Maximum 2 header clusters** on any Lobby screen (Left: Avatar/Name/ELO; Right: Coins + Settings).
- **Mandatory Phase 0 Sign-Off Gate:** Present high-resolution rendered screenshots of all core screens (using the real processed 3D PNGs) and obtain visual sign-off before locking final UI implementation.

## 7. Real-Device Unity uGUI, Motion-Only Shine & GPU QA Invariants (Learned from Carrom #021)
1. **Adult Luxury Craft Over Hyper-Casual Loudness:** Match each game's distinct world palette with razor-thin hairline borders (`_BorderWidth ~ 0.0065`), restrained specular rim (`0.075`), and dark derived physical lips (`bottom * 0.48` whenever `border.a < 0.90` so translucent frost borders never bleed as white bottom stripes).
2. **Calm Matte-Satin at Rest, Motion-Only Specular Shine:** Never bake harsh permanent glare onto resting playing pieces or strikers. Keep resting pieces matte-satin (`_SpecBoost 0.22–0.28`, subtle texture highlight `<= 0.14`) and animate `_MotionShine` per-piece via `MaterialPropertyBlock` strictly while moving, sliding, or aiming.
3. **Corner Close Buttons & Drawers:** Pin modal/drawer close (`X`) buttons with fixed `sizeDelta` (e.g., `68×68`) and `anchorMin = anchorMax = pivot = (1,1)` — NEVER attach `AspectRatioFitter.FitInParent` (it forces the button into the parent's center and collides with adjacent header controls).
4. **Inset Pill Progress Bars at Tiny Percentages (`< 2%`):** Render progress fills inside a padded child (`6px` inset) using a rounded pill surface with a minimum capsule width (`Mathf.Max(0.068f, ratio)`) rather than square `RectMask2D` clipping so `1%` fill never pokes outside a rounded track.
5. **Static TMP SDF Font Safety:** Baked static SDF atlases omit glyphs like `±` and `°`. Standardize UI telemetry strings on ASCII (`+/-`, `DEG`, `->`) and add an EditMode regression test banning missing glyphs.
6. **Non-Blocking Onboarding & Callout Deconfliction:** Place first-match tabletop coaches in the upper gutter off the board (`y: 0.77..0.89`), dismiss floating chat toasts before showing Foul/Objective callout banners, and suppress overlapping coin-toss banners while a coach card is visible.
7. **Physically Modeled Acoustics & Win64 GPU QA Harness:** Use velocity-layered studio WAVs (soft/mid/hard impacts, cushions, pockets, UI wood taps — never raw oscillator beeps) and maintain a batch-runnable Win64 GPU QA runner (`-qaCaptureDir=...` at portrait mobile aspect `540×1170`) covering every screen and modal, visually inspected via `read_file` before any release build.
