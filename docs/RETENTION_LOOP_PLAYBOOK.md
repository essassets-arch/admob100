# Brand Retention Loop Playbook — The 4 Mandatory Pillars

AdMob revenue compounds on **Day-7 and Day-30 retention**, not raw Day-1 downloads. Every Emperor Smart Solutions app implements this exact **4-Pillar Retention Contract** via `@emperor/core-retention` + `@emperor/core-notifications` (Expo) and `com.emperorsmartsolutions.core` (Unity 6).

---

## Pillar 1: Call User Daily (Smart Rolling 7-Day Local Notifications)
- **Permission Priming (Never Buried in Settings)**: Present a clean, value-driven opt-in sheet immediately after Day-1 onboarding or the player's first win (*"Get your daily reward & streak shield reminder at 9 AM"*). Roll back UI state cleanly if OS permission is denied.
- **Android 14/15 Google Play Policy Safety**:
  - Register explicit Android Notification Channels (`daily_rewards`, `streak_guard`, `league_alerts`).
  - Enable `RECEIVE_BOOT_COMPLETED` / reboot rescheduling so reminders survive phone restarts.
  - **STRICTLY FORBIDDEN**: Never request `SCHEDULE_EXACT_ALARM` on non-alarm apps (causes Google Play rejections). Always schedule inexact/best-effort daily triggers.
- **Quiet-Hours Protection**: Clamp all notifications cleanly inside `08:00–21:30` local time.
- **Rolling 7-Day Personalized Queue** (refreshed on every app open/background, each carrying a deep-link `route`):
  1. **Day +1 Morning (`09:00`)**: Daily Challenge / Daily Reward Chest ready (`route: "daily"`).
  2. **Day +1 Evening (`19:30`, conditional if today's session incomplete)**: Streak-at-Risk + Named Rival Overtake (*"Aria just passed you for #4 in Silver Queue!"*, `route: "queue"`).
  3. **Day +2 (`48h` inactive)**: Comeback Bonus (*"Your Streak Freeze + 150 Coins are waiting"*, `route: "daily"`).
  4. **Day +4 (`96h` inactive)**: Weekend / Chapter Challenge reminder.
  5. **Day +7 (`168h` inactive)**: Welcome-back Gift Box.
  6. **Sunday (`18:00`)**: Weekly League Promotion Finale countdown (`route: "queue"`).

---

## Pillar 2: Daily Rewards & Soft Economy
- **Unified Local Wallet**: `coins`, `stars`, `streakFreezes`, `xp`, `rankLevel` stored in structured local storage (synced via OS Auto Backup + `.essbackup` v2).
- **7-Day Escalating Login Calendar**:
  - Day 1: `+50 Coins` · Day 2: `+75 Coins` · Day 3: `+1 Hint / Booster` · Day 4: `+120 Coins` · Day 5: `+1 Streak Freeze` · Day 6: `+180 Coins` · **Day 7 Grand Chest**: `+350 Coins + Exclusive Theme/Skin Voucher`!
- **30-Day Monthly Stamp Card**: Tracks cumulative monthly active days toward a seasonal Studio Badge.
- **High-eCPM Opt-In Multiplier**: Every Daily Chest offers a clean optional **"Watch 1 Short Video → Claim 2× Rewards"** button (strictly player-initiated, never forced).

---

## Pillar 3: Names in Queue (Social Drive Without Mandatory Login)
Zero forced sign-up walls, maximum daily competitive & organizational momentum:
1. **Local Player Profile**: Set your **Display Name**, **Avatar Emblem**, and **Unlocked Frame** on Day 1 (editable anytime).
2. **Weekly Ranked Rival Queue (Games, Fitness, Education & Habit Apps)**:
   - Deterministic 30-name seasonal cohort across 6 divisions (**Bronze → Silver → Gold → Emerald → Obsidian → Emperor Crown**).
   - Named rivals advance organically by day-of-week so every time you open the app you see exact rivals right ahead and behind you (e.g., `#6 Kenji · 310 pts` / `#5 YOU · 345 pts` / `#4 Aria · 360 pts — 15 pts to pass!`).
   - Top 5 promote on Sunday for a Promotion Chest; clean `LeaderboardProvider` interface allows plugging in an optional **Cloudflare Workers + D1 live backend** later for breakout >5k DAU winners.
3. **Up-Next 7-Day Challenge Queue**: Named upcoming daily themes and weekend boss events.
4. **Domain Queues (Studios & Utilities)**:
   - `#091 Creator Teleprompter`: **Shoot Queue (Script Playlist)** — queue multiple named scripts to film back-to-back cleanly + dedicated **Takes History** log.
   - Pass-and-Play Games (`#019`, `#093`): Named **Player Turn Queue**.

---

## Pillar 4: Design Customize UI Studio & Progressive Levels
- **Earnable Customize Studio Tab**: Players spend Coins, Streaks, Level milestones, or watch 1 optional Rewarded Ad to unlock & preview:
  - **Surface Themes** (Editorial White default + curated Studio themes)
  - **Board / Tile / HUD Skins** (Kyoto ink tiles, Hinoki woodblocks, Teleprompter eye-line reticles & typography packs)
  - **Avatar Frames & Hanko/Studio Seals** (visible inside the Rival Queue!)
  - **Sound Packs**
- **Levels, Chapters & Mastery Ranks**:
  - **Games**: Multi-chapter Saga Map (10–15 levels per chapter, 1–3 Star mastery, Chapter Bosses, Chapter Chests, plus verified endless procedural generation — e.g., **1,000+ levels incl. `20×20` pinch-zoom** in `#001`).
  - **Utilities & Creator Studios**: Mastery Rank Ladder (e.g., *Rookie Creator → One-Take Pro → Broadcast Director*) + Streak Badges + Take/Project Milestones.
