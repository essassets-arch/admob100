import React, { useEffect, useState } from "react";
import {
  Linking,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Switch,
  Text,
  TextInput,
  View
} from "react-native";
import {
  fetchPortfolioFeedSafe,
  selectCrossPromoRecommendations,
  type CrossPromoAppEntry
} from "@emperor/core-crosspromo";
import { EDITORIAL_SHADOW, PrivacyOptionsRow } from "@emperor/ui-kit";
import { openPrivacyPreferences } from "../ads/AdController";
import { playStudioSfx } from "../audio/soundEngine";
import type { PrompterSettings, StudioProfile } from "../engine/types";
import {
  requestFilmingReminderPermission,
  syncCreatorNotifications
} from "../notifications/scheduler";
import {
  estimateStudioBackupHealth,
  parseStudioBackupAsync,
  serializeStudioBackupAsync
} from "../storage/teleprompterStorage";
import { STUDIO_FONTS, toStudioEditorialPalette, type MonitorPalette } from "../theme";

interface Props {
  profile: StudioProfile;
  palette: MonitorPalette;
  onBack?: () => void;
  embedded?: boolean;
  onOpenGuide: () => void;
  onUpdateSettings: (patch: Partial<PrompterSettings>) => void;
  onReplaceProfile: (next: StudioProfile) => void;
}

export const SettingsBackupScreen: React.FC<Props> = ({
  profile,
  palette,
  onBack,
  embedded = false,
  onOpenGuide,
  onUpdateSettings,
  onReplaceProfile
}) => {
  const [passphrase, setPassphrase] = useState("");
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [privacyMsg, setPrivacyMsg] = useState<string | null>(null);
  const [siblings, setSiblings] = useState<CrossPromoAppEntry[]>([]);
  const s = profile.settings;
  const health = estimateStudioBackupHealth(profile);
  const edPalette = toStudioEditorialPalette(palette);

  useEffect(() => {
    (async () => {
      const feed = await fetchPortfolioFeedSafe();
      if (feed) {
        setSiblings(
          selectCrossPromoRecommendations({
            feed,
            currentAppSlug: "creator-teleprompter-studio",
            currentCategory: "Creator & Niche Micro-Studios",
            limit: 4
          })
        );
      }
    })();
  }, []);

  const handleExportVault = async () => {
    playStudioSfx("tap", s.soundEnabled);
    try {
      const content = await serializeStudioBackupAsync(profile, passphrase.trim() || undefined);
      const filename = `teleprompter-vault-${new Date().toISOString().slice(0, 10)}.essbackup`;
      if (Platform.OS === "web") {
        const blob = new Blob([content], { type: "application/json" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = filename;
        a.click();
        URL.revokeObjectURL(url);
        playStudioSfx("take_saved", s.soundEnabled);
        setStatusMsg(`Exported AES-256-GCM ${filename} (${profile.scripts.length} scripts).`);
        return;
      }

      const FileSystem = await import("expo-file-system");
      const Sharing = await import("expo-sharing");
      const uri = `${FileSystem.cacheDirectory}${filename}`;
      await FileSystem.writeAsStringAsync(uri, content, { encoding: FileSystem.EncodingType.UTF8 });
      if (await Sharing.isAvailableAsync()) {
        await Sharing.shareAsync(uri, { dialogTitle: "Save Encrypted Script Vault" });
      }
      playStudioSfx("take_saved", s.soundEnabled);
      setStatusMsg(`AES-256-GCM Vault exported: ${filename}`);
    } catch (e: any) {
      playStudioSfx("error", s.soundEnabled);
      setStatusMsg(`Export failed: ${e?.message ?? "Unknown error"}`);
    }
  };

  const handleRestoreVault = async () => {
    playStudioSfx("tap", s.soundEnabled);
    try {
      if (Platform.OS === "web") {
        const input = document.createElement("input");
        input.type = "file";
        input.accept = ".essbackup,.json";
        input.onchange = () => {
          const file = input.files?.[0];
          if (!file) return;
          const reader = new FileReader();
          reader.onload = () => {
            void (async () => {
              try {
                const restored = await parseStudioBackupAsync(
                  String(reader.result || ""),
                  passphrase.trim() || undefined
                );
                onReplaceProfile(restored);
                playStudioSfx("take_saved", s.soundEnabled);
                setStatusMsg(`Restored ${restored.scripts.length} scripts cleanly!`);
              } catch (err: any) {
                playStudioSfx("error", s.soundEnabled);
                setStatusMsg(`Restore failed: ${err?.message ?? "Invalid file or wrong passphrase"}`);
              }
            })();
          };
          reader.readAsText(file);
        };
        input.click();
        return;
      }

      const DocumentPicker = await import("expo-document-picker");
      const FileSystem = await import("expo-file-system");
      const picked = await DocumentPicker.getDocumentAsync({ copyToCacheDirectory: true });
      if (picked.canceled || !picked.assets?.[0]?.uri) return;
      const raw = await FileSystem.readAsStringAsync(picked.assets[0].uri);
      const restored = await parseStudioBackupAsync(raw, passphrase.trim() || undefined);
      onReplaceProfile(restored);
      playStudioSfx("take_saved", s.soundEnabled);
      setStatusMsg(`AES-256-GCM Vault restored (${restored.scripts.length} scripts)!`);
    } catch (e: any) {
      playStudioSfx("error", s.soundEnabled);
      setStatusMsg(`Restore error: ${e?.message ?? "Invalid file or wrong passphrase"}`);
    }
  };

  const handleToggleFilmingReminders = async (enabled: boolean) => {
    playStudioSfx("tap", s.soundEnabled);
    if (!enabled) {
      const next: StudioProfile = {
        ...profile,
        dailyReminderEnabled: false,
        retention: { ...profile.retention, notificationsEnabled: false }
      };
      onReplaceProfile(next);
      await syncCreatorNotifications(next);
      setStatusMsg("Filming reminders silenced.");
      return;
    }

    const granted = await requestFilmingReminderPermission();
    if (!granted) {
      // Strict denial rollback so UI switch always reflects OS truth
      onReplaceProfile({
        ...profile,
        dailyReminderEnabled: false,
        retention: { ...profile.retention, notificationsEnabled: false }
      });
      setStatusMsg("Notification permission declined — enable anytime in Device Settings.");
      return;
    }

    const enabledProfile: StudioProfile = {
      ...profile,
      dailyReminderEnabled: true,
      retention: { ...profile.retention, notificationsEnabled: true, notificationPrimed: true }
    };
    onReplaceProfile(enabledProfile);
    const count = await syncCreatorNotifications(enabledProfile);
    setStatusMsg(
      Platform.OS === "web"
        ? "Filming cadence reminders enabled (native devices schedule quiet-hours rolling queue)."
        : `Scheduled ${count} quiet-hours safe filming & creator reward reminders.`
    );
  };

  const handleManagePrivacy = async () => {
    playStudioSfx("tap", s.soundEnabled);
    const res = await openPrivacyPreferences();
    setPrivacyMsg(
      res.requestNonPersonalizedAdsOnly
        ? "Consent saved: Non-personalized contextual ads active."
        : "Consent saved: Ad preferences updated via Google UMP."
    );
  };

  const checklistDone = [
    profile.guideCompleted,
    profile.scripts.length > 6,
    profile.takesHistory.length > 0,
    s.mirrorX || s.mirrorY || profile.takesHistory.some((t) => t.mirrorRigUsed)
  ].filter(Boolean).length;

  const content = (
    <ScrollView contentContainerStyle={styles.body} showsVerticalScrollIndicator={false}>
      {/* Creator Quick-Start & Milestones */}
      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>STUDIO GUIDE</Text>
      <Pressable
        onPress={() => {
          playStudioSfx("tap", s.soundEnabled);
          onOpenGuide();
        }}
        style={[
          styles.groupCard,
          styles.guideRow,
          { backgroundColor: palette.surface },
          EDITORIAL_SHADOW
        ]}
      >
        <View style={{ flex: 1 }}>
          <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14.5, color: palette.ink }}>
            One-Take Filming Quick Guide
          </Text>
          <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12.5, color: palette.inkMuted, marginTop: 2 }}>
            {checklistDone}/4 setup milestones done · {profile.takesHistory.length} total takes logged
          </Text>
        </View>
        <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.tungsten }}>
          Open →
        </Text>
      </Pressable>

      {/* Broadcast Rig Calibration */}
      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>PROMPTER RIG CALIBRATION</Text>
      <View style={[styles.groupCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
        <Text style={[styles.optionLabel, { color: palette.ink }]}>Pre-Roll Countdown</Text>
        <View style={styles.segRow}>
          {([0, 3, 5] as const).map((sec) => {
            const active = s.countdownSec === sec;
            return (
              <Pressable
                key={sec}
                onPress={() => {
                  playStudioSfx("countdown_tick", s.soundEnabled);
                  onUpdateSettings({ countdownSec: sec });
                }}
                style={[
                  styles.segBtn,
                  { backgroundColor: active ? palette.accent : palette.surfaceMuted }
                ]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: active ? palette.onAccent : palette.ink }}>
                  {sec === 0 ? "Instant" : `${sec} sec`}
                </Text>
              </Pressable>
            );
          })}
        </View>

        <Text style={[styles.optionLabel, { color: palette.ink, marginTop: 15 }]}>Lens Eye-Line Position</Text>
        <View style={styles.segRow}>
          {[
            { label: "Top (20%)", pct: 20 },
            { label: "Balanced (26%)", pct: 26 },
            { label: "Center (34%)", pct: 34 }
          ].map((opt) => {
            const active = s.eyeLinePct === opt.pct;
            return (
              <Pressable
                key={opt.pct}
                onPress={() => {
                  playStudioSfx("speed_tick", s.soundEnabled);
                  onUpdateSettings({ eyeLinePct: opt.pct });
                }}
                style={[
                  styles.segBtn,
                  { backgroundColor: active ? palette.accent : palette.surfaceMuted }
                ]}
              >
                <Text numberOfLines={1} style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12, color: active ? palette.onAccent : palette.ink }}>
                  {opt.label}
                </Text>
              </Pressable>
            );
          })}
        </View>

        <Text style={[styles.optionLabel, { color: palette.ink, marginTop: 15 }]}>Reading Margins</Text>
        <View style={styles.segRow}>
          {[
            { label: "Wide", val: 12 },
            { label: "Studio", val: 22 },
            { label: "Narrow Lens", val: 40 }
          ].map((opt) => {
            const active = s.marginHorizontal === opt.val;
            return (
              <Pressable
                key={opt.val}
                onPress={() => {
                  playStudioSfx("speed_tick", s.soundEnabled);
                  onUpdateSettings({ marginHorizontal: opt.val });
                }}
                style={[
                  styles.segBtn,
                  { backgroundColor: active ? palette.accent : palette.surfaceMuted }
                ]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12, color: active ? palette.onAccent : palette.ink }}>
                  {opt.label}
                </Text>
              </Pressable>
            );
          })}
        </View>
      </View>

      {/* Audio, Haptics & Rolling Reminders */}
      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>AUDIO, HAPTICS &amp; REMINDERS</Text>
      <View style={[styles.groupCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
        {[
          [
            "Action Sound Effects",
            "Countdown pips, hardware clicks & clapboard snap",
            s.soundEnabled,
            (v: boolean) => {
              onUpdateSettings({ soundEnabled: v });
              if (v) playStudioSfx("countdown_go", true);
            }
          ],
          [
            "Mute Audio While Rolling",
            "Keep lapel microphone recordings silent during playback",
            s.muteWhileRolling,
            (v: boolean) => {
              playStudioSfx("tap", s.soundEnabled);
              onUpdateSettings({ muteWhileRolling: v });
            }
          ],
          [
            "Tactile Haptics",
            "Subtle vibration on countdown and mirror flip",
            s.hapticsEnabled,
            (v: boolean) => {
              playStudioSfx("tap", s.soundEnabled);
              onUpdateSettings({ hapticsEnabled: v });
            }
          ],
          [
            "Rolling 7-Day Filming Reminders",
            "Daily creator drop, streak guard & shoot queue alerts (quiet-hours safe)",
            profile.dailyReminderEnabled,
            handleToggleFilmingReminders
          ]
        ].map(([label, desc, val, onChange]: any, idx, arr) => (
          <View
            key={label}
            style={[
              styles.switchRow,
              idx < arr.length - 1 ? { borderBottomWidth: 1, borderBottomColor: palette.hairline } : { paddingBottom: 0 }
            ]}
          >
            <View style={{ flex: 1, paddingRight: 12 }}>
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.ink }}>{label}</Text>
              <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12, color: palette.inkMuted, marginTop: 2 }}>{desc}</Text>
            </View>
            <Switch
              value={val}
              onValueChange={onChange}
              trackColor={{ false: palette.surfaceMuted, true: palette.tungsten }}
              thumbColor={Platform.OS === "android" ? "#FFFFFF" : undefined}
            />
          </View>
        ))}
      </View>

      {/* AES-256-GCM Script Vault Backup */}
      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>AES-256-GCM SCRIPT VAULT</Text>
      <View style={[styles.groupCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
        <View style={[styles.statusBadge, { backgroundColor: palette.successBg }]}>
          <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: palette.success }}>
            ✓ OS Cloud Backup Active ({health.percentOfAndroidLimit}% of 25 MB)
          </Text>
        </View>
        <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12.5, color: palette.inkMuted, marginTop: 9, lineHeight: 18 }}>
          Your scripts, shoot queue, takes &amp; unlocked studio themes stay strictly on your phone. Export an AES-256-GCM encrypted .essbackup file anytime.
        </Text>

        <TextInput
          value={passphrase}
          onChangeText={setPassphrase}
          placeholder="Optional AES-256 encryption passphrase..."
          placeholderTextColor={palette.inkMuted}
          secureTextEntry
          style={[styles.input, { color: palette.ink, backgroundColor: palette.surfaceMuted }]}
        />

        <View style={{ flexDirection: "row", gap: 10, marginTop: 12 }}>
          <Pressable onPress={handleExportVault} style={[styles.actionBtn, { backgroundColor: palette.accent }]}>
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.onAccent }}>
              Export Vault
            </Text>
          </Pressable>
          <Pressable onPress={handleRestoreVault} style={[styles.actionBtn, { backgroundColor: palette.secondaryBtnBg }]}>
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.secondaryBtnText }}>
              Restore Vault
            </Text>
          </Pressable>
        </View>

        {statusMsg && (
          <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12.5, color: palette.tungsten, marginTop: 10 }}>
            {statusMsg}
          </Text>
        )}
      </View>

      {/* Mandatory GDPR / CCPA Privacy Options */}
      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>PRIVACY &amp; AD CONSENT</Text>
      <View style={[styles.groupCard, { backgroundColor: palette.surface, gap: 10 }, EDITORIAL_SHADOW]}>
        <PrivacyOptionsRow onPress={handleManagePrivacy} palette={edPalette} />
        {privacyMsg ? (
          <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12, color: palette.success }}>
            {privacyMsg}
          </Text>
        ) : null}
        <Pressable
          onPress={() => {
            playStudioSfx("tap", s.soundEnabled);
            void Linking.openURL("https://emperorsmartsolutions.com/privacy/creator-teleprompter-studio/");
          }}
        >
          <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 13, color: palette.tungsten }}>
            Privacy Policy &amp; Data Ownership ↗
          </Text>
        </Pressable>
      </View>

      {siblings.length > 0 && (
        <>
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>MORE EMPEROR OFFLINE STUDIOS</Text>
          <View style={[styles.groupCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
            {siblings.map((app, i) => (
              <Pressable
                key={app.id}
                onPress={() => {
                  playStudioSfx("tap", s.soundEnabled);
                  void Linking.openURL(Platform.OS === "ios" ? app.appStoreUrl : app.playStoreUrl);
                }}
                style={{
                  paddingVertical: 10,
                  borderBottomWidth: i < siblings.length - 1 ? 1 : 0,
                  borderBottomColor: palette.hairline
                }}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.ink }}>{app.name}</Text>
                <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12.5, color: palette.inkMuted }}>{app.tagline}</Text>
              </Pressable>
            ))}
          </View>
        </>
      )}

      <Text style={{ fontFamily: STUDIO_FONTS.sansMedium, fontSize: 11.5, color: palette.inkMuted, textAlign: "center" }}>
        Emperor Smart Solutions · v2.0 Brand Studio · 100% Offline
      </Text>
    </ScrollView>
  );

  if (embedded) return <View style={{ flex: 1 }}>{content}</View>;

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <View style={styles.shell}>
        <View style={[styles.header, { borderBottomColor: palette.hairline }]}>
          {onBack ? (
            <Pressable
              onPress={() => {
                playStudioSfx("tap", s.soundEnabled);
                onBack();
              }}
              style={{ paddingVertical: 6, width: 76 }}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 15, color: palette.inkMuted }}>
                ← Scripts
              </Text>
            </Pressable>
          ) : (
            <View style={{ width: 76 }} />
          )}
          <Text style={[styles.title, { color: palette.ink }]}>Rig &amp; Vault</Text>
          <View style={{ width: 76 }} />
        </View>
        {content}
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1 },
  shell: { flex: 1, width: "100%", maxWidth: 480, alignSelf: "center" },
  header: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 18,
    paddingVertical: 13,
    borderBottomWidth: 1
  },
  title: { fontFamily: STUDIO_FONTS.display, fontSize: 19, textAlign: "center" },
  body: { padding: 18, paddingBottom: 32 },
  secTitle: { fontFamily: STUDIO_FONTS.sansBold, fontSize: 11.5, letterSpacing: 0.8, marginBottom: 8, marginLeft: 4 },
  groupCard: { borderRadius: 18, padding: 15, marginBottom: 18 },
  guideRow: { flexDirection: "row", alignItems: "center", gap: 12 },
  optionLabel: { fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, marginBottom: 8 },
  segRow: { flexDirection: "row", gap: 7 },
  segBtn: { flex: 1, borderRadius: 10, paddingVertical: 10, paddingHorizontal: 6, alignItems: "center" },
  switchRow: { flexDirection: "row", alignItems: "center", paddingVertical: 11 },
  statusBadge: { borderRadius: 10, paddingHorizontal: 12, paddingVertical: 8 },
  input: {
    borderRadius: 11,
    paddingHorizontal: 13,
    paddingVertical: 11,
    marginTop: 12,
    fontFamily: STUDIO_FONTS.sansMedium,
    fontSize: 14
  },
  actionBtn: { flex: 1, borderRadius: 11, paddingVertical: 12, alignItems: "center" }
});
