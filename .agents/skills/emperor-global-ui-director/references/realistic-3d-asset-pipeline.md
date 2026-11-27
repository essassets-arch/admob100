# Realistic 3D Studio Asset & Tactile UI Pipeline (Nonogram `#001` Benchmark)

This reference defines the exact, repeatable production workflow proven in **InkClash / Nonogram `#001`** (`assets_store/001_nonogram_studio_offline/`) so **every** Emperor Smart Solutions game achieves authentic Apple Arcade photorealistic miniature craft — with **zero raw emojis and zero flat emoji-like clipart SVGs**.

---

## 1. Canonical Asset Directory Layout

Every game keeps its master processed 3D asset library in `assets_store/` and mirrors runtime assets into Unity `Assets/Resources/Art/` (and serves them directly to Phase 0 `design-board.html`):

```text
assets_store/<game_num>_<game_slug>/
├── icons_3d/               # 512x512 transparent PNGs (coins, chests, trophies, flames, reaction crests)
├── boards_and_tiles_3d/    # 256x256..1024x1024 flush top-down PBR boards, tiles, surfaces
├── pieces_3d/              # 256x256..512x512 transparent PNGs (pucks, strikers, pawns, dice, tokens)
├── characters/             # 512x512 Sobel-cutout 3D sculpted figurine avatars anchored to bottom pedestal
├── scripts/
│   └── process-3d-assets.ps1
└── figma/                  # Optional local Figma Desktop Dev Plugin (zero MCP Starter quota usage)
    ├── manifest.json
    ├── code.js
    └── README.md

unity/games/game_<game_num>_<game_slug>/
└── Assets/
    ├── Resources/Art/
    │   ├── Icons3D/
    │   ├── Boards3D/
    │   ├── Pieces3D/
    │   └── Characters/
    └── Shaders/UI/
        └── EmperorUI_StudioCard.shader
```

---

## 2. Stage 1 — `image-generator` Photorealistic 3D Prompt Blueprints

Invoke the `image-generator` subagent in parallel batches. **Every prompt MUST specify physical materials, three-point studio softbox lighting, clean background isolation, and explicit anti-text / anti-clipart constraints.**

### A. Reward & UI Icons (`icons_3d/` → `512×512` transparent PNG)
Used for coins, bronze/silver/gold/emperor chests, trophies, streak flames, crowns, powerups, and **sculpted 3D reaction medallions** (which replace emoji emotes completely).

> **Prompt Template:**
> *"Photorealistic 3D miniature studio product render of [SUBJECT, e.g., a heavy embossed 24k brushed gold game coin / an ornate royal cobalt enamel and brushed brass treasure chest slightly cracked open with warm inner glow / a sculptural polished gold arena champion cup trophy], Apple Arcade tactile collectible toy craftsmanship, real physical materials with subtle micro-scratches, bevels, and glossy specular rim highlights, soft three-point studio softbox lighting from upper-left, centered 3/4 isometric studio product angle, floating cleanly on a solid flat pure white `#FFFFFF` studio background with zero drop shadow on the floor, ultra-clean crisp silhouette edges, NO text, NO letters, NO numbers, NO watermarks, NO flat 2D cartoon outlines, NO emoji look."*

### B. Physical Boards & Tiles (`boards_and_tiles_3d/` → `256×256` to `1024×1024` flush PNG)
Used for wooden carrom boards, Hinoki wood/jade/ceramic/kintsugi tiles, chess/ludo/backgammon boards, and tabletop felt trays.

> **Prompt Template:**
> *"Strictly orthographic straight top-down 90-degree flat-lay studio photograph of [SUBJECT, e.g., a tournament-grade championship Carrom board crafted from satin-varnished light Hinoki maple plywood and thick hand-rubbed dark walnut outer frame, crisp traditional red and charcoal geometric compass star rose and corner arrows inked smoothly into the wood grain, four circular woven cotton net corner pockets / a single square carved Hinoki cedar game tile with softly beveled edges], authentic macro wood grain and lacquer sheen, even soft overhead studio softbox lighting with subtle directional top-left specular bevel highlight, square `1:1` framing filling the frame edge-to-edge cleanly, NO perspective tilt, NO hands, NO game pieces on board, NO text, NO watermark."*

### C. Sculpted Game Pieces (`pieces_3d/` → `256×256` to `512×512` transparent PNG)
Used for carrom pucks, Queen coin, tournament strikers, board tokens, chess pieces, and dice.

> **Prompt Template:**
> *"Strictly orthographic straight top-down studio product render of a single [SUBJECT, e.g., turned natural ivory-maple wooden Carrom men puck with concentric precision lathe rings / glossy lacquered crimson-red Queen Carrom disc / luxury royal cobalt sapphire and brushed 24k gold tournament Carrom striker with geometric inlaid crest], tactile physical weight and real satin lacquer specular highlight from upper-left, centered cleanly on a solid pure white `#FFFFFF` background with ZERO floor shadow, crisp circular silhouette, NO text, NO watermark, NO flat vector illustration."*

### D. Collectible Figurine Avatars (`characters/` → `512×512` transparent PNG)
Used for player avatars, bot rivals, coaches, and showcase characters (InkClash benchmark: `char_01_kitsune_hiro.png`).

> **Prompt Template:**
> *"Photorealistic 3D sculpted vinyl and glazed ceramic designer toy figurine of [CHARACTER CONCEPT, e.g., a charismatic Carrom champion fox artisan wearing a royal cobalt satin jacket holding a miniature golden striker], standing proudly on a compact round warm Hinoki wood pedestal, Pixar / Apple Arcade studio miniature lighting with soft three-point studio softboxes and crisp rim light, front-facing 3/4 portrait framing full figure + pedestal cleanly with breathing margin on all sides, solid uniform soft pure light studio backdrop `#F4F6FA`, ultra-crisp silhouette edge contrast against backdrop, NO text, NO watermark, NO cartoon 2D outlines."*

---

## 3. Stage 2 — C# `LockBits` Alpha-Matting & Cutout Pipeline

Clone and adapt the proven PowerShell + embedded C# `System.Drawing` (`LockBits`) processor from:
- Reference implementation: [process-3d-assets.ps1](file:///d:/projects/admob100/assets_store/001_nonogram_studio_offline/scripts/process-3d-assets.ps1)

It provides three production-tested methods:

| Method | Target Category | Algorithm & Verified Parameters | Output Spec |
| :--- | :--- | :--- | :--- |
| `ProcessIconToTransparentPng(src, dst, 512)` | `icons_3d/`, `pieces_3d/` | 4-edge BFS flood-fill from pure white `#FFFFFF` (`maxDiff <= 28 && chroma <= 18`), 1-ring boundary fringe feathering (`lum > 210 && chroma < 35`, `alphaF = clamp((248 - lum) / 42, 0, 1)`), tight non-bg bounding box + `6%` padding, `HighQualityBicubic` resample | `512×512` (or `256×256`) RGBA PNG |
| `ProcessTileFlushCropPng(src, dst, size)` | `boards_and_tiles_3d/` | Corner spread check (`< 60`), midpoint inward scan across all 4 sides stopping at color delta `> 42`, `+3px` inward safety inset to eliminate studio table halo, `HighQualityBicubic` resample | `256×256` (tiles) or `1024×1024` (boards) PNG |
| `ProcessCharacterToCutoutPng(src, dst, 512)` | `characters/` | Top-half perimeter backdrop mean + per-row side reference, **Sobel edge magnitude hard stop (`grad > 22.0`)** so bright white fur/porcelain/brass never leaks, center protection ellipse (`cx = 0.5w, cy = 0.52h`, `rx = 0.36w, ry = 0.42h`; outer `maxBgDist = 46, maxStep = 32`, inner `24 / 18`), 5×5 anti-aliased fringe + 1-pass edge blur, **bottom-pedestal anchor (`oyDraw = outSize - pad - dh`, `4%` pad)** | `512×512` RGBA PNG |

> **Critical Quality Note:** If an `image-generator` render leaves a light studio floor shadow under a puck or icon, regenerate with *"floating cleanly on solid pure white `#FFFFFF` with zero floor shadow"* rather than shipping a grey halo smudge.

---

## 4. Stage 3 — Phase 0 Visual Design Board & Local Figma Plugin

1. **Real Assets in Phase 0 (`design-board.html`):**
   - Serve `assets_store/<id>_<slug>/` via a local HTTP route (e.g., `/studio-assets/icons_3d/...`, `/studio-assets/boards_and_tiles_3d/...`, `/studio-assets/pieces_3d/...`, `/studio-assets/characters/...`).
   - Reference real `<img>` tags pointing to those processed 3D PNGs inside every phone artboard (`430×932` or `390×844`) with realistic CSS soft drop shadows (`filter: drop-shadow(0 6px 12px rgba(15, 23, 42, 0.22))`).
   - **Never** draw placeholder flat SVG coins, chests, boards, pucks, trophies, or emotes in Phase 0 boards.
2. **Local Figma Desktop Dev Plugin (Figma Starter Quota Bypass):**
   - If the Figma MCP server hits Starter-plan monthly write limits (`use_figma` quota error), generate a local plugin at `assets_store/<id>_<slug>/figma/`:
     - `manifest.json` (`"api": "1.0.0"`, `"editorType": ["figma"]`, `"documentAccess": "dynamic-page"`, `"networkAccess": { "allowedDomains": ["none"] }`)
     - `code.js` creating the Variable Collection (color/radius/spacing tokens) and all mobile screen artboards cleanly in Figma Desktop with **zero MCP quota consumption**.
   - Reference example: [assets_store/001_nonogram_studio_offline/figma/README.md](file:///d:/projects/admob100/assets_store/001_nonogram_studio_offline/figma/README.md).

---

## 5. Stage 4 — Unity URP Tactile Surface & Micro-Interaction Stack

Every Unity 6.3 LTS flagship game implements these core tactile building blocks (reference in `unity/games/game_001_nonogram_duel_studio/`):

1. **Custom SDF Bevel/Sheen UI Shader (`Emperor/UI/StudioGradientCard`):**
   - Source blueprint: [EmperorUI_StudioCard.shader](file:///d:/projects/admob100/unity/games/game_001_nonogram_duel_studio/Assets/Shaders/UI/EmperorUI_StudioCard.shader)
   - Key material properties:
     - `_TopColor`, `_BottomColor` (vertical Apple Arcade surface gradient)
     - `_LipColor`, `_LipHeight` (physical 3D bottom bevel lip, `0.07–0.11` UV on primary CTAs)
     - `_Specular` (`0.18–0.32` glossy upper rim highlight)
     - `_SheenSpeed` (`0.45–0.85` animated diagonal shimmer on primary hero CTA buttons)
     - `_Radius`, `_Aspect`, `_BorderColor`, `_BorderWidth` (crisp SDF anti-aliased rounded corners via `fwidth(d)`)
     - Full `Stencil` + `UNITY_UI_CLIP_RECT` support for `ScrollRect` / `RectMask2D`.
2. **Surface & Button Components:**
   - `StudioCardSurface`: Automatically keeps `_Aspect = rect.width / rect.height` synchronized on `OnRectTransformDimensionsChange` so corners stay mathematically circular across all aspect ratios (iPhone SE → iPhone 16 Pro Max → iPad → WebGL).
   - `TactileBevelButton`: Physical `-5px` Y-depression + `0.96` scale squash on pointer-down, `OutBack` spring rebound on pointer-up, subtle tactile sound trigger.
3. **3D Sprite Import & Runtime Binding:**
   - Import processed PNGs under `Assets/Resources/Art/` as `TextureImporterType.Sprite`, `SpriteMeshType.FullRect`, `alphaIsTransparency = true`, `mipmapEnabled = false` (UI) or `true` (3D/scaled board), `Bilinear`/`Trilinear`, uncompressed `RGBA32` or high-quality `ASTC 4x4` (mobile) to keep specular edges razor sharp.
   - Render boards, tiles, pucks, and strikers using the real studio-lit `Sprite` textures plus a subtly offset dark contact shadow sprite underneath (`rgba(15, 23, 42, 0.24)`, offset `(+2px, -4px)` matching the upper-left studio softbox).

---

## 6. Stage 5 — Mandatory Visual Realism QA Checklist

Before presenting Phase 0 boards or playable builds to the user, inspect rendered PNGs via `read_file` and verify **all 8 gates pass**:

- [ ] **Zero Unicode Emojis:** Zero emoji glyphs in UI text, buttons, pills, emotes, or code.
- [ ] **Zero Flat Clipart SVGs:** Coins, chests, trophies, flames, emotes, avatars, boards, tiles, and pieces are all real 3D studio-lit PNGs.
- [ ] **Utility SVGs Only:** Any remaining vector SVG is strictly a monochrome thin-stroke system control (back, close, gear, audio, share, lock, nav outline).
- [ ] **Crisp Alpha Cutouts:** Zero white/grey fringe halos or jagged pixelated edges on dark OR light porcelain surfaces.
- [ ] **Consistent Studio Lighting:** Upper-left softbox highlights + matching subtle lower-right contact shadows across board, pieces, and cards.
- [ ] **Zero Baked-In AI Text:** No garbled letters or artifacts inside generated 3D textures.
- [ ] **Physical UI Depth:** Primary CTA buttons and cards exhibit vertical gradient, top specular sheen, and physical bottom bevel lip.
- [ ] **Typography & Spacing:** Strictly `Outfit` + `Plus Jakarta Sans` + `JetBrains Mono`, max 2 Lobby header clusters, zero clipped text, zero active-gameplay banners.
