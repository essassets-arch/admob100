import React, { useMemo, useState } from "react";
import { Platform, Pressable, ScrollView, StyleSheet, Text, View } from "react-native";
import { SafeAdBanner } from "../ads/AdController";
import { playStudioSfx } from "../audio/soundEngine";
import { StudioBackdrop } from "../components/StudioBackdrop";
import {
  ClapperIcon,
  EditPenIcon,
  ImportFileIcon,
  PlayIcon,
  PlusIcon,
  SettingsIcon,
  SoundIcon
} from "../components/StudioIcons";
import {
  countDirectorCues,
  countSpokenWords,
  estimateDurationSec,
  formatShortDuration,
  parseImportedTextFile
} from "../engine/scriptMath";
import { FOLDER_META } from "../engine/starterScripts";
import type { MonitorThemeId, ScriptFolder, StudioProfile, TeleprompterScript } from "../engine/types";
import { MONITOR_THEMES, STUDIO_FONTS, type MonitorPalette } from "../theme";

interface Props {
  profile: StudioProfile;
  palette: MonitorPalette;
  onLaunchPrompter: (script: TeleprompterScript) => void;
  onEditScript: (script: TeleprompterScript) => void;
  onNewScript: () => void;
  onImportScript: (title: string, body: string) => void;
  onOpenSettings: () => void;
  onOpenGuide: () => void;
  onToggleSound: () => void;
  onSelectTheme: (themeId: MonitorThemeId) => void;
}

const FOLDER_FILTERS: Array<{ id: "all" | ScriptFolder; label: string }> = [
  { id: "all", label: "All Scripts" },
  { id: "youtube", label: "YouTube" },
  { id: "reels", label: "Reels" },
  { id: "pitch", label: "Pitch" },
  { id: "podcast", label: "Podcast" },
  { id: "custom", label: "Rig" }
];

export const LibraryScreen: React.FC<Props> = ({
  profile,
  palette,
  onLaunchPrompter,
  onEditScript,
  onNewScript,
  onImportScript,
  onOpenSettings,
  onOpenGuide,
  onToggleSound,
  onSelectTheme
}) => {
  const [activeFolder, setActiveFolder] = useState<"all" | ScriptFolder>("all");
  const [importNotice, setImportNotice] = useState<string | null>(null);
  const sfxOn = profile.settings.soundEnabled;

  const activeScript = useMemo(() => {
    return (
      profile.scripts.find((s) => s.id === profile.lastOpenedScriptId) ??
      profile.scripts[0] ??
      null
    );
  }, [profile.scripts, profile.lastOpenedScriptId]);

  const filteredScripts = useMemo(() => {
    if (activeFolder === "all") return profile.scripts;
    return profile.scripts.filter((s) => s.folder === activeFolder);
  }, [profile.scripts, activeFolder]);

  const totalTakes = profile.takesHistory.length;

  const handleImportFile = async () => {
    playStudioSfx("tap", sfxOn);
    try {
      if (Platform.OS === "web") {
        const input = document.createElement("input");
        input.type = "file";
        input.accept = ".txt,.md,.markdown,text/plain,text/markdown";
        input.onchange = () => {
          const file = input.files?.[0];
          if (!file) return;
          const reader = new FileReader();
          reader.onload = () => {
            const text = typeof reader.result === "string" ? reader.result : "";
            const parsed = parseImportedTextFile(file.name, text);
            playStudioSfx("take_saved", sfxOn);
            onImportScript(parsed.title, parsed.body);
            setImportNotice(`Imported "${parsed.title}" cleanly.`);
            setTimeout(() => setImportNotice(null), 3200);
          };
          reader.readAsText(file);
        };
        input.click();
        return;
      }

      const DocumentPicker = await import("expo-document-picker");
      const FileSystem = await import("expo-file-system");
      const res = await DocumentPicker.getDocumentAsync({
        type: ["text/plain", "text/markdown", "*/*"],
        copyToCacheDirectory: true
      });
      if (res.canceled || !res.assets?.[0]?.uri) return;
      const asset = res.assets[0];
      const raw = await FileSystem.readAsStringAsync(asset.uri);
      const parsed = parseImportedTextFile(asset.name ?? "Imported.txt", raw);
      playStudioSfx("take_saved", sfxOn);
      onImportScript(parsed.title, parsed.body);
      setImportNotice(`Imported "${parsed.title}" cleanly.`);
      setTimeout(() => setImportNotice(null), 3200);
    } catch {
      playStudioSfx("error", sfxOn);
      setImportNotice("Could not read file. Use UTF-8 .txt or .md files.");
      setTimeout(() => setImportNotice(null), 3200);
    }
  };

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <StudioBackdrop palette={palette} />

      <View style={styles.shell}>
        {/* Brushed Cinema Director Masthead */}
        <View style={[styles.masthead, { borderBottomColor: palette.borderStrong }]}>
          <View style={styles.brandRow}>
            <View
              style={[
                styles.tallyBadge,
                { backgroundColor: palette.tallyGlow, borderColor: palette.tallyRed }
              ]}
            >
              <View style={[styles.tallyLed, { backgroundColor: palette.tallyRed }]} />
              <Text style={[styles.tallyText, { color: palette.tallyRed }]}>REC</Text>
            </View>
            <View style={{ flex: 1, minWidth: 0 }}>
              <Text numberOfLines={1} style={[styles.eyebrow, { color: palette.inkMuted }]}>
                CINEMA DIRECTOR MONITOR
              </Text>
              <Text numberOfLines={1} style={[styles.brand, { color: palette.ink }]}>
                Teleprompter Studio
              </Text>
            </View>
          </View>

          <View style={styles.headerActions}>
            <Pressable
              onPress={() => {
                playStudioSfx("tap", sfxOn);
                onOpenGuide();
              }}
              accessibilityLabel="Creator Quick-Start Guide"
              style={({ pressed }) => [
                styles.iconBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: !profile.guideCompleted ? palette.tungsten : palette.border,
                  opacity: pressed ? 0.78 : 1
                }
              ]}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 14, color: palette.ink }}>?</Text>
            </Pressable>

            <Pressable
              onPress={onToggleSound}
              accessibilityLabel="Toggle Studio Sound Effects"
              style={({ pressed }) => [
                styles.iconBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: sfxOn ? palette.tungsten : palette.border,
                  opacity: pressed ? 0.78 : 1
                }
              ]}
            >
              <SoundIcon enabled={sfxOn} color={sfxOn ? palette.tungsten : palette.inkMuted} size={17} />
            </Pressable>

            <Pressable
              onPress={() => {
                playStudioSfx("tap", sfxOn);
                onOpenSettings();
              }}
              accessibilityLabel="Open Rig Settings and Backup"
              style={({ pressed }) => [
                styles.iconBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: palette.borderStrong,
                  opacity: pressed ? 0.78 : 1
                }
              ]}
            >
              <SettingsIcon color={palette.ink} size={17} />
            </Pressable>
          </View>
        </View>

        <ScrollView contentContainerStyle={styles.scrollContent} showsVerticalScrollIndicator={false}>
          {/* 1-Tap Monitor Surface Preset Strip */}
          <View style={styles.themeStrip}>
            {(Object.keys(MONITOR_THEMES) as MonitorThemeId[]).map((tid) => {
              const t = MONITOR_THEMES[tid];
              const active = profile.settings.themeId === tid;
              return (
                <Pressable
                  key={tid}
                  onPress={() => {
                    playStudioSfx("speed_tick", sfxOn);
                    onSelectTheme(tid);
                  }}
                  style={[
                    styles.themePill,
                    {
                      backgroundColor: active ? palette.surfaceElevated : palette.surfaceMuted,
                      borderColor: active ? palette.tungsten : palette.border,
                      borderWidth: active ? 1.8 : 1
                    }
                  ]}
                >
                  <View
                    style={[
                      styles.swatchDot,
                      { backgroundColor: t.prompterBg, borderColor: t.tungsten }
                    ]}
                  />
                  <Text
                    numberOfLines={1}
                    style={{
                      fontFamily: active ? STUDIO_FONTS.sansBold : STUDIO_FONTS.sansMedium,
                      fontSize: 12,
                      color: active ? palette.ink : palette.inkMuted
                    }}
                  >
                    {t.shortName}
                  </Text>
                </Pressable>
              );
            })}
          </View>

          {/* Creator First-Shoot Checklist Strip */}
          {(() => {
            const checklist = [
              { done: profile.guideCompleted, label: "Quick Guide" },
              { done: profile.scripts.length > 6, label: "Add Script" },
              { done: totalTakes > 0, label: "Log Take #1" },
              { done: profile.settings.mirrorX || profile.settings.mirrorY || profile.takesHistory.some((t) => t.mirrorRigUsed), label: "Test Rig" }
            ];
            const doneCount = checklist.filter((c) => c.done).length;
            return (
              <Pressable
                onPress={() => {
                  playStudioSfx("tap", sfxOn);
                  onOpenGuide();
                }}
                style={[
                  styles.checklistBar,
                  { backgroundColor: palette.surfaceElevated, borderColor: palette.borderStrong }
                ]}
              >
                <View style={{ flexDirection: "row", justifyContent: "space-between", alignItems: "center", marginBottom: 7 }}>
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, letterSpacing: 0.9, color: palette.tungsten }}>
                    ★ CREATOR SHOOT CHECKLIST ({doneCount}/{checklist.length})
                  </Text>
                  <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 11, color: palette.inkMuted }}>
                    Guide →
                  </Text>
                </View>
                <View style={{ flexDirection: "row", gap: 6, flexWrap: "wrap" }}>
                  {checklist.map((item) => (
                    <View
                      key={item.label}
                      style={[
                        styles.checkPill,
                        {
                          backgroundColor: item.done ? palette.successBg : palette.surfaceMuted,
                          borderColor: item.done ? palette.success : palette.border
                        }
                      ]}
                    >
                      <Text
                        style={{
                          fontFamily: STUDIO_FONTS.monoBold,
                          fontSize: 10,
                          color: item.done ? palette.success : palette.inkMuted
                        }}
                      >
                        {item.done ? "✓ " : "○ "}
                        {item.label}
                      </Text>
                    </View>
                  ))}
                </View>
              </Pressable>
            );
          })()}

          {/* Active Take Quick-Roll Hero Monitor Card */}
          {activeScript && (
            <View
              style={[
                styles.heroCard,
                {
                  backgroundColor: palette.surface,
                  borderColor: palette.borderStrong,
                  shadowColor: palette.cardShadow
                }
              ]}
            >
              <View style={styles.heroTopRow}>
                <View style={{ flexDirection: "row", alignItems: "center", gap: 6 }}>
                  <ClapperIcon color={palette.tungsten} size={15} />
                  <Text style={[styles.heroTag, { color: palette.tungsten }]}>READY ON DECK</Text>
                </View>
                <View style={[styles.timecodeBadge, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}>
                  <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11, color: palette.ink }}>
                    {formatShortDuration(estimateDurationSec(activeScript.body, activeScript.targetWpm))} ·{" "}
                    {activeScript.targetWpm} WPM
                  </Text>
                </View>
              </View>

              <Text numberOfLines={2} style={[styles.heroTitle, { color: palette.ink }]}>
                {activeScript.title}
              </Text>
              <Text numberOfLines={2} style={[styles.heroExcerpt, { color: palette.inkMuted }]}>
                {activeScript.body.replace(/^#+\s+/gm, "").replace(/\n+/g, " ").trim()}
              </Text>

              <View style={styles.heroBtnRow}>
                <Pressable
                  onPress={() => {
                    playStudioSfx("transport_click", sfxOn);
                    onLaunchPrompter(activeScript);
                  }}
                  style={({ pressed }) => [
                    styles.primaryRollBtn,
                    {
                      backgroundColor: palette.tungsten,
                      opacity: pressed ? 0.88 : 1
                    }
                  ]}
                >
                  <PlayIcon color={palette.onTungsten} size={15} />
                  <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.onTungsten }}>
                    Launch Prompter
                  </Text>
                </Pressable>

                <Pressable
                  onPress={() => {
                    playStudioSfx("tap", sfxOn);
                    onEditScript(activeScript);
                  }}
                  style={({ pressed }) => [
                    styles.secondaryActionBtn,
                    {
                      backgroundColor: palette.secondaryBtnBg,
                      borderColor: palette.secondaryBtnBorder,
                      opacity: pressed ? 0.85 : 1
                    }
                  ]}
                >
                  <EditPenIcon color={palette.secondaryBtnText} size={15} />
                  <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.secondaryBtnText }}>
                    Edit
                  </Text>
                </Pressable>
              </View>
            </View>
          )}

          {/* Create & Import Action Strip */}
          <View style={styles.utilityRow}>
            <Pressable
              onPress={() => {
                playStudioSfx("tap", sfxOn);
                onNewScript();
              }}
              style={({ pressed }) => [
                styles.utilityBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: palette.borderStrong,
                  opacity: pressed ? 0.86 : 1
                }
              ]}
            >
              <PlusIcon color={palette.tungsten} size={15} />
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.ink }}>
                New Script
              </Text>
            </Pressable>

            <Pressable
              onPress={handleImportFile}
              style={({ pressed }) => [
                styles.utilityBtn,
                {
                  backgroundColor: palette.surfaceElevated,
                  borderColor: palette.border,
                  opacity: pressed ? 0.86 : 1
                }
              ]}
            >
              <ImportFileIcon color={palette.ink} size={15} />
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.ink }}>
                Import .txt / .md
              </Text>
            </Pressable>
          </View>

          {importNotice && (
            <View style={[styles.noticeBar, { backgroundColor: palette.successBg, borderColor: palette.success }]}>
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12.5, color: palette.success }}>
                {importNotice}
              </Text>
            </View>
          )}

          {/* Folder Filter Pills */}
          <ScrollView
            horizontal
            showsHorizontalScrollIndicator={false}
            contentContainerStyle={styles.folderStrip}
          >
            {FOLDER_FILTERS.map((f) => {
              const active = activeFolder === f.id;
              return (
                <Pressable
                  key={f.id}
                  onPress={() => {
                    playStudioSfx("speed_tick", sfxOn);
                    setActiveFolder(f.id);
                  }}
                  style={[
                    styles.folderChip,
                    {
                      backgroundColor: active ? palette.tungsten : palette.surface,
                      borderColor: active ? palette.tungstenDeep : palette.border
                    }
                  ]}
                >
                  <Text
                    style={{
                      fontFamily: active ? STUDIO_FONTS.sansBold : STUDIO_FONTS.sansMedium,
                      fontSize: 12,
                      color: active ? palette.onTungsten : palette.inkMuted
                    }}
                  >
                    {f.label}
                  </Text>
                </Pressable>
              );
            })}
          </ScrollView>

          {/* Scripts Shelf */}
          <View style={styles.sectionHeader}>
            <Text style={[styles.sectionTitle, { color: palette.inkMuted }]}>SCRIPT LIBRARY</Text>
            <Text style={[styles.sectionTitle, { color: palette.inkMuted }]}>
              {filteredScripts.length} {filteredScripts.length === 1 ? "SCRIPT" : "SCRIPTS"}
            </Text>
          </View>

          {filteredScripts.map((script) => {
            const meta = FOLDER_META[script.folder];
            const words = countSpokenWords(script.body);
            const cues = countDirectorCues(script.body);
            const durSec = estimateDurationSec(script.body, script.targetWpm);

            return (
              <View
                key={script.id}
                style={[
                  styles.scriptCard,
                  {
                    backgroundColor: palette.surface,
                    borderColor: palette.border,
                    shadowColor: palette.cardShadow
                  }
                ]}
              >
                <View style={[styles.folderBar, { backgroundColor: meta.accent }]} />

                <View style={{ flex: 1, minWidth: 0 }}>
                  <View style={styles.cardMetaRow}>
                    <View style={[styles.folderBadge, { backgroundColor: palette.surfaceMuted }]}>
                      <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 9.5, color: meta.accent }}>
                        {meta.badge}
                      </Text>
                    </View>
                    <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11, color: palette.tungsten }}>
                      {formatShortDuration(durSec)}
                    </Text>
                    <Text style={{ fontFamily: STUDIO_FONTS.mono, fontSize: 10.5, color: palette.inkMuted }}>
                      · {words}w · {script.targetWpm} WPM
                    </Text>
                  </View>

                  <Text numberOfLines={1} style={[styles.scriptTitle, { color: palette.ink }]}>
                    {script.title}
                  </Text>

                  <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 11.5, color: palette.inkMuted, marginTop: 2 }}>
                    {cues} director {cues === 1 ? "cue" : "cues"} · {script.takesCount}{" "}
                    {script.takesCount === 1 ? "take" : "takes"} logged
                  </Text>

                  <View style={styles.cardActionRow}>
                    <Pressable
                      onPress={() => {
                        playStudioSfx("transport_click", sfxOn);
                        onLaunchPrompter(script);
                      }}
                      style={({ pressed }) => [
                        styles.cardRollBtn,
                        {
                          backgroundColor: palette.tungsten,
                          opacity: pressed ? 0.86 : 1
                        }
                      ]}
                    >
                      <PlayIcon color={palette.onTungsten} size={12} />
                      <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12, color: palette.onTungsten }}>
                        Prompt
                      </Text>
                    </Pressable>

                    <Pressable
                      onPress={() => {
                        playStudioSfx("tap", sfxOn);
                        onEditScript(script);
                      }}
                      style={({ pressed }) => [
                        styles.cardEditBtn,
                        {
                          backgroundColor: palette.secondaryBtnBg,
                          borderColor: palette.secondaryBtnBorder,
                          opacity: pressed ? 0.85 : 1
                        }
                      ]}
                    >
                      <EditPenIcon color={palette.secondaryBtnText} size={12} />
                      <Text
                        style={{
                          fontFamily: STUDIO_FONTS.sansSemi,
                          fontSize: 12,
                          color: palette.secondaryBtnText
                        }}
                      >
                        Edit
                      </Text>
                    </Pressable>
                  </View>
                </View>
              </View>
            );
          })}

          {/* Bottom Studio Telemetry Strip */}
          <View
            style={[
              styles.telemetryBar,
              { backgroundColor: palette.surfaceElevated, borderColor: palette.border }
            ]}
          >
            <View style={styles.telCell}>
              <Text style={[styles.telVal, { color: palette.tungsten }]}>{profile.scripts.length}</Text>
              <Text style={[styles.telLbl, { color: palette.inkMuted }]}>SCRIPTS</Text>
            </View>
            <View style={[styles.telDiv, { backgroundColor: palette.border }]} />
            <View style={styles.telCell}>
              <Text style={[styles.telVal, { color: palette.success }]}>{totalTakes}</Text>
              <Text style={[styles.telLbl, { color: palette.inkMuted }]}>TAKES</Text>
            </View>
            <View style={[styles.telDiv, { backgroundColor: palette.border }]} />
            <View style={styles.telCell}>
              <Text style={[styles.telVal, { color: palette.ink }]}>{profile.settings.defaultWpm}</Text>
              <Text style={[styles.telLbl, { color: palette.inkMuted }]}>WPM</Text>
            </View>
            <View style={[styles.telDiv, { backgroundColor: palette.border }]} />
            <View style={styles.telCell}>
              <Text
                style={[
                  styles.telVal,
                  { color: profile.settings.mirrorX || profile.settings.mirrorY ? palette.tallyRed : palette.ink }
                ]}
              >
                {profile.settings.mirrorX ? "MIR-H" : profile.settings.mirrorY ? "MIR-V" : "STD"}
              </Text>
              <Text style={[styles.telLbl, { color: palette.inkMuted }]}>RIG</Text>
            </View>
          </View>
        </ScrollView>

        <SafeAdBanner palette={palette} />
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1 },
  shell: { flex: 1, width: "100%", maxWidth: 480, alignSelf: "center" },
  masthead: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 14,
    paddingVertical: 12,
    borderBottomWidth: 1.8,
    gap: 10
  },
  brandRow: { flex: 1, flexDirection: "row", alignItems: "center", gap: 10, minWidth: 0 },
  tallyBadge: {
    borderWidth: 1.5,
    borderRadius: 8,
    paddingHorizontal: 8,
    paddingVertical: 6,
    flexDirection: "row",
    alignItems: "center",
    gap: 5
  },
  tallyLed: { width: 7, height: 7, borderRadius: 99 },
  tallyText: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 0.8 },
  eyebrow: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 9.5, letterSpacing: 1 },
  brand: { fontFamily: STUDIO_FONTS.display, fontSize: 20, lineHeight: 24 },
  headerActions: { flexDirection: "row", alignItems: "center", gap: 7 },
  iconBtn: {
    width: 35,
    height: 35,
    borderWidth: 1.4,
    borderRadius: 9,
    alignItems: "center",
    justifyContent: "center"
  },
  scrollContent: { padding: 14, paddingBottom: 24 },
  themeStrip: { flexDirection: "row", gap: 8, marginBottom: 14 },
  themePill: {
    flex: 1,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 6,
    borderRadius: 10,
    paddingVertical: 8,
    paddingHorizontal: 6
  },
  swatchDot: { width: 12, height: 12, borderRadius: 99, borderWidth: 2.5 },
  checklistBar: {
    borderWidth: 1.4,
    borderRadius: 12,
    padding: 11,
    marginBottom: 12
  },
  checkPill: {
    borderWidth: 1,
    borderRadius: 7,
    paddingHorizontal: 8,
    paddingVertical: 4
  },
  heroCard: {
    borderWidth: 1.8,
    borderRadius: 15,
    padding: 15,
    marginBottom: 12,
    shadowOffset: { width: 0, height: 5 },
    shadowOpacity: 0.2,
    shadowRadius: 10,
    elevation: 5
  },
  heroTopRow: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: 8,
    marginBottom: 8
  },
  heroTag: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 0.9 },
  timecodeBadge: { borderWidth: 1, borderRadius: 7, paddingHorizontal: 8, paddingVertical: 3 },
  heroTitle: { fontFamily: STUDIO_FONTS.display, fontSize: 19, lineHeight: 24 },
  heroExcerpt: { fontFamily: STUDIO_FONTS.sans, fontSize: 12.5, lineHeight: 18, marginTop: 5 },
  heroBtnRow: { flexDirection: "row", gap: 9, marginTop: 14 },
  primaryRollBtn: {
    flex: 2,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 8,
    borderRadius: 11,
    paddingVertical: 12
  },
  secondaryActionBtn: {
    flex: 1,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 6,
    borderWidth: 1.4,
    borderRadius: 11,
    paddingVertical: 12
  },
  utilityRow: { flexDirection: "row", gap: 9, marginBottom: 14 },
  utilityBtn: {
    flex: 1,
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 7,
    borderWidth: 1.3,
    borderRadius: 11,
    paddingVertical: 10
  },
  noticeBar: {
    borderWidth: 1.2,
    borderRadius: 10,
    paddingHorizontal: 12,
    paddingVertical: 8,
    marginBottom: 12
  },
  folderStrip: { gap: 7, paddingBottom: 12 },
  folderChip: {
    borderWidth: 1.2,
    borderRadius: 9,
    paddingHorizontal: 12,
    paddingVertical: 7
  },
  sectionHeader: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center",
    marginBottom: 9
  },
  sectionTitle: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 1 },
  scriptCard: {
    borderWidth: 1.3,
    borderRadius: 13,
    padding: 13,
    flexDirection: "row",
    gap: 11,
    marginBottom: 10,
    shadowOffset: { width: 0, height: 3 },
    shadowOpacity: 0.12,
    shadowRadius: 6,
    elevation: 3
  },
  folderBar: { width: 4, borderRadius: 99 },
  cardMetaRow: { flexDirection: "row", alignItems: "center", gap: 6, flexWrap: "wrap" },
  folderBadge: { borderRadius: 5, paddingHorizontal: 6, paddingVertical: 2 },
  scriptTitle: { fontFamily: STUDIO_FONTS.displaySemi, fontSize: 16, marginTop: 4 },
  cardActionRow: { flexDirection: "row", gap: 8, marginTop: 10 },
  cardRollBtn: {
    flexDirection: "row",
    alignItems: "center",
    gap: 6,
    borderRadius: 8,
    paddingHorizontal: 13,
    paddingVertical: 7
  },
  cardEditBtn: {
    flexDirection: "row",
    alignItems: "center",
    gap: 6,
    borderWidth: 1.2,
    borderRadius: 8,
    paddingHorizontal: 12,
    paddingVertical: 7
  },
  telemetryBar: {
    marginTop: 6,
    borderWidth: 1.2,
    borderRadius: 12,
    paddingVertical: 11,
    paddingHorizontal: 8,
    flexDirection: "row",
    alignItems: "center"
  },
  telCell: { flex: 1, alignItems: "center" },
  telVal: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 14.5 },
  telLbl: { fontFamily: STUDIO_FONTS.mono, fontSize: 9.5, marginTop: 2, letterSpacing: 0.6 },
  telDiv: { width: 1, height: 24 }
});
