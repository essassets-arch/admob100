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
import { adjustForQuietHours } from "@emperor/core-notifications";
import { playSfx } from "../audio/soundEngine";
import { PaperBackdrop } from "../components/PaperBackdrop";
import type { PlayerProfile } from "../engine/types";
import {
  estimateBackupHealth,
  parseNonogramBackup,
  serializeNonogramBackup
} from "../storage/nonogramStorage";
import { KYOTO_THEMES, TYPOGRAPHY, type KyotoPalette, type ThemeId } from "../theme";

interface Props {
  profile: PlayerProfile;
  palette: KyotoPalette;
  onBack: () => void;
  onUpdateProfile: (updater: (prev: PlayerProfile) => PlayerProfile) => void;
}

export const SettingsBackupScreen: React.FC<Props> = ({
  profile,
  palette,
  onBack,
  onUpdateProfile
}) => {
  const [passphrase, setPassphrase] = useState("");
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [siblings, setSiblings] = useState<CrossPromoAppEntry[]>([]);

  const backupHealth = estimateBackupHealth(profile);

  useEffect(() => {
    (async () => {
      const feed = await fetchPortfolioFeedSafe();
      if (feed) {
        setSiblings(
          selectCrossPromoRecommendations({
            feed,
            currentAppSlug: "nonogram-studio-offline",
            currentCategory: "Brain, IQ & Logic Games",
            limit: 4
          })
        );
      }
    })();
  }, []);

  const handleExportBackup = async () => {
    playSfx("tap", profile.soundEnabled);
    try {
      const content = serializeNonogramBackup(profile, passphrase.trim() || undefined);
      const filename = `nonogram-studio-${new Date().toISOString().slice(0, 10)}.essbackup`;

      if (Platform.OS === "web") {
        const blob = new Blob([content], { type: "application/json" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = filename;
        a.click();
        URL.revokeObjectURL(url);
        playSfx("line_complete", profile.soundEnabled);
        setStatusMsg(`Exported ${filename} (${content.length} bytes). Save it to your Drive or iCloud!`);
        return;
      }

      const FileSystem = await import("expo-file-system");
      const Sharing = await import("expo-sharing");
      const fileUri = `${FileSystem.cacheDirectory}${filename}`;
      await FileSystem.writeAsStringAsync(fileUri, content, { encoding: FileSystem.EncodingType.UTF8 });
      if (await Sharing.isAvailableAsync()) {
        await Sharing.shareAsync(fileUri, { dialogTitle: "Save Encrypted Nonogram Backup" });
      }
      playSfx("line_complete", profile.soundEnabled);
      setStatusMsg(`Backup ready: ${filename}`);
    } catch (e: any) {
      playSfx("mistake", profile.soundEnabled);
      setStatusMsg(`Backup failed: ${e?.message ?? "Unknown error"}`);
    }
  };

  const handleRestoreBackup = async () => {
    playSfx("tap", profile.soundEnabled);
    try {
      if (Platform.OS === "web") {
        setStatusMsg("On Android/iOS, this opens your Files, Google Drive, or iCloud picker to restore .essbackup.");
        return;
      }
      const DocumentPicker = await import("expo-document-picker");
      const FileSystem = await import("expo-file-system");
      const picked = await DocumentPicker.getDocumentAsync({ copyToCacheDirectory: true });
      if (picked.canceled || !picked.assets?.[0]?.uri) return;
      const raw = await FileSystem.readAsStringAsync(picked.assets[0].uri);
      const restored = parseNonogramBackup(raw, passphrase.trim() || undefined);
      onUpdateProfile(() => restored);
      playSfx("victory", profile.soundEnabled);
      setStatusMsg("Backup verified & restored cleanly!");
    } catch (e: any) {
      playSfx("mistake", profile.soundEnabled);
      setStatusMsg(`Restore error: ${e?.message ?? "Invalid file or wrong passphrase"}`);
    }
  };

  const handleToggleDailyReminder = async (enabled: boolean) => {
    playSfx("tap", profile.soundEnabled);
    onUpdateProfile((p) => ({ ...p, dailyReminderEnabled: enabled }));
    if (Platform.OS === "web") return;
    try {
      const Notifications = await import("expo-notifications");
      await Notifications.cancelAllScheduledNotificationsAsync();
      if (enabled) {
        const perm = await Notifications.requestPermissionsAsync();
        if (perm.granted) {
          const safeTime = adjustForQuietHours(new Date(new Date().setHours(9, 0, 0, 0)));
          await Notifications.scheduleNotificationAsync({
            content: {
              title: "Daily Kyoto Nonogram Ready",
              body: "A fresh 10×10 zero-guess ink puzzle is waiting offline."
            },
            trigger: {
              type: Notifications.SchedulableTriggerInputTypes.DAILY,
              hour: safeTime.getHours(),
              minute: safeTime.getMinutes()
            }
          });
        }
      }
    } catch {
      // Non-fatal on simulators without notification entitlements
    }
  };

  const toggleRows: Array<[string, string, boolean, (v: boolean) => void]> = [
    [
      "Action Sound Effects",
      "Woodblock ink stamp, bamboo cross & koto chimes",
      profile.soundEnabled,
      (v) => {
        onUpdateProfile((p) => ({ ...p, soundEnabled: v }));
        if (v) playSfx("line_complete", true);
      }
    ],
    [
      "Assisted 3-Heart Checking",
      "Highlights wrong cells immediately (off = Pure Logic)",
      profile.assistMode,
      (v) => {
        playSfx("tap", profile.soundEnabled);
        onUpdateProfile((p) => ({ ...p, assistMode: v }));
      }
    ],
    [
      "Auto-Cross Completed Lines",
      "Automatically marks × on solved rows & columns",
      profile.autoCrossCompleted,
      (v) => {
        playSfx("tap", profile.soundEnabled);
        onUpdateProfile((p) => ({ ...p, autoCrossCompleted: v }));
      }
    ],
    [
      "Tactile Haptics",
      "Crisp subtle vibration on mobile fill & line solve",
      profile.hapticsEnabled,
      (v) => {
        playSfx("tap", profile.soundEnabled);
        onUpdateProfile((p) => ({ ...p, hapticsEnabled: v }));
      }
    ],
    [
      "Daily 9 AM Puzzle Reminder",
      "Local offline reminder (quiet-hours protected)",
      profile.dailyReminderEnabled,
      handleToggleDailyReminder
    ]
  ];

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <PaperBackdrop palette={palette} />

      <View style={styles.shell}>
        <View style={[styles.header, { borderBottomColor: palette.borderStrong }]}>
          <Pressable
            onPress={() => {
              playSfx("tap", profile.soundEnabled);
              onBack();
            }}
            style={[
              styles.backBtn,
              {
                borderColor: palette.secondaryBtnBorder,
                backgroundColor: palette.secondaryBtnBg
              }
            ]}
          >
            <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.secondaryBtnText }}>
              ← Back
            </Text>
          </Pressable>
          <Text numberOfLines={1} style={[styles.title, { color: palette.ink }]}>
            Studio &amp; Backup
          </Text>
          <View style={{ width: 68 }} />
        </View>

        <ScrollView contentContainerStyle={styles.body} showsVerticalScrollIndicator={false}>
          {/* Theme Studio */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>PAPER &amp; INK THEME</Text>
          <View style={{ flexDirection: "row", gap: 9, marginBottom: 20 }}>
            {(Object.keys(KYOTO_THEMES) as ThemeId[]).map((tid) => {
              const t = KYOTO_THEMES[tid];
              const active = profile.themeId === tid;
              return (
                <Pressable
                  key={tid}
                  onPress={() => {
                    playSfx("tap", profile.soundEnabled);
                    onUpdateProfile((p) => ({ ...p, themeId: tid }));
                  }}
                  style={[
                    styles.themeCard,
                    {
                      backgroundColor: t.canvas,
                      borderColor: active ? palette.fillCell : palette.borderStrong,
                      borderWidth: active ? 2.5 : 1.2
                    }
                  ]}
                >
                  <View style={{ flexDirection: "row", gap: 5, marginBottom: 8 }}>
                    <View style={{ width: 20, height: 20, borderRadius: 6, backgroundColor: t.fillCell }} />
                    <View style={{ width: 10, height: 20, borderRadius: 4, backgroundColor: t.sealBg }} />
                  </View>
                  <Text numberOfLines={2} style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12.5, color: t.ink }}>
                    {t.name}
                  </Text>
                </Pressable>
              );
            })}
          </View>

          {/* Gameplay & Feedback Controls */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>SOUND &amp; GAMEPLAY RULES</Text>
          <View
            style={[
              styles.card,
              {
                backgroundColor: palette.surface,
                borderColor: palette.borderStrong,
                shadowColor: palette.cardShadow
              }
            ]}
          >
            {toggleRows.map(([label, desc, val, onChange], idx) => (
              <View
                key={label}
                style={[
                  styles.switchRow,
                  idx < toggleRows.length - 1
                    ? { borderBottomWidth: 1, borderBottomColor: palette.border }
                    : { borderBottomWidth: 0, paddingBottom: 2 }
                ]}
              >
                <View style={{ flex: 1, paddingRight: 12 }}>
                  <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13.5, color: palette.ink }}>
                    {label}
                  </Text>
                  <Text style={{ fontFamily: TYPOGRAPHY.sans, fontSize: 12, color: palette.inkMuted, marginTop: 2 }}>
                    {desc}
                  </Text>
                </View>
                <Switch
                  value={val}
                  onValueChange={onChange}
                  trackColor={{ false: palette.border, true: palette.fillCell }}
                  thumbColor={Platform.OS === "android" ? "#FFFFFF" : undefined}
                />
              </View>
            ))}
          </View>

          {/* 3-Layer User-Owned Personal Backup Vault */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>PERSONAL BACKUP VAULT</Text>
          <View
            style={[
              styles.card,
              {
                backgroundColor: palette.surface,
                borderColor: palette.borderStrong,
                shadowColor: palette.cardShadow
              }
            ]}
          >
            <View style={[styles.statusBadge, { backgroundColor: palette.successBg }]}>
              <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12.5, color: palette.success }}>
                ✓ Automatic OS Cloud Backup Active ({backupHealth.percentOfAndroidLimit}% of 25 MB)
              </Text>
            </View>
            <Text style={{ fontFamily: TYPOGRAPHY.sans, fontSize: 12.5, color: palette.inkMuted, marginTop: 8, lineHeight: 18 }}>
              Your solved artworks stay strictly on your device and your own Android Google Drive or iOS iCloud backup. Export an encrypted .essbackup file anytime to move progress between phones.
            </Text>

            <TextInput
              value={passphrase}
              onChangeText={setPassphrase}
              placeholder="Optional encryption passphrase..."
              placeholderTextColor={palette.inkMuted}
              secureTextEntry
              style={[
                styles.input,
                {
                  borderColor: palette.borderStrong,
                  color: palette.ink,
                  backgroundColor: palette.surfaceMuted
                }
              ]}
            />

            <View style={{ flexDirection: "row", gap: 10, marginTop: 12 }}>
              <Pressable
                onPress={handleExportBackup}
                style={({ pressed }) => [
                  styles.actionBtn,
                  {
                    backgroundColor: palette.fillCell,
                    borderColor: palette.fillCellDeep,
                    borderWidth: 1.5,
                    opacity: pressed ? 0.85 : 1
                  }
                ]}
              >
                <Text style={[styles.actionBtnText, { color: palette.onPrimary }]}>
                  Export .essbackup
                </Text>
              </Pressable>

              <Pressable
                onPress={handleRestoreBackup}
                style={({ pressed }) => [
                  styles.actionBtn,
                  {
                    backgroundColor: palette.secondaryBtnBg,
                    borderColor: palette.secondaryBtnBorder,
                    borderWidth: 1.5,
                    opacity: pressed ? 0.85 : 1
                  }
                ]}
              >
                <Text style={[styles.actionBtnText, { color: palette.secondaryBtnText }]}>
                  Restore Backup
                </Text>
              </Pressable>
            </View>

            {statusMsg && (
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 12, color: palette.fillCell, marginTop: 10, lineHeight: 17 }}>
                {statusMsg}
              </Text>
            )}
          </View>

          {/* Cross-Promo Emperor Smart Solutions */}
          {siblings.length > 0 && (
            <>
              <Text style={[styles.secTitle, { color: palette.inkMuted }]}>MORE FREE OFFLINE APPS BY EMPEROR</Text>
              <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.border }]}>
                {siblings.map((app, i) => (
                  <Pressable
                    key={app.id}
                    onPress={() => {
                      playSfx("tap", profile.soundEnabled);
                      void Linking.openURL(Platform.OS === "ios" ? app.appStoreUrl : app.playStoreUrl);
                    }}
                    style={{
                      paddingVertical: 9,
                      borderBottomWidth: i < siblings.length - 1 ? 1 : 0,
                      borderBottomColor: palette.border
                    }}
                  >
                    <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13.5, color: palette.ink }}>
                      {app.name}
                    </Text>
                    <Text style={{ fontFamily: TYPOGRAPHY.sans, fontSize: 12, color: palette.inkMuted }}>
                      {app.tagline}
                    </Text>
                  </Pressable>
                ))}
              </View>
            </>
          )}

          {/* Legal & Privacy Footer (Generous Bottom Safe Space, Zero Clipping) */}
          <View style={styles.footer}>
            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                void Linking.openURL("https://emperorsmartsolutions.com/privacy/nonogram-studio-offline/");
              }}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 13, color: palette.fillCell }}>
                Privacy Policy &amp; Data Ownership ↗
              </Text>
            </Pressable>
            <Text style={{ fontFamily: TYPOGRAPHY.mono, fontSize: 11, color: palette.inkMuted, textAlign: "center" }}>
              Emperor Smart Solutions · v1.0.0 · 100% Offline Engine
            </Text>
          </View>
        </ScrollView>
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
    paddingHorizontal: 14,
    paddingVertical: 12,
    borderBottomWidth: 1.5
  },
  backBtn: { borderWidth: 1.4, borderRadius: 9, paddingHorizontal: 12, paddingVertical: 7 },
  title: { fontFamily: TYPOGRAPHY.display, fontSize: 20, textAlign: "center", flex: 1 },
  body: { padding: 16, paddingBottom: 56 },
  secTitle: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 11, letterSpacing: 1, marginBottom: 9 },
  themeCard: { flex: 1, borderRadius: 13, padding: 11 },
  card: {
    borderWidth: 1.6,
    borderRadius: 14,
    padding: 14,
    marginBottom: 20,
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.12,
    shadowRadius: 8,
    elevation: 4
  },
  switchRow: {
    flexDirection: "row",
    alignItems: "center",
    paddingVertical: 10
  },
  statusBadge: {
    borderRadius: 8,
    paddingHorizontal: 10,
    paddingVertical: 7
  },
  input: {
    borderWidth: 1.2,
    borderRadius: 10,
    paddingHorizontal: 12,
    paddingVertical: 10,
    marginTop: 12,
    fontFamily: TYPOGRAPHY.sans,
    fontSize: 13.5
  },
  actionBtn: {
    flex: 1,
    borderRadius: 10,
    paddingVertical: 12,
    paddingHorizontal: 8,
    alignItems: "center",
    justifyContent: "center"
  },
  actionBtnText: {
    fontFamily: TYPOGRAPHY.sansBold,
    fontSize: 13
  },
  footer: {
    alignItems: "center",
    paddingTop: 8,
    paddingBottom: 20,
    gap: 8
  }
});
