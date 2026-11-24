import { getTodayDateKey } from "./dailyGenerator";
import type { MissionProgressStats, PlayerProfile } from "./types";

export interface StudioMission {
  id: string;
  group: "starter" | "daily";
  title: string;
  subtitle: string;
  current: number;
  target: number;
  rewardHints: number;
  completed: boolean;
  claimed: boolean;
}

export interface ArtistRankInfo {
  title: string;
  level: number;
  points: number;
  nextPoints: number;
}

export function normalizeDailyStats(
  stats: MissionProgressStats,
  todayKey = getTodayDateKey()
): MissionProgressStats {
  if (stats.dailyDateKey === todayKey) return stats;
  return {
    ...stats,
    dailyDateKey: todayKey,
    dailyInkStamped: 0,
    dailyLinesCompleted: 0
  };
}

export function recordMissionDelta(
  profile: PlayerProfile,
  delta: {
    inkStamped?: number;
    crossPlaced?: number;
    linesCompleted?: number;
    hintUsed?: number;
    flawlessWin?: number;
  },
  todayKey = getTodayDateKey()
): PlayerProfile {
  const base = normalizeDailyStats(profile.missionProgress, todayKey);
  return {
    ...profile,
    missionProgress: {
      ...base,
      totalCrossMarksPlaced: base.totalCrossMarksPlaced + (delta.crossPlaced ?? 0),
      totalHintsUsed: base.totalHintsUsed + (delta.hintUsed ?? 0),
      totalFlawlessWins: base.totalFlawlessWins + (delta.flawlessWin ?? 0),
      dailyInkStamped: base.dailyInkStamped + (delta.inkStamped ?? 0),
      dailyLinesCompleted: base.dailyLinesCompleted + (delta.linesCompleted ?? 0)
    }
  };
}

export function computeStudioMissions(
  profile: PlayerProfile,
  todayKey = getTodayDateKey()
): {
  starter: StudioMission[];
  daily: StudioMission[];
  claimableCount: number;
  nextHighlightedMission: StudioMission | null;
  rank: ArtistRankInfo;
} {
  const stats = normalizeDailyStats(profile.missionProgress, todayKey);
  const solvedCount = Object.keys(profile.solvedRecords).length;
  const solvedWarmups = Object.keys(profile.solvedRecords).filter((id) => id.startsWith("w5_")).length;
  const dailySolvedToday = profile.solvedDailyDates.includes(todayKey) ? 1 : 0;

  const make = (
    id: string,
    group: "starter" | "daily",
    title: string,
    subtitle: string,
    rawCurrent: number,
    target: number,
    rewardHints: number
  ): StudioMission => {
    const current = Math.min(target, Math.max(0, rawCurrent));
    const completed = current >= target;
    const claimed = profile.claimedMissionIds.includes(id);
    return { id, group, title, subtitle, current, target, rewardHints, completed, claimed };
  };

  const starter: StudioMission[] = [
    make(
      "starter_tutorial",
      "starter",
      "First Brushstroke",
      "Complete the 3-step interactive How-to-Play training",
      profile.tutorialCompleted ? 1 : 0,
      1,
      2
    ),
    make(
      "starter_first_warmup",
      "starter",
      "Reveal Your First Artwork",
      "Solve any 5×5 Kyoto Warmup puzzle",
      solvedWarmups,
      1,
      2
    ),
    make(
      "starter_cross_master",
      "starter",
      "Master of the Cross (×)",
      "Mark 8 empty cells with the × Cross tool",
      stats.totalCrossMarksPlaced,
      8,
      1
    ),
    make(
      "starter_use_hint",
      "starter",
      "Logic Apprentice",
      "Use 1 Smart Deductive Hint to learn an overlap rule",
      stats.totalHintsUsed,
      1,
      2
    ),
    make(
      "starter_flawless",
      "starter",
      "Flawless Sumi Ink",
      "Finish any puzzle with zero mistakes",
      stats.totalFlawlessWins,
      1,
      3
    ),
    make(
      "starter_five_solved",
      "starter",
      "Kyoto Folio Collector",
      "Solve 5 total puzzles across any grid size",
      solvedCount,
      5,
      3
    )
  ];

  const daily: StudioMission[] = [
    make(
      `daily_ink_${todayKey}`,
      "daily",
      "Daily Ink Flow",
      "Stamp 20 correct ink tiles today",
      stats.dailyInkStamped,
      20,
      1
    ),
    make(
      `daily_lines_${todayKey}`,
      "daily",
      "Clean Line Sweep",
      "Complete 5 full rows or columns today",
      stats.dailyLinesCompleted,
      5,
      1
    ),
    make(
      `daily_challenge_${todayKey}`,
      "daily",
      "Daily Folio Champion",
      "Complete Today's 10×10 Zero-Guess Daily Challenge",
      dailySolvedToday,
      1,
      3
    )
  ];

  const all = [...starter, ...daily];
  const claimable = all.filter((m) => m.completed && !m.claimed);
  const nextUnfinished = all.find((m) => !m.completed) ?? null;

  // Artist Rank ladder driven by solved artworks + claimed quests
  const points = solvedCount * 10 + profile.claimedMissionIds.length * 5;
  const tiers: Array<{ title: string; min: number; next: number }> = [
    { title: "Ink Apprentice", min: 0, next: 25 },
    { title: "Paper Craftsman", min: 25, next: 70 },
    { title: "Kyoto Folio Artist", min: 70, next: 150 },
    { title: "Sumi Logic Master", min: 150, next: 300 },
    { title: "Grand Nikoli Sensei", min: 300, next: 500 }
  ];
  let levelIdx = 0;
  for (let i = 0; i < tiers.length; i++) {
    if (points >= tiers[i].min) levelIdx = i;
  }
  const tier = tiers[levelIdx];

  return {
    starter,
    daily,
    claimableCount: claimable.length,
    nextHighlightedMission: claimable[0] ?? nextUnfinished,
    rank: {
      title: tier.title,
      level: levelIdx + 1,
      points,
      nextPoints: tier.next
    }
  };
}

export function claimMissionReward(
  profile: PlayerProfile,
  missionId: string,
  todayKey = getTodayDateKey()
): { profile: PlayerProfile; awardedHints: number } {
  const { starter, daily } = computeStudioMissions(profile, todayKey);
  const target = [...starter, ...daily].find((m) => m.id === missionId);
  if (!target || !target.completed || target.claimed) {
    return { profile, awardedHints: 0 };
  }
  return {
    awardedHints: target.rewardHints,
    profile: {
      ...profile,
      hintsBalance: profile.hintsBalance + target.rewardHints,
      claimedMissionIds: [...profile.claimedMissionIds, missionId]
    }
  };
}
