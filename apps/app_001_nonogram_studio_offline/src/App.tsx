import React, { useCallback, useEffect, useState } from "react";
import { ActivityIndicator, Platform, View } from "react-native";
import { StatusBar } from "expo-status-bar";
import { SafeAreaProvider, SafeAreaView } from "react-native-safe-area-context";
import { useFonts } from "expo-font";
import { Fraunces_600SemiBold, Fraunces_700Bold } from "@expo-google-fonts/fraunces";
import { Inter_400Regular, Inter_500Medium, Inter_600SemiBold, Inter_700Bold } from "@expo-google-fonts/inter";
import { JetBrainsMono_600SemiBold, JetBrainsMono_700Bold } from "@expo-google-fonts/jetbrains-mono";
import { shouldPromptForStoreReview } from "@emperor/core-review";
import { bootstrapConsentAndAds } from "./ads/AdController";
import { playSfx, warmUpSoundEngine } from "./audio/soundEngine";
import { getTodayDateKey } from "./engine/dailyGenerator";
import { getPuzzlesByPack } from "./engine/puzzles";
import type { NonogramPuzzle, PlayerProfile } from "./engine/types";
import { GameScreen } from "./screens/GameScreen";
import { HomeScreen } from "./screens/HomeScreen";
import { SettingsBackupScreen } from "./screens/SettingsBackupScreen";
import {
  createDefaultProfile,
  loadPlayerProfile,
  savePlayerProfile
} from "./storage/nonogramStorage";
import { KYOTO_THEMES, type ThemeId } from "./theme";

type Route =
  | { name: "home" }
  | { name: "settings" }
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
  const [hydrated, setHydrated] = useState(false);
  const [route, setRoute] = useState<Route>({ name: "home" });

  useEffect(() => {
    warmUpSoundEngine();
    (async () => {
      const loaded = await loadPlayerProfile();
      setProfile(loaded);
      setHydrated(true);
      await bootstrapConsentAndAds();
    })();
  }, []);

  const updateProfile = useCallback((updater: (prev: PlayerProfile) => PlayerProfile) => {
    setProfile((prev) => {
      const next = updater(prev);
      void savePlayerProfile(next);
      return next;
    });
  }, []);

  const handleToggleSound = useCallback(() => {
    setProfile((prev) => {
      const nextEnabled = !prev.soundEnabled;
      const next = { ...prev, soundEnabled: nextEnabled };
      void savePlayerProfile(next);
      if (nextEnabled) playSfx("line_complete", true);
      return next;
    });
  }, []);

  const handleSelectTheme = useCallback(
    (themeId: ThemeId) => {
      updateProfile((prev) => ({ ...prev, themeId }));
    },
    [updateProfile]
  );

  const handlePuzzleSolved = useCallback(
    (puzzle: NonogramPuzzle, elapsedSec: number, mistakes: number) => {
      const today = getTodayDateKey();
      let shouldAskReview = false;

      updateProfile((prev) => {
        const prevRec = prev.solvedRecords[puzzle.id];
        const bestTimeSec = prevRec ? Math.min(prevRec.bestTimeSec, elapsedSec) : elapsedSec;

        const nextSolvedRecords = {
          ...prev.solvedRecords,
          [puzzle.id]: {
            puzzleId: puzzle.id,
            bestTimeSec,
            mistakes,
            completedAt: new Date().toISOString()
          }
        };

        let currentStreak = prev.currentStreak;
        let longestStreak = prev.longestStreak;
        let lastDailySolvedDate = prev.lastDailySolvedDate;
        const solvedDailyDates = [...prev.solvedDailyDates];

        if (puzzle.pack === "daily" && !solvedDailyDates.includes(today)) {
          solvedDailyDates.push(today);
          const yesterday = new Date();
          yesterday.setDate(yesterday.getDate() - 1);
          const yKey = getTodayDateKey(yesterday);
          currentStreak = prev.lastDailySolvedDate === yKey ? prev.currentStreak + 1 : 1;
          longestStreak = Math.max(longestStreak, currentStreak);
          lastDailySolvedDate = today;
        }

        const totalWins = Object.keys(nextSolvedRecords).length;
        shouldAskReview = shouldPromptForStoreReview({
          installedAtMs: prev.installedAtMs,
          positiveWinCount: totalWins,
          lastPromptedAtMs: prev.lastReviewPromptAtMs
        });

        return {
          ...prev,
          currentStreak,
          longestStreak,
          lastDailySolvedDate,
          solvedDailyDates,
          solvedRecords: nextSolvedRecords,
          lastReviewPromptAtMs: shouldAskReview ? Date.now() : prev.lastReviewPromptAtMs
        };
      });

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

  const palette = KYOTO_THEMES[profile.themeId] ?? KYOTO_THEMES.washi;

  if (!hydrated || (!fontsLoaded && Platform.OS !== "web")) {
    return (
      <View style={{ flex: 1, backgroundColor: palette.canvas, alignItems: "center", justifyContent: "center" }}>
        <ActivityIndicator size="large" color={palette.fillCell} />
      </View>
    );
  }

  const findNextInPack = (current: NonogramPuzzle): NonogramPuzzle | undefined => {
    if (current.pack === "daily") return undefined;
    const packList = getPuzzlesByPack(current.pack);
    const idx = packList.findIndex((p) => p.id === current.id);
    return idx >= 0 && idx + 1 < packList.length ? packList[idx + 1] : undefined;
  };

  return (
    <SafeAreaProvider>
      <SafeAreaView style={{ flex: 1, backgroundColor: palette.canvas }} edges={["top", "left", "right"]}>
        <StatusBar style={palette.statusBarStyle} />

        {route.name === "home" && (
          <HomeScreen
            profile={profile}
            palette={palette}
            onStartPuzzle={(puzzle) => setRoute({ name: "game", puzzle })}
            onOpenSettings={() => setRoute({ name: "settings" })}
            onToggleSound={handleToggleSound}
            onSelectTheme={handleSelectTheme}
          />
        )}

        {route.name === "settings" && (
          <SettingsBackupScreen
            profile={profile}
            palette={palette}
            onBack={() => setRoute({ name: "home" })}
            onUpdateProfile={updateProfile}
          />
        )}

        {route.name === "game" && (
          <GameScreen
            puzzle={route.puzzle}
            profile={profile}
            palette={palette}
            onBack={() => setRoute({ name: "home" })}
            onToggleSound={handleToggleSound}
            onNextPuzzle={(() => {
              const nxt = findNextInPack(route.puzzle);
              return nxt ? () => setRoute({ name: "game", puzzle: nxt }) : undefined;
            })()}
            onUpdateProfile={updateProfile}
            onPuzzleSolved={handlePuzzleSolved}
          />
        )}
      </SafeAreaView>
    </SafeAreaProvider>
  );
}
