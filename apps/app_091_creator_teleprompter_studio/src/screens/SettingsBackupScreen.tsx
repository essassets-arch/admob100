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
import { StudioBackdrop } from "../components/StudioBackdrop";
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
  onUpdateSettings: (patch: Partial<PrompterSettings>) => void;
  onReplaceProfile: (next: StudioProfile) => void;
}

export const SettingsBackupScreen: React.FC<Props> = ({
  profile,
  palette,
  onBack,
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
        setStatusMsg(`Exported ${filename} (${profile.scripts.length} scripts). Save to Drive or iCloud!`);
        return;
      }

      const FileSystem = await import("expo-file-system");
      const Sharing = await import("expo-sharing");
      const uri = `${FileSystem.cacheDirectory}${filename}`;
      await FileSystem.writeAsStringAsync(uri, content, { encoding: FileSystem.EncodingType.UTF8 });
      if (await Sharing.isAvailableAsync()) {
        await Sharing.shareAsync(uri, { dialogTitle: "Save Encrypted Teleprompter Vault" });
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
              setStatusMsg(`Restore failed: ${err?.message ?? "Wrong passphrase or invalid vault file"}`);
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

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <StudioBackdrop palette={palette} showViewfinder={false} />

      <View style={styles.shell}>
        <View style={[styles.header, { borderBottomColor: palette.borderStrong }]}>
          <Pressable
            onPress={() => {
              playStudioSfx("tap", s.soundEnabled);
              onBack();
            }}
            style={[
              styles.backBtn,
              { backgroundColor: palette.secondaryBtnBg, borderColor: palette.secondaryBtnBorder }
            ]}
          >
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.secondaryBtnText }}>
              ← Back
            </Text>
          </Pressable>
          <Text numberOfLines={1} style={[styles.title, { color: palette.ink }]}>
            Rig &amp; Vault
          </Text>
          <View style={{ width: 68 }} />
        </View>

        <ScrollView contentContainerStyle={styles.body} showsVerticalScrollIndicator={false}>
          {/* Monitor Surface Themes */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>DIRECTOR MONITOR PRESET</Text>
          <View style={{ flexDirection: "row", gap: 9, marginBottom: 18 }}>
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
                    styles.themeCard,
                    {
                      backgroundColor: t.canvas,
                      borderColor: active ? palette.tungsten : palette.borderStrong,
                      borderWidth: active ? 2.4 : 1.2
                    }
                  ]}
                >
                  <View style={{ flexDirection: "row", gap: 5, marginBottom: 7 }}>
                    <View style={{ width: 20, height: 20, borderRadius: 6, backgroundColor: t.tungsten }} />
                    <View style={{ width: 10, height: 20, borderRadius: 4, backgroundColor: t.tallyRed }} />
                  </View>
                  <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12, color: t.ink }}>
                    {t.name}
                  </Text>
                </Pressable>
              );
            })}
          </View>

          {/* Broadcast Rig Calibration */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>HARDWARE RIG &amp; OPTICS CALIBRATION</Text>
          <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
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
                      {
                        backgroundColor: active ? palette.tungsten : palette.surfaceMuted,
                        borderColor: active ? palette.tungstenDeep : palette.border
                      }
                    ]}
                  >
                    <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 12, color: active ? palette.onTungsten : palette.ink }}>
                      {sec === 0 ? "Instant" : `${sec} sec`}
                    </Text>
                  </Pressable>
                );
              })}
            </View>

            <Text style={[styles.optionLabel, { color: palette.ink, marginTop: 14 }]}>Lens Eye-Line Position</Text>
            <View style={styles.segRow}>
              {[
                { label: "Top Lens (20%)", pct: 20 },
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
                      {
                        backgroundColor: active ? palette.tungsten : palette.surfaceMuted,
                        borderColor: active ? palette.tungstenDeep : palette.border
                      }
                    ]}
                  >
                    <Text numberOfLines={1} style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 11, color: active ? palette.onTungsten : palette.ink }}>
                      {opt.label}
                    </Text>
                  </Pressable>
                );
              })}
            </View>

            <Text style={[styles.optionLabel, { color: palette.ink, marginTop: 14 }]}>Reading Column Margins</Text>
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
                      {
                        backgroundColor: active ? palette.tungsten : palette.surfaceMuted,
                        borderColor: active ? palette.tungstenDeep : palette.border
                      }
                    ]}
                  >
                    <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 11.5, color: active ? palette.onTungsten : palette.ink }}>
                      {opt.label}
                    </Text>
                  </Pressable>
                );
              })}
            </View>
          </View>

          {/* Audio & Tactile Feedback */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>STUDIO AUDIO &amp; HAPTICS</Text>
          <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
            {[
              [
                "Action Sound Effects",
                "SMPTE 1000Hz countdown pips, transport clicks & clapboard",
                s.soundEnabled,
                (v: boolean) => {
                  onUpdateSettings({ soundEnabled: v });
                  if (v) playStudioSfx("countdown_go", true);
                }
              ],
              [
                "Mute Audio While Rolling",
                "Silence UI pips during live roll to keep lapel mic tracks clean",
                s.muteWhileRolling,
                (v: boolean) => {
                  playStudioSfx("tap", s.soundEnabled);
                  onUpdateSettings({ muteWhileRolling: v });
                }
              ],
              [
                "Tactile Haptics",
                "Subtle hardware pulse on countdown & mirror flip",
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
                  idx < arr.length - 1 ? { borderBottomWidth: 1, borderBottomColor: palette.border } : { paddingBottom: 2 }
                ]}
              >
                <View style={{ flex: 1, paddingRight: 12 }}>
                  <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.ink }}>{label}</Text>
                  <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12, color: palette.inkMuted, marginTop: 2 }}>{desc}</Text>
                </View>
                <Switch
                  value={val}
                  onValueChange={onChange}
                  trackColor={{ false: palette.border, true: palette.tungsten }}
                  thumbColor={Platform.OS === "android" ? "#FFFFFF" : undefined}
                />
              </View>
            ))}
          </View>

          {/* Personal Script Backup Vault */}
          <Text style={[styles.secTitle, { color: palette.inkMuted }]}>PERSONAL SCRIPT VAULT BACKUP</Text>
          <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.borderStrong }]}>
            <View style={[styles.statusBadge, { backgroundColor: palette.successBg }]}>
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: palette.success }}>
                ✓ Automatic OS Cloud Backup Active ({health.percentOfAndroidLimit}% of 25 MB)
              </Text>
            </View>
            <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12.5, color: palette.inkMuted, marginTop: 8, lineHeight: 18 }}>
              All scripts and take logs live strictly on your device and your own Google Drive / iCloud backup. Export a portable encrypted .essbackup file anytime.
            </Text>

            <TextInput
              value={passphrase}
              onChangeText={setPassphrase}
              placeholder="Optional vault encryption passphrase..."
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
                onPress={handleExportVault}
                style={[styles.actionBtn, { backgroundColor: palette.tungsten, borderColor: palette.tungstenDeep, borderWidth: 1.5 }]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.onTungsten }}>
                  Export .essbackup
                </Text>
              </Pressable>

              <Pressable
                onPress={handleRestoreVault}
                style={[
                  styles.actionBtn,
                  {
                    backgroundColor: palette.secondaryBtnBg,
                    borderColor: palette.secondaryBtnBorder,
                    borderWidth: 1.5
                  }
                ]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.secondaryBtnText }}>
                  Restore Vault
                </Text>
              </Pressable>
            </View>

            {statusMsg && (
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12, color: palette.tungsten, marginTop: 10 }}>
                {statusMsg}
              </Text>
            )}
          </View>

          {siblings.length > 0 && (
            <>
              <Text style={[styles.secTitle, { color: palette.inkMuted }]}>MORE OFFLINE STUDIOS BY EMPEROR</Text>
              <View style={[styles.card, { backgroundColor: palette.surface, borderColor: palette.border }]}>
                {siblings.map((app, i) => (
                  <Pressable
                    key={app.id}
                    onPress={() => {
                      playStudioSfx("tap", s.soundEnabled);
                      void Linking.openURL(Platform.OS === "ios" ? app.appStoreUrl : app.playStoreUrl);
                    }}
                    style={{
                      paddingVertical: 9,
                      borderBottomWidth: i < siblings.length - 1 ? 1 : 0,
                      borderBottomColor: palette.border
                    }}
                  >
                    <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.ink }}>{app.name}</Text>
                    <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12, color: palette.inkMuted }}>{app.tagline}</Text>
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
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 13, color: palette.tungsten }}>
                Privacy Policy &amp; Data Ownership ↗
              </Text>
            </Pressable>
            <Text style={{ fontFamily: STUDIO_FONTS.mono, fontSize: 11, color: palette.inkMuted, textAlign: "center" }}>
              Emperor Smart Solutions · v1.0.0 · 100% Offline Studio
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
  title: { fontFamily: STUDIO_FONTS.display, fontSize: 20, flex: 1, textAlign: "center" },
  body: { padding: 16, paddingBottom: 56 },
  secTitle: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 1, marginBottom: 8 },
  themeCard: { flex: 1, borderRadius: 12, padding: 11 },
  card: { borderWidth: 1.5, borderRadius: 14, padding: 14, marginBottom: 18 },
  optionLabel: { fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, marginBottom: 7 },
  segRow: { flexDirection: "row", gap: 7 },
  segBtn: { flex: 1, borderWidth: 1.2, borderRadius: 9, paddingVertical: 9, paddingHorizontal: 6, alignItems: "center" },
  switchRow: { flexDirection: "row", alignItems: "center", paddingVertical: 10 },
  statusBadge: { borderRadius: 8, paddingHorizontal: 10, paddingVertical: 7 },
  input: {
    borderWidth: 1.2,
    borderRadius: 10,
    paddingHorizontal: 12,
    paddingVertical: 10,
    marginTop: 12,
    fontFamily: STUDIO_FONTS.sans,
    fontSize: 13.5
  },
  actionBtn: { flex: 1, borderRadius: 10, paddingVertical: 12, paddingHorizontal: 8, alignItems: "center" },
  footer: { alignItems: "center", paddingTop: 8, paddingBottom: 20, gap: 8 }
});
