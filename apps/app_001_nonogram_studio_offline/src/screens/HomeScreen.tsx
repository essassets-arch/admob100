import React, { useMemo, useState } from "react";
import { Pressable, ScrollView, StyleSheet, Text, View } from "react-native";
import {
  buildSevenDayChallengeQueue,
  canClaimDailyReward,
  getRankInfo,
  type AvatarId,
  type CosmeticItem
} from "@emperor/core-retention";
import {
  BrandTabBar,
  CustomizeStudioGrid,
  EDITORIAL_SHADOW,
  WeeklyRivalQueueView,
  type BrandTabItem
} from "@emperor/ui-kit";
import { SafeAdBanner } from "../ads/AdController";
import { playSfx } from "../audio/soundEngine";
import { HankoSeal, SparkleIcon } from "../components/KyotoIcons";
import { PixelArtworkPreview } from "../components/PixelArtworkPreview";
import { generateDailyPuzzle, getTodayDateKey } from "../engine/dailyGenerator";
import { formatDuration } from "../engine/gameState";
import { computeStudioMissions } from "../engine/missions";
import { CURATED_PUZZLES } from "../engine/puzzles";
import {
  getSagaLevelId,
  getSagaPuzzle,
  getSagaPuzzleById,
  NONOGRAM_FRAME_COSMETICS,
  NONOGRAM_HUD_COSMETICS,
  NONOGRAM_THEME_COSMETICS,
  SAGA_CHAPTERS,
  TOTAL_SAGA_LEVELS
} from "../engine/sagaCatalog";
import type { NonogramPuzzle, PlayerProfile } from "../engine/types";
import { SettingsBackupScreen } from "./SettingsBackupScreen";
import { toEditorialPalette, TYPOGRAPHY, type KyotoPalette } from "../theme";

export type NonogramTabKey = "saga" | "queue" | "customize" | "vault";

interface Props {
  profile: PlayerProfile;
  palette: KyotoPalette;
  activeTab: NonogramTabKey;
  onChangeTab: (tab: NonogramTabKey) => void;
  onStartPuzzle: (puzzle: NonogramPuzzle) => void;
  onOpenDailyReward: () => void;
  onOpenTutorial: () => void;
  onOpenMissions: () => void;
  onUpdateProfile: (updater: (prev: PlayerProfile) => PlayerProfile) => void;
  onUpdatePlayerIdentity: (patch: { displayName?: string; avatarId?: AvatarId }) => void;
  onEquipCosmetic: (item: CosmeticItem) => void;
  onUnlockCosmeticWithCoins: (item: CosmeticItem) => void;
  onTryCosmeticWithAd: (item: CosmeticItem) => void;
  customizeNotice: string | null;
}

const LEVELS_PER_PAGE = 20;

const PREVIEW_ART = [
  [0, 1, 1, 1, 0],
  [1, 0, 1, 0, 1],
  [1, 1, 1, 1, 1],
  [0, 1, 1, 1, 0],
  [0, 0, 1, 0, 0]
];

export const HomeScreen: React.FC<Props> = ({
  profile,
  palette,
  activeTab,
  onChangeTab,
  onStartPuzzle,
  onOpenDailyReward,
  onOpenTutorial,
  onOpenMissions,
  onUpdateProfile,
  onUpdatePlayerIdentity,
  onEquipCosmetic,
  onUnlockCosmeticWithCoins,
  onTryCosmeticWithAd,
  customizeNotice
}) => {
  const [selectedChapterIdx, setSelectedChapterIdx] = useState(0);
  const [chapterPage, setChapterPage] = useState(0);

  const todayKey = getTodayDateKey();
  const edPalette = useMemo(() => toEditorialPalette(palette), [palette]);
  const rewardClaimable = canClaimDailyReward(profile.retention, todayKey);
  const rankInfo = useMemo(() => getRankInfo(profile.retention.profile.xp), [profile.retention.profile.xp]);
  const missionState = useMemo(() => computeStudioMissions(profile, todayKey), [profile, todayKey]);

  const dailyQueue = useMemo(
    () =>
      buildSevenDayChallengeQueue({
        todayIso: todayKey,
        appId: "001",
        completedDates: profile.solvedDailyDates,
        titles: [
          "Kyoto Morning Drop",
          "Kamo Bridge Deduction",
          "Autumn Lantern 10×10",
          "Tea House Pattern",
          "Origami Crest Drop",
          "Arashiyama Sprint",
          "Sunday Crown Folio"
        ]
      }),
    [todayKey, profile.solvedDailyDates]
  );

  // Resume active in-progress puzzle if present
  const resumable = useMemo(() => {
    const entries = Object.values(profile.activeSessions)
      .filter((s) => !s.completed && !s.failed && s.undoStack.length > 0)
      .sort((a, b) => b.updatedAt.localeCompare(a.updatedAt));
    if (entries.length === 0) return null;
    const session = entries[0];
    if (session.puzzleId.startsWith("daily_")) {
      const dk = session.puzzleId.replace("daily_", "");
      return { puzzle: generateDailyPuzzle(dk, 10), session };
    }
    const found = getSagaPuzzleById(session.puzzleId);
    return found ? { puzzle: found, session } : null;
  }, [profile.activeSessions]);

  // Compute next unsolved Saga level across 1..1050
  const nextSagaLevelNum = useMemo(() => {
    for (let lvl = 1; lvl <= TOTAL_SAGA_LEVELS; lvl++) {
      if (!profile.solvedRecords[getSagaLevelId(lvl)]) return lvl;
    }
    return 1;
  }, [profile.solvedRecords]);

  const totalSagaSolved = useMemo(
    () => Object.keys(profile.solvedRecords).filter((id) => !id.startsWith("daily_")).length,
    [profile.solvedRecords]
  );

  const activeChapter = SAGA_CHAPTERS[selectedChapterIdx] ?? SAGA_CHAPTERS[0];
  const chapterTotal = activeChapter.endLevel - activeChapter.startLevel + 1;
  const totalPages = Math.max(1, Math.ceil(chapterTotal / LEVELS_PER_PAGE));
  const safePage = Math.min(chapterPage, totalPages - 1);
  const pageStartLvl = activeChapter.startLevel + safePage * LEVELS_PER_PAGE;
  const pageEndLvl = Math.min(activeChapter.endLevel, pageStartLvl + LEVELS_PER_PAGE - 1);

  const levelNumbersOnPage = useMemo(() => {
    const nums: number[] = [];
    for (let l = pageStartLvl; l <= pageEndLvl; l++) nums.push(l);
    return nums;
  }, [pageStartLvl, pageEndLvl]);

  const tabs: BrandTabItem[] = [
    { key: "saga", label: "Saga", icon: "❖" },
    {
      key: "queue",
      label: "Daily",
      icon: "♛",
      badgeDot: rewardClaimable || missionState.claimableCount > 0
    },
    { key: "customize", label: "Customize", icon: "✦" },
    { key: "vault", label: "Vault", icon: "⚙" }
  ];

  const handleSelectChapter = (idx: number) => {
    playSfx("tap", profile.soundEnabled);
    setSelectedChapterIdx(idx);
    setChapterPage(0);
  };

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <View style={styles.shell}>
        {/* Crisp Editorial Masthead — Clean, Airy, High Contrast */}
        <View style={styles.masthead}>
          <View style={styles.brandRow}>
            <HankoSeal palette={palette} size={34} glyph="墨" />
            <View style={{ flex: 1, minWidth: 0 }}>
              <Text numberOfLines={1} style={[styles.brand, { color: palette.ink }]}>
                Nonogram Studio
              </Text>
              <Text numberOfLines={1} style={[styles.subBrand, { color: palette.inkMuted }]}>
                Lv.{rankInfo.level} {rankInfo.title} · {totalSagaSolved}/{TOTAL_SAGA_LEVELS} Solved
              </Text>
            </View>
          </View>

          <View style={styles.topPills}>
            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                onOpenDailyReward();
              }}
              style={[
                styles.coinPill,
                { backgroundColor: palette.surface },
                EDITORIAL_SHADOW
              ]}
            >
              <Text style={[styles.coinText, { color: palette.ink }]}>
                🪙 {profile.retention.wallet.coins}
              </Text>
              {rewardClaimable && <View style={[styles.giftDot, { backgroundColor: palette.crossMark }]} />}
            </Pressable>

            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                onOpenTutorial();
              }}
              accessibilityLabel="Interactive How to Play Guide"
              style={[styles.helpBtn, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 14, color: palette.ink }}>?</Text>
            </Pressable>
          </View>
        </View>

        {/* ==================== TAB 1: SAGA (1,050 LEVELS) ==================== */}
        {activeTab === "saga" && (
          <ScrollView contentContainerStyle={styles.scrollBody} showsVerticalScrollIndicator={false}>
            {/* Primary Hero Card: Continue Saga or Claim Daily Gift */}
            <View style={[styles.heroCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
              <View style={styles.heroTopRow}>
                <View style={{ flex: 1 }}>
                  <Text style={[styles.kicker, { color: palette.fillCell }]}>
                    {resumable ? "IN PROGRESS" : "NEXT SAGA EDITION"}
                  </Text>
                  <Text style={[styles.heroTitle, { color: palette.ink }]}>
                    {resumable
                      ? `${resumable.puzzle.title} (${resumable.puzzle.size}×${resumable.puzzle.size})`
                      : `Level #${nextSagaLevelNum} · ${getSagaPuzzle(nextSagaLevelNum).title}`}
                  </Text>
                  <Text style={[styles.heroSub, { color: palette.inkMuted }]}>
                    {resumable
                      ? `Elapsed ${formatDuration(resumable.session.elapsedSec)} · Zero-guess verified`
                      : `${getSagaPuzzle(nextSagaLevelNum).size}×${getSagaPuzzle(nextSagaLevelNum).size} grid · Earn Coins, XP & League Pts`}
                  </Text>
                </View>
                <Pressable
                  onPress={() => {
                    playSfx("tap", profile.soundEnabled);
                    onStartPuzzle(resumable ? resumable.puzzle : getSagaPuzzle(nextSagaLevelNum));
                  }}
                  style={[styles.playCircle, { backgroundColor: palette.fillCell }]}
                >
                  <Text style={{ color: palette.onPrimary, fontSize: 18, fontWeight: "800" }}>▶</Text>
                </Pressable>
              </View>

              <View style={styles.heroMetaRow}>
                <Pressable
                  onPress={() => {
                    playSfx("tap", profile.soundEnabled);
                    onStartPuzzle(generateDailyPuzzle(todayKey, 10));
                  }}
                  style={[styles.softChip, { backgroundColor: palette.surfaceMuted }]}
                >
                  <Text style={[styles.softChipText, { color: palette.ink }]}>
                    {profile.solvedDailyDates.includes(todayKey) ? "✓ Today's 10×10 Done" : "★ Play Today's 10×10"}
                  </Text>
                </Pressable>
                <Pressable
                  onPress={() => {
                    playSfx("tap", profile.soundEnabled);
                    onOpenDailyReward();
                  }}
                  style={[
                    styles.softChip,
                    { backgroundColor: rewardClaimable ? palette.warningBg : palette.surfaceMuted }
                  ]}
                >
                  <Text
                    style={[
                      styles.softChipText,
                      { color: rewardClaimable ? palette.warning : palette.inkMuted }
                    ]}
                  >
                    {rewardClaimable ? "🎁 Claim Daily Gift" : `🔥 ${profile.retention.dailyRewards.streakCount}d Streak`}
                  </Text>
                </Pressable>
              </View>
            </View>

            {/* Chapter Selector (10 Chapters · 5x5 through 20x20) */}
            <View style={styles.sectionHeaderRow}>
              <Text style={[styles.sectionTitle, { color: palette.ink }]}>Saga Chapters</Text>
              <Text style={[styles.sectionCount, { color: palette.inkMuted }]}>1,050 Levels</Text>
            </View>

            <ScrollView
              horizontal
              showsHorizontalScrollIndicator={false}
              contentContainerStyle={styles.chapterStrip}
            >
              {SAGA_CHAPTERS.map((ch, idx) => {
                const active = idx === selectedChapterIdx;
                return (
                  <Pressable
                    key={ch.id}
                    onPress={() => handleSelectChapter(idx)}
                    style={[
                      styles.chapterTab,
                      {
                        backgroundColor: active ? palette.ink : palette.surface
                      },
                      !active && EDITORIAL_SHADOW
                    ]}
                  >
                    <Text
                      style={{
                        fontFamily: TYPOGRAPHY.monoBold,
                        fontSize: 10,
                        color: active ? "#CBD5E1" : ch.accent
                      }}
                    >
                      CH.{ch.chapterNumber} · {ch.size}×{ch.size}
                    </Text>
                    <Text
                      numberOfLines={1}
                      style={{
                        fontFamily: TYPOGRAPHY.sansBold,
                        fontSize: 13,
                        color: active ? "#FFFFFF" : palette.ink,
                        marginTop: 2
                      }}
                    >
                      {ch.title}
                    </Text>
                  </Pressable>
                );
              })}
            </ScrollView>

            {/* Chapter Level Grid (Paginated 20 per page — Crisp White Cards) */}
            <View style={[styles.chapterCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
              <View style={styles.chapterTop}>
                <View style={{ flex: 1 }}>
                  <Text style={[styles.chapterTitle, { color: palette.ink }]}>
                    {activeChapter.title} ({activeChapter.size}×{activeChapter.size})
                  </Text>
                  <Text style={[styles.chapterSub, { color: palette.inkMuted }]}>
                    {activeChapter.subtitle} · +{activeChapter.coinReward} 🪙 per win
                  </Text>
                </View>
                <View style={[styles.sizeTag, { backgroundColor: `${activeChapter.accent}18` }]}>
                  <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 11, color: activeChapter.accent }}>
                    #{pageStartLvl}–{pageEndLvl}
                  </Text>
                </View>
              </View>

              <View style={styles.levelGrid}>
                {levelNumbersOnPage.map((lvlNum) => {
                  const id = getSagaLevelId(lvlNum);
                  const solvedRec = profile.solvedRecords[id];
                  const isCurrent = lvlNum === nextSagaLevelNum;
                  const curated = lvlNum <= CURATED_PUZZLES.length ? CURATED_PUZZLES[lvlNum - 1] : null;

                  return (
                    <Pressable
                      key={lvlNum}
                      onPress={() => {
                        playSfx("tap", profile.soundEnabled);
                        onStartPuzzle(getSagaPuzzle(lvlNum));
                      }}
                      style={[
                        styles.levelTile,
                        {
                          backgroundColor: solvedRec
                            ? palette.successBg
                            : isCurrent
                              ? `${palette.fillCell}16`
                              : palette.surfaceMuted,
                          borderColor: isCurrent ? palette.fillCell : "transparent",
                          borderWidth: isCurrent ? 1.5 : 0
                        }
                      ]}
                    >
                      {solvedRec && curated ? (
                        <PixelArtworkPreview
                          solution={curated.solution}
                          color={curated.revealColor}
                          emptyColor={palette.surface}
                          sizePx={25}
                        />
                      ) : (
                        <Text
                          style={{
                            fontFamily: TYPOGRAPHY.monoBold,
                            fontSize: 12.5,
                            color: solvedRec
                              ? palette.success
                              : isCurrent
                                ? palette.fillCell
                                : palette.ink
                          }}
                        >
                          {lvlNum}
                        </Text>
                      )}
                      <Text
                        style={{
                          fontFamily: TYPOGRAPHY.sansBold,
                          fontSize: 9.5,
                          color: solvedRec ? palette.success : palette.inkMuted,
                          marginTop: 2
                        }}
                      >
                        {solvedRec ? "✓ Done" : isCurrent ? "Play" : `${activeChapter.size}×${activeChapter.size}`}
                      </Text>
                    </Pressable>
                  );
                })}
              </View>

              {totalPages > 1 && (
                <View style={styles.pagerBar}>
                  <Pressable
                    disabled={safePage === 0}
                    onPress={() => {
                      playSfx("tap", profile.soundEnabled);
                      setChapterPage((p) => Math.max(0, p - 1));
                    }}
                    style={[
                      styles.pagerBtn,
                      { backgroundColor: palette.surfaceMuted, opacity: safePage === 0 ? 0.45 : 1 }
                    ]}
                  >
                    <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12, color: palette.ink }}>
                      ← Prev
                    </Text>
                  </Pressable>
                  <Text style={{ fontFamily: TYPOGRAPHY.monoBold, fontSize: 11.5, color: palette.inkMuted }}>
                    Page {safePage + 1} / {totalPages}
                  </Text>
                  <Pressable
                    disabled={safePage >= totalPages - 1}
                    onPress={() => {
                      playSfx("tap", profile.soundEnabled);
                      setChapterPage((p) => Math.min(totalPages - 1, p + 1));
                    }}
                    style={[
                      styles.pagerBtn,
                      {
                        backgroundColor: palette.surfaceMuted,
                        opacity: safePage >= totalPages - 1 ? 0.45 : 1
                      }
                    ]}
                  >
                    <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12, color: palette.ink }}>
                      Next →
                    </Text>
                  </Pressable>
                </View>
              )}
            </View>
          </ScrollView>
        )}

        {/* ==================== TAB 2: DAILY & NAMES IN QUEUE ==================== */}
        {activeTab === "queue" && (
          <ScrollView contentContainerStyle={styles.scrollBody} showsVerticalScrollIndicator={false}>
            {/* Daily Reward & Quests Quick Actions */}
            <View style={{ flexDirection: "row", gap: 10 }}>
              <Pressable
                onPress={() => {
                  playSfx("tap", profile.soundEnabled);
                  onOpenDailyReward();
                }}
                style={[styles.quickCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}
              >
                <Text style={[styles.kicker, { color: rewardClaimable ? palette.crossMark : palette.success }]}>
                  {rewardClaimable ? "GIFT READY" : "CLAIMED"}
                </Text>
                <Text style={[styles.quickTitle, { color: palette.ink }]}>7-Day Rewards</Text>
                <Text style={[styles.quickSub, { color: palette.inkMuted }]}>
                  Day {profile.retention.dailyRewards.cycleDay} · 🔥 {profile.retention.dailyRewards.streakCount}d streak
                </Text>
              </Pressable>

              <Pressable
                onPress={() => {
                  playSfx("tap", profile.soundEnabled);
                  onOpenMissions();
                }}
                style={[styles.quickCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}
              >
                <View style={{ flexDirection: "row", alignItems: "center", gap: 5 }}>
                  <SparkleIcon color={palette.accentGold} size={12} />
                  <Text style={[styles.kicker, { color: palette.accentGold }]}>
                    {missionState.claimableCount > 0 ? `${missionState.claimableCount} READY` : "QUESTS"}
                  </Text>
                </View>
                <Text style={[styles.quickTitle, { color: palette.ink }]}>Studio Tasks</Text>
                <Text style={[styles.quickSub, { color: palette.inkMuted }]}>
                  Earn free Logic Hints ({profile.hintsBalance})
                </Text>
              </Pressable>
            </View>

            {/* 7-Day Up-Next Daily Challenge Queue */}
            <View style={[styles.card, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
              <Text style={[styles.sectionTitle, { color: palette.ink, marginBottom: 10 }]}>
                7-Day Up-Next Daily Queue
              </Text>
              <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }}>
                {dailyQueue.map((drop) => {
                  const playable = drop.status === "active" || drop.status === "catch_up";
                  return (
                    <Pressable
                      key={drop.dateIso}
                      disabled={!playable}
                      onPress={() => {
                        playSfx("tap", profile.soundEnabled);
                        onStartPuzzle(generateDailyPuzzle(drop.dateIso, 10));
                      }}
                      style={[
                        styles.dropTile,
                        {
                          backgroundColor:
                            drop.status === "completed"
                              ? palette.successBg
                              : drop.status === "active"
                                ? `${palette.fillCell}16`
                                : palette.surfaceMuted,
                          borderColor: drop.status === "active" ? palette.fillCell : "transparent",
                          borderWidth: drop.status === "active" ? 1.5 : 0,
                          opacity: drop.status === "upcoming" ? 0.68 : 1
                        }
                      ]}
                    >
                      <Text
                        style={{
                          fontFamily: TYPOGRAPHY.monoBold,
                          fontSize: 10,
                          color:
                            drop.status === "completed"
                              ? palette.success
                              : drop.status === "active"
                                ? palette.fillCell
                                : palette.inkMuted
                        }}
                      >
                        {drop.dayLabel.toUpperCase()}
                      </Text>
                      <Text
                        numberOfLines={2}
                        style={{
                          fontFamily: TYPOGRAPHY.sansBold,
                          fontSize: 12,
                          color: palette.ink,
                          marginTop: 4,
                          minHeight: 30
                        }}
                      >
                        {drop.title}
                      </Text>
                      <Text
                        style={{
                          fontFamily: TYPOGRAPHY.sansBold,
                          fontSize: 11,
                          color: drop.status === "completed" ? palette.success : palette.accentGold,
                          marginTop: 4
                        }}
                      >
                        {drop.status === "completed"
                          ? "✓ Solved"
                          : playable
                            ? `Play +${drop.rewardCoins} 🪙`
                            : "Locked"}
                      </Text>
                    </Pressable>
                  );
                })}
              </ScrollView>
            </View>

            {/* 30-Name Weekly Rival League Queue */}
            <WeeklyRivalQueueView
              state={profile.retention}
              onUpdateProfile={onUpdatePlayerIdentity}
              palette={edPalette}
              pointsLabel="PTS"
            />
          </ScrollView>
        )}

        {/* ==================== TAB 3: DESIGN CUSTOMIZE UI STUDIO ==================== */}
        {activeTab === "customize" && (
          <ScrollView contentContainerStyle={styles.scrollBody} showsVerticalScrollIndicator={false}>
            {/* Live Equipped Theme + Rank Preview */}
            <View style={[styles.previewCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
              <View style={{ flex: 1 }}>
                <Text style={[styles.kicker, { color: palette.fillCell }]}>DESIGN STUDIO</Text>
                <Text style={[styles.heroTitle, { color: palette.ink }]}>
                  {palette.name}
                </Text>
                <Text style={[styles.heroSub, { color: palette.inkMuted }]}>
                  Lv.{rankInfo.level} {rankInfo.title} · {rankInfo.xpInCurrentLevel}/{rankInfo.xpForNextLevel} XP
                </Text>
                <View style={[styles.xpTrack, { backgroundColor: palette.surfaceMuted }]}>
                  <View
                    style={[
                      styles.xpFill,
                      { width: `${rankInfo.progressPct}%`, backgroundColor: palette.fillCell }
                    ]}
                  />
                </View>
              </View>
              <View style={[styles.miniBoardBox, { backgroundColor: palette.canvas, borderColor: palette.border }]}>
                <PixelArtworkPreview
                  solution={PREVIEW_ART}
                  color={palette.fillCell}
                  emptyColor={palette.surface}
                  sizePx={50}
                />
              </View>
            </View>

            {customizeNotice ? (
              <View style={[styles.noticeBanner, { backgroundColor: palette.successBg }]}>
                <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12.5, color: palette.success }}>
                  {customizeNotice}
                </Text>
              </View>
            ) : null}

            <CustomizeStudioGrid
              title="Paper & Ink Themes"
              subtitle="Earn coins by solving puzzles or try any studio palette 24h free"
              items={NONOGRAM_THEME_COSMETICS}
              equippedId={profile.themeId}
              state={profile.retention}
              onEquip={onEquipCosmetic}
              onUnlockWithCoins={onUnlockCosmeticWithCoins}
              onTryWithRewardedAd={onTryCosmeticWithAd}
              palette={edPalette}
            />

            <CustomizeStudioGrid
              title="Tile & Grid Styles"
              subtitle="Customize how your ink blocks feel on the canvas"
              items={NONOGRAM_HUD_COSMETICS}
              equippedId={profile.retention.customize.equippedHudId}
              state={profile.retention}
              onEquip={onEquipCosmetic}
              onUnlockWithCoins={onUnlockCosmeticWithCoins}
              onTryWithRewardedAd={onTryCosmeticWithAd}
              palette={edPalette}
            />

            <CustomizeStudioGrid
              title="Weekly Queue Avatar Frames"
              subtitle="Stand out in the 30-player Weekly Rival Queue"
              items={NONOGRAM_FRAME_COSMETICS}
              equippedId={profile.retention.customize.equippedFrameId}
              state={profile.retention}
              onEquip={onEquipCosmetic}
              onUnlockWithCoins={onUnlockCosmeticWithCoins}
              onTryWithRewardedAd={onTryCosmeticWithAd}
              palette={edPalette}
            />
          </ScrollView>
        )}

        {/* ==================== TAB 4: STUDIO VAULT & SETTINGS ==================== */}
        {activeTab === "vault" && (
          <SettingsBackupScreen
            profile={profile}
            palette={palette}
            embedded
            onUpdateProfile={onUpdateProfile}
          />
        )}

        <SafeAdBanner palette={palette} />

        <BrandTabBar
          tabs={tabs}
          activeKey={activeTab}
          onSelect={(key) => {
            playSfx("tap", profile.soundEnabled);
            onChangeTab(key as NonogramTabKey);
          }}
          palette={edPalette}
        />
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1 },
  shell: { flex: 1, width: "100%", maxWidth: 480, alignSelf: "center" },
  masthead: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 16,
    paddingTop: 12,
    paddingBottom: 10,
    gap: 10
  },
  brandRow: { flexDirection: "row", alignItems: "center", gap: 10, flex: 1, minWidth: 0 },
  brand: { fontFamily: TYPOGRAPHY.display, fontSize: 19 },
  subBrand: { fontFamily: TYPOGRAPHY.sansMedium, fontSize: 11.5, marginTop: 1 },
  topPills: { flexDirection: "row", alignItems: "center", gap: 8 },
  coinPill: {
    flexDirection: "row",
    alignItems: "center",
    paddingHorizontal: 11,
    paddingVertical: 7,
    borderRadius: 999,
    position: "relative"
  },
  coinText: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 12.5 },
  giftDot: {
    position: "absolute",
    top: -1,
    right: -1,
    width: 9,
    height: 9,
    borderRadius: 99
  },
  helpBtn: {
    width: 34,
    height: 34,
    borderRadius: 17,
    alignItems: "center",
    justifyContent: "center"
  },
  scrollBody: { padding: 16, gap: 16, paddingBottom: 26 },
  heroCard: { borderRadius: 22, padding: 18, gap: 14 },
  heroTopRow: { flexDirection: "row", alignItems: "center", gap: 12 },
  kicker: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 10.5, letterSpacing: 0.9 },
  heroTitle: { fontFamily: TYPOGRAPHY.display, fontSize: 20, marginTop: 2 },
  heroSub: { fontFamily: TYPOGRAPHY.sans, fontSize: 12.5, marginTop: 3 },
  playCircle: {
    width: 50,
    height: 50,
    borderRadius: 25,
    alignItems: "center",
    justifyContent: "center"
  },
  heroMetaRow: { flexDirection: "row", gap: 8 },
  softChip: {
    flex: 1,
    borderRadius: 12,
    paddingVertical: 9,
    paddingHorizontal: 10,
    alignItems: "center"
  },
  softChipText: { fontFamily: TYPOGRAPHY.sansBold, fontSize: 12 },
  sectionHeaderRow: {
    flexDirection: "row",
    alignItems: "baseline",
    justifyContent: "space-between",
    marginBottom: -6
  },
  sectionTitle: { fontFamily: TYPOGRAPHY.sansBold, fontSize: 16 },
  sectionCount: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 11.5 },
  chapterStrip: { gap: 8, paddingVertical: 4 },
  chapterTab: {
    borderRadius: 16,
    paddingHorizontal: 14,
    paddingVertical: 10,
    minWidth: 142
  },
  chapterCard: { borderRadius: 22, padding: 16, gap: 14 },
  chapterTop: { flexDirection: "row", alignItems: "flex-start", gap: 10 },
  chapterTitle: { fontFamily: TYPOGRAPHY.sansBold, fontSize: 15.5 },
  chapterSub: { fontFamily: TYPOGRAPHY.sans, fontSize: 12, marginTop: 2 },
  sizeTag: { paddingHorizontal: 10, paddingVertical: 4, borderRadius: 99 },
  levelGrid: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: 8
  },
  levelTile: {
    width: "18%",
    minWidth: 56,
    aspectRatio: 1,
    borderRadius: 14,
    alignItems: "center",
    justifyContent: "center",
    padding: 4
  },
  pagerBar: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingTop: 4
  },
  pagerBtn: { paddingHorizontal: 14, paddingVertical: 8, borderRadius: 10 },
  quickCard: { flex: 1, borderRadius: 18, padding: 14, gap: 3 },
  quickTitle: { fontFamily: TYPOGRAPHY.sansBold, fontSize: 15 },
  quickSub: { fontFamily: TYPOGRAPHY.sans, fontSize: 11.5 },
  card: { borderRadius: 20, padding: 16 },
  dropTile: { width: 124, borderRadius: 16, padding: 11 },
  previewCard: {
    borderRadius: 20,
    padding: 16,
    flexDirection: "row",
    alignItems: "center",
    gap: 14
  },
  xpTrack: { height: 7, borderRadius: 99, overflow: "hidden", marginTop: 10 },
  xpFill: { height: "100%", borderRadius: 99 },
  miniBoardBox: {
    width: 68,
    height: 68,
    borderRadius: 16,
    borderWidth: 1,
    alignItems: "center",
    justifyContent: "center"
  },
  noticeBanner: { borderRadius: 14, paddingHorizontal: 14, paddingVertical: 10 }
});
