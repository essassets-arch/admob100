// Emperor Smart Solutions — #001 Nonogram Duel Studio
// Official Local Figma Development Plugin (Zero MCP Quota Required)
// Imports Porcelain Alabaster design variables, typography tokens, and all 10 mobile frames (390x844)
// into Figma Desktop (Plugins -> Development -> Import plugin from manifest...).

const TOKENS = {
  bgCanvas: { r: 0.965, g: 0.969, b: 0.980 },       // #F6F7FA Porcelain Alabaster
  surface: { r: 1, g: 1, b: 1 },                     // #FFFFFF Ceramic Elevated
  trayRecessed: { r: 0.875, g: 0.902, b: 0.945 },    // #DFE6F1 Recessed Ceramic Tray
  cobaltPrimary: { r: 0.145, g: 0.388, b: 0.922 },   // #2563EB Royal Cobalt
  cobaltDeep: { r: 0.114, g: 0.278, b: 0.722 },      // #1D47B8 Cobalt 3D Lip
  emerald: { r: 0.020, g: 0.588, b: 0.412 },         // #059669 Kyoto Emerald
  gold: { r: 0.961, g: 0.620, b: 0.043 },            // #F59E0B Kintsugi Gold
  coral: { r: 0.957, g: 0.247, b: 0.369 },           // #F43F5E Coral Crimson
  inkPrimary: { r: 0.059, g: 0.090, b: 0.165 },      // #0F172A Deep Ink Slate
  inkMuted: { r: 0.392, g: 0.455, b: 0.545 },        // #64748B Muted Slate
  darkStage: { r: 0.067, g: 0.094, b: 0.153 }        // #111827 Arena Clash Backdrop
};

const SCREENS = [
  { id: "01_Home_Battle_Hub", title: "Home & Live 1v1 Battle Hub", dark: false, banner: true,
    note: "Max 2 header pills (Avatar+ELO+Fire Aura | Coins). 3D Hero PLAY 1v1 DUEL CTA, 4-Slot Win Chests, 3D Sculpted HUD icons only." },
  { id: "02a_Match_Reel_Spinning", title: "Matchmaking — Both-Way Scrolling Reels", dark: true, banner: false,
    note: "Left column scrolls DOWN locking Player Ink Master; Right column simultaneously scrolls UP cycling rival portraits synced to sfx_reel_tick.wav." },
  { id: "02b_Match_VS_Slam_Lock", title: "Matchmaking — VS Lightning Slam Lock", dark: true, banner: false,
    note: "Diagonal Royal Cobalt vs Coral split, spring overshoot character lock, 3D Duel Crest VS clash, sfx_vs_clash_gong.wav + camera shake." },
  { id: "03_Live_1v1_Nonogram_Board", title: "Live 1v1 Nonogram Board (ZERO BANNER)", dark: false, banner: false,
    note: "STRICT ZERO BANNER AD. Dual Ink Master portraits, Tug-of-War meter, live opponent silhouette mini-board, recessed 10x10 ceramic board, 3D tool dock." },
  { id: "04_Victory_Defeat_Rematch", title: "Victory Podium & 1-Tap Rematch", dark: false, banner: false,
    note: "Winning Ink Master podium, revealed pixel art, +28 ELO, Win Chest drop, giant Cobalt 1-Tap REMATCH (8s) + Emerald 2x COINS Rewarded Ad CTA." },
  { id: "05_Character_Roster_Gallery", title: "20 Ink Masters Sculpted Roster", dark: false, banner: true,
    note: "Hero 3D turntable pedestal, Common/Rare/Epic/Legendary tabs, all 20 sculpted vinyl/porcelain characters with signature ink trail & victory quote." },
  { id: "06_Solo_Saga_&_Daily", title: "Solo Kyoto Saga (1,050 Levels) & Daily", dark: false, banner: true,
    note: "Winding Kyoto ceramic Saga trail (5x5 to 20x20), Today's 10x10 Zero-Guess Daily Folio, 7-Day Escalating Streak Calendar with Streak Freeze." },
  { id: "07_Leagues_&_Friend_Room", title: "ELO Arenas & Private Friend Room", dark: false, banner: true,
    note: "6 Competitive Arenas (Bronze -> Emperor Crown), 30-player Promotion/Demotion zone ladder, 6-char NONO-48K Private Friend Room." },
  { id: "08_Season_Pass_&_Customize", title: "30-Tier Free Season Track & 3D Tile Studio", dark: false, banner: true,
    note: "100% Free 30-Tier Season Track, 3D Tile Skins (Cobalt Ceramic, Kyoto Jade, Gold Kintsugi, Hinoki Wood), AES-256-GCM Encrypted Vault." },
  { id: "09_Interactive_How_To_Play", title: "Candy-Crush-Style Guided 3-Step Onboarding", dark: false, banner: false,
    note: "Interactive 3-step live 5x5 Ink Stamp tutorial + starter checklist quests so brand-new players master Nonogram overlap logic in 25 seconds." }
];

async function run() {
  const fonts = await figma.listAvailableFontsAsync();
  const pickFont = (family, preferred) => {
    const matches = fonts.filter(f => f.fontName.family === family);
    for (const style of preferred) {
      const hit = matches.find(m => m.fontName.style === style);
      if (hit) return hit.fontName;
    }
    return matches[0] ? matches[0].fontName : { family: "Inter", style: "Regular" };
  };

  const displayBold = pickFont("Outfit", ["ExtraBold", "Extra Bold", "Bold"]);
  const uiSemi = pickFont("Plus Jakarta Sans", ["SemiBold", "Semi Bold", "Bold", "Medium"]);
  const uiReg = pickFont("Plus Jakarta Sans", ["Regular", "Medium"]);
  const monoBold = pickFont("JetBrains Mono", ["Bold", "SemiBold", "Regular"]);

  await Promise.all([
    figma.loadFontAsync(displayBold),
    figma.loadFontAsync(uiSemi),
    figma.loadFontAsync(uiReg),
    figma.loadFontAsync(monoBold),
  ]);

  // 1. Create Variable Collection: Emperor Tokens
  const col = figma.variables.createVariableCollection("Emperor Nonogram Tokens");
  const modeId = col.modes[0].modeId;
  for (const [k, v] of Object.entries(TOKENS)) {
    const vr = figma.variables.createVariable(`color/${k}`, col, "COLOR");
    vr.setValueForMode(modeId, v);
  }

  const page = figma.currentPage;
  page.name = "001 Nonogram Duel Studio — Apple Arcade Master UI";
  const created = [];

  // 2. Build all 10 Mobile Artboards (390x844) cleanly spaced in a 2x5 studio grid
  SCREENS.forEach((sc, idx) => {
    const colIdx = idx % 5;
    const rowIdx = Math.floor(idx / 5);
    const frame = figma.createFrame();
    frame.name = sc.id;
    frame.resize(390, 844);
    frame.x = colIdx * 450;
    frame.y = rowIdx * 940;
    frame.cornerRadius = 36;
    frame.clipsContent = true;
    frame.fills = [{ type: "SOLID", color: sc.dark ? TOKENS.darkStage : TOKENS.bgCanvas }];

    // Header badge
    const header = figma.createFrame();
    header.name = "Header";
    header.resize(358, 64);
    header.x = 16;
    header.y = 48;
    header.cornerRadius = 18;
    header.fills = [{ type: "SOLID", color: sc.dark ? { r: 0.12, g: 0.16, b: 0.24 } : TOKENS.surface }];
    frame.appendChild(header);

    const tTitle = figma.createText();
    tTitle.fontName = displayBold;
    tTitle.fontSize = 18;
    tTitle.characters = sc.title;
    tTitle.x = 16;
    tTitle.y = 14;
    tTitle.fills = [{ type: "SOLID", color: sc.dark ? TOKENS.surface : TOKENS.inkPrimary }];
    header.appendChild(tTitle);

    const tBadge = figma.createText();
    tBadge.fontName = monoBold;
    tBadge.fontSize = 11;
    tBadge.characters = sc.banner ? "AD POLICY: LOBBY BANNER ALLOWED" : "AD POLICY: ZERO BANNER SAFE ZONE";
    tBadge.x = 16;
    tBadge.y = 40;
    tBadge.fills = [{ type: "SOLID", color: sc.banner ? TOKENS.gold : TOKENS.emerald }];
    header.appendChild(tBadge);

    // Spec card inside body
    const card = figma.createFrame();
    card.name = "ArtDirectionSpec";
    card.resize(358, 560);
    card.x = 16;
    card.y = 128;
    card.cornerRadius = 24;
    card.fills = [{ type: "SOLID", color: sc.dark ? { r: 0.10, g: 0.14, b: 0.22 } : TOKENS.surface }];
    card.strokes = [{ type: "SOLID", color: TOKENS.trayRecessed }];
    card.strokeWeight = 1.5;
    frame.appendChild(card);

    const tNote = figma.createText();
    tNote.fontName = uiReg;
    tNote.fontSize = 14;
    tNote.resize(326, 200);
    tNote.x = 16;
    tNote.y = 24;
    tNote.characters = `${sc.note}\n\nDrop generated PNGs from:\nassets_store/001_nonogram_studio_offline/\n• icons_3d/ (10 transparent 3D PNGs)\n• tiles_3d/ (4 flush 3D ceramic/wood PNGs)\n• characters/ (20 sculpted 3D Ink Masters)\n\nFull pixel-accurate interactive preview:\ntools/nonogram-duel-qa/public/design-board.html`;
    tNote.fills = [{ type: "SOLID", color: sc.dark ? { r: 0.85, g: 0.90, b: 0.96 } : TOKENS.inkPrimary }];
    card.appendChild(tNote);

    // Primary 3D CTA preview button
    const cta = figma.createFrame();
    cta.name = "Primary_3D_CTA";
    cta.resize(326, 58);
    cta.x = 16;
    cta.y = 480;
    cta.cornerRadius = 18;
    cta.fills = [{ type: "SOLID", color: TOKENS.cobaltPrimary }];
    cta.effects = [{ type: "DROP_SHADOW", color: { ...TOKENS.cobaltDeep, a: 1 }, offset: { x: 0, y: 5 }, radius: 0, visible: true, blendMode: "NORMAL" }];
    card.appendChild(cta);

    const ctaText = figma.createText();
    ctaText.fontName = displayBold;
    ctaText.fontSize = 16;
    ctaText.characters = "PLAY LIVE 1v1 DUEL";
    ctaText.x = 84;
    ctaText.y = 19;
    ctaText.fills = [{ type: "SOLID", color: TOKENS.surface }];
    cta.appendChild(ctaText);

    page.appendChild(frame);
    created.push(frame);
  });

  figma.viewport.scrollAndZoomIntoView(created);
  figma.closePlugin("Emperor #001 Nonogram Duel Studio — 10 Artboards & Design Tokens Created!");
}

run();
