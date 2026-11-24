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
import { playSfx } from "../audio/soundEngine";
import type { PlayerProfile } from "../engine/types";
import {
  requestDailyReminderPermission,
  syncRollingDailyNotifications
} from "../notifications/scheduler";
import {
  estimateBackupHealth,
  parseNonogramBackupAsync,
  serializeNonogramBackupAsync
} from "../storage/nonogramStorage";
import { toEditorialPalette, TYPOGRAPHY, type KyotoPalette } from "../theme";

interface Props {
  profile: PlayerProfile;
  palette: KyotoPalette;
  onBack?: () => void;
  embedded?: boolean;
  onUpdateProfile: (updater: (prev: PlayerProfile) => PlayerProfile) => void;
}

export const SettingsBackupScreen: React.FC<Props> = ({
  profile,
  palette,
  onBack,
  embedded = false,
  onUpdateProfile
}) => {
  const [passphrase, setPassphrase] = useState("");
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [privacyMsg, setPrivacyMsg] = useState<string | null>(null);
  const [siblings, setSiblings] = useState<CrossPromoAppEntry[]>([]);

  const backupHealth = estimateBackupHealth(profile);
  const edPalette = toEditorialPalette(palette);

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
      const content = await serializeNonogramBackupAsync(profile, passphrase.trim() || undefined);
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
        setStatusMsg(
          `Exported AES-256-GCM ${filename} (${content.length} bytes). Save it to your Drive or iCloud!`
        );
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
      setStatusMsg(`AES-256-GCM Backup ready: ${filename}`);
    } catch (e: any) {
      playSfx("mistake", profile.soundEnabled);
      setStatusMsg(`Backup failed: ${e?.message ?? "Unknown error"}`);
    }
  };

  const handleRestoreBackup = async () => {
    playSfx("tap", profile.soundEnabled);
    try {
      if (Platform.OS === "web") {
        setStatusMsg(
          "On Android/iOS, this opens your Files, Google Drive, or iCloud picker to verify & restore AES-256-GCM .essbackup archives."
        );
        return;
      }
      const DocumentPicker = await import("expo-document-picker");
      const FileSystem = await import("expo-file-system");
      const picked = await DocumentPicker.getDocumentAsync({ copyToCacheDirectory: true });
      if (picked.canceled || !picked.assets?.[0]?.uri) return;
      const raw = await FileSystem.readAsStringAsync(picked.assets[0].uri);
      const restored = await parseNonogramBackupAsync(raw, passphrase.trim() || undefined);
      onUpdateProfile(() => restored);
      playSfx("victory", profile.soundEnabled);
      setStatusMsg("AES-256-GCM backup verified & restored cleanly!");
    } catch (e: any) {
      playSfx("mistake", profile.soundEnabled);
      setStatusMsg(`Restore error: ${e?.message ?? "Invalid file or wrong passphrase"}`);
    }
  };

  const handleToggleDailyReminder = async (enabled: boolean) => {
    playSfx("tap", profile.soundEnabled);
    if (!enabled) {
      const next = {
        ...profile,
        dailyReminderEnabled: false,
        retention: { ...profile.retention, notificationsEnabled: false }
      };
      onUpdateProfile(() => next);
      await syncRollingDailyNotifications(next);
      setStatusMsg("Daily reminders silenced.");
      return;
    }

    const granted = await requestDailyReminderPermission();
    if (!granted) {
      // Permission-denial rollback: NEVER leave switch stuck ON if OS denied permission!
      onUpdateProfile((p) => ({
        ...p,
        dailyReminderEnabled: false,
        retention: { ...p.retention, notificationsEnabled: false }
      }));
      setStatusMsg("Notification permission declined by OS — enable it in Device Settings anytime.");
      return;
    }

    const enabledProfile: PlayerProfile = {
      ...profile,
      dailyReminderEnabled: true,
      retention: { ...profile.retention, notificationsEnabled: true, notificationPrimed: true }
    };
    onUpdateProfile(() => enabledProfile);
    const count = await syncRollingDailyNotifications(enabledProfile);
    setStatusMsg(
      Platform.OS === "web"
        ? "Daily reminders enabled (native Android/iOS schedules rolling 7-day quiet-hours queue)."
        : `Scheduled ${count} quiet-hours protected daily reminders (10 PM–8 AM silent).`
    );
  };

  const handleManagePrivacy = async () => {
    playSfx("tap", profile.soundEnabled);
    const result = await openPrivacyPreferences();
    setPrivacyMsg(
      result.requestNonPersonalizedAdsOnly
        ? "Consent saved: Non-personalized contextual ads active."
        : "Consent saved: Ad preferences updated via Google UMP."
    );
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
      "Rolling 7-Day Daily Reminders",
      "Morning drops, streak-guard & Sunday league alerts (quiet-hours safe)",
      profile.dailyReminderEnabled,
      handleToggleDailyReminder
    ]
  ];

  const innerContent = (
    <ScrollView contentContainerStyle={styles.body} showsVerticalScrollIndicator={false}>
      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>STUDIO &amp; REMINDERS</Text>
      <View style={[styles.card, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
        {toggleRows.map(([label, desc, val, onChange], idx) => (
          <View
            key={label}
            style={[
              styles.switchRow,
              idx < toggleRows.length - 1
                ? { borderBottomWidth: StyleSheet.hairlineWidth, borderBottomColor: palette.border }
                : { borderBottomWidth: 0, paddingBottom: 2 }
            ]}
          >
            <View style={{ flex: 1, paddingRight: 12 }}>
              <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 14, color: palette.ink }}>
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

      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>AES-256-GCM BACKUP VAULT</Text>
      <View style={[styles.card, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
        <View style={[styles.statusBadge, { backgroundColor: palette.successBg }]}>
          <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 12.5, color: palette.success }}>
            ✓ Automatic OS Cloud Backup Active ({backupHealth.percentOfAndroidLimit}% of 25 MB)
          </Text>
        </View>
        <Text
          style={{
            fontFamily: TYPOGRAPHY.sans,
            fontSize: 12.5,
            color: palette.inkMuted,
            marginTop: 8,
            lineHeight: 18
          }}
        >
          Your solved artworks, coins, streak &amp; unlocks stay strictly on your device and your OS backup. Export an AES-256-GCM encrypted .essbackup file anytime to move across phones.
        </Text>

        <TextInput
          value={passphrase}
          onChangeText={setPassphrase}
          placeholder="Optional AES-256 encryption passphrase..."
          placeholderTextColor={palette.inkMuted}
          secureTextEntry
          style={[
            styles.input,
            {
              borderColor: palette.border,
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
              { backgroundColor: palette.fillCell, opacity: pressed ? 0.85 : 1 }
            ]}
          >
            <Text style={[styles.actionBtnText, { color: palette.onPrimary }]}>Export .essbackup</Text>
          </Pressable>

          <Pressable
            onPress={handleRestoreBackup}
            style={({ pressed }) => [
              styles.actionBtn,
              { backgroundColor: palette.secondaryBtnBg, opacity: pressed ? 0.85 : 1 }
            ]}
          >
            <Text style={[styles.actionBtnText, { color: palette.secondaryBtnText }]}>Restore Backup</Text>
          </Pressable>
        </View>

        {statusMsg && (
          <Text
            style={{
              fontFamily: TYPOGRAPHY.sansSemi,
              fontSize: 12,
              color: palette.fillCell,
              marginTop: 10,
              lineHeight: 17
            }}
          >
            {statusMsg}
          </Text>
        )}
      </View>

      <Text style={[styles.secTitle, { color: palette.inkMuted }]}>PRIVACY &amp; AD CONSENT</Text>
      <View style={[styles.card, { backgroundColor: palette.surface, gap: 10 }, EDITORIAL_SHADOW]}>
        <PrivacyOptionsRow onPress={handleManagePrivacy} palette={edPalette} />
        {privacyMsg ? (
          <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 12, color: palette.success }}>
            {privacyMsg}
          </Text>
        ) : null}
        <Pressable
          onPress={() => {
            playSfx("tap", profile.soundEnabled);
            void Linking.openURL("https://emperorsmartsolutions.com/privacy/nonogram-studio-offline/");
          }}
          style={{ paddingVertical: 4 }}
        >
          <Text style={{ fontFamily: TYPOGRAPHY.sansSemi, fontSize: 13, color: palette.fillCell }}>
            Privacy Policy &amp; Data Ownership ↗
          </Text>
        </Pressable>
      </View>

      {siblings.length > 0 && (
        <>
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>MORE EMPEROR OFFLINE STUDIOS</Text>
          <View style={[styles.card, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
            {siblings.map((app, i) => (
              <Pressable
                key={app.id}
                onPress={() => {
                  playSfx("tap", profile.soundEnabled);
                  void Linking.openURL(Platform.OS === "ios" ? app.appStoreUrl : app.playStoreUrl);
                }}
                style={{
                  paddingVertical: 10,
                  borderBottomWidth: i < siblings.length - 1 ? StyleSheet.hairlineWidth : 0,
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

      <Text style={{ fontFamily: TYPOGRAPHY.mono, fontSize: 11, color: palette.inkMuted, textAlign: "center", marginTop: 4 }}>
        Emperor Smart Solutions · v2.0 Brand Edition · 100% Offline
      </Text>
    </ScrollView>
  );

  if (embedded) {
    return <View style={{ flex: 1 }}>{innerContent}</View>;
  }

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <View style={styles.shell}>
        <View style={[styles.header, { borderBottomColor: palette.border }]}>
          {onBack ? (
            <Pressable
              onPress={() => {
                playSfx("tap", profile.soundEnabled);
                onBack();
              }}
              style={[styles.backBtn, { backgroundColor: palette.surfaceMuted }]}
            >
              <Text style={{ fontFamily: TYPOGRAPHY.sansBold, fontSize: 13, color: palette.ink }}>
                ← Back
              </Text>
            </Pressable>
          ) : (
            <View style={{ width: 64 }} />
          )}
          <Text numberOfLines={1} style={[styles.title, { color: palette.ink }]}>
            Studio Vault
          </Text>
          <View style={{ width: 64 }} />
        </View>
        {innerContent}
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
    paddingHorizontal: 16,
    paddingVertical: 12,
    borderBottomWidth: StyleSheet.hairlineWidth
  },
  backBtn: { borderRadius: 10, paddingHorizontal: 12, paddingVertical: 7 },
  title: { fontFamily: TYPOGRAPHY.display, fontSize: 20, textAlign: "center", flex: 1 },
  body: { padding: 16, paddingBottom: 32 },
  secTitle: { fontFamily: TYPOGRAPHY.monoBold, fontSize: 11, letterSpacing: 0.9, marginBottom: 8, marginTop: 4 },
  card: {
    borderRadius: 20,
    padding: 16,
    marginBottom: 16
  },
  switchRow: {
    flexDirection: "row",
    alignItems: "center",
    paddingVertical: 10
  },
  statusBadge: {
    borderRadius: 10,
    paddingHorizontal: 11,
    paddingVertical: 8
  },
  input: {
    borderWidth: 1,
    borderRadius: 12,
    paddingHorizontal: 12,
    paddingVertical: 10,
    marginTop: 12,
    fontFamily: TYPOGRAPHY.sans,
    fontSize: 13.5
  },
  actionBtn: {
    flex: 1,
    borderRadius: 12,
    paddingVertical: 12,
    paddingHorizontal: 10,
    alignItems: "center",
    justifyContent: "center"
  },
  actionBtnText: {
    fontFamily: TYPOGRAPHY.sansBold,
    fontSize: 13
  }
});
