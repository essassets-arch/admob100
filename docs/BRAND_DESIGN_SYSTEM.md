# Emperor Smart Solutions — Brand Design System Constitution

Every app under **Emperor Smart Solutions** must feel like a flagship consumer brand worthy of an App Store / Google Play feature—**never a generic single-screen utility or cluttered dark developer dashboard**.

## 1. Non-Negotiable Visual Principles
1. **Crisp Editorial Daylight Default**:
   - Default workspaces, libraries, hubs, and settings to bright, warm editorial white/alabaster surfaces (`#F5F5F2` / `#F7F3EA` canvas with pure `#FFFFFF` borderless elevated cards and whisper-soft ambient shadows).
   - Reserve pitch-black matte surfaces strictly for purposeful modes (active live Teleprompter filming glass, OLED bedtime dark theme chosen by the user, or space/neon arcade playfields).
2. **Zero Boxy Border Clutter ("Anti-Dashboard Rule")**:
   - Use **surface elevation + soft shadows + generous whitespace**, NOT heavy `1.5px` stroke borders around every widget.
   - **Never** place 3-button theme switchers, raw developer badges (`REC` boxes, `$0 ZERO-CLOUD`, `AdMob Test Mode`), duplicate hero cards, or nested multi-pill checklist boxes at the top of a primary landing screen.
   - House Theme Studio, Calibration, Backup Vault, and Privacy Options cleanly inside dedicated **Customize** or **Settings/Rig** tabs.
3. **Real Multi-Tab Brand Shell (3–5 Tabs)**:
   - Every app ships a clean native-style bottom navigation bar (`Play/Saga`, `Daily & Queue`, `Customize`, `Vault/Profile` for games; `Home/Library`, `Queue`, `History/Stats`, `Rig/Settings` for studios/utilities) plus crisp modal sheets.
4. **WCAG AAA Contrast Discipline**:
   - Always drive button text from explicit semantic palette tokens (`onPrimary`, `onAccent`, `secondaryBtnText`)—**never** hardcode `#FFFFFF` text on bright or light-themed surfaces.
5. **Pagination & Scannability**:
   - All catalogs, level lists, take logs, and ops dashboards paginate cleanly—never dump 100 unpaginated rows or cram 30 elements into one viewport.
6. **Zero-Overflow Responsive Geometry**:
   - Interactive canvases (Nonogram boards, block grids, prompter HUDs) must dynamically size from **both** viewport width AND viewport height so `320px` SE screens up to tablets never clip controls or clues.

## 2. Sensory Craft Floor (Required from Day 1)
- **Tactile Action Sound Effects**: Every meaningful action (tap, place/stamp, cross, combo/line clear, countdown pip, cue hit, mistake, reward claim, victory fanfare) has bespoke offline SFX (`Web Audio API` on Web + pooled `expo-audio` / Unity `AudioSource` `.wav` files on native), with a 1-tap speaker toggle.
- **Tactile Haptics**: Light impact on primary interactions, success notification on line/level clears and reward claims, error feedback on mistakes.
- **Smooth Motion & Feedback**: No dead static state jumps—celebrate rewards, star ratings, rank-ups, and puzzle reveals with smooth spring/scale/confetti feedback.
- **Interactive Day-1 Onboarding**: New users learn by **doing** (3-step playable or visual hands-on walkthrough on first run + `?` replay button anytime), never a wall of text.

## 3. Anti-Clone Portfolio Diversity
Across all 100 apps, shared `@emperor/ui-kit` provides clean structural primitives, while **each app owns a distinct color palette, display font pairing, icon motif, and domain-tailored interaction** so Google Play and Apple App Store (Guideline 4.3) see 100 authentic single-purpose brands.
