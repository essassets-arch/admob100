export interface DesignColorToken {
  role: string;
  hex: string;
  usage: string;
}

export interface ScreenBlueprint {
  id: string;
  title: string;
  purpose: string;
  adPlacement: string;
}

export interface MasterUiSpec {
  appId: string;
  slug: string;
  appName: string;
  category: string;
  iconPngPath: string;
  designLanguageName: string;
  inspirationLineage: string;
  whyNotAiSlop: string;
  navigationChrome: string;
  typography: {
    displayFont: string;
    bodyFont: string;
    numericFont: string;
    heroSize: string;
    bodySize: string;
  };
  palette: DesignColorToken[];
  screens: ScreenBlueprint[];
  signatureInteraction: string;
  adMobBlueprint: {
    bannerZone: string;
    rewardedTrigger: string;
    interstitialMoment: string;
    safeSpacingRule: string;
  };
  backupUxPlacement: string;
}

export const WAVE1_MASTER_UI_SPECS: MasterUiSpec[] = [
  {
    appId: "001",
    slug: "nonogram-studio-offline",
    appName: "Nonogram Studio Offline",
    category: "Brain, IQ & Logic Games",
    iconPngPath: "assets_store/001_nonogram_studio_offline/icon-1024.png",
    designLanguageName: "Kyoto Paper & Sumi Ink",
    inspirationLineage: "Japanese puzzle print magazines (Nikoli) × Muji stationery",
    whyNotAiSlop:
      "Rejects loud candy-crush gradients and glossy buttons. Uses warm unbleached Washi paper (#F7F3EA), razor-sharp 1px/2px Sumi ink borders, Prussian indigo filled tiles, and vermilion cross-marks so eyes stay relaxed for 45-minute offline sessions.",
    navigationChrome: "Zero bottom tab bar during play — top compact clue header + floating ergonomic thumb-dock (Fill / Cross / Undo / Hint) anchored cleanly above the AdMob safe buffer.",
    typography: {
      displayFont: "Fraunces (Editorial Serif)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (Tabular Clues)",
      heroSize: "26pt Bold",
      bodySize: "14pt Medium"
    },
    palette: [
      { role: "Washi Canvas", hex: "#F7F3EA", usage: "Main screen paper surface" },
      { role: "Board Card", hex: "#FFFDF9", usage: "Crisp puzzle grid surface" },
      { role: "Sumi Ink", hex: "#161614", usage: "Grid lines, 5x5 dividers & primary text" },
      { role: "Prussian Fill", hex: "#1D4E89", usage: "Solved filled cells & active tool" },
      { role: "Vermilion Mark", hex: "#D9482B", usage: "Cross-out X marks & error alerts" }
    ],
    screens: [
      { id: "board", title: "Live Picross Board", purpose: "Distraction-free interactive grid with auto-dimmed completed row/col clues and Fill/Cross thumb toggle.", adPlacement: "Bottom Adaptive Banner separated by 18dp hairline divider" },
      { id: "packs", title: "Daily & Grid Packs", purpose: "Magazine-index grid size selector (5x5 Warmup, 10x10 Classic, 15x15 Deep, 20x20 Master) + monthly streak calendar.", adPlacement: "Native card neatly below active monthly pack" },
      { id: "hint", title: "Smart Logic Hint Sheet", purpose: "Explains WHY a row is logically forced before revealing a cell — plus 1-tap Rewarded Video for 3 hints.", adPlacement: "Opt-in Rewarded Video button (highest eCPM)" }
    ],
    signatureInteraction: "Tap cells directly in the preview below to toggle Filled / Crossed / Empty and watch row clues dynamically complete in real time!",
    adMobBlueprint: {
      bannerZone: "Docked 50dp Adaptive Banner at bottom with 18dp solid Washi margin below thumb controls.",
      rewardedTrigger: "Zero-pressure 'Watch 1 ad -> +3 Logic Hints' or 'Unlock Past Month Archive'.",
      interstitialMoment: "Strictly after puzzle artwork reveal celebration (≥150s cooldown).",
      safeSpacingRule: "Thumb Fill/Cross toggle sits 22dp above banner divider to eliminate accidental taps."
    },
    backupUxPlacement: "Subtle 'Archive & Backup' drawer item showing Android/iCloud auto-backup status + 1-tap .essbackup export of solved puzzles."
  },
  {
    appId: "011",
    slug: "block-grid-zen-offline",
    appName: "Block Grid Zen Offline",
    category: "Offline Arcade & Board Games",
    iconPngPath: "assets_store/011_block_grid_zen_offline/icon-1024.png",
    designLanguageName: "Hinoki Woodcraft & Warm Brass",
    inspirationLineage: "Physical Japanese Yosegi wooden puzzle boxes × tactile tabletop craft",
    whyNotAiSlop:
      "Every clone uses harsh neon-blue blocks on black. We craft warm natural cedar/walnut wood-bevel blocks resting in recessed linen board slots with brass combo rings — warm, calm, and unmistakably premium.",
    navigationChrome: "Instant-into-board launch (zero splash menus). Minimalist top score/crown ribbon + bottom recessed 3-piece wooden tray.",
    typography: {
      displayFont: "Plus Jakarta Sans (ExtraBold)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (Score Ticker)",
      heroSize: "34pt ExtraBold",
      bodySize: "14pt Regular"
    },
    palette: [
      { role: "Linen Table", hex: "#F6EFE4", usage: "Warm tabletop background" },
      { role: "Recessed Tray", hex: "#E5D8C5", usage: "Empty board cells & piece dock" },
      { role: "Walnut Block", hex: "#8B5A2B", usage: "Primary placed wooden blocks" },
      { role: "Amber Cedar", hex: "#C87D32", usage: "Active combo highlight blocks" },
      { role: "Espresso Ink", hex: "#2C1D11", usage: "Scores, headings & tactile depth" }
    ],
    screens: [
      { id: "play", title: "Tactile Wood Grid", purpose: "Direct 9x9/6x6 placement arena with instant row/column combo highlight and 3-piece dock.", adPlacement: "Bottom Adaptive Banner strictly below recessed piece tray (20dp gap)" },
      { id: "skins", title: "Craft Materials Studio", purpose: "Switch between Hinoki Cedar, Smoked Walnut, Kyoto Slate, and Matcha Ceramic materials.", adPlacement: "Rewarded Video unlock for Smoked Walnut / Ceramic tactile pack" },
      { id: "revive", title: "Second-Chance Blast", purpose: "When no pieces fit, calm modal offers 3x3 center blast revive via 1 optional Rewarded Video.", adPlacement: "High-converting Rewarded Video revive + post-game Interstitial (150s cap)" }
    ],
    signatureInteraction: "Select a wooden piece from the tray and tap grid slots to place blocks and trigger live line clears with combo score updates!",
    adMobBlueprint: {
      bannerZone: "Anchored below piece tray with a solid 20dp raised linen ledge preventing thumb drag-overs.",
      rewardedTrigger: "1x per run '3x3 Blast Revive' OR 'Rotate Piece' power-up.",
      interstitialMoment: "Only when declining revive and starting a brand-new run (≥150s cooldown).",
      safeSpacingRule: "Drag gestures cancel cleanly above the tray bottom border — zero accidental banner drags."
    },
    backupUxPlacement: "Top-right gear sheet stores high scores, unlocked wood themes & daily streaks via automatic OS backup + portable export."
  },
  {
    appId: "021",
    slug: "offline-pdf-vault-toolkit",
    appName: "Offline PDF Vault Toolkit",
    category: "Document, PDF & Office Tools",
    iconPngPath: "assets_store/021_offline_pdf_vault_toolkit/icon-1024.png",
    designLanguageName: "Swiss Archival Binder",
    inspirationLineage: "Josef Müller-Brockmann Swiss Grid × Dieter Rams office instruments",
    whyNotAiSlop:
      "No bloated purple cloud upsells or busy banners. Uses stark paper-white architecture (#FFFFFF), crisp hairline grid borders (#E4E4E7), Signal Archival Red (#C81E1E), and a permanent hardware-style '0 BYTES UPLOADED · LOCAL ENGINE' trust strip.",
    navigationChrome: "Clean 2-mode top segmented header (`Tools | Local Vault`) + structured 2×3 Swiss action grid + pinned recent documents strip.",
    typography: {
      displayFont: "Plus Jakarta Sans (Bold)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (File Sizes & Pages)",
      heroSize: "24pt Bold",
      bodySize: "14pt Regular"
    },
    palette: [
      { role: "Pure Paper", hex: "#FFFFFF", usage: "Primary workspace & document cards" },
      { role: "Archival Gray", hex: "#F4F4F5", usage: "Tool cells & metadata strips" },
      { role: "Carbon Ink", hex: "#111113", usage: "Primary labels & structural lines" },
      { role: "Signal Red", hex: "#C81E1E", usage: "PDF emblem, primary CTA & lock badge" },
      { role: "Verified Green", hex: "#15803D", usage: "100% Local / Offline verification pill" }
    ],
    screens: [
      { id: "tools", title: "Swiss Tool Matrix", purpose: "6 primary local tools (Merge, Split, Compress, Reorder, Img->PDF, AES Lock) + permanent offline trust pill.", adPlacement: "Clean top-separated bottom Adaptive Banner" },
      { id: "compress", title: "On-Device Compress & Lock", purpose: "Live target-size slider comparing Original MB vs Estimated KB + optional AES-256 password toggle.", adPlacement: "Interstitial strictly AFTER local file finishes saving (≥150s cap)" },
      { id: "vault", title: "Local Files & Backup", purpose: "Searchable processed PDF list with instant WhatsApp/Email Share + `.essbackup` archive option.", adPlacement: "Rewarded Video to unlock batch >10-file merge queue" }
    ],
    signatureInteraction: "Drag the compression slider on Screen 2 to see live estimated PDF size reduction (e.g., 14.8 MB → 1.9 MB) and toggle AES-256 Lock!",
    adMobBlueprint: {
      bannerZone: "Docked bottom banner separated from tool cards by 16dp neutral strip.",
      rewardedTrigger: "'Watch 1 short video for Batch Queue (>10 PDFs) or Remove Stamp Preset'.",
      interstitialMoment: "Strictly on 'PDF Saved Successfully' confirmation transition (≥150s cooldown).",
      safeSpacingRule: "Primary red CTA sits inside card body, never flush against bottom banner."
    },
    backupUxPlacement: "Local Vault tab displays 'Stored Strictly On Device' + 1-tap Share/Export to user's own Google Drive or iCloud Files."
  },
  {
    appId: "031",
    slug: "loan-mortgage-emi-pro",
    appName: "Loan, Mortgage & EMI Pro",
    category: "Personal Finance & Calculators",
    iconPngPath: "assets_store/031_loan_mortgage_emi_pro/icon-1024.png",
    designLanguageName: "Zurich Private Banking Ledger",
    inspirationLineage: "Swiss wealth-management print statements × Financial Times editorial clarity",
    whyNotAiSlop:
      "Most finance calculators look like 2012 blue Excel forms. This uses warm ivory paper (#FCFBF7), deep Zurich British-racing forest (#0B3B2E), muted champagne gold (#B8893A), and high-craft serif figures (`Fraunces`) so complex mortgage numbers feel calm, authoritative, and trustworthy.",
    navigationChrome: "Editorial top underline ledger tabs (`Calculate | Compare | Prepay`) — zero bulky bottom icons crowding the calculation viewport.",
    typography: {
      displayFont: "Fraunces (Editorial Financial Serif)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (Tabular Currency)",
      heroSize: "34pt SemiBold",
      bodySize: "14pt Regular"
    },
    palette: [
      { role: "Ivory Ledger", hex: "#FCFBF7", usage: "Page background" },
      { role: "Statement White", hex: "#FFFFFF", usage: "Summary & amortization cards" },
      { role: "Zurich Forest", hex: "#0B3B2E", usage: "Hero KPI header & principal bar" },
      { role: "Champagne Gold", hex: "#B8893A", usage: "Interest portion & savings callout" },
      { role: "Slate Ink", hex: "#1C2421", usage: "Primary ledger copy" }
    ],
    screens: [
      { id: "calc", title: "EMI & Prepayment Lab", purpose: "Hero Monthly Payment card, Principal vs Interest split bar, and live interactive Extra Monthly Payment slider.", adPlacement: "Subtle bottom Adaptive Banner" },
      { id: "compare", title: "Bank A vs Bank B Split", purpose: "Side-by-side 2-column comparison highlighting exact lifetime interest difference with 'WINNER' gold seal.", adPlacement: "Clean below-fold native card" },
      { id: "schedule", title: "Amortization & PDF Export", purpose: "Crisp tabular yearly/monthly breakdown + 1-tap Rewarded PDF Amortization Report export.", adPlacement: "Rewarded Video to unlock multi-year Printable PDF Schedule" }
    ],
    signatureInteraction: "Drag the 'Extra Monthly Prepayment' slider right inside the phone to watch exact Years Cut & Total Interest Saved recalculate live!",
    adMobBlueprint: {
      bannerZone: "Anchored bottom banner with 18dp ivory buffer below interactive sliders.",
      rewardedTrigger: "'Watch 1 video -> Export Branded 30-Year PDF Amortization Schedule'.",
      interstitialMoment: "Only after PDF generation finishes (≥150s cooldown).",
      safeSpacingRule: "Slider thumbs stay in upper 65% of screen — zero proximity to banner."
    },
    backupUxPlacement: "Saved Scenarios shelf backed up automatically via OS Backup + encrypted `.essbackup` export."
  },
  {
    appId: "041",
    slug: "sound-meter-db-spectrum",
    appName: "Sound Meter (dB) & Spectrum",
    category: "Everyday Utilities & Device Tools",
    iconPngPath: "assets_store/041_sound_meter_db_spectrum/icon-1024.png",
    designLanguageName: "Braun / Teenage Engineering Instrument",
    inspirationLineage: "Dieter Rams Braun ET66 & T3 Radio × Teenage Engineering TP-7 field recorder",
    whyNotAiSlop:
      "Ditches fake sci-fi neon green oscilloscopes. Treats the phone as a precision anodized aluminum acoustic instrument (#EAE8E2 faceplate, matte graphite #1B1D1F dial window, tactile physical Signal Orange #F04E23 record switch, crisp 1px tick marks).",
    navigationChrome: "Direct hardware faceplate — zero traditional nav bar! Bottom physical rocker buttons switch cleanly between `METER`, `CAL`, and `LOGS`.",
    typography: {
      displayFont: "Space Grotesk (Technical Geometric)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (LED Readout)",
      heroSize: "48pt Bold",
      bodySize: "13.5pt Medium"
    },
    palette: [
      { role: "Matte Aluminum", hex: "#EAE8E2", usage: "Tactile hardware faceplate" },
      { role: "Instrument Display", hex: "#181A1C", usage: "High-contrast recessed dB screen" },
      { role: "Signal Orange", hex: "#F04E23", usage: "Active needle, REC button & alert ticks" },
      { role: "Acoustic Mint", hex: "#16A34A", usage: "Safe hearing zone (<70 dB)" },
      { role: "Engraved Graphite", hex: "#26282B", usage: "Hardware labels & micro-borders" }
    ],
    screens: [
      { id: "meter", title: "Live Acoustic Meter", purpose: "Recessed dark OLED-style VU arc + rolling 12-band spectrum bars + Min/Avg/Peak telemetry + physical REC button.", adPlacement: "Bottom Adaptive Banner visually framed below hardware chassis" },
      { id: "calibrate", title: "Calibration & WHO Tiers", purpose: "Precision -15 to +15 dB hardware mic offset dial + clear WHO hearing-safety decibel reference chart.", adPlacement: "Clean inline spacing" },
      { id: "logs", title: "Timestamped Evidence Logs", purpose: "Saved location-tagged noise recordings (Apartment HVAC, Street Traffic) with CSV/PDF evidence export.", adPlacement: "Rewarded Video to export timestamped Noise Evidence PDF/CSV" }
    ],
    signatureInteraction: "Toggle 'Simulate Room vs Street vs Concert' right inside the aluminum faceplate to watch the dB needle, spectrum bars, and WHO safety pill respond live!",
    adMobBlueprint: {
      bannerZone: "Separate bottom strip below the hardware rocker buttons (18dp metallic bezel gap).",
      rewardedTrigger: "'Watch 1 video -> Export Timestamped Evidence PDF/CSV Report'.",
      interstitialMoment: "Only after tapping 'Save & Export Session Log' (≥150s cooldown).",
      safeSpacingRule: "Hardware rocker buttons sit inside raised faceplate well above ad boundary."
    },
    backupUxPlacement: "Saved calibration offset & noise logs auto-backed up via OS Backup + CSV/JSON export."
  },
  {
    appId: "051",
    slug: "shift-work-rotating-roster",
    appName: "Shift Work & Rotating Roster",
    category: "Productivity & Time Mastery",
    iconPngPath: "assets_store/051_shift_work_rotating_roster/icon-1024.png",
    designLanguageName: "Nordic Hospital Clarity",
    inspirationLineage: "Scandinavian clinical signage × Apple Calendar / Things 3 serene precision",
    whyNotAiSlop:
      "Nurses and doctors check rosters bleary-eyed at 5 AM. No tiny text, no rainbow clutter — ultra-crisp daylight white (#FFFFFF), generous tap cells, colorblind-safe shift shapes (Amber Sun `D`, Indigo Half-Moon `E`, Navy Moon `N`, Sage `OFF`), and instant monthly paycheck math.",
    navigationChrome: "Full-width clean month calendar + sticky bottom quick-stamp shift brush bar (`D | E | N | OFF | OT`) for painting an entire year in 5 seconds.",
    typography: {
      displayFont: "Plus Jakarta Sans (Bold)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (Hours & Pay)",
      heroSize: "24pt Bold",
      bodySize: "14pt Medium"
    },
    palette: [
      { role: "Daylight White", hex: "#FFFFFF", usage: "Calendar grid canvas" },
      { role: "Soft Mist", hex: "#F4F7FA", usage: "Summary strip & header" },
      { role: "Day Shift Amber", hex: "#D97706", usage: "Day shift badge (D)" },
      { role: "Night Shift Navy", hex: "#1E3A8A", usage: "Night shift badge (N)" },
      { role: "Off Duty Sage", hex: "#0F766E", usage: "Rest days & estimated pay badge" }
    ],
    screens: [
      { id: "calendar", title: "Color Roster Calendar", purpose: "Interactive monthly grid showing D/E/N/OFF shifts, total scheduled hours, and live projected monthly paycheck.", adPlacement: "Top-separated Adaptive Banner below stamp bar" },
      { id: "patterns", title: "1-Tap Rotation Painter", purpose: "Pick 4-on/4-off, Pitman 2-2-3, Continental, or custom loop to auto-fill 12 months in one tap.", adPlacement: "Clean layout, zero mid-edit interruptions" },
      { id: "pay", title: "Overtime & Partner Sync", purpose: "Base rate + night differential + 1.5x overtime math + 1-tap clean PNG roster image share for family.", adPlacement: "Rewarded Video to unlock Dual-Partner Comparison & Yearly Pay PDF" }
    ],
    signatureInteraction: "Pick a shift stamp (`DAY`, `NIGHT`, `OFF`) below the calendar and tap any calendar day to repaint your shift and watch Hours & Pay update live!",
    adMobBlueprint: {
      bannerZone: "Docked at bottom below the shift-stamp tray with 18dp clear separator.",
      rewardedTrigger: "'Watch 1 video -> Compare Partner Roster Side-by-Side or Export Annual Pay PDF'.",
      interstitialMoment: "Only after exporting a shareable PNG/PDF roster (≥180s cooldown).",
      safeSpacingRule: "Stamp brush pills sit 20dp clear of ad unit."
    },
    backupUxPlacement: "Direct Layer-3 Google Drive `appDataFolder` / iCloud backup card inside Roster Settings so 3 years of shift history never vanish."
  },
  {
    appId: "061",
    slug: "hiit-tabata-boxing-timer",
    appName: "HIIT, Tabata & Boxing Timer",
    category: "Health, Fitness & Mindfulness",
    iconPngPath: "assets_store/061_hiit_tabata_boxing_timer/icon-1024.png",
    designLanguageName: "Kinetic Gym Wall-Clock (Swiss Sport)",
    inspirationLineage: "CrossFit wall LED timers × Nike Run Club bold kinetic typography",
    whyNotAiSlop:
      "Intentionally engineered to be read from 12 feet away through sweat: flips the ENTIRE viewport background cleanly between high-visibility Electric Volt (#C6F62A) on WORK, Signal Crimson (#E11D48) on REST, and Amber (#F59E0B) on PREP, with giant condensed tabular digits.",
    navigationChrome: "Zero clutter during active timer — full-bleed color canvas, giant Pause/Skip bar, and swipe-up Preset Deck.",
    typography: {
      displayFont: "Barlow Condensed (ExtraBold 800)",
      bodyFont: "Inter",
      numericFont: "Barlow Condensed (Tabular 96pt Clock)",
      heroSize: "92pt ExtraBold",
      bodySize: "15pt SemiBold"
    },
    palette: [
      { role: "Work Volt", hex: "#C6F62A", usage: "Full-bleed active interval state" },
      { role: "Rest Crimson", hex: "#E11D48", usage: "Full-bleed recovery interval state" },
      { role: "Prep Amber", hex: "#F59E0B", usage: "3-2-1 countdown phase" },
      { role: "Gym Pitch", hex: "#0B0C0E", usage: "High-contrast numerals on Volt / Preset Deck dark surface" },
      { role: "Chalk White", hex: "#FFFFFF", usage: "Numerals on Crimson & dark cards" }
    ],
    screens: [
      { id: "clock", title: "Full-Bleed Kinetic Clock", purpose: "Massive 12-foot readable countdown, round pip tracker (Round 4/8), next-interval preview, and instant Start/Pause.", adPlacement: "ZERO ads flashing during active workout — banner cleanly hidden in active timer mode!" },
      { id: "presets", title: "Workout Preset Decks", purpose: "1-tap Tabata 20/10, Boxing 12×3m, Kettlebell EMOM, and Custom Circuit Builder.", adPlacement: "Clean Adaptive Banner docked on Preset Selection screen" },
      { id: "summary", title: "Session Complete Card", purpose: "Total work time, rounds crushed, weekly streak flame + instant Restart.", adPlacement: "Post-workout natural transition Interstitial (≥180s cap) + Rewarded Voice Cue Pack" }
    ],
    signatureInteraction: "Tap 'Switch Phase (WORK / REST / PREP)' or hit Play/Pause inside the gym clock to experience the full-bleed color state flip live!",
    adMobBlueprint: {
      bannerZone: "Shown ONLY on Preset Deck & Settings — automatically hidden during live workout so athletes never mis-tap!",
      rewardedTrigger: "'Watch 1 video -> Unlock Custom Spoken Exercise Cue Builder or CSV History'.",
      interstitialMoment: "Strictly on the post-workout 'Workout Crushed' summary exit (≥180s cooldown).",
      safeSpacingRule: "Giant Start/Pause button sits centered; zero ads near workout controls."
    },
    backupUxPlacement: "Custom workout circuits & training streak auto-backed up via OS Backup + portable `.essbackup`."
  },
  {
    appId: "071",
    slug: "spaced-repetition-cards-sm2",
    appName: "Spaced Repetition Cards (SM-2)",
    category: "Education & Exam Prep",
    iconPngPath: "assets_store/071_spaced_repetition_cards_sm2/icon-1024.png",
    designLanguageName: "Oxford Index Card & Fountain Ink",
    inspirationLineage: "Classic physical 3×5 ruled study index cards × serene academic typography",
    whyNotAiSlop:
      "Anki looks like Windows 98; Quizlet feels like a loud arcade. We elevate studying into a calm, tactile physical index card floating on warm library paper (#F4F1EA), complete with a subtle red top header rule, Oxford Blue ink (#163A70), and crisp SM-2 interval buttons.",
    navigationChrome: "Minimalist deck progress bar at top + centered tactile flip card + bottom 4-button SM-2 recall rail (`Again | Hard | Good | Easy`).",
    typography: {
      displayFont: "Fraunces (Academic Serif)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (SM-2 Intervals)",
      heroSize: "22pt SemiBold",
      bodySize: "15pt Regular"
    },
    palette: [
      { role: "Library Desk", hex: "#EFECE4", usage: "Warm outer study canvas" },
      { role: "Index Card", hex: "#FFFDF8", usage: "Tactile 3×5 card surface" },
      { role: "Oxford Ink", hex: "#163A70", usage: "Primary headings & deck progress" },
      { role: "Margin Crimson", hex: "#C2413B", usage: "Classic index-card top rule & Again button" },
      { role: "Mastery Emerald", hex: "#15803D", usage: "Good / Easy SM-2 interval badges" }
    ],
    screens: [
      { id: "study", title: "Interactive Flip Card", purpose: "Tap card to flip Question → Answer (with Cloze highlight) and rate recall with exact SM-2 next-review intervals.", adPlacement: "Zero intrusive ads mid-card — unobtrusive top-separated banner only on Deck Home" },
      { id: "decks", title: "Decks & Due Queue", purpose: "Clean subject folders (Neuroanatomy, AWS Solutions, Spanish B2) showing exact New / Learning / Due counts + CSV import.", adPlacement: "Clean Native Ad slot below deck list" },
      { id: "forecast", title: "Retention & Forecast", purpose: "14-day upcoming review workload bars + yearly study heatmap + Drive/iCloud Sync card.", adPlacement: "Rewarded Video to unlock Exam Cram Mode or Bulk >500 CSV Import" }
    ],
    signatureInteraction: "Tap the physical ruled index card inside the phone preview to flip between the Cloze Question and Answer, then tap Good/Easy to advance cards!",
    adMobBlueprint: {
      bannerZone: "Placed on Decks Home & Forecast screens only — zero distractions on active study card!",
      rewardedTrigger: "'Watch 1 video -> Unlock Exam Cram Ahead Mode or Bulk CSV/Anki Deck Import'.",
      interstitialMoment: "Strictly after finishing the entire daily Due Queue ('All Caught Up!') (≥180s cooldown).",
      safeSpacingRule: "4 SM-2 rating buttons stay cleanly isolated with zero banner beneath them."
    },
    backupUxPlacement: "Layer-3 Google Drive `appDataFolder` / iCloud Backup badge prominently displayed on Decks screen so 5,000 flashcards are always safe."
  },
  {
    appId: "081",
    slug: "diy-paint-tile-concrete-pro",
    appName: "DIY Paint, Tile & Concrete Pro",
    category: "Home, Cooking & DIY Tools",
    iconPngPath: "assets_store/081_diy_paint_tile_concrete_pro/icon-1024.png",
    designLanguageName: "Architect's Blueprint & Measuring Tape",
    inspirationLineage: "Prussian cyanotype architectural drawings × contractor jobsite clarity",
    whyNotAiSlop:
      "Feels unmistakably built for real renovation projects: a Prussian Blueprint header (#102E52) featuring live architectural room-dimension sketches above crisp drafting-grid white cards (#FAFBFD) and high-visibility Safety Orange (#EA580C) purchase totals.",
    navigationChrome: "Blueprint visual room header + scrollable drafting-spec inputs + sticky bottom 'Exact Material Takeoff' bar.",
    typography: {
      displayFont: "Space Grotesk (Architectural Bold)",
      bodyFont: "Inter",
      numericFont: "JetBrains Mono (Dimensions & Quantities)",
      heroSize: "28pt Bold",
      bodySize: "14pt Medium"
    },
    palette: [
      { role: "Drafting Paper", hex: "#FAFBFD", usage: "Main spec canvas with subtle grid" },
      { role: "Prussian Blueprint", hex: "#102E52", usage: "Live visual dimension schematic header" },
      { role: "Contractor Orange", hex: "#EA580C", usage: "Exact Cans/Boxes result & CTA" },
      { role: "Blueprint Line", hex: "#93C5FD", usage: "Schematic dimension arrows" },
      { role: "Graphite Ink", hex: "#1E293B", usage: "Field labels & takeoff totals" }
    ],
    screens: [
      { id: "paint", title: "Room Paint & Cutouts", purpose: "Live blueprint wall schematic + Width/Height/Coats & Door/Window subtraction -> exact Paint Gallons & cost.", adPlacement: "Bottom Adaptive Banner below takeoff bar" },
      { id: "hub", title: "8-Material Calculator Hub", purpose: "Paint, Floor Tile + Grout, Concrete Bags, Drywall, Wallpaper, Mulch, Fence & Lumber with Imperial/Metric toggle.", adPlacement: "Clean inline spacing" },
      { id: "list", title: "Hardware Shopping List", purpose: "Multi-room combined checklist ready for Home Depot / Lowe's aisle + Rewarded PDF estimate export.", adPlacement: "Rewarded Video to export Multi-Room Contractor PDF Shopping List" }
    ],
    signatureInteraction: "Adjust Room Perimeter, Wall Height, Coats, and Windows/Doors right inside the phone to watch exact Paint Gallons & Total Cost recalculate live!",
    adMobBlueprint: {
      bannerZone: "Docked bottom banner separated cleanly from stepper inputs by 18dp solid bar.",
      rewardedTrigger: "'Watch 1 video -> Export Multi-Room Hardware Store Shopping List PDF'.",
      interstitialMoment: "Only after saving a completed multi-room project estimate (≥150s cooldown).",
      safeSpacingRule: "Stepper +/- controls positioned well above bottom sticky takeoff card."
    },
    backupUxPlacement: "Multi-room renovation projects backed up via OS Backup + portable `.essbackup`."
  },
  {
    appId: "091",
    slug: "creator-teleprompter-studio",
    appName: "Creator Teleprompter Studio",
    category: "Creator & Niche Micro-Studios",
    iconPngPath: "assets_store/091_creator_teleprompter_studio/icon-1024.png",
    designLanguageName: "Cinema Director Monitor (Anamorphic HUD)",
    inspirationLineage: "RED / Blackmagic Cinema camera monitors × clean studio broadcast ergonomics",
    whyNotAiSlop:
      "Intentionally pitch-matte cinema black (#090A0D) to eliminate screen glare on studio glasses/teleprompter glass! Features an authentic camera viewfinder framing bracket, glowing Tungsten Amber (#F59E0B) eye-line pointer right beside the front lens, REC tally red (#EF4444), and tactile hardware transport controls.",
    navigationChrome: "Full-screen prompter stage with auto-dimming studio transport dock (Play/Pause, WPM Speed, Font Size, Rig Mirror Flip).",
    typography: {
      displayFont: "Space Grotesk (Studio Sans)",
      bodyFont: "Plus Jakarta Sans (High-Legibility Prompter Script)",
      numericFont: "JetBrains Mono (Timecode & WPM)",
      heroSize: "24pt SemiBold Script",
      bodySize: "14pt Medium"
    },
    palette: [
      { role: "Matte Monitor Black", hex: "#090A0D", usage: "Zero-glare prompter stage" },
      { role: "Studio Bezel", hex: "#16181F", usage: "Transport dock & script cards" },
      { role: "Tungsten Eye-Line", hex: "#F59E0B", usage: "Lens-level reading focus marker" },
      { role: "Tally REC Red", hex: "#EF4444", usage: "Live recording indicator & active play" },
      { role: "Broadcast White", hex: "#F8FAFC", usage: "Crisp high-contrast scrolling script" }
    ],
    screens: [
      { id: "prompter", title: "Live Scrolling Prompter", purpose: "Smooth WPM script scroller with tungsten eye-line arrows, live Play/Pause, WPM slider & 1-tap Mirror Flip for glass rigs.", adPlacement: "ZERO ads visible during live prompter playback!" },
      { id: "scripts", title: "Scripts & Time Estimator", purpose: "Local script folders with exact spoken duration badges (e.g., '1m 42s @ 140 WPM') + .md/.txt import.", adPlacement: "Clean Adaptive Banner on Scripts Library screen" },
      { id: "rig", title: "Rig & Camera Overlay", purpose: "Horizontal/Vertical glass-rig mirror presets, Bluetooth pedal mapping & Front-Camera overlay toggle.", adPlacement: "Rewarded Video to unlock Front-Camera Framing Overlay or Unlimited Scripts" }
    ],
    signatureInteraction: "Hit PLAY right inside the director monitor to watch the script smoothly scroll past the Tungsten Eye-Line marker, adjust WPM speed, and toggle Rig Mirror Flip!",
    adMobBlueprint: {
      bannerZone: "Displayed ONLY on Scripts Library & Settings — completely removed during live filming!",
      rewardedTrigger: "'Watch 1 video -> Unlock Front-Camera Overlay Mode (24h) or Unlimited Scripts'.",
      interstitialMoment: "Strictly after ending a take and returning to the Scripts Library (≥180s cooldown).",
      safeSpacingRule: "Transport Play/Pause button isolated on full-screen monitor with zero ads."
    },
    backupUxPlacement: "Script vault backed up automatically via OS Backup + Layer-3 Google Drive `appDataFolder` / iCloud sync."
  }
];
