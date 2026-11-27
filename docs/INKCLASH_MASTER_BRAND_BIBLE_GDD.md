# INKCLASH — Master Brand Bible & Game Design Document (GDD)

> **Document Owner:** Emperor Smart Solutions  
> **Flagship Brand:** **InkClash** (*App Store / Play Store Subtitle:* `InkClash: Live Logic Duel`)  
> **Document Version:** `3.0 (360° Global \$1M Launch Edition)`  
> **Status:** Authoritative Studio Source of Truth

---

## 1. Historical Origin & Why This Game Can Become a Global Category Leader

### 1.1 Origin of the Puzzle (Tokyo, 1987)
- In **1987 in Tokyo**, Japanese graphics editor **Non Ishida** created glowing silhouette artworks by switching lights on and off across skyscraper windows—inventing a pure visual logic puzzle. Independently, Japanese puzzle designer **Tetsuya Nishio** published the same number-grid deduction mechanic.
- Named **Nonogram** after Non Ishida and popularized worldwide as **Picross** (Nintendo) and **Griddlers**, the puzzle enjoys **39+ years of universal cross-cultural love** across Japan, South Korea, North America, Europe, Latin America, and India.
- **Why players never burn out:** Unlike luck-based match-3 games or trivia games locked to one language, every square in a Nonogram is **100% pure deductive brainpower** (zero language barrier, zero luck, zero guessing)—and completing a board delivers a magical **hidden artwork reveal**.

### 1.2 The Market Gap & InkClash's Founding Motive
Existing Nonogram apps on the App Store and Google Play are stuck in 2012: flat black-and-white spreadsheets, silent clicks, lonely solo menus, and aggressive full-screen ad spam.

**InkClash's Motive:** Elevate classic Japanese ink-grid logic into **the world's first Social 3D Logic Studio & Live Mind Sport**, combining four proven \$100M+ consumer mobile pillars into one unmistakable brand:
1. **Collectible 3D Character Soul (*Subway Surfers*):** Every player owns and showcases interactive 360°-rotatable 3D Ink Master figurines with themed pedestals, signature animations, voices, and Offline Saga specialties.
2. **Cozy, Zero-Stress Offline Journey (*Candy Crush*):** A winding 1,050-stage Saga World Map across 20 themed Kyoto & Imperial chapters with **NO game-over countdown timer**—replaced by a thrilling **Decaying Golden Coin Vault** that rewards faster minds (`500 → 100` coins) while letting casual players finish stress-free.
3. **Heart-Pounding Real-Time PvP & Social Rooms (*Clash Royale*):** Live authoritative 1v1 races, instant Friend Room Codes (`INK-XXXX`), live opponent mini-grid silhouettes, animated battle emotes, and a Global Lounge Chat with clickable **1-Tap Join Room** battle cards.
4. **Unmistakable Brand Sound & Cognitive Prestige (*Snapchat* + *Chess.com*):** One proprietary 3-note ceramic-crystal sonic trademark (`sfx_brand_chime` + native iOS `.caf` & Android push notification sound) plus a globally shareable **Brain Speed Index (`BSI 50–200`, e.g., `Top 2.1% Worldwide`)**.

---

## 2. Brand Identity, Naming, Visual & Sonic Constitution

### 2.1 Consumer Brand Discipline (Zero Developer Jargon)
- Players **never** see engine names, shader names, font technicalities, or debug terms anywhere in the app, loading screen, share cards, or store pages. Every touchpoint speaks strictly in the warm, confident voice of **InkClash**.

### 2.2 Visual Identity (Apple Arcade Porcelain Studio)
- **Primary Canvas:** Porcelain Alabaster `#F6F7FA` with elevated Ceramic White `#FFFFFF` surfaces and recessed `#DFE6F1` puzzle trays.
- **Signature Action Palette:** Royal Cobalt (`#3B82F6 → #2563EB`), Kyoto Emerald (`#10B981 → #059669`), Kintsugi Crown Gold (`#FCD34D → #F59E0B`), Rival Coral (`#FB7185 → #F43F5E`), Imperial Violet (`#8B5CF6 → #6D28D9`).
- **Typography:** Display Impact **`Outfit` Black/Bold**, UI Body **`Plus Jakarta Sans` Bold/SemiBold**, Tabular Clocks/Scores/Codes **`JetBrains Mono` Bold** (rendered crisp via SDF16).
- **Zero Raw Unicode Emojis:** Strictly sculpted 3D icons, 3D ceramic/jade/wood/kintsugi tiles, and interactive 3D characters.

### 2.3 Proprietary Sonic Identity ("The Snapchat Effect")
- **InkClash Signature Chime (`sfx_brand_chime` / `brand_notify`):** 3-note ascending ceramic-wood + crystal triad (`E5 → B5 → E6`, `0.68s`) played on App Open, Match Found, Victory Stamp, Video Ad Outro, and OS Push Notifications (iOS `.caf` + Android `emperor_duel_alerts` raw channel).
- **Adaptive Dynamic Soundtrack:**
  - *Lobby & 3D Turntable:* Warm serene Kyoto koto + pentatonic marimba loop (`bgm_lobby_kyoto`).
  - *Offline Saga:* Cozy, zero-stress bamboo & kalimba focus groove (`bgm_saga_focus`).
  - *Live 1v1 PvP:* Energetic pulse (`bgm_duel_live`) that seamlessly crossfades into an adrenaline climax layer (`bgm_duel_climax`) when either player reaches `70%+` progress or the final `20 seconds`.
  - Automatic `-5 dB` music ducking during Character Voice Barks and the Signature Brand Chime.

---

## 3. Complete 360° Progression Hierarchy & Scoring Blueprint

InkClash enforces a **Single Source of Truth (SSOT)** across Offline encrypted saves and AWS Aurora PostgreSQL with **three clearly separated, never-confused player tracks**:

### Track 1 — Master Account Level (`LV 1 → LV 200+`)
- **What it measures:** Lifetime dedication across **BOTH** Offline Saga and Online Duels (Account XP).
- **What it unlocks:** Strict **Merit Character Unlock Gates** (all 20 Ink Masters require reaching their required Master Level + spending earned in-game Coins — **zero direct real-money pay-to-win shortcuts**).

### Track 2 — Offline / Cloud Saga World (`Stage 1 → 1,050+`, 20 Themed Chapters)
- **Truthful Start:** Every new account begins at **Stage 1 (`Kyoto Lantern`)** with `0` fake pre-completed stages.
- **Zero Time Limit + Decaying Golden Coin Vault:** Players never lose an offline stage to a countdown clock. Instead, a live Golden Coin Vault ticks smoothly across Admin-tunable tiers (5×5 / 7×7 base; scaled `1.6×` for `10×10`, `2.5×` for `15×15`):
  - `0:00 – 3:00` → **`500 Coins`** · **3 Stars (Master Speed)**
  - `3:01 – 4:00` → **`400 Coins`** · **2 Stars**
  - `4:01 – 5:00` → **`300 Coins`** · **2 Stars**
  - `5:01 – 7:00` → **`200 Coins`** · **1 Star**
  - `7:01+` → **`100 Coins` Permanent Floor** · **1 Star** (always rewarding to finish!)
- **3-Layer Stage Creation Engine (Never Repetitive):**
  1. *Stages 1–200 & Boss Nodes:* Curated recognizable full-color pixel-art silhouettes (`Kyoto Lantern`, `Kitsune Mask`, `Golden Koi`, `Sakura Fan`, `Origami Crane`, `Imperial Crown`, `Jade Dragon`, `Torii Gate`, `Great Wave`, etc.) revealing painted artwork into the player's **Art Album**.
  2. *Stages 201–1,050+:* Parametric 6-family visual archetypes (*Mandala*, *Heraldic Mirror*, *Skyline*, *Botanical*, *Origami Diagonal*, *Imperial Seal*) mathematically certified **zero-guess solvable** by our `O(N×K)` DP Depth Grader.
  3. *Candy Crush Sawtooth Curve:* Every 10 stages follow `Warm-Up → Rising Logic → Mini-Boss → Breather → Skill Spike → Chapter Boss`, with new seasonal chapters publishable OTA from the Founder Admin Panel.

### Track 3 — Live Global Competitive Arena (Authoritative AWS)
- **Live 1v1 Ranked & Friend Room Race (`INK-XXXX`):** Server holds the puzzle solution privately, sends **clues only** to both players, validates every move server-side, broadcasts live opponent mini-grid silhouettes + emotes + Cross-Clear Ink Splash attacks, and awards instant victory to **First to 100% Solve** (or highest valid score on clock end).
- **Room Code SSOT:** Never displays unregistered local dummy codes. Creating a room registers live in AWS (`04:59` TTL), changing board size updates the server room atomically, and Victory screen invites mint a fresh room.
- **Global Competitive ELO (`1,000 → 3,000+`):** Glicko-2/ELO strictly from Online Ranked PvP (`Bronze → Silver → Gold → Emerald → Obsidian → Emperor Crown`). Offline Saga never hurts Online ELO.
- **Brain Speed Index (`BSI 50 → 200`):** Measures *"how fast you think & deduce"* (`Top X.X% Worldwide`) updated **strictly on 100% completed boards** (forfeits never inflate BSI).
- **Personal Match Scoreboard Formula:**
  `Score = (ValidInk × 25) + (FirstCross × 5) + (ClearedLines × 65) + (CrossClears × 90) + FlawlessBonus(250 if 0 mistakes) - (Mistakes × 20)`

---

## 4. The 20 3D Ink Masters — Specialties, Themes & Fair Esports Split

- **3D Interactive Showcase:** All 20 Ink Masters stand on a swipe-to-rotate **360° URP 3D Turntable Stage** with themed pedestals, 3-point lighting, dynamic shadows, tap-to-perform signature animations, voice barks, and plug-and-play `.glb` model support.
- **Fair Esports Split:** Named Character Specialties activate in **Offline Saga** (and optional **Arcade Power Duel**) for deep collectible joy; **Global Ranked 1v1 ELO** enforces pure-skill parity (specialties shine as signature Ink Trails, 3D Victory Dances, and Voice Taunts).

| # | Name | Theme World | Specialty Name | Offline Saga Passive | Unlock Gate |
| :-: | :--- | :--- | :--- | :--- | :--- |
| 1 | Kitsune Hiro | Kyoto Bamboo Village | Origami Foresight | +15s Tier-1 500-Coin vault grace | Starter (LV 1) |
| 2 | Mochi Tanuki | Kyoto Bamboo Village | Matcha Calm | First mistake forgiven (0 penalty) | LV 3 + 180c |
| 3 | Sora Crane | Kyoto Bamboo Village | Sky Glimpse | Auto-marks 0-clue empty lines | LV 5 + 220c |
| 4 | Bento Shiba | Sakura River Crossing | Artisan Focus | +10% Account XP on 3-Star clear | LV 8 + 260c |
| 5 | Pebble Kappa | Sakura River Crossing | River Flow | +15 bonus coins per Cross-Clear | LV 11 + 300c |
| 6 | Nori Cat | Sakura River Crossing | Lucky Bell | 20% free +1 Hint drop on clear | LV 14 + 340c |
| 7 | Koi Ren | Golden Temple Terrace | Golden Upstream | +8% Saga Coin Vault payout | LV 18 + 480c |
| 8 | Sakura Yuki | Golden Temple Terrace | Blossom Drift | 15% slower coin decay after 3m | LV 22 + 520c |
| 9 | Daruma Ken | Golden Temple Terrace | Unbreakable Will | Shields first 2 Boss mistakes | LV 26 + 560c |
| 10 | Bamboo Bao | Jade Observatory | Zen Clarity | Highlights 1 deducible line (1x) | LV 32 + 600c |
| 11 | Lantern Hoot | Jade Observatory | Twilight Insight | Reveals 2 corner anchors (10x10+) | LV 38 + 640c |
| 12 | Origami Kero | Jade Observatory | Ninja Leap | +25s Tier-1 500-Coin vault grace | LV 45 + 680c |
| 13 | Tengu Raijin | Thunder Shrine Spire | Thunder Sweep | Auto-clears 1 starter row (10x10+) | LV 55 + 950c |
| 14 | Kintsugi Fox | Thunder Shrine Spire | 24K Repair | Turns 1st mistake into a hint | LV 65 + 1,100c |
| 15 | Shogun Kabuto | Imperial Cloud Citadel | Iron Formation | +15% Boss Stage coins & XP | LV 75 + 1,200c |
| 16 | Moon Usagi | Imperial Cloud Citadel | Starlight Hint | +1 free temp Hint every Saga stage | LV 85 + 1,300c |
| 17 | Obsidian Kuro | Imperial Cloud Citadel | Abyssal Precision | +20% Flawless zero-mistake coins | LV 92 + 1,450c |
| 18 | Emperor Ryu | Emperor Crown Peak | Imperial Mint | +15% Saga coins & +20s vault grace | LV 100 + 2,400c |
| 19 | Wave Spirit | Emperor Crown Peak | Tidal Reveal | Auto-clears 1 row+1 col (15x15) | LV 110 + 2,600c |
| 20 | Grandmaster Sumi | Emperor Crown Peak | Living Inkstone | +20% Coins, 1 Shield & +30s grace | LV 120 + 3,000c |

---

## 5. Social Cloud Sync, Safe Chat & Ethical \$1M Monetization

### 5.1 Cross-Device Cloud Login Providers (AWS Aurora PostgreSQL SSOT)
- **Zero Day-1 Login Wall:** Instant silent Guest session, seamlessly upgraded via **Google Sign-In**, **Sign in with Apple** *(mandatory on iOS)*, **Facebook Login** *(including iOS ATT Limited Login OIDC JWKS)*, or **Snapchat OAuth 2.0 + PKCE** *(syncs unique Snap ID → AWS save + Display Name + Bitmoji avatar)*.

### 5.2 Store-Compliant Social Chat (Apple 1.2 & Google Play UGC)
- **Active Match:** Fast preset Quick-Chat & animated emotes (never blocks the board with a keyboard).
- **Global / Country Lounge & Friend Room Chat:** Real-time channels (`#global`, `#country`, `#duel-invites`) with clickable **`JOIN LIVE ROOM INK-XXXX`** battle cards, automated profanity/PII scrubber, `1 msg / 2s` rate limit, 1-tap Report & Block, Under-13 Quick-Chat Safe Mode, and Admin Mute/Ban + Global Kill-Switch.

### 5.3 Ethical AdMob Honeymoon & Founder LiveOps Admin Panel
- **New-User Ad Honeymoon Shield:** Completely **AD-FREE for a player's first `4` games** (`adFreeFirstNGames = 4`, configurable live from the Web Admin Panel `apps/inkclash-admin/` in `< 60s` with zero App Store update!).
- **Zero Banner Ads During Active Gameplay:** Permanently enforced in code and Admin lock.
- **High-ARPDAU Ethical Mix:** Opt-in Rewarded Ads (`2×` Coins, Instant Chest, Streak Freeze, Extra Hint), gentle post-honeymoon Interstitials (`>= 150s` cooldown, suppressed after Rewarded or Rematch), No-Ads Monthly VIP Pass, and pure non-P2W cosmetics.

---

## 6. \$1,000,000 Global Marketing KPI Measurement Hierarchy

Before scaling full \$1M UA across Meta, TikTok, Google App Campaigns, and AppLovin, soft-launch cohorts must pass:
1. **Retention Gate:** `D1 ≥ 42%` · `D7 ≥ 16%` · `D30 ≥ 6%`
2. **Virality Gate:** Room-Code & Story-Share Organic K-Factor `≥ 0.25`
3. **Gameplay Health Gate:** Tutorial completion `> 85%`, zero Saga stage quit-spike `> 12%`, Matchmaking p95 `< 5s`
4. **Unit Economics Gate:** `D30 LTV > 1.3× CPI` (measured via AppsFlyer/Adjust MMP + SKAdNetwork 4.0)
5. **Technical SRE Gate:** Crash-Free Sessions `≥ 99.6%`, WebSocket Ack p95 `< 60ms`, REST p95 `< 120ms`.
