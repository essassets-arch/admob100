/**
 * @emperor/core-retention
 *
 * Shared 4-Pillar Daily Retention Core for Emperor Smart Solutions (Expo Track).
 * Mirrored 1:1 in Unity 6 C# (`unity/packages/com.emperorsmartsolutions.core`).
 *
 * Pillars:
 * 1. Daily Login Rewards & Soft Economy (7-day escalating calendar + 30-day stamp card + 2x Rewarded multiplier)
 * 2. Names in Queue (Player Handle + 30-name Weekly Rival League + 7-Day Up-Next Queue + Domain Queues)
 * 3. Design Customize UI Studio (Earnable themes, avatar frames, HUDs & SFX packs + 24h rewarded trials)
 * 4. Mastery XP & Ranks (Unified level/rank progression across puzzles, creator tools & utilities)
 */

export type AvatarId = "lotus" | "camera" | "crown" | "compass" | "bolt" | "spark" | "owl" | "flame";
export type CosmeticKind = "theme" | "frame" | "hud" | "sfx";

export interface PlayerProfile {
  displayName: string;
  avatarId: AvatarId;
  frameId: string;
  xp: number;
  createdAt: string;
}

export interface SoftWallet {
  coins: number;
  stars: number;
  streakFreezes: number;
  totalEarnedCoins: number;
}

export interface DailyRewardsProgress {
  cycleDay: number; // 1..7 (next day to claim if not yet claimed today)
  lastClaimDate: string | null; // YYYY-MM-DD
  totalDaysClaimed: number;
  monthlyStampMonth: string; // YYYY-MM
  monthlyStampDates: string[];
  streakCount: number;
  bestStreak: number;
}

export interface WeeklyLeagueState {
  weekKey: string; // e.g. "2026-W48"
  divisionIndex: number; // 0..5
  playerWeeklyScore: number;
  lastProcessedWeekKey: string | null;
  lastPromotionDelta: -1 | 0 | 1;
  lastWeekFinalRank: number | null;
  lastWeekRewardCoins: number;
}

export interface CustomizeInventory {
  unlockedIds: string[];
  equippedThemeId: string;
  equippedFrameId: string;
  equippedHudId: string;
  equippedSfxPackId: string;
  /** itemId -> ISO timestamp until which the 24h rewarded trial remains active */
  rewardedTrials: Record<string, string>;
}

export interface DomainQueueItem {
  id: string;
  refId: string;
  label: string;
  subtitle?: string;
  addedAt: string;
}

export interface DomainQueueState {
  items: DomainQueueItem[];
  completedCount: number;
}

export interface RetentionState {
  version: 1;
  appId: string;
  profile: PlayerProfile;
  wallet: SoftWallet;
  dailyRewards: DailyRewardsProgress;
  league: WeeklyLeagueState;
  customize: CustomizeInventory;
  domainQueue: DomainQueueState;
  notificationPrimed: boolean;
  notificationsEnabled: boolean;
  completedCoreActions: number;
}

export interface DailyRewardTier {
  day: number; // 1..7
  coins: number;
  xp: number;
  streakFreezes: number;
  label: string;
  highlight?: boolean;
}

export const DAILY_REWARD_CALENDAR: readonly DailyRewardTier[] = [
  { day: 1, coins: 40, xp: 25, streakFreezes: 0, label: "Day 1 Warmup" },
  { day: 2, coins: 65, xp: 35, streakFreezes: 0, label: "Day 2 Spark" },
  { day: 3, coins: 90, xp: 50, streakFreezes: 0, label: "Day 3 Momentum" },
  { day: 4, coins: 120, xp: 65, streakFreezes: 0, label: "Day 4 Craft" },
  { day: 5, coins: 150, xp: 85, streakFreezes: 1, label: "Day 5 + Freeze", highlight: true },
  { day: 6, coins: 210, xp: 110, streakFreezes: 0, label: "Day 6 Surge" },
  { day: 7, coins: 350, xp: 180, streakFreezes: 1, label: "Day 7 Grand Chest", highlight: true }
] as const;

export interface LeagueDivisionSpec {
  index: number;
  id: string;
  name: string;
  color: string;
  accentBg: string;
  minRivalWeeklyPts: number;
  maxRivalWeeklyPts: number;
}

export const LEAGUE_DIVISIONS: readonly LeagueDivisionSpec[] = [
  { index: 0, id: "bronze", name: "Bronze Queue", color: "#9A5B25", accentBg: "#FEF3E7", minRivalWeeklyPts: 60, maxRivalWeeklyPts: 420 },
  { index: 1, id: "silver", name: "Silver Queue", color: "#475569", accentBg: "#F1F5F9", minRivalWeeklyPts: 140, maxRivalWeeklyPts: 720 },
  { index: 2, id: "gold", name: "Gold Queue", color: "#B45309", accentBg: "#FEF9C3", minRivalWeeklyPts: 260, maxRivalWeeklyPts: 1150 },
  { index: 3, id: "emerald", name: "Emerald Queue", color: "#047857", accentBg: "#DCFCE7", minRivalWeeklyPts: 420, maxRivalWeeklyPts: 1680 },
  { index: 4, id: "obsidian", name: "Obsidian Queue", color: "#312E81", accentBg: "#E0E7FF", minRivalWeeklyPts: 650, maxRivalWeeklyPts: 2400 },
  { index: 5, id: "emperor", name: "Emperor Crown", color: "#9D174D", accentBg: "#FCE7F3", minRivalWeeklyPts: 950, maxRivalWeeklyPts: 3400 }
] as const;

export const AVATAR_FRAMES: readonly { id: string; name: string; borderColor: string; badgeText: string; costCoins: number }[] = [
  { id: "classic_clean", name: "Studio Ink", borderColor: "#CBD5E1", badgeText: "Classic", costCoins: 0 },
  { id: "cobalt_ring", name: "Cobalt Pulse", borderColor: "#2563EB", badgeText: "Cobalt", costCoins: 180 },
  { id: "emerald_crest", name: "Emerald Crest", borderColor: "#059669", badgeText: "Emerald", costCoins: 320 },
  { id: "gold_leaf", name: "Kyoto Gold Leaf", borderColor: "#D97706", badgeText: "Gold", costCoins: 520 },
  { id: "emperor_crown", name: "Emperor Crown", borderColor: "#BE185D", badgeText: "Emperor", costCoins: 900 }
] as const;

const RIVAL_NAME_POOL = [
  "Kenji T.", "Maya R.", "Lucas V.", "Priya S.", "Elena M.", "Mateo G.",
  "Hana W.", "Noah B.", "Aisha K.", "Liam O.", "Yuki N.", "Sofia D.",
  "Owen P.", "Zara H.", "Kai L.", "Clara F.", "Arjun M.", "Freya J.",
  "Daniel C.", "Nadia Z.", "Sora K.", "Leo A.", "Mina P.", "Ethan W.",
  "Ananya R.", "Hugo B.", "Chloe S.", "Tarek E.", "Rina O.", "Miles D.",
  "Isla C.", "Devon H.", "Aoi T.", "Samira N.", "Felix G.", "Nora V.",
  "Rohan K.", "Tessa L.", "Julian M.", "Mei Y.", "Caleb S.", "Layla A.",
  "Victor P.", "Kira B.", "Idris O.", "Sienna W.", "Ren H.", "Amara J.",
  "Theo R.", "Yuna M.", "Gavin T.", "Farah D.", "Oscar N.", "Lina C.",
  "Dante F.", "esther K.", "Bram V.", "Nikhil S.", "Poppy E.", "Zayn M."
].map((n) => n.charAt(0).toUpperCase() + n.slice(1));

const RIVAL_AVATARS: readonly AvatarId[] = ["lotus", "camera", "crown", "compass", "bolt", "spark", "owl", "flame"];

function hashString(input: string): number {
  let h = 2166136261 >>> 0;
  for (let i = 0; i < input.length; i++) {
    h ^= input.charCodeAt(i);
    h = Math.imul(h, 16777619) >>> 0;
  }
  return h >>> 0;
}

function mulberry32(seed: number): () => number {
  let t = seed >>> 0;
  return () => {
    t = (t + 0x6d2b79f5) >>> 0;
    let x = Math.imul(t ^ (t >>> 15), 1 | t);
    x ^= x + Math.imul(x ^ (x >>> 7), 61 | x);
    return ((x ^ (x >>> 14)) >>> 0) / 4294967296;
  };
}

export function toIsoDate(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}

export function diffCalendarDays(fromIso: string, toIso: string): number {
  const [y1, m1, d1] = fromIso.split("-").map(Number);
  const [y2, m2, d2] = toIso.split("-").map(Number);
  const t1 = Date.UTC(y1, (m1 || 1) - 1, d1 || 1);
  const t2 = Date.UTC(y2, (m2 || 1) - 1, d2 || 1);
  return Math.round((t2 - t1) / 86_400_000);
}

/**
 * Computes ISO-8601 week key (`YYYY-Www`) cleanly across year boundaries.
 */
export function getIsoWeekKey(date: Date): string {
  const utc = new Date(Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()));
  const dayNum = utc.getUTCDay() || 7; // Mon=1..Sun=7
  utc.setUTCDate(utc.getUTCDate() + 4 - dayNum);
  const yearStart = new Date(Date.UTC(utc.getUTCFullYear(), 0, 1));
  const weekNo = Math.ceil(((utc.getTime() - yearStart.getTime()) / 86_400_000 + 1) / 7);
  return `${utc.getUTCFullYear()}-W${String(weekNo).padStart(2, "0")}`;
}

export function createDefaultRetentionState(params: {
  appId: string;
  defaultDisplayName?: string;
  defaultAvatarId?: AvatarId;
  defaultThemeId: string;
  defaultHudId?: string;
  defaultSfxPackId?: string;
  now?: Date;
}): RetentionState {
  const now = params.now ?? new Date();
  const todayIso = toIsoDate(now);
  return {
    version: 1,
    appId: params.appId,
    profile: {
      displayName: params.defaultDisplayName ?? "You",
      avatarId: params.defaultAvatarId ?? "crown",
      frameId: "classic_clean",
      xp: 0,
      createdAt: now.toISOString()
    },
    wallet: {
      coins: 120,
      stars: 0,
      streakFreezes: 1,
      totalEarnedCoins: 120
    },
    dailyRewards: {
      cycleDay: 1,
      lastClaimDate: null,
      totalDaysClaimed: 0,
      monthlyStampMonth: todayIso.slice(0, 7),
      monthlyStampDates: [],
      streakCount: 0,
      bestStreak: 0
    },
    league: {
      weekKey: getIsoWeekKey(now),
      divisionIndex: 0,
      playerWeeklyScore: 0,
      lastProcessedWeekKey: null,
      lastPromotionDelta: 0,
      lastWeekFinalRank: null,
      lastWeekRewardCoins: 0
    },
    customize: {
      unlockedIds: [params.defaultThemeId, "classic_clean", params.defaultHudId ?? "standard_hud", params.defaultSfxPackId ?? "studio_default"],
      equippedThemeId: params.defaultThemeId,
      equippedFrameId: "classic_clean",
      equippedHudId: params.defaultHudId ?? "standard_hud",
      equippedSfxPackId: params.defaultSfxPackId ?? "studio_default",
      rewardedTrials: {}
    },
    domainQueue: {
      items: [],
      completedCount: 0
    },
    notificationPrimed: false,
    notificationsEnabled: false,
    completedCoreActions: 0
  };
}

// ==================== Mastery Rank & XP ====================
export interface RankInfo {
  level: number;
  title: string;
  xpInCurrentLevel: number;
  xpForNextLevel: number;
  progressPct: number;
}

const RANK_TITLES = [
  "Novice",
  "Apprentice",
  "Craftsman",
  "Specialist",
  "Artisan",
  "Virtuoso",
  "Master",
  "Grandmaster",
  "Luminary",
  "Emperor"
];

export function getRankInfo(totalXp: number): RankInfo {
  const safeXp = Math.max(0, Math.floor(totalXp));
  let level = 1;
  let remaining = safeXp;
  let needed = 120;

  while (remaining >= needed && level < 50) {
    remaining -= needed;
    level += 1;
    needed = 120 + (level - 1) * 45;
  }

  const titleIdx = Math.min(RANK_TITLES.length - 1, Math.floor((level - 1) / 5));
  return {
    level,
    title: RANK_TITLES[titleIdx],
    xpInCurrentLevel: remaining,
    xpForNextLevel: needed,
    progressPct: Math.min(100, Math.round((remaining / needed) * 100))
  };
}

// ==================== Daily Rewards & Streak Freeze ====================
export function canClaimDailyReward(state: RetentionState, todayIso: string): boolean {
  return state.dailyRewards.lastClaimDate !== todayIso;
}

export function getActiveDailyRewardTier(state: RetentionState): DailyRewardTier {
  const idx = ((state.dailyRewards.cycleDay - 1) % 7 + 7) % 7;
  return DAILY_REWARD_CALENDAR[idx];
}

export interface DailyClaimOutcome {
  state: RetentionState;
  claimedDay: number;
  coinsAwarded: number;
  xpAwarded: number;
  streakFreezesAwarded: number;
  monthlyMilestoneCoins: number;
  streakFreezeUsed: boolean;
  doubled: boolean;
}

export function claimDailyReward(
  state: RetentionState,
  todayIso: string,
  options: { doubledByRewardedAd?: boolean } = {}
): DailyClaimOutcome {
  if (!canClaimDailyReward(state, todayIso)) {
    return {
      state,
      claimedDay: state.dailyRewards.cycleDay,
      coinsAwarded: 0,
      xpAwarded: 0,
      streakFreezesAwarded: 0,
      monthlyMilestoneCoins: 0,
      streakFreezeUsed: false,
      doubled: false
    };
  }

  const dr = state.dailyRewards;
  let nextStreak = 1;
  let streakFreezeUsed = false;
  let nextFreezes = state.wallet.streakFreezes;
  let claimedDay = dr.cycleDay;

  if (dr.lastClaimDate) {
    const gap = diffCalendarDays(dr.lastClaimDate, todayIso);
    if (gap === 1) {
      nextStreak = dr.streakCount + 1;
    } else if (gap === 2 && nextFreezes > 0) {
      // Automatic Streak-Freeze protection saves a 1-day miss!
      nextFreezes -= 1;
      streakFreezeUsed = true;
      nextStreak = dr.streakCount + 1;
    } else if (gap > 1) {
      nextStreak = 1;
      claimedDay = 1;
    } else {
      nextStreak = Math.max(1, dr.streakCount);
    }
  }

  const tier = DAILY_REWARD_CALENDAR[(claimedDay - 1) % 7];
  const doubled = Boolean(options.doubledByRewardedAd);
  const multiplier = doubled ? 2 : 1;
  const coinsAwarded = tier.coins * multiplier;
  const xpAwarded = tier.xp * multiplier;
  const streakFreezesAwarded = tier.streakFreezes;

  // Monthly 30-day stamp tracker
  const currentMonth = todayIso.slice(0, 7);
  const stampsBase = dr.monthlyStampMonth === currentMonth ? dr.monthlyStampDates : [];
  const nextStamps = stampsBase.includes(todayIso) ? stampsBase : [...stampsBase, todayIso];

  let monthlyMilestoneCoins = 0;
  if (nextStamps.length === 7) monthlyMilestoneCoins = 200;
  else if (nextStamps.length === 15) monthlyMilestoneCoins = 450;
  else if (nextStamps.length === 25) monthlyMilestoneCoins = 900;

  const totalCoinsGain = coinsAwarded + monthlyMilestoneCoins;
  const nextCycleDay = claimedDay >= 7 ? 1 : claimedDay + 1;

  const nextState: RetentionState = {
    ...state,
    profile: {
      ...state.profile,
      xp: state.profile.xp + xpAwarded
    },
    wallet: {
      ...state.wallet,
      coins: state.wallet.coins + totalCoinsGain,
      totalEarnedCoins: state.wallet.totalEarnedCoins + totalCoinsGain,
      streakFreezes: nextFreezes + streakFreezesAwarded
    },
    dailyRewards: {
      cycleDay: nextCycleDay,
      lastClaimDate: todayIso,
      totalDaysClaimed: dr.totalDaysClaimed + 1,
      monthlyStampMonth: currentMonth,
      monthlyStampDates: nextStamps,
      streakCount: nextStreak,
      bestStreak: Math.max(dr.bestStreak, nextStreak)
    },
    league: {
      ...state.league,
      playerWeeklyScore: state.league.playerWeeklyScore + (doubled ? 30 : 20)
    }
  };

  return {
    state: nextState,
    claimedDay,
    coinsAwarded,
    xpAwarded,
    streakFreezesAwarded,
    monthlyMilestoneCoins,
    streakFreezeUsed,
    doubled
  };
}

// ==================== Names in Queue: Weekly 30-Name Rival League ====================
export interface LeagueStanding {
  id: string;
  rank: number;
  displayName: string;
  avatarId: AvatarId;
  frameId: string;
  score: number;
  isPlayer: boolean;
  zone: "promote" | "safe" | "relegate";
}

export interface WeeklyRivalLeagueBoard {
  weekKey: string;
  division: LeagueDivisionSpec;
  standings: LeagueStanding[];
  playerRank: number;
  playerScore: number;
  rivalDirectlyAhead: LeagueStanding | null;
  pointsToOvertakeNext: number;
  promotionZoneMaxRank: number;
  relegationZoneMinRank: number;
  hoursRemainingInWeek: number;
}

function getWeekProgressFraction(now: Date): { fraction: number; hoursRemaining: number } {
  const dayMon0 = (now.getDay() + 6) % 7; // Mon=0..Sun=6
  const elapsedHours = dayMon0 * 24 + now.getHours() + now.getMinutes() / 60;
  const totalHours = 7 * 24;
  return {
    fraction: Math.min(1, Math.max(0.06, elapsedHours / totalHours)),
    hoursRemaining: Math.max(1, Math.ceil(totalHours - elapsedHours))
  };
}

export function buildWeeklyRivalLeague(
  state: RetentionState,
  now: Date = new Date()
): WeeklyRivalLeagueBoard {
  const weekKey = state.league.weekKey;
  const divIdx = Math.max(0, Math.min(LEAGUE_DIVISIONS.length - 1, state.league.divisionIndex));
  const division = LEAGUE_DIVISIONS[divIdx];
  const { fraction, hoursRemaining } = getWeekProgressFraction(now);

  const seed = hashString(`${state.appId}:${weekKey}:div${divIdx}`);
  const rand = mulberry32(seed);

  // Deterministically select 29 unique rival names from pool
  const pool = [...RIVAL_NAME_POOL];
  for (let i = pool.length - 1; i > 0; i--) {
    const j = Math.floor(rand() * (i + 1));
    [pool[i], pool[j]] = [pool[j], pool[i]];
  }
  const selectedNames = pool.slice(0, 29);

  const rawEntries: Array<Omit<LeagueStanding, "rank" | "zone">> = selectedNames.map((name, idx) => {
    // Bell-curved spread so top 10 feels aspirational and middle ranks are tightly clustered
    const u = (rand() + rand()) / 2;
    const weeklyTarget =
      division.minRivalWeeklyPts + u * (division.maxRivalWeeklyPts - division.minRivalWeeklyPts);
    const currentScore = Math.max(15, Math.round(weeklyTarget * fraction));
    const frameIdx = Math.min(AVATAR_FRAMES.length - 1, Math.floor(rand() * (divIdx + 2)));
    return {
      id: `rival_${weekKey}_${idx}`,
      displayName: name,
      avatarId: RIVAL_AVATARS[Math.floor(rand() * RIVAL_AVATARS.length)],
      frameId: AVATAR_FRAMES[frameIdx].id,
      score: currentScore,
      isPlayer: false
    };
  });

  rawEntries.push({
    id: "player_self",
    displayName: state.profile.displayName || "You",
    avatarId: state.profile.avatarId,
    frameId: state.customize.equippedFrameId || state.profile.frameId,
    score: state.league.playerWeeklyScore,
    isPlayer: true
  });

  rawEntries.sort((a, b) => {
    if (b.score !== a.score) return b.score - a.score;
    return a.isPlayer ? -1 : b.isPlayer ? 1 : a.displayName.localeCompare(b.displayName);
  });

  const promotionZoneMaxRank = divIdx < LEAGUE_DIVISIONS.length - 1 ? 10 : 3;
  const relegationZoneMinRank = divIdx > 0 ? 26 : 31;

  const standings: LeagueStanding[] = rawEntries.map((entry, idx) => {
    const rank = idx + 1;
    const zone: LeagueStanding["zone"] =
      rank <= promotionZoneMaxRank ? "promote" : rank >= relegationZoneMinRank ? "relegate" : "safe";
    return { ...entry, rank, zone };
  });

  const playerIdx = standings.findIndex((s) => s.isPlayer);
  const playerStanding = standings[playerIdx];
  const rivalDirectlyAhead = playerIdx > 0 ? standings[playerIdx - 1] : null;
  const pointsToOvertakeNext = rivalDirectlyAhead
    ? Math.max(1, rivalDirectlyAhead.score - playerStanding.score + 1)
    : 0;

  return {
    weekKey,
    division,
    standings,
    playerRank: playerStanding.rank,
    playerScore: playerStanding.score,
    rivalDirectlyAhead,
    pointsToOvertakeNext,
    promotionZoneMaxRank,
    relegationZoneMinRank,
    hoursRemainingInWeek: hoursRemaining
  };
}

/**
 * Checks if a new ISO week has started; if so, settles last week's standings,
 * awards podium/promotion coins, adjusts division, and starts the new week cleanly.
 */
export function rolloverWeeklyLeagueIfNeeded(
  state: RetentionState,
  now: Date = new Date()
): { state: RetentionState; rolledOver: boolean } {
  const currentWeek = getIsoWeekKey(now);
  if (state.league.weekKey === currentWeek) {
    return { state, rolledOver: false };
  }

  // Evaluate end-of-week standings at full 100% Sunday completion
  const sundayEnd = new Date(now.getTime() - 24 * 60 * 60 * 1000);
  sundayEnd.setHours(23, 55, 0, 0);
  const prevBoard = buildWeeklyRivalLeague(state, sundayEnd);
  const rank = prevBoard.playerRank;

  let delta: -1 | 0 | 1 = 0;
  let rewardCoins = 40;
  if (rank === 1) rewardCoins = 400;
  else if (rank === 2) rewardCoins = 260;
  else if (rank === 3) rewardCoins = 180;
  else if (rank <= 10) rewardCoins = 110;

  if (rank <= prevBoard.promotionZoneMaxRank && state.league.divisionIndex < LEAGUE_DIVISIONS.length - 1) {
    delta = 1;
  } else if (rank >= prevBoard.relegationZoneMinRank && state.league.divisionIndex > 0) {
    delta = -1;
  }

  const nextDivision = Math.max(0, Math.min(LEAGUE_DIVISIONS.length - 1, state.league.divisionIndex + delta));

  return {
    rolledOver: true,
    state: {
      ...state,
      wallet: {
        ...state.wallet,
        coins: state.wallet.coins + rewardCoins,
        totalEarnedCoins: state.wallet.totalEarnedCoins + rewardCoins
      },
      league: {
        weekKey: currentWeek,
        divisionIndex: nextDivision,
        playerWeeklyScore: 0,
        lastProcessedWeekKey: state.league.weekKey,
        lastPromotionDelta: delta,
        lastWeekFinalRank: rank,
        lastWeekRewardCoins: rewardCoins
      }
    }
  };
}

// ==================== 7-Day Up-Next Challenge Queue ====================
export interface DailyQueueDrop {
  dateIso: string;
  dayLabel: string; // e.g. "Yesterday", "Today", "Tomorrow", "Thu"
  title: string;
  rewardCoins: number;
  status: "completed" | "active" | "catch_up" | "upcoming";
}

const WEEKDAY_SHORT = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

export function buildSevenDayChallengeQueue(params: {
  todayIso: string;
  appId: string;
  completedDates: readonly string[];
  titles?: readonly string[];
}): DailyQueueDrop[] {
  const [y, m, d] = params.todayIso.split("-").map(Number);
  const baseDate = new Date(y, (m || 1) - 1, d || 1);
  const completedSet = new Set(params.completedDates);
  const defaultTitles = [
    "Morning Precision Drop",
    "Speed Sprint Edition",
    "Artisan Logic Cut",
    "Golden Hour Challenge",
    "Master Craft Session",
    "Weekend Deep Dive",
    "Sunday Crown Finale"
  ];
  const titles = params.titles && params.titles.length > 0 ? params.titles : defaultTitles;

  const drops: DailyQueueDrop[] = [];
  for (let offset = -1; offset <= 5; offset++) {
    const dt = new Date(baseDate.getTime());
    dt.setDate(dt.getDate() + offset);
    const iso = toIsoDate(dt);
    const isDone = completedSet.has(iso);
    const seedIdx = hashString(`${params.appId}:${iso}`) % titles.length;

    let dayLabel = WEEKDAY_SHORT[dt.getDay()];
    if (offset === -1) dayLabel = "Yesterday";
    else if (offset === 0) dayLabel = "Today";
    else if (offset === 1) dayLabel = "Tomorrow";

    const status: DailyQueueDrop["status"] = isDone
      ? "completed"
      : offset === 0
        ? "active"
        : offset < 0
          ? "catch_up"
          : "upcoming";

    drops.push({
      dateIso: iso,
      dayLabel,
      title: titles[seedIdx],
      rewardCoins: offset === 0 ? 75 : offset < 0 ? 45 : 60,
      status
    });
  }
  return drops;
}

// ==================== Activity Progress & Profile Helpers ====================
export function updatePlayerProfile(
  state: RetentionState,
  patch: Partial<Pick<PlayerProfile, "displayName" | "avatarId">>
): RetentionState {
  const cleanName =
    patch.displayName !== undefined
      ? patch.displayName.trim().slice(0, 18) || state.profile.displayName
      : state.profile.displayName;
  return {
    ...state,
    profile: {
      ...state.profile,
      displayName: cleanName,
      avatarId: patch.avatarId ?? state.profile.avatarId
    }
  };
}

export function awardActivityProgress(
  state: RetentionState,
  delta: {
    xp?: number;
    coins?: number;
    stars?: number;
    leaguePoints?: number;
    incrementCoreAction?: boolean;
  }
): RetentionState {
  const coins = Math.max(0, Math.round(delta.coins ?? 0));
  const xp = Math.max(0, Math.round(delta.xp ?? 0));
  const stars = Math.max(0, Math.round(delta.stars ?? 0));
  const leaguePts = Math.max(0, Math.round(delta.leaguePoints ?? 0));

  return {
    ...state,
    profile: {
      ...state.profile,
      xp: state.profile.xp + xp
    },
    wallet: {
      ...state.wallet,
      coins: state.wallet.coins + coins,
      stars: state.wallet.stars + stars,
      totalEarnedCoins: state.wallet.totalEarnedCoins + coins
    },
    league: {
      ...state.league,
      playerWeeklyScore: state.league.playerWeeklyScore + leaguePts
    },
    completedCoreActions:
      state.completedCoreActions + (delta.incrementCoreAction === false ? 0 : 1)
  };
}

// ==================== Design Customize UI Studio Inventory ====================
export interface CosmeticItem {
  id: string;
  kind: CosmeticKind;
  name: string;
  subtitle: string;
  costCoins: number;
  requiredLevel?: number;
  previewColors: [string, string, string];
  trialAllowed?: boolean;
}

export function isCosmeticUnlocked(state: RetentionState, item: CosmeticItem): boolean {
  return item.costCoins === 0 || state.customize.unlockedIds.includes(item.id);
}

export function isCosmeticTrialActive(
  state: RetentionState,
  itemId: string,
  now: Date = new Date()
): boolean {
  const exp = state.customize.rewardedTrials[itemId];
  if (!exp) return false;
  return new Date(exp).getTime() > now.getTime();
}

export function isCosmeticUsable(
  state: RetentionState,
  item: CosmeticItem,
  now: Date = new Date()
): boolean {
  return isCosmeticUnlocked(state, item) || isCosmeticTrialActive(state, item.id, now);
}

export function unlockCosmeticWithCoins(
  state: RetentionState,
  item: CosmeticItem
): { ok: boolean; reason?: string; state: RetentionState } {
  if (isCosmeticUnlocked(state, item)) {
    return { ok: true, state: equipCosmetic(state, item) };
  }
  const rank = getRankInfo(state.profile.xp);
  if (item.requiredLevel && rank.level < item.requiredLevel) {
    return { ok: false, reason: `Reach Level ${item.requiredLevel} to unlock`, state };
  }
  if (state.wallet.coins < item.costCoins) {
    return { ok: false, reason: `Need ${item.costCoins - state.wallet.coins} more coins`, state };
  }

  const unlockedState: RetentionState = {
    ...state,
    wallet: {
      ...state.wallet,
      coins: state.wallet.coins - item.costCoins
    },
    customize: {
      ...state.customize,
      unlockedIds: Array.from(new Set([...state.customize.unlockedIds, item.id]))
    }
  };
  return { ok: true, state: equipCosmetic(unlockedState, item) };
}

export function grantCosmeticRewardedTrial(
  state: RetentionState,
  item: CosmeticItem,
  now: Date = new Date(),
  hours = 24
): RetentionState {
  const expiresIso = new Date(now.getTime() + hours * 3_600_000).toISOString();
  const withTrial: RetentionState = {
    ...state,
    customize: {
      ...state.customize,
      rewardedTrials: {
        ...state.customize.rewardedTrials,
        [item.id]: expiresIso
      }
    }
  };
  return equipCosmetic(withTrial, item, now);
}

export function equipCosmetic(
  state: RetentionState,
  item: CosmeticItem,
  now: Date = new Date()
): RetentionState {
  if (!isCosmeticUsable(state, item, now)) return state;
  const customize = { ...state.customize };
  const profile = { ...state.profile };

  if (item.kind === "theme") customize.equippedThemeId = item.id;
  else if (item.kind === "frame") {
    customize.equippedFrameId = item.id;
    profile.frameId = item.id;
  } else if (item.kind === "hud") customize.equippedHudId = item.id;
  else if (item.kind === "sfx") customize.equippedSfxPackId = item.id;

  return { ...state, profile, customize };
}

// ==================== Domain Queue Helpers (e.g. Shoot Playlist / Turn Queue) ====================
export function enqueueDomainItem(
  state: RetentionState,
  item: Omit<DomainQueueItem, "id" | "addedAt">,
  now: Date = new Date()
): RetentionState {
  const entry: DomainQueueItem = {
    id: `q_${now.getTime()}_${Math.floor(Math.random() * 10000)}`,
    refId: item.refId,
    label: item.label,
    subtitle: item.subtitle,
    addedAt: now.toISOString()
  };
  return {
    ...state,
    domainQueue: {
      ...state.domainQueue,
      items: [...state.domainQueue.items, entry]
    }
  };
}

export function removeDomainQueueItem(state: RetentionState, queueItemId: string): RetentionState {
  return {
    ...state,
    domainQueue: {
      ...state.domainQueue,
      items: state.domainQueue.items.filter((i) => i.id !== queueItemId)
    }
  };
}

export function moveDomainQueueItem(
  state: RetentionState,
  queueItemId: string,
  direction: "up" | "down"
): RetentionState {
  const items = [...state.domainQueue.items];
  const idx = items.findIndex((i) => i.id === queueItemId);
  if (idx < 0) return state;
  const target = direction === "up" ? idx - 1 : idx + 1;
  if (target < 0 || target >= items.length) return state;
  [items[idx], items[target]] = [items[target], items[idx]];
  return {
    ...state,
    domainQueue: { ...state.domainQueue, items }
  };
}

export function completeHeadDomainQueueItem(state: RetentionState): RetentionState {
  if (state.domainQueue.items.length === 0) return state;
  return {
    ...state,
    domainQueue: {
      items: state.domainQueue.items.slice(1),
      completedCount: state.domainQueue.completedCount + 1
    }
  };
}
