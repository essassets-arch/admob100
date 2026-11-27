# Emperor Smart Solutions — Global Game Visual Realism Standard (`admob100`)

These studio visual standards are mandatory for **every game and consumer app** built in this workspace.

## 1. Load Visual Director Skill First
Before designing or implementing any game screen, icon, emote, board, tile, playing piece, avatar, Phase 0 design board, or Unity/mobile UI, you MUST read:
- `.agents/skills/emperor-global-ui-director/SKILL.md`
- `.agents/skills/emperor-global-ui-director/references/realistic-3d-asset-pipeline.md`

## 2. Hard Visual Realism Rules (Zero Exceptions Across All Games)
1. **ZERO Unicode Emojis:** Never render raw Unicode emojis (`🪙`, `🏆`, `🔥`, `👑`, `🎁`, `⚡`, `🎯`, `👏`, `✨`, etc.) anywhere in UI chrome, buttons, HUD pills, emotes, notifications, or design boards.
2. **ZERO Flat Clipart / Emoji-Style SVGs for Game Art:** Never draw flat 2D vector clipart or plain colored geometric circles/boxes for coins, chests, trophies, flames, crowns, powerups, reaction emotes, avatars, boards, tiles, pucks, strikers, or game pieces. Restrict monochrome thin-stroke SVGs strictly to minimal system utility chrome (back arrow, close `X`, settings gear, sound toggle, share/copy, lock, simple nav outlines).
3. **Mandatory Nonogram `#001` Photorealistic 3D Studio Pipeline:** Every game-world object, reward icon, reaction medallion, board/tile surface, playing piece, and avatar MUST be produced as a photorealistic, studio-lit 3D PBR transparent/flush PNG (via `image-generator` + the C# `LockBits` cutout pipeline in `assets_store/<id>_<slug>/scripts/process-3d-assets.ps1`), mirrored into Unity `Assets/Resources/Art/`.
4. **Real 3D Assets in Phase 0 Sign-Off:** Phase 0 `design-board.html` and captured screenshots MUST render the **actual processed 3D PNGs** — never submit flat SVG placeholders for visual approval.
5. **Tactile Unity URP Surface Stack:** Frame game UI with the custom URP SDF shader (`Emperor/UI/StudioGradientCard` — gradient, top specular sheen, physical bottom bevel lip) + `StudioCardSurface` + `TactileBevelButton`, and apply real studio-lit 3D sprites with subtle directional contact shadows on all gameplay boards and pieces.
6. **Mandatory Visual Inspection Before Delivery:** Visually inspect processed PNG cutouts and rendered screenshots (`read_file`) before presenting work to the user. Reject and regenerate any asset with flat clipart/emoji vibes, white alpha halos, baked-in AI text, or clipped UI.
7. **Typography & Ad Hygiene:** Use strictly `Outfit` (Display), `Plus Jakarta Sans` (UI/Body), and `JetBrains Mono` (Tabular Telemetry); zero curly serifs; zero developer jargon in consumer UI; zero banner ads during active gameplay.
