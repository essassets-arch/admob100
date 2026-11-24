import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { ActivityIndicator, Platform, View } from "react-native";
import { StatusBar } from "expo-status-bar";
import { SafeAreaProvider, SafeAreaView } from "react-native-safe-area-context";
import { useFonts } from "expo-font";
import { Fraunces_600SemiBold, Fraunces_700Bold } from "@expo-google-fonts/fraunces";
import { Inter_400Regular, Inter_500Medium, Inter_600SemiBold, Inter_700Bold } from "@expo-google-fonts/inter";
import { JetBrainsMono_600SemiBold, JetBrainsMono_700Bold } from "@expo-google-fonts/jetbrains-mono";
import { shouldShowNotificationPriming } from "@emperor/core-notifications";
import {
  awardActivityProgress,
  canClaimDailyReward,
  claimDailyReward,
  equipCosmetic,
  grantCosmeticRewardedTrial,
  unlockCosmeticWithCoins,
  updatePlayerProfile,
  type AvatarId,
  type CosmeticItem
} from "@emperor/core-retention";
import { shouldPromptForStoreReview } from "@emperor/core-review";
import { DailyRewardModal, NotificationPrimingModal } from "@emperor/ui-kit";
import { bootstrapConsentAndAds, showRewardedHintAd } from "./ads/AdController";
import { playSfx, warmUpSoundEngine } from "./audio/soundEngine";
import { InteractiveTutorialModal } from "./components/InteractiveTutorialModal";
import { MissionsDrawerModal } from "./components/MissionsDrawerModal";
import { getTodayDateKey } from "./engine/dailyGenerator";
import { claimMissionReward, computeStudioMissions, recordMissionDelta } from "./engine/missions";
import { findChapterForLevel, getSagaPuzzle, TOTAL_SAGA_LEVELS } from "./engine/sagaCatalog";
import type { NonogramPuzzle, PlayerProfile, ThemeId } from "./engine/types";
import {
  ensureNotificationChannelsReady,
  requestDailyReminderPermission,
  syncRollingDailyNotifications
} from "./notifications/scheduler";
import { GameScreen } from "./screens/GameScreen";
import { HomeScreen, type NonogramTabKey } from "./screens/HomeScreen";
import {
  createDefaultProfile,
  loadPlayerProfile,
  savePlayerProfile
} from "./storage/nonogramStorage";
import { KYOTO_THEMES, toEditorialPalette } from "./theme";

type Route =
  | { name: "home" }
  | { name: "game"; puzzle: NonogramPuzzle };

export default function App() {
  const [fontsLoaded] = useFonts({
    Fraunces_600SemiBold,
    Fraunces_700Bold,
    Inter_400Regular,
    Inter_500Medium,
    Inter_600SemiBold,
    Inter_700Bold,
    JetBrainsMono_600SemiBold,
    JetBrainsMono_700Bold
  });

  const [profile, setProfile] = useState<PlayerProfile>(() => createDefaultProfile());
  const profileRef = useRef<PlayerProfile>(profile);
  profileRef.current = profile;

  const [hydrated, setHydrated] = useState(false);
  const [activeTab, setActiveTab] = useState<NonogramTabKey>("saga");
  const [route, setRoute] = useState<Route>({ name: "home" });
  const [showTutorial, setShowTutorial] = useState(false);
  const [showMissions, setShowMissions] = useState(false);
  const [showDailyReward, setShowDailyReward] = useState(false);
  const [showNotifPrime, setShowNotifPrime] = useState(false);
  const [rewardBusy, setRewardBusy] = useState(false);
  const [customizeNotice, setCustomizeNotice] = useState<string | null>(null);

  useEffect(() => {
    warmUpSoundEngine();
    (async () => {
      await ensureNotificationChannelsReady();
      const loaded = await loadPlayerProfile();
      profileRef.current = loaded;
      setProfile(loaded);
      setHydrated(true);

      const today = getTodayDateKey();
      if (!loaded.tutorialCompleted && Object.keys(loaded.solvedRecords).length === 0) {
        setShowTutorial(true);
      } else if (canClaimDailyReward(loaded.retention, today)) {
        setShowDailyReward(true);
      }

      void syncRollingDailyNotifications(loaded);
      await bootstrapConsentAndAds();
    })();
  }, []);

  const updateProfile = useCallback((updater: (prev: PlayerProfile) => PlayerProfile) => {
    setProfile((prev) => {
      const next = updater(prev);
      profileRef.current = next;
      void savePlayerProfile(next);
      return next;
    });
  }, []);

  const handleToggleSound = useCallback(() => {
    updateProfile((prev) => {
      const nextEnabled = !prev.soundEnabled;
      if (nextEnabled) playSfx("line_complete", true);
      return { ...prev, soundEnabled: nextEnabled };
    });
  }, [updateProfile]);

  const handleCompleteTutorial = useCallback(
    (grantStarterBonus: boolean) => {
      setShowTutorial(false);
      updateProfile((prev) => ({
        ...prev,
        tutorialCompleted: true,
        hintsBalance: grantStarterBonus ? prev.hintsBalance + 2 : prev.hintsBalance,
        claimedMissionIds:
          grantStarterBonus && !prev.claimedMissionIds.includes("starter_tutorial")
            ? [...prev.claimedMissionIds, "starter_tutorial"]
            : prev.claimedMissionIds,
        retention: grantStarterBonus
          ? awardActivityProgress(prev.retention, {
              xp: 40,
              coins: 50,
              leaguePoints: 25,
              incrementCoreAction: false
            })
          : prev.retention
      }));
    },
    [updateProfile]
  );

  const handleClaimMission = useCallback(
    (missionId: string) => {
      updateProfile((prev) => {
        const res = claimMissionReward(prev, missionId);
        return {
          ...res.profile,
          retention:
            res.awardedHints > 0
              ? awardActivityProgress(res.profile.retention, {
                  coins: 35,
                  xp: 30,
                  leaguePoints: 15,
                  incrementCoreAction: false
                })
              : res.profile.retention
        };
      });
    },
    [updateProfile]
  );

  const handleClaimDailyReward = useCallback(
    async (doubled: boolean) => {
      setRewardBusy(true);
      try {
        let actuallyDoubled = false;
        if (doubled) {
          const outcome = await showRewardedHintAd();
          actuallyDoubled = outcome === "rewarded" || outcome === "offline_fallback";
        }
        const today = getTodayDateKey();
        updateProfile((prev) => {
          const claimed = claimDailyReward(prev.retention, today, {
            doubledByRewardedAd: actuallyDoubled
          });
          const next: PlayerProfile = {
            ...prev,
            retention: claimed.state
          };
          void syncRollingDailyNotifications(next);
          return next;
        });
        playSfx("victory", profileRef.current.soundEnabled);
        setShowDailyReward(false);
      } finally {
        setRewardBusy(false);
      }
    },
    [updateProfile]
  );

  const handleUpdatePlayerIdentity = useCallback(
    (patch: { displayName?: string; avatarId?: AvatarId }) => {
      playSfx("tap", profileRef.current.soundEnabled);
      updateProfile((prev) => ({
        ...prev,
        retention: updatePlayerProfile(prev.retention, patch)
      }));
    },
    [updateProfile]
  );

  const handleEquipCosmetic = useCallback(
    (item: CosmeticItem) => {
      playSfx("line_complete", profileRef.current.soundEnabled);
      updateProfile((prev) => {
        const nextRet = equipCosmetic(prev.retention, item);
        return {
          ...prev,
          themeId: item.kind === "theme" ? (item.id as ThemeId) : prev.themeId,
          retention: nextRet
        };
      });
      setCustomizeNotice(`Equipped ${item.name}!`);
    },
    [updateProfile]
  );

  const handleUnlockCosmeticWithCoins = useCallback(
    (item: CosmeticItem) => {
      const cur = profileRef.current;
      const result = unlockCosmeticWithCoins(cur.retention, item);
      if (!result.ok) {
        playSfx("mistake", cur.soundEnabled);
        setCustomizeNotice(result.reason ?? "Not enough coins yet — solve puzzles or claim daily gifts!");
        return;
      }
      playSfx("victory", cur.soundEnabled);
      updateProfile((prev) => ({
        ...prev,
        themeId: item.kind === "theme" ? (item.id as ThemeId) : prev.themeId,
        retention: result.state
      }));
      setCustomizeNotice(`Unlocked & equipped ${item.name}!`);
    },
    [updateProfile]
  );

  const handleTryCosmeticWithAd = useCallback(
    async (item: CosmeticItem) => {
      playSfx("tap", profileRef.current.soundEnabled);
      const outcome = await showRewardedHintAd();
      if (outcome === "rewarded" || outcome === "offline_fallback") {
        playSfx("victory", profileRef.current.soundEnabled);
        updateProfile((prev) => ({
          ...prev,
          themeId: item.kind === "theme" ? (item.id as ThemeId) : prev.themeId,
          retention: grantCosmeticRewardedTrial(prev.retention, item, new Date(), 24)
        }));
        setCustomizeNotice(`24-hour Studio Trial activated for ${item.name}!`);
      }
    },
    [updateProfile]
  );

  const handlePuzzleSolved = useCallback(
    (puzzle: NonogramPuzzle, elapsedSec: number, mistakes: number) => {
      const today = getTodayDateKey();
      const prev = profileRef.current;

      // Compute review eligibility synchronously BEFORE state update (fixes React 19 concurrent batch race!)
      const alreadyCounted = Boolean(prev.solvedRecords[puzzle.id]);
      const projectedTotalWins = Object.keys(prev.solvedRecords).length + (alreadyCounted ? 0 : 1);
      const shouldAskReview = shouldPromptForStoreReview({
        installedAtMs: prev.installedAtMs,
        positiveWinCount: projectedTotalWins,
        lastPromptedAtMs: prev.lastReviewPromptAtMs
      });

      const chapter = puzzle.pack === "daily" ? null : findChapterForLevel(puzzle.number);
      const baseCoins = puzzle.pack === "daily" ? 75 : chapter?.coinReward ?? 35;
      const bonusFlawless = mistakes === 0 ? 15 : 0;
      const xpEarned = puzzle.size * 5 + bonusFlawless;
      const leaguePts = puzzle.size * 3 + (mistakes === 0 ? 15 : 0);

      const willPrimeNotif = shouldShowNotificationPriming({
        completedCoreActions: prev.retention.completedCoreActions + 1,
        alreadyPrimed: prev.retention.notificationPrimed,
        notificationsEnabled: prev.dailyReminderEnabled
      });

      updateProfile((cur) => {
        const prevRec = cur.solvedRecords[puzzle.id];
        const bestTimeSec = prevRec ? Math.min(prevRec.bestTimeSec, elapsedSec) : elapsedSec;

        const nextSolvedRecords = {
          ...cur.solvedRecords,
          [puzzle.id]: {
            puzzleId: puzzle.id,
            bestTimeSec,
            mistakes,
            completedAt: new Date().toISOString()
          }
        };

        let currentStreak = cur.currentStreak;
        let longestStreak = cur.longestStreak;
        let lastDailySolvedDate = cur.lastDailySolvedDate;
        const solvedDailyDates = [...cur.solvedDailyDates];

        if (puzzle.pack === "daily" && !solvedDailyDates.includes(today)) {
          solvedDailyDates.push(today);
          const yesterday = new Date();
          yesterday.setDate(yesterday.getDate() - 1);
          const yKey = getTodayDateKey(yesterday);
          currentStreak = cur.lastDailySolvedDate === yKey ? cur.currentStreak + 1 : 1;
          longestStreak = Math.max(longestStreak, currentStreak);
          lastDailySolvedDate = today;
        }

        const nextRetention = awardActivityProgress(cur.retention, {
          coins: baseCoins + bonusFlawless,
          xp: xpEarned,
          stars: mistakes === 0 ? 3 : 2,
          leaguePoints: leaguePts,
          incrementCoreAction: true
        });

        const withWin: PlayerProfile = {
          ...cur,
          currentStreak,
          longestStreak,
          lastDailySolvedDate,
          solvedDailyDates,
          solvedRecords: nextSolvedRecords,
          lastReviewPromptAtMs: shouldAskReview ? Date.now() : cur.lastReviewPromptAtMs,
          retention: nextRetention
        };

        const finalProfile =
          mistakes === 0 ? recordMissionDelta(withWin, { flawlessWin: 1 }, today) : withWin;
        void syncRollingDailyNotifications(finalProfile);
        return finalProfile;
      });

      if (willPrimeNotif) {
        setTimeout(() => setShowNotifPrime(true), 1200);
      }

      if (shouldAskReview && Platform.OS !== "web") {
        void (async () => {
          try {
            const StoreReview = await import("expo-store-review");
            if (await StoreReview.hasAction()) await StoreReview.requestReview();
          } catch {
            // Non-fatal
          }
        })();
      }
    },
    [updateProfile]
  );

  const handleEnablePrimedNotifications = useCallback(async () => {
    setShowNotifPrime(false);
    const granted = await requestDailyReminderPermission();
    updateProfile((prev) => {
      const next: PlayerProfile = {
        ...prev,
        dailyReminderEnabled: granted,
        retention: {
          ...prev.retention,
          notificationPrimed: true,
          notificationsEnabled: granted
        }
      };
      void syncRollingDailyNotifications(next);
      return next;
    });
  }, [updateProfile]);

  const handleSkipPrimedNotifications = useCallback(() => {
    setShowNotifPrime(false);
    updateProfile((prev) => ({
      ...prev,
      retention: { ...prev.retention, notificationPrimed: true }
    }));
  }, [updateProfile]);

  const palette = KYOTO_THEMES[profile.themeId] ?? KYOTO_THEMES.washi;
  const edPalette = useMemo(() => toEditorialPalette(palette), [palette]);
  const missionState = useMemo(() => computeStudioMissions(profile), [profile]);

  if (!hydrated || (!fontsLoaded && Platform.OS !== "web")) {
    return (
      <View style={{ flex: 1, backgroundColor: palette.canvas, alignItems: "center", justifyContent: "center" }}>
        <ActivityIndicator size="large" color={palette.fillCell} />
      </View>
    );
  }

  const findNextSagaLevel = (current: NonogramPuzzle): NonogramPuzzle | undefined => {
    if (current.pack === "daily") return undefined;
    if (current.number >= 1 && current.number < TOTAL_SAGA_LEVELS) {
      return getSagaPuzzle(current.number + 1);
    }
    return undefined;
  };

  return (
    <SafeAreaProvider>
      <SafeAreaView style={{ flex: 1, backgroundColor: palette.canvas }} edges={["top", "left", "right"]}>
        <StatusBar style={palette.statusBarStyle} />

        {route.name === "home" && (
          <HomeScreen
            profile={profile}
            palette={palette}
            activeTab={activeTab}
            onChangeTab={setActiveTab}
            onStartPuzzle={(puzzle) => setRoute({ name: "game", puzzle })}
            onOpenDailyReward={() => setShowDailyReward(true)}
            onOpenTutorial={() => setShowTutorial(true)}
            onOpenMissions={() => setShowMissions(true)}
            onUpdateProfile={updateProfile}
            onUpdatePlayerIdentity={handleUpdatePlayerIdentity}
            onEquipCosmetic={handleEquipCosmetic}
            onUnlockCosmeticWithCoins={handleUnlockCosmeticWithCoins}
            onTryCosmeticWithAd={handleTryCosmeticWithAd}
            customizeNotice={customizeNotice}
          />
        )}

        {route.name === "game" && (
          <GameScreen
            puzzle={route.puzzle}
            profile={profile}
            palette={palette}
            onBack={() => setRoute({ name: "home" })}
            onToggleSound={handleToggleSound}
            onOpenTutorial={() => setShowTutorial(true)}
            onNextPuzzle={(() => {
              const nxt = findNextSagaLevel(route.puzzle);
              return nxt ? () => setRoute({ name: "game", puzzle: nxt }) : undefined;
            })()}
            onUpdateProfile={updateProfile}
            onPuzzleSolved={handlePuzzleSolved}
          />
        )}

        <InteractiveTutorialModal
          visible={showTutorial}
          palette={palette}
          soundEnabled={profile.soundEnabled}
          alreadyCompleted={profile.tutorialCompleted}
          onFinish={handleCompleteTutorial}
          onClose={() => setShowTutorial(false)}
        />

        <MissionsDrawerModal
          visible={showMissions}
          palette={palette}
          soundEnabled={profile.soundEnabled}
          starter={missionState.starter}
          daily={missionState.daily}
          rank={missionState.rank}
          onClaim={handleClaimMission}
          onStartTutorial={() => setShowTutorial(true)}
          onClose={() => setShowMissions(false)}
        />

        <DailyRewardModal
          visible={showDailyReward}
          state={profile.retention}
          todayIso={getTodayDateKey()}
          onClaim={handleClaimDailyReward}
          onClose={() => setShowDailyReward(false)}
          palette={edPalette}
          busy={rewardBusy}
        />

        <NotificationPrimingModal
          visible={showNotifPrime}
          appShortName="Nonogram Studio"
          onEnable={handleEnablePrimedNotifications}
          onSkip={handleSkipPrimedNotifications}
          palette={edPalette}
        />
      </SafeAreaView>
    </SafeAreaProvider>
  );
}
