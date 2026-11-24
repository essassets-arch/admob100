import type { ScriptFolder, TeleprompterScript } from "./types";

export const FOLDER_META: Record<
  ScriptFolder,
  { label: string; badge: string; accent: string }
> = {
  youtube: { label: "YouTube", badge: "YT", accent: "#EF4444" },
  reels: { label: "Reels / Shorts", badge: "9:16", accent: "#F59E0B" },
  pitch: { label: "Pitch & Talks", badge: "DECK", accent: "#38BDF8" },
  podcast: { label: "Podcast", badge: "MIC", accent: "#A78BFA" },
  custom: { label: "Rig & Notes", badge: "RIG", accent: "#34D399" }
};

export function createStarterScripts(): TeleprompterScript[] {
  const now = new Date().toISOString();
  return [
    {
      id: "script_yt_hook",
      title: "YouTube Review — 60s One-Take Intro",
      folder: "youtube",
      targetWpm: 140,
      takesCount: 0,
      createdAt: now,
      updatedAt: now,
      body: `# HOOK — LOCK EYE CONTACT
[SMILE & BREATHE]

Most creators waste two hours filming a five-minute video because they keep looking away at sticky notes off to the side of the lens.

[PAUSE 1s]

Today, I am going to show you the exact three-step desk setup that lets you nail clean, natural one-take videos while keeping razor-sharp eye contact the entire time.

# STEP 1 — LENS ALIGNMENT
Position your script text right at the top third of your phone, directly beside the front camera lens. Keep your horizontal margins narrow so your eyes never dart left and right.

[B-ROLL: OVERHEAD DESK RIG]

# STEP 2 — NATURAL PACING
Set your teleprompter to one hundred and forty words per minute. That gives you room to pause, emphasize key numbers, and sound like you are talking to a friend instead of reading a robot transcript.

[PAUSE 1s]

Hit subscribe if you want the full lighting breakdown next week — let's jump straight into the test footage.`
    },
    {
      id: "script_reel_30s",
      title: "Reels & Shorts — 30s High-Retention Hook",
      folder: "reels",
      targetWpm: 155,
      takesCount: 0,
      createdAt: now,
      updatedAt: now,
      body: `[ENERGY UP — LOOK DIRECTLY AT LENS]

Stop filming vertical videos twice because you forgot your middle line.

Here are three tiny habits that doubled my completion rate in thirty days:

# 1. CUT THE THROAT CLEARING
Never open with "Hey guys, welcome back." Start on the problem in the very first second.

# 2. SHORT PUNCHY BEATS
[PAUSE 1s]
Keep every sentence under twelve words so your delivery hits with crisp rhythm.

# 3. ONE CLEAR PAYOFF
Save this clip before your next shoot and test it on your very next Reel.`
    },
    {
      id: "script_investor_pitch",
      title: "2-Minute Founder & Client Pitch",
      folder: "pitch",
      targetWpm: 132,
      takesCount: 0,
      createdAt: now,
      updatedAt: now,
      body: `# OPENING — CALM AUTHORITY
[PAUSE 1s]

Good morning. Every day, independent creators and small teams lose hours stitching together awkward takes because studio hardware is expensive and cloud apps lock their scripts behind monthly subscriptions.

# OUR SOLUTION
We built an offline-first mobile studio suite that turns any smartphone into a broadcast-grade production tool — zero login walls, zero cloud latency, and complete ownership of every script and backup file.

[SLOW DOWN FOR METRICS]

# TRACTION & ECONOMICS
Because one hundred percent of the engine runs locally on-device, our server overhead is effectively zero. Every new user improves unit margins immediately while preserving instant speed even on flights or remote shoot locations.

[PAUSE 2s]

# THE ASK
I would love to spend ten minutes walking you through our product roadmap and distribution flywheel. Thank you for your time — what questions can I answer first?`
    },
    {
      id: "script_yt_outro",
      title: "Channel Outro & End-Screen CTA",
      folder: "youtube",
      targetWpm: 145,
      takesCount: 0,
      createdAt: now,
      updatedAt: now,
      body: `# WRAP UP
[WARM SMILE]

If this workflow saved you even twenty minutes on your next edit, tap the like button so YouTube shows it to more solo creators.

[POINT TOWARD END-SCREEN CARD]

Next up, watch this video right here where I test three budget microphones under fifty dollars in an untreated bedroom.

[PAUSE 1s]

Thanks for watching — I will see you in the next frame.`
    },
    {
      id: "script_podcast_open",
      title: "Solo Podcast Episode Opener",
      folder: "podcast",
      targetWpm: 135,
      takesCount: 0,
      createdAt: now,
      updatedAt: now,
      body: `# EPISODE INTRO
[RELAXED VOICE — CLOSE TO MIC]

Welcome back to the show. Grab a coffee, settle in, and let's unpack a question I received from dozens of listeners this week.

[PAUSE 1s]

How do you stay consistent shipping creative work every week without burning out or turning your studio into a second full-time job?

# TODAY'S ROADMAP
Over the next fifteen minutes, we are breaking down the three-part batching cadence, why perfectionism kills momentum on episode four, and the exact checklist I run ten minutes before hitting record.

[CUE: INTRO MUSIC FADE OUT]

Let's get right into part one.`
    },
    {
      id: "script_rig_calibration",
      title: "Beam-Splitter Glass Rig Mirror Calibration",
      folder: "custom",
      targetWpm: 120,
      takesCount: 0,
      createdAt: now,
      updatedAt: now,
      body: `# MIRROR RIG ALIGNMENT CHECK
[TAP MIRROR H FOR BEAM-SPLITTER GLASS]

Line One — Confirm left-to-right readability inside your teleprompter hood.

Line Two — Adjust horizontal margins so text stays centered inside the camera lens sweet spot.

[PAUSE 1s]

Line Three — Step back to filming distance (four to six feet) and increase font size until every word reads effortlessly without squinting.

Line Four — Check eye-line tracking across the glowing Tungsten marker. Ready to roll.`
    }
  ];
}
