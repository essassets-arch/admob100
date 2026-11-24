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
import { playStudioSfx } from "../audio/soundEngine";
import type { MonitorThemeId, PrompterSettings, StudioProfile } from "../engine/types";
import {
  estimateStudioBackupHealth,
  parseStudioBackup,
  serializeStudioBackup
} from "../storage/teleprompterStorage";
import { MONITOR_THEMES, STUDIO_FONTS, type MonitorPalette } from "../theme";

interface Props {
  profile: StudioProfile;
  palette: MonitorPalette;
  onBack: () => void;
  onOpenGuide: () => void;
  onUpdateSettings: (patch: Partial<PrompterSettings>) => void;
  onReplaceProfile: (next: StudioProfile) => void;
}

export const SettingsBackupScreen: React.FC<Props> = ({
  profile,
  palette,
  onBack,
  onOpenGuide,
  onUpdateSettings,
  onReplaceProfile
}) => {
  const [passphrase, setPassphrase] = useState("");
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [siblings, setSiblings] = useState<CrossPromoAppEntry[]>([]);
  const s = profile.settings;
  const health = estimateStudioBackupHealth(profile);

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
      const content = serializeStudioBackup(profile, passphrase.trim() || undefined);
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
        setStatusMsg(`Exported ${filename} (${profile.scripts.length} scripts).`);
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
      setStatusMsg(`Vault exported: ${filename}`);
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
            try {
              const restored = parseStudioBackup(String(reader.result || ""), passphrase.trim() || undefined);
              onReplaceProfile(restored);
              playStudioSfx("take_saved", s.soundEnabled);
              setStatusMsg(`Restored ${restored.scripts.length} scripts cleanly!`);
            } catch (err: any) {
              playStudioSfx("error", s.soundEnabled);
              setStatusMsg(`Restore failed: ${err?.message ?? "Invalid file or wrong passphrase"}`);
            }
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
      const restored = parseStudioBackup(raw, passphrase.trim() || undefined);
      onReplaceProfile(restored);
      playStudioSfx("take_saved", s.soundEnabled);
      setStatusMsg(`Restored ${restored.scripts.length} scripts cleanly!`);
    } catch (e: any) {
      playStudioSfx("error", s.soundEnabled);
      setStatusMsg(`Restore error: ${e?.message ?? "Invalid file or wrong passphrase"}`);
    }
  };

  const checklistDone = [
    profile.guideCompleted,
    profile.scripts.length > 6,
    profile.takesHistory.length > 0,
    s.mirrorX || s.mirrorY || profile.takesHistory.some((t) => t.mirrorRigUsed)
  ].filter(Boolean).length;

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <View style={styles.shell}>
        {/* Clean Borderless Header */}
        <View style={[styles.header, { borderBottomColor: palette.hairline }]}>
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
          <Text style={[styles.title, { color: palette.ink }]}>Rig &amp; Vault</Text>
          <View style={{ width: 76 }} />
        </View>

        <ScrollView contentContainerStyle={styles.body} showsVerticalScrollIndicator={false}>
          {/* Workspace Appearance */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>APPEARANCE</Text>
          <View style={[styles.groupCard, { backgroundColor: palette.surface, shadowColor: palette.cardShadow }]}>
            <View style={{ flexDirection: "row", gap: 9 }}>
              {(Object.keys(MONITOR_THEMES) as MonitorThemeId[]).map((tid) => {
                const t = MONITOR_THEMES[tid];
                const active = s.themeId === tid;
                return (
                  <Pressable
                    key={tid}
                    onPress={() => {
                      playStudioSfx("speed_tick", s.soundEnabled);
                      onUpdateSettings({ themeId: tid });
                    }}
                    style={[
                      styles.themeTile,
                      {
                        backgroundColor: t.canvas,
                        borderColor: active ? palette.tungsten : palette.hairline,
                        borderWidth: active ? 2.2 : 1
                      }
                    ]}
                  >
                    <View style={{ flexDirection: "row", gap: 5, marginBottom: 8 }}>
                      <View style={{ width: 16, height: 16, borderRadius: 99, backgroundColor: t.accent }} />
                      <View style={{ width: 16, height: 16, borderRadius: 99, backgroundColor: t.tungsten }} />
                    </View>
                    <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: t.ink }}>
                      {t.shortName}
                    </Text>
                  </Pressable>
                );
              })}
            </View>
            <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12, color: palette.inkMuted, marginTop: 10 }}>
              Note: Live teleprompter playback always uses zero-glare black for crisp glass readability.
            </Text>
          </View>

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
              { backgroundColor: palette.surface, shadowColor: palette.cardShadow }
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
          <View style={[styles.groupCard, { backgroundColor: palette.surface, shadowColor: palette.cardShadow }]}>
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

          {/* Audio & Tactile Feedback */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>AUDIO &amp; HAPTICS</Text>
          <View style={[styles.groupCard, { backgroundColor: palette.surface, shadowColor: palette.cardShadow }]}>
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
                  <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12.5, color: palette.inkMuted, marginTop: 2 }}>{desc}</Text>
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

          {/* Personal Script Vault Backup */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>SCRIPT VAULT BACKUP</Text>
          <View style={[styles.groupCard, { backgroundColor: palette.surface, shadowColor: palette.cardShadow }]}>
            <View style={[styles.statusBadge, { backgroundColor: palette.successBg }]}>
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: palette.success }}>
                ✓ OS Cloud Backup Active ({health.percentOfAndroidLimit}% of 25 MB)
              </Text>
            </View>
            <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 13, color: palette.inkMuted, marginTop: 9, lineHeight: 19 }}>
              Your scripts stay strictly on your phone and your personal Google Drive / iCloud backup. Export an encrypted .essbackup file anytime.
            </Text>

            <TextInput
              value={passphrase}
              onChangeText={setPassphrase}
              placeholder="Optional encryption passphrase..."
              placeholderTextColor={palette.inkMuted}
              secureTextEntry
              style={[
                styles.input,
                { color: palette.ink, backgroundColor: palette.surfaceMuted }
              ]}
            />

            <View style={{ flexDirection: "row", gap: 10, marginTop: 12 }}>
              <Pressable
                onPress={handleExportVault}
                style={[styles.actionBtn, { backgroundColor: palette.accent }]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.onAccent }}>
                  Export Vault
                </Text>
              </Pressable>

              <Pressable
                onPress={handleRestoreVault}
                style={[styles.actionBtn, { backgroundColor: palette.secondaryBtnBg }]}
              >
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

          {siblings.length > 0 && (
            <>
              <Text style={[styles.secTitle, { color: palette.inkMuted }]}>MORE OFFLINE APPS BY EMPEROR</Text>
              <View style={[styles.groupCard, { backgroundColor: palette.surface, shadowColor: palette.cardShadow }]}>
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

          <View style={styles.footer}>
            <Pressable
              onPress={() => {
                playStudioSfx("tap", s.soundEnabled);
                void Linking.openURL("https://emperorsmartsolutions.com/privacy/creator-teleprompter-studio/");
              }}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 13.5, color: palette.tungsten }}>
                Privacy Policy &amp; Data Ownership ↗
              </Text>
            </Pressable>
            <Text style={{ fontFamily: STUDIO_FONTS.sansMedium, fontSize: 12, color: palette.inkMuted }}>
              Emperor Smart Solutions · v1.0.0 · 100% Offline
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
    paddingHorizontal: 18,
    paddingVertical: 13,
    borderBottomWidth: 1
  },
  title: { fontFamily: STUDIO_FONTS.display, fontSize: 19, textAlign: "center" },
  body: { padding: 18, paddingBottom: 56 },
  secTitle: { fontFamily: STUDIO_FONTS.sansBold, fontSize: 11.5, letterSpacing: 0.8, marginBottom: 8, marginLeft: 4 },
  groupCard: {
    borderRadius: 18,
    padding: 15,
    marginBottom: 20,
    shadowOffset: { width: 0, height: 3 },
    shadowOpacity: 0.05,
    shadowRadius: 10,
    elevation: 2
  },
  guideRow: { flexDirection: "row", alignItems: "center", gap: 12 },
  themeTile: { flex: 1, borderRadius: 13, padding: 12 },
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
  actionBtn: { flex: 1, borderRadius: 11, paddingVertical: 12, alignItems: "center" },
  footer: { alignItems: "center", paddingTop: 6, paddingBottom: 20, gap: 8 }
});
