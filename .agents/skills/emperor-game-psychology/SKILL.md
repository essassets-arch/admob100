---
name: emperor-game-psychology
description: Ethical behavioral psychology, live multiplayer retention loops, and high-ARPDAU AdMob monetization standards for Emperor Smart Solutions flagship games. Built on Nir Eyal's Hooked Model and Yu-kai Chou's Octalysis framework with zero pay-to-win or predatory dark patterns.
---

# Emperor Game Psychology & AdMob Retention Playbook

Every flagship game must create a genuine daily return habit (Day-1, Day-7, Day-30 retention) while keeping monetization **100% ethical, cosmetic-only, and Rewarded-first**.

## 1. First 60 Seconds — Zero-Friction Competence Loop
- **Zero Day-1 Login Wall:** Authenticate silently via `POST /v1/auth/guest` on launch; offer **"Save Forever with Google / Apple"** only after the player has invested (e.g. reaching Arena 2 or Settings).
- **Instant Mastery:** Open into a 1-move guided clear or instant starter match so the player hears tactile combo audio, watches particles explode, and earns a Starter Chest inside 60 seconds.

## 2. Core Retention Pillars (Hooked + Octalysis)
1. **4-Slot Win Chest Dock (Zeigarnik Effect + Appointment Loop):**
   - 1v1 victories drop timed Win Chests into 4 visible lobby slots (`Bronze 15m`, `Silver 1h`, `Gold 3h`, `Emperor 6h`).
   - Only 1 chest unlocks by countdown at a time; players either return later (nudged by one inexact local notification outside 22:00–08:00 quiet hours) **or** watch 1 opt-in Rewarded Ad to unlock immediately.
2. **Zero-Dead-Lobby 5-Second Ghost Fallback:**
   - Live 1v1 matchmaking (`MatchmakerDO`) pairs real players within `±150` ELO (expanding cleanly).
   - If no human joins within **5 seconds**, the server seamlessly loads a skill-matched historical player replay from Cloudflare D1 (`ghost_replays`) using that replay's exact deterministic seed — guaranteeing instant competitive tension from Day 1 with zero stalled spinners.
3. **Live Competitive Counterplay & 1-Tap Rematch:**
   - Simultaneous 90-second same-seed duel with live tug-of-war score bar and real-time opponent 81-bit mini-board silhouette.
   - Clearing `2+` lines simultaneously fires `1–2` **Cracked Stone Attack blocks** onto the rival's grid.
   - Post-match Victory/Defeat sheet puts a giant **1-TAP REMATCH** button front-and-center with an 8-second live rival readiness badge.
4. **Win-Streak Fire Aura & Loss Aversion:**
   - `3+` consecutive wins ignite a visual Fire Aura on the player's avatar in Home Hub, Matchmaking VS Clash, and Leagues.
   - Losing a `3+` streak offers a single 5-second Streak Freeze rescue (consumable earned from Daily Calendar / Season Track or 1 opt-in Rewarded Ad).
5. **ELO Divisions + 30-Day Free Season Track + Private Friend Rooms:**
   - 6 competitive Arenas (`Bronze` → `Silver` → `Gold` → `Emerald` → `Obsidian` → `Emperor Crown`) with weekly Top-10 promotion zones.
   - 6-character Private Friend Room codes (`ZEN-48K`) for effortless WhatsApp/iMessage 1v1 invites.
   - 100% Free 30-Tier Season Track unlocking coins, Streak Freezes, avatar rings, and 3D sculpted tile skins.

## 3. High-ARPDAU Ethical AdMob Pacing
- **Rewarded Ads (~65% revenue — strictly opt-in):**
  - Instant Win Chest Unlock
  - `2×` Post-Match Coins on Victory Sheet
  - `2×` Daily Login Gift
  - Solo 3×3 Center Revive Blast / Piece Rotate Recharge
  - 24-Hour Free Trial of any 3D Tile Skin
  - Win-Streak Rescue
- **Interstitials (~25% revenue):**
  - Strictly between completed matches or Solo Game Over (`120–150s` minimum cooldown; max 8/session).
  - **Automatically suppressed** if the player watched a Rewarded Ad within the last 90 seconds or tapped **1-Tap Rematch**.
- **Adaptive Banner (~10% revenue):**
  - Lobby, Leagues, and Customize tabs ONLY — **hidden completely during active 1v1 or Solo gameplay**.
- **Compliance Mandatory:** Google UMP → iOS ATT → `MobileAds.Initialize()` → Preload, Settings GDPR/CCPA Privacy Options button, and Google Test Ad IDs in Editor/Debug builds.
