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
      setStatusMsg(`Backup ready: ${filename}`);
    } catch (e: any) {
      setStatusMsg(`Backup failed: ${e?.message ?? "Unknown error"}`);
    }
  };

  const handleRestoreBackup = async () => {
    try {
      if (Platform.OS === "web") {
        setStatusMsg("On mobile, this opens your Files / Google Drive / iCloud picker to restore .essbackup.");
        return;
      }
      const DocumentPicker = await import("expo-document-picker");
      const FileSystem = await import("expo-file-system");
      const picked = await DocumentPicker.getDocumentAsync({ copyToCacheDirectory: true });
      if (picked.canceled || !picked.assets?.[0]?.uri) return;
      const raw = await FileSystem.readAsStringAsync(picked.assets[0].uri);
      const restored = parseNonogramBackup(raw, passphrase.trim() || undefined);
      onUpdateProfile(() => restored);
      setStatusMsg("Backup verified & restored cleanly!");
    } catch (e: any) {
      setStatusMsg(`Restore error: ${e?.message ?? "Invalid file or wrong passphrase"}`);
    }
  };

  const handleToggleDailyReminder = async (enabled: boolean) => {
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

  return (
    <View style={[styles.container, { backgroundColor: palette.canvas }]}>
      <View style={[styles.header, { borderBottomColor: palette.borderStrong }]}>
        <Pressable onPress={onBack} style={[styles.backBtn, { borderColor: palette.borderStrong, backgroundColor: palette.surface }]}>
          <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.ink }}>← Back</Text>
        </Pressable>
        <Text style={[styles.title, { color: palette.ink }]}>Studio &amp; Backup</Text>
        <View style={{ width: 64 }} />
      </View>

      <ScrollView contentContainerStyle={styles.body} showsVerticalScrollIndicator={false}>
        {/* Theme Studio */}
        <Text style={[styles.secTitle, { color: palette.inkMuted }]}>PAPER &amp; INK THEME</Text>
        <View style={{ flexDirection: "row", gap: 8, marginBottom: 18 }}>
          {(Object.keys(KYOTO_THEMES) as ThemeId[]).map((tid) => {
            const t = KYOTO_THEMES[tid];
            const active = profile.themeId === tid;
            return (
              <Pressable
                key={tid}
                onPress={() => onUpdateProfile((p) => ({ ...p, themeId: tid }))}
                style={[
                  styles.themeCard,
                  {
                    backgroundColor: t.canvas,
                    borderColor: active ? palette.fillCell : palette.border,
                    borderWidth: active ? 2.5 : 1
                  }
                ]}
              >
                <View style={{ width: 24, height: 24, borderRadius: 6, backgroundColor: t.fillCell, marginBottom: 6 }} />
                <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12, color: t.ink }}>{t.name}</Text>
              </Pressable>
            );
          })}
        </View>

        {/* Gameplay Controls */}
        <Text style={[styles.secTitle, { color: palette.inkMuted }]}>GAMEPLAY RULES</Text>
        <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.border }]}>
          {[
            ["Assisted 3-Heart Checking", "Highlights wrong cells immediately (off = Pure Logic)", profile.assistMode, (v: boolean) => onUpdateProfile((p) => ({ ...p, assistMode: v }))],
            ["Auto-Cross Completed Lines", "Automatically marks × on solved rows & columns", profile.autoCrossCompleted, (v: boolean) => onUpdateProfile((p) => ({ ...p, autoCrossCompleted: v }))],
            ["Tactile Haptics", "Crisp subtle vibration on fill & line solve", profile.hapticsEnabled, (v: boolean) => onUpdateProfile((p) => ({ ...p, hapticsEnabled: v }))],
            ["Daily 9 AM Puzzle Reminder", "Local offline reminder (quiet-hours protected)", profile.dailyReminderEnabled, handleToggleDailyReminder]
          ].map(([label, desc, val, onChange]: any) => (
            <View key={label} style={[styles.switchRow, { borderBottomColor: palette.border }]}>
              <View style={{ flex: 1, paddingRight: 12 }}>
                <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13.5, color: palette.ink }}>{label}</Text>
                <Text style={{ fontFamily: TYPOGRAPHY.sans, fontSize: 12, color: palette.inkMuted }}>{desc}</Text>
              </View>
              <Switch value={val} onValueChange={onChange} />
            </View>
          ))}
        </View>

        {/* 3-Layer User-Owned Backup */}
        <Text style={[styles.secTitle, { color: palette.inkMuted }]}>YOUR DATA &amp; CLOUD BACKUP ($0 ZERO-CLOUD)</Text>
        <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
          <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13.5, color: palette.success }}>
            ✓ Automatic OS Cloud Backup Active ({backupHealth.percentOfAndroidLimit}% of 25 MB cap)
          </Text>
          <Text style={{ fontFamily: TYPOGRAPHY.sans, fontSize: 12.5, color: palette.inkMuted, marginTop: 4 }}>
            Your progress stays strictly on your phone &amp; your own Android Google Drive / iOS iCloud backup. Export an encrypted `.essbackup` anytime to transfer across Android ↔ iOS.
          </Text>

          <TextInput
            value={passphrase}
            onChangeText={setPassphrase}
            placeholder="Optional encryption passphrase..."
            placeholderTextColor={palette.inkMuted}
            secureTextEntry
            style={[styles.input, { borderColor: palette.border, color: palette.ink, backgroundColor: palette.canvas }]}
          />

          <View style={{ flexDirection: "row", gap: 8, marginTop: 10 }}>
            <Pressable onPress={handleExportBackup} style={[styles.actionBtn, { backgroundColor: palette.fillCell }]}>
              <Text style={styles.actionBtnText}>Export .essbackup</Text>
            </Pressable>
            <Pressable onPress={handleRestoreBackup} style={[styles.actionBtn, { backgroundColor: palette.ink }]}>
              <Text style={styles.actionBtnText}>Restore Backup</Text>
            </Pressable>
          </View>

          {statusMsg && (
            <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 12, color: palette.fillCell, marginTop: 10 }}>
              {statusMsg}
            </Text>
          )}
        </View>

        {/* Cross-Promo Emperor Smart Solutions */}
        {siblings.length > 0 && (
          <>
            <Text style={[styles.secTitle, { color: palette.inkMuted }]}>MORE FREE OFFLINE APPS BY EMPEROR</Text>
            <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.border }]}>
              {siblings.map((app) => (
                <Pressable
                  key={app.id}
                  onPress={() => Linking.openURL(Platform.OS === "ios" ? app.appStoreUrl : app.playStoreUrl)}
                  style={{ paddingVertical: 8, borderBottomWidth: 1, borderBottomColor: palette.border }}
                >
                  <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13.5, color: palette.ink }}>{app.name}</Text>
                  <Text style={{ fontFamily: TYPOGRAPHY.sans, fontSize: 12, color: palette.inkMuted }}>{app.tagline}</Text>
                </Pressable>
              ))}
            </View>
          </>
        )}

        {/* Legal & Privacy Footer */}
        <View style={{ alignItems: "center", paddingVertical: 14, gap: 6 }}>
          <Pressable onPress={() => Linking.openURL("https://emperorsmartsolutions.com/privacy/nonogram-studio-offline/")}>
            <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 13, color: palette.fillCell }}>
              Privacy Policy &amp; Data Ownership ↗
            </Text>
          </Pressable>
          <Text style={{ fontFamily: TYPOGRAPHY.mono, fontSize: 11, color: palette.inkMuted }}>
            Emperor Smart Solutions · v1.0.0 · 100% Offline Engine
          </Text>
        </View>
      </ScrollView>
    </View>
  );
};

const styles = StyleSheet.create({
  container: { flex: 1 },
  header: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 16,
    paddingVertical: 12,
    borderBottomWidth: 1.5
  },
  backBtn: { borderWidth: 1.5, borderRadius: 9, paddingHorizontal: 11, paddingVertical: 6 },
  title: { fontFamily: TYPOGRAPHY.display, fontSize: 20 },
  body: { padding: 16, paddingBottom: 40 },
  secTitle: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 11, letterSpacing: 1, marginBottom: 8 },
  themeCard: { flex: 1, borderRadius: 12, padding: 11 },
  card: { borderWidth: 1.5, borderRadius: 13, padding: 14, marginBottom: 18 },
  switchRow: {
    flexDirection: "row",
    alignItems: "center",
    paddingVertical: 10,
    borderBottomWidth: 1
  },
  input: {
    borderWidth: 1,
    borderRadius: 9,
    paddingHorizontal: 12,
    paddingVertical: 9,
    marginTop: 10,
    fontFamily: TYPOGRAPHY.sans
  },
  actionBtn: {
    flex: 1,
    borderRadius: 9,
    paddingVertical: 11,
    alignItems: "center"
  },
  actionBtnText: {
    color: "#FFFFFF",
    fontFamily: TYPOGRAPHY.sansBold,
    fontSize: 13
  }
});
