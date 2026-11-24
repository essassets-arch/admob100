import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { ActivityIndicator, Platform, View } from "react-native";
import { StatusBar } from "expo-status-bar";
import { SafeAreaProvider, SafeAreaView } from "react-native-safe-area-context";
import { useFonts } from "expo-font";
import { SpaceGrotesk_600SemiBold, SpaceGrotesk_700Bold } from "@expo-google-fonts/space-grotesk";
import {
  PlusJakartaSans_400Regular,
  PlusJakartaSans_500Medium,
  PlusJakartaSans_600SemiBold,
  PlusJakartaSans_700Bold
} from "@expo-google-fonts/plus-jakarta-sans";
import { JetBrainsMono_600SemiBold, JetBrainsMono_700Bold } from "@expo-google-fonts/jetbrains-mono";
import { shouldShowNotificationPriming } from "@emperor/core-notifications";
import {
  awardActivityProgress,
  canClaimDailyReward,
  claimDailyReward,
  completeHeadDomainQueueItem,
  enqueueDomainItem,
  equipCosmetic,
  grantCosmeticRewardedTrial,
  moveDomainQueueItem,
  removeDomainQueueItem,
  toIsoDate,
  unlockCosmeticWithCoins,
  updatePlayerProfile,
  type AvatarId,
  type CosmeticItem
} from "@emperor/core-retention";
import { shouldPromptForStoreReview } from "@emperor/core-review";
import { DailyRewardModal, NotificationPrimingModal } from "@emperor/ui-kit";
import { bootstrapConsentAndAds, showRewardedCameraUnlockAd } from "./ads/AdController";
import { playStudioSfx, warmUpStudioSfx } from "./audio/soundEngine";
import { QuickStartGuideModal } from "./components/QuickStartGuideModal";
import type { MonitorThemeId, PrompterSettings, StudioProfile, TeleprompterScript } from "./engine/types";
import {
  ensureStudioNotificationChannels,
  requestFilmingReminderPermission,
  syncCreatorNotifications
} from "./notifications/scheduler";
import { EditorScreen } from "./screens/EditorScreen";
import { LibraryScreen, type StudioTabKey } from "./screens/LibraryScreen";
import { PrompterScreen } from "./screens/PrompterScreen";
import {
  createDefaultStudioProfile,
  loadStudioProfile,
  saveStudioProfile
} from "./storage/teleprompterStorage";
import { MONITOR_THEMES, toStudioEditorialPalette } from "./theme";

type Route =
  | { name: "library" }
  | { name: "editor"; script: TeleprompterScript | null }
  | { name: "prompter"; scriptId: string; queueMode?: boolean };

export default function App() {
  const [fontsLoaded] = useFonts({
    SpaceGrotesk_600SemiBold,
    SpaceGrotesk_700Bold,
    PlusJakartaSans_400Regular,
    PlusJakartaSans_500Medium,
    PlusJakartaSans_600SemiBold,
    PlusJakartaSans_700Bold,
    JetBrainsMono_600SemiBold,
    JetBrainsMono_700Bold
  });

  const [profile, setProfile] = useState<StudioProfile>(() => createDefaultStudioProfile());
  const profileRef = useRef<StudioProfile>(profile);
  profileRef.current = profile;

  const [hydrated, setHydrated] = useState(false);
  const [activeTab, setActiveTab] = useState<StudioTabKey>("scripts");
  const [route, setRoute] = useState<Route>({ name: "library" });
  const [showGuide, setShowGuide] = useState(false);
  const [showDailyReward, setShowDailyReward] = useState(false);
  const [showNotifPrime, setShowNotifPrime] = useState(false);
  const [rewardBusy, setRewardBusy] = useState(false);
  const [customizeNotice, setCustomizeNotice] = useState<string | null>(null);

  useEffect(() => {
    warmUpStudioSfx();
    (async () => {
      await ensureStudioNotificationChannels();
      const loaded = await loadStudioProfile();
      profileRef.current = loaded;
      setProfile(loaded);
      setHydrated(true);

      const todayIso = toIsoDate(new Date());
      if (!loaded.guideCompleted && loaded.takesHistory.length === 0) {
        setShowGuide(true);
      } else if (canClaimDailyReward(loaded.retention, todayIso)) {
        setShowDailyReward(true);
      }

      void syncCreatorNotifications(loaded);
      await bootstrapConsentAndAds();
    })();
  }, []);

  const updateProfile = useCallback((updater: (prev: StudioProfile) => StudioProfile) => {
    setProfile((prev) => {
      const next = updater(prev);
      profileRef.current = next;
      void saveStudioProfile(next);
      return next;
    });
  }, []);

  const handleUpdateSettings = useCallback(
    (patch: Partial<PrompterSettings>) => {
      updateProfile((prev) => ({
        ...prev,
        settings: { ...prev.settings, ...patch }
      }));
    },
    [updateProfile]
  );

  const handleToggleSound = useCallback(() => {
    updateProfile((prev) => {
      const nextEnabled = !prev.settings.soundEnabled;
      if (nextEnabled) playStudioSfx("countdown_go", true);
      return { ...prev, settings: { ...prev.settings, soundEnabled: nextEnabled } };
    });
  }, [updateProfile]);

  const handleSaveScript = useCallback(
    (saved: TeleprompterScript, launchAfterSave: boolean) => {
      updateProfile((prev) => {
        const idx = prev.scripts.findIndex((s) => s.id === saved.id);
        const scripts =
          idx >= 0
            ? prev.scripts.map((s) => (s.id === saved.id ? saved : s))
            : [saved, ...prev.scripts];
        return { ...prev, scripts, lastOpenedScriptId: saved.id };
      });
      setRoute(launchAfterSave ? { name: "prompter", scriptId: saved.id } : { name: "library" });
    },
    [updateProfile]
  );

  const handleDeleteScript = useCallback(
    (scriptId: string) => {
      updateProfile((prev) => {
        const remaining = prev.scripts.filter((s) => s.id !== scriptId);
        return {
          ...prev,
          scripts: remaining,
          lastOpenedScriptId: remaining[0]?.id ?? null,
          retention: {
            ...prev.retention,
            domainQueue: {
              ...prev.retention.domainQueue,
              items: prev.retention.domainQueue.items.filter((q) => q.refId !== scriptId)
            }
          }
        };
      });
      setRoute({ name: "library" });
    },
    [updateProfile]
  );

  const handleImportScript = useCallback(
    (title: string, body: string) => {
      const now = new Date().toISOString();
      const created: TeleprompterScript = {
        id: `script_${Date.now()}`,
        title,
        folder: "custom",
        body,
        targetWpm: profileRef.current.settings.defaultWpm,
        takesCount: 0,
        createdAt: now,
        updatedAt: now
      };
      updateProfile((prev) => ({
        ...prev,
        scripts: [created, ...prev.scripts],
        lastOpenedScriptId: created.id
      }));
    },
    [updateProfile]
  );

  const handleAddScriptToQueue = useCallback(
    (script: TeleprompterScript) => {
      updateProfile((prev) => ({
        ...prev,
        retention: enqueueDomainItem(prev.retention, {
          refId: script.id,
          label: script.title,
          subtitle: `${script.targetWpm} WPM`
        })
      }));
    },
    [updateProfile]
  );

  const handleRemoveQueueItem = useCallback(
    (queueItemId: string) => {
      playStudioSfx("tap", profileRef.current.settings.soundEnabled);
      updateProfile((prev) => ({
        ...prev,
        retention: removeDomainQueueItem(prev.retention, queueItemId)
      }));
    },
    [updateProfile]
  );

  const handleMoveQueueItem = useCallback(
    (queueItemId: string, dir: "up" | "down") => {
      playStudioSfx("speed_tick", profileRef.current.settings.soundEnabled);
      updateProfile((prev) => ({
        ...prev,
        retention: moveDomainQueueItem(prev.retention, queueItemId, dir)
      }));
    },
    [updateProfile]
  );

  const handleLaunchShootQueue = useCallback(() => {
    const first = profileRef.current.retention.domainQueue.items[0];
    if (!first) return;
    setRoute({ name: "prompter", scriptId: first.refId, queueMode: true });
  }, []);

  const handleClaimDailyReward = useCallback(
    async (doubled: boolean) => {
      setRewardBusy(true);
      try {
        let actuallyDoubled = false;
        if (doubled) {
          const outcome = await showRewardedCameraUnlockAd();
          actuallyDoubled = outcome === "rewarded" || outcome === "offline_fallback";
        }
        const todayIso = toIsoDate(new Date());
        updateProfile((prev) => {
          const claimed = claimDailyReward(prev.retention, todayIso, {
            doubledByRewardedAd: actuallyDoubled
          });
          const next = { ...prev, retention: claimed.state };
          void syncCreatorNotifications(next);
          return next;
        });
        playStudioSfx("take_saved", profileRef.current.settings.soundEnabled);
        setShowDailyReward(false);
      } finally {
        setRewardBusy(false);
      }
    },
    [updateProfile]
  );

  const handleUpdateCreatorIdentity = useCallback(
    (patch: { displayName?: string; avatarId?: AvatarId }) => {
      playStudioSfx("tap", profileRef.current.settings.soundEnabled);
      updateProfile((prev) => ({
        ...prev,
        retention: updatePlayerProfile(prev.retention, patch)
      }));
    },
    [updateProfile]
  );

  const handleEquipCosmetic = useCallback(
    (item: CosmeticItem) => {
      playStudioSfx("speed_tick", profileRef.current.settings.soundEnabled);
      updateProfile((prev) => ({
        ...prev,
        settings:
          item.kind === "theme"
            ? { ...prev.settings, themeId: item.id as MonitorThemeId }
            : prev.settings,
        retention: equipCosmetic(prev.retention, item)
      }));
      setCustomizeNotice(`Equipped ${item.name}!`);
    },
    [updateProfile]
  );

  const handleUnlockCosmeticWithCoins = useCallback(
    (item: CosmeticItem) => {
      const cur = profileRef.current;
      const res = unlockCosmeticWithCoins(cur.retention, item);
      if (!res.ok) {
        playStudioSfx("error", cur.settings.soundEnabled);
        setCustomizeNotice(res.reason ?? "Earn more coins by logging filming takes or daily gifts!");
        return;
      }
      playStudioSfx("take_saved", cur.settings.soundEnabled);
      updateProfile((prev) => ({
        ...prev,
        settings:
          item.kind === "theme"
            ? { ...prev.settings, themeId: item.id as MonitorThemeId }
            : prev.settings,
        retention: res.state
      }));
      setCustomizeNotice(`Unlocked & equipped ${item.name}!`);
    },
    [updateProfile]
  );

  const handleTryCosmeticWithAd = useCallback(
    async (item: CosmeticItem) => {
      playStudioSfx("tap", profileRef.current.settings.soundEnabled);
      const outcome = await showRewardedCameraUnlockAd();
      if (outcome === "rewarded" || outcome === "offline_fallback") {
        playStudioSfx("take_saved", profileRef.current.settings.soundEnabled);
        updateProfile((prev) => ({
          ...prev,
          settings:
            item.kind === "theme"
              ? { ...prev.settings, themeId: item.id as MonitorThemeId }
              : prev.settings,
          retention: grantCosmeticRewardedTrial(prev.retention, item, new Date(), 24)
        }));
        setCustomizeNotice(`24-hour Studio Trial activated for ${item.name}!`);
      }
    },
    [updateProfile]
  );

  const handleTakeLogged = useCallback(
    (
      script: TeleprompterScript,
      durationSec: number,
      wpmUsed: number,
      mirrorUsed: boolean,
      fromQueue: boolean
    ) => {
      const prev = profileRef.current;

      // Evaluate store review synchronously BEFORE React state batching (fixes React 19 race!)
      const shouldAskReview = shouldPromptForStoreReview({
        installedAtMs: prev.installedAtMs,
        positiveWinCount: prev.takesHistory.length + 1,
        lastPromptedAtMs: prev.lastReviewPromptAtMs
      });

      const willPrimeNotif = shouldShowNotificationPriming({
        completedCoreActions: prev.retention.completedCoreActions + 1,
        alreadyPrimed: prev.retention.notificationPrimed,
        notificationsEnabled: prev.dailyReminderEnabled
      });

      updateProfile((cur) => {
        const nextTakes = [
          {
            id: `take_${Date.now()}`,
            scriptId: script.id,
            scriptTitle: script.title,
            durationSec,
            wpmUsed,
            mirrorRigUsed: mirrorUsed,
            recordedAt: new Date().toISOString()
          },
          ...cur.takesHistory
        ].slice(0, 100);

        const nextScripts = cur.scripts.map((s) =>
          s.id === script.id ? { ...s, takesCount: s.takesCount + 1, targetWpm: wpmUsed } : s
        );

        let nextRet = awardActivityProgress(cur.retention, {
          coins: 45,
          xp: 55,
          stars: 1,
          leaguePoints: 40,
          incrementCoreAction: true
        });
        if (fromQueue) {
          nextRet = completeHeadDomainQueueItem(nextRet);
        }

        const nextProfile: StudioProfile = {
          ...cur,
          scripts: nextScripts,
          takesHistory: nextTakes,
          lastReviewPromptAtMs: shouldAskReview ? Date.now() : cur.lastReviewPromptAtMs,
          retention: nextRet
        };
        void syncCreatorNotifications(nextProfile);
        return nextProfile;
      });

      if (willPrimeNotif) {
        setTimeout(() => setShowNotifPrime(true), 1000);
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
    const granted = await requestFilmingReminderPermission();
    updateProfile((prev) => {
      const next: StudioProfile = {
        ...prev,
        dailyReminderEnabled: granted,
        retention: {
          ...prev.retention,
          notificationPrimed: true,
          notificationsEnabled: granted
        }
      };
      void syncCreatorNotifications(next);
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

  const palette = MONITOR_THEMES[profile.settings.themeId] ?? MONITOR_THEMES.studio;
  const edPalette = useMemo(() => toStudioEditorialPalette(palette), [palette]);
  const cameraUnlocked =
    Boolean(profile.cameraOverlayUnlockedUntilMs && profile.cameraOverlayUnlockedUntilMs > Date.now());

  if (!hydrated || (!fontsLoaded && Platform.OS !== "web")) {
    return (
      <View style={{ flex: 1, backgroundColor: palette.canvas, alignItems: "center", justifyContent: "center" }}>
        <ActivityIndicator size="large" color={palette.tungsten} />
      </View>
    );
  }

  const prompterScript =
    route.name === "prompter"
      ? profile.scripts.find((s) => s.id === route.scriptId) ?? profile.scripts[0]
      : null;

  const isQueueRoll = route.name === "prompter" && Boolean(route.queueMode);
  const nextQueuedItem = isQueueRoll ? profile.retention.domainQueue.items[1] : undefined;

  return (
    <SafeAreaProvider>
      <SafeAreaView
        style={{ flex: 1, backgroundColor: route.name === "prompter" ? palette.prompterBg : palette.canvas }}
        edges={["top", "left", "right"]}
      >
        <StatusBar style={route.name === "prompter" ? "light" : palette.statusBarStyle} />

        {route.name === "library" && (
          <LibraryScreen
            profile={profile}
            palette={palette}
            activeTab={activeTab}
            onChangeTab={setActiveTab}
            onLaunchPrompter={(script) => {
              updateProfile((p) => ({ ...p, lastOpenedScriptId: script.id }));
              setRoute({ name: "prompter", scriptId: script.id, queueMode: false });
            }}
            onLaunchShootQueue={handleLaunchShootQueue}
            onAddScriptToQueue={handleAddScriptToQueue}
            onRemoveQueueItem={handleRemoveQueueItem}
            onMoveQueueItem={handleMoveQueueItem}
            onEditScript={(script) => setRoute({ name: "editor", script })}
            onNewScript={() => setRoute({ name: "editor", script: null })}
            onImportScript={handleImportScript}
            onOpenDailyReward={() => setShowDailyReward(true)}
            onOpenGuide={() => setShowGuide(true)}
            onToggleSound={handleToggleSound}
            onUpdateSettings={handleUpdateSettings}
            onReplaceProfile={(next) => {
              profileRef.current = next;
              setProfile(next);
              void saveStudioProfile(next);
            }}
            onUpdateCreatorIdentity={handleUpdateCreatorIdentity}
            onEquipCosmetic={handleEquipCosmetic}
            onUnlockCosmeticWithCoins={handleUnlockCosmeticWithCoins}
            onTryCosmeticWithAd={handleTryCosmeticWithAd}
            customizeNotice={customizeNotice}
          />
        )}

        {route.name === "editor" && (
          <EditorScreen
            initialScript={route.script}
            defaultWpm={profile.settings.defaultWpm}
            soundEnabled={profile.settings.soundEnabled}
            canDelete={profile.scripts.length > 1}
            palette={palette}
            onCancel={() => setRoute({ name: "library" })}
            onSave={handleSaveScript}
            onDelete={handleDeleteScript}
          />
        )}

        {route.name === "prompter" && prompterScript && (
          <PrompterScreen
            key={`${prompterScript.id}_${isQueueRoll ? "q" : "s"}`}
            script={prompterScript}
            settings={profile.settings}
            cameraOverlayUnlocked={cameraUnlocked}
            palette={palette}
            hudStyle={profile.retention.customize.equippedHudId}
            nextQueuedTitle={nextQueuedItem?.label}
            onExit={() => setRoute({ name: "library" })}
            onUpdateSettings={handleUpdateSettings}
            onUnlockCameraOverlay={() =>
              updateProfile((p) => ({
                ...p,
                cameraOverlayUnlockedUntilMs: Date.now() + 24 * 60 * 60 * 1000
              }))
            }
            onTakeLogged={(dur, wpm, mir) => {
              handleTakeLogged(prompterScript, dur, wpm, mir, isQueueRoll);
              if (isQueueRoll && nextQueuedItem) {
                setRoute({ name: "prompter", scriptId: nextQueuedItem.refId, queueMode: true });
              }
            }}
          />
        )}

        <QuickStartGuideModal
          visible={showGuide}
          palette={palette}
          soundEnabled={profile.settings.soundEnabled}
          onFinish={() => {
            setShowGuide(false);
            updateProfile((p) => ({ ...p, guideCompleted: true }));
          }}
          onClose={() => setShowGuide(false)}
        />

        <DailyRewardModal
          visible={showDailyReward}
          state={profile.retention}
          todayIso={toIsoDate(new Date())}
          onClaim={handleClaimDailyReward}
          onClose={() => setShowDailyReward(false)}
          palette={edPalette}
          busy={rewardBusy}
        />

        <NotificationPrimingModal
          visible={showNotifPrime}
          appShortName="Teleprompter Studio"
          headline="Stay Consistent on Camera"
          description="Get one clean daily filming reminder for your Shoot Queue and Creator Rewards. Quiet-hours safe (10 PM–8 AM), 100% offline."
          onEnable={handleEnablePrimedNotifications}
          onSkip={handleSkipPrimedNotifications}
          palette={edPalette}
        />
      </SafeAreaView>
    </SafeAreaProvider>
  );
}
