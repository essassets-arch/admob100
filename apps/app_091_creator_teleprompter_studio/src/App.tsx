import React, { useCallback, useEffect, useState } from "react";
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
import { shouldPromptForStoreReview } from "@emperor/core-review";
import { bootstrapConsentAndAds } from "./ads/AdController";
import { playStudioSfx, warmUpStudioSfx } from "./audio/soundEngine";
import { QuickStartGuideModal } from "./components/QuickStartGuideModal";
import type { MonitorThemeId, PrompterSettings, StudioProfile, TeleprompterScript } from "./engine/types";
import { EditorScreen } from "./screens/EditorScreen";
import { LibraryScreen } from "./screens/LibraryScreen";
import { PrompterScreen } from "./screens/PrompterScreen";
import { SettingsBackupScreen } from "./screens/SettingsBackupScreen";
import {
  createDefaultStudioProfile,
  loadStudioProfile,
  saveStudioProfile
} from "./storage/teleprompterStorage";
import { MONITOR_THEMES } from "./theme";

type Route =
  | { name: "library" }
  | { name: "settings" }
  | { name: "editor"; script: TeleprompterScript | null }
  | { name: "prompter"; scriptId: string };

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
  const [hydrated, setHydrated] = useState(false);
  const [route, setRoute] = useState<Route>({ name: "library" });
  const [showGuide, setShowGuide] = useState(false);

  useEffect(() => {
    warmUpStudioSfx();
    (async () => {
      const loaded = await loadStudioProfile();
      setProfile(loaded);
      setHydrated(true);
      if (!loaded.guideCompleted && loaded.takesHistory.length === 0) {
        setShowGuide(true);
      }
      await bootstrapConsentAndAds();
    })();
  }, []);

  const updateProfile = useCallback((updater: (prev: StudioProfile) => StudioProfile) => {
    setProfile((prev) => {
      const next = updater(prev);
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
    setProfile((prev) => {
      const nextEnabled = !prev.settings.soundEnabled;
      const next = { ...prev, settings: { ...prev.settings, soundEnabled: nextEnabled } };
      void saveStudioProfile(next);
      if (nextEnabled) playStudioSfx("countdown_go", true);
      return next;
    });
  }, []);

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
          lastOpenedScriptId: remaining[0]?.id ?? null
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
        targetWpm: profile.settings.defaultWpm,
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
    [profile.settings.defaultWpm, updateProfile]
  );

  const handleTakeLogged = useCallback(
    (script: TeleprompterScript, durationSec: number, wpmUsed: number, mirrorUsed: boolean) => {
      let shouldAskReview = false;
      updateProfile((prev) => {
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
          ...prev.takesHistory
        ].slice(0, 100);

        const nextScripts = prev.scripts.map((s) =>
          s.id === script.id ? { ...s, takesCount: s.takesCount + 1, targetWpm: wpmUsed } : s
        );

        shouldAskReview = shouldPromptForStoreReview({
          installedAtMs: prev.installedAtMs,
          positiveWinCount: nextTakes.length,
          lastPromptedAtMs: prev.lastReviewPromptAtMs
        });

        return {
          ...prev,
          scripts: nextScripts,
          takesHistory: nextTakes,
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

  const palette = MONITOR_THEMES[profile.settings.themeId] ?? MONITOR_THEMES.cinema;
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
            onLaunchPrompter={(script) => {
              updateProfile((p) => ({ ...p, lastOpenedScriptId: script.id }));
              setRoute({ name: "prompter", scriptId: script.id });
            }}
            onEditScript={(script) => setRoute({ name: "editor", script })}
            onNewScript={() => setRoute({ name: "editor", script: null })}
            onImportScript={handleImportScript}
            onOpenSettings={() => setRoute({ name: "settings" })}
            onOpenGuide={() => setShowGuide(true)}
            onToggleSound={handleToggleSound}
            onSelectTheme={(themeId: MonitorThemeId) => handleUpdateSettings({ themeId })}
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
            script={prompterScript}
            settings={profile.settings}
            cameraOverlayUnlocked={cameraUnlocked}
            palette={palette}
            onExit={() => setRoute({ name: "library" })}
            onUpdateSettings={handleUpdateSettings}
            onUnlockCameraOverlay={() =>
              updateProfile((p) => ({
                ...p,
                cameraOverlayUnlockedUntilMs: Date.now() + 24 * 60 * 60 * 1000
              }))
            }
            onTakeLogged={(dur, wpm, mir) => handleTakeLogged(prompterScript, dur, wpm, mir)}
          />
        )}

        {route.name === "settings" && (
          <SettingsBackupScreen
            profile={profile}
            palette={palette}
            onBack={() => setRoute({ name: "library" })}
            onUpdateSettings={handleUpdateSettings}
            onReplaceProfile={(next) => {
              setProfile(next);
              void saveStudioProfile(next);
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
      </SafeAreaView>
    </SafeAreaProvider>
  );
}
