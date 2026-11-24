import React, { useMemo, useState } from "react";
import {
  KeyboardAvoidingView,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View
} from "react-native";
import { playStudioSfx } from "../audio/soundEngine";
import { StudioBackdrop } from "../components/StudioBackdrop";
import { PlayIcon } from "../components/StudioIcons";
import {
  countDirectorCues,
  countSpokenWords,
  estimateDurationSec,
  formatShortDuration
} from "../engine/scriptMath";
import { FOLDER_META } from "../engine/starterScripts";
import type { ScriptFolder, TeleprompterScript } from "../engine/types";
import { STUDIO_FONTS, type MonitorPalette } from "../theme";

interface Props {
  initialScript: TeleprompterScript | null;
  defaultWpm: number;
  soundEnabled: boolean;
  canDelete: boolean;
  palette: MonitorPalette;
  onCancel: () => void;
  onSave: (script: TeleprompterScript, launchAfterSave: boolean) => void;
  onDelete?: (scriptId: string) => void;
}

const CUE_CHIPS = [
  { label: "+ Pause 2s", snippet: "\n[PAUSE 2s]\n" },
  { label: "+ Smile", snippet: "\n[SMILE & BREATHE]\n" },
  { label: "+ Slow Down", snippet: "\n[SLOW DOWN]\n" },
  { label: "+ B-Roll", snippet: "\n[B-ROLL: CUTAWAY]\n" },
  { label: "+ Section", snippet: "\n# NEW SECTION\n" }
];

export const EditorScreen: React.FC<Props> = ({
  initialScript,
  defaultWpm,
  soundEnabled,
  canDelete,
  palette,
  onCancel,
  onSave,
  onDelete
}) => {
  const [title, setTitle] = useState(initialScript?.title ?? "");
  const [folder, setFolder] = useState<ScriptFolder>(initialScript?.folder ?? "youtube");
  const [targetWpm, setTargetWpm] = useState(initialScript?.targetWpm ?? defaultWpm);
  const [body, setBody] = useState(initialScript?.body ?? "");
  const [confirmDelete, setConfirmDelete] = useState(false);

  const stats = useMemo(
    () => ({
      words: countSpokenWords(body),
      cues: countDirectorCues(body),
      durationSec: estimateDurationSec(body, targetWpm)
    }),
    [body, targetWpm]
  );

  const handleCommit = (launchAfterSave: boolean) => {
    const cleanTitle = title.trim() || "Untitled Studio Script";
    const cleanBody = body.trim() || "Start speaking here...";
    const now = new Date().toISOString();
    const saved: TeleprompterScript = {
      id: initialScript?.id ?? `script_${Date.now()}`,
      title: cleanTitle,
      folder,
      body: cleanBody,
      targetWpm,
      takesCount: initialScript?.takesCount ?? 0,
      createdAt: initialScript?.createdAt ?? now,
      updatedAt: now
    };
    playStudioSfx(launchAfterSave ? "transport_click" : "take_saved", soundEnabled);
    onSave(saved, launchAfterSave);
  };

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <StudioBackdrop palette={palette} showViewfinder={false} />

      <KeyboardAvoidingView
        style={styles.shell}
        behavior={Platform.OS === "ios" ? "padding" : undefined}
      >
        {/* Header */}
        <View style={[styles.header, { borderBottomColor: palette.borderStrong }]}>
          <Pressable
            onPress={() => {
              playStudioSfx("tap", soundEnabled);
              onCancel();
            }}
            style={[
              styles.backBtn,
              {
                backgroundColor: palette.secondaryBtnBg,
                borderColor: palette.secondaryBtnBorder
              }
            ]}
          >
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: palette.secondaryBtnText }}>
              ← Scripts
            </Text>
          </Pressable>

          <Text numberOfLines={1} style={[styles.headerTitle, { color: palette.ink }]}>
            {initialScript ? "Edit Script" : "New Script"}
          </Text>

          <Pressable
            onPress={() => handleCommit(true)}
            style={[styles.rollTopBtn, { backgroundColor: palette.tungsten }]}
          >
            <PlayIcon color={palette.onTungsten} size={12} />
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: palette.onTungsten }}>
              Roll
            </Text>
          </Pressable>
        </View>

        {/* Live Spoken Timing Telemetry Strip */}
        <View
          style={[
            styles.liveTimingBar,
            { backgroundColor: palette.surfaceElevated, borderBottomColor: palette.border }
          ]}
        >
          <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5, color: palette.tungsten }}>
            EST. {formatShortDuration(stats.durationSec)}
          </Text>
          <Text style={{ fontFamily: STUDIO_FONTS.mono, fontSize: 11, color: palette.inkMuted }}>
            {stats.words} words · {stats.cues} cues
          </Text>
          <View style={styles.wpmMini}>
            <Pressable
              onPress={() => {
                playStudioSfx("speed_tick", soundEnabled);
                setTargetWpm((w) => Math.max(70, w - 10));
              }}
              style={[styles.wpmMiniBtn, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.monoBold, color: palette.ink }}>-</Text>
            </Pressable>
            <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11, color: palette.ink, minWidth: 52, textAlign: "center" }}>
              {targetWpm} WPM
            </Text>
            <Pressable
              onPress={() => {
                playStudioSfx("speed_tick", soundEnabled);
                setTargetWpm((w) => Math.min(230, w + 10));
              }}
              style={[styles.wpmMiniBtn, { backgroundColor: palette.surfaceMuted, borderColor: palette.border }]}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.monoBold, color: palette.ink }}>+</Text>
            </Pressable>
          </View>
        </View>

        <ScrollView contentContainerStyle={styles.bodyWrap} keyboardShouldPersistTaps="handled">
          <Text style={[styles.label, { color: palette.inkMuted }]}>SCRIPT TITLE</Text>
          <TextInput
            value={title}
            onChangeText={setTitle}
            placeholder="e.g., YouTube Episode #14 — Camera Lighting"
            placeholderTextColor={palette.inkMuted}
            style={[
              styles.titleInput,
              {
                backgroundColor: palette.surface,
                borderColor: palette.borderStrong,
                color: palette.ink
              }
            ]}
          />

          <Text style={[styles.label, { color: palette.inkMuted, marginTop: 12 }]}>FOLDER</Text>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 7, marginBottom: 14 }}>
            {(Object.keys(FOLDER_META) as ScriptFolder[]).map((fid) => {
              const active = folder === fid;
              return (
                <Pressable
                  key={fid}
                  onPress={() => {
                    playStudioSfx("speed_tick", soundEnabled);
                    setFolder(fid);
                  }}
                  style={[
                    styles.folderBtn,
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
                    {FOLDER_META[fid].label}
                  </Text>
                </Pressable>
              );
            })}
          </ScrollView>

          <Text style={[styles.label, { color: palette.inkMuted }]}>INSERT DIRECTOR CUE TAG</Text>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 7, marginBottom: 10 }}>
            {CUE_CHIPS.map((c) => (
              <Pressable
                key={c.label}
                onPress={() => {
                  playStudioSfx("cue_marker", soundEnabled);
                  setBody((prev) => `${prev}${prev.endsWith("\n") || prev.length === 0 ? "" : "\n"}${c.snippet.trim()}\n`);
                }}
                style={[
                  styles.cueChip,
                  { backgroundColor: palette.cueBg, borderColor: palette.cueBorder }
                ]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11, color: palette.cueText }}>
                  {c.label}
                </Text>
              </Pressable>
            ))}
          </ScrollView>

          <TextInput
            value={body}
            onChangeText={setBody}
            multiline
            textAlignVertical="top"
            placeholder="Write or paste your script here... Use # HEADING for sections and [PAUSE 2s] for director cues."
            placeholderTextColor={palette.inkMuted}
            style={[
              styles.bodyInput,
              {
                backgroundColor: palette.surface,
                borderColor: palette.borderStrong,
                color: palette.ink
              }
            ]}
          />

          <View style={styles.bottomBtnRow}>
            <Pressable
              onPress={() => handleCommit(false)}
              style={[
                styles.saveOnlyBtn,
                {
                  backgroundColor: palette.secondaryBtnBg,
                  borderColor: palette.secondaryBtnBorder
                }
              ]}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.secondaryBtnText }}>
                Save Script
              </Text>
            </Pressable>

            <Pressable
              onPress={() => handleCommit(true)}
              style={[styles.saveRollBtn, { backgroundColor: palette.tungsten }]}
            >
              <PlayIcon color={palette.onTungsten} size={14} />
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.onTungsten }}>
                Save &amp; Prompt
              </Text>
            </Pressable>
          </View>

          {initialScript && canDelete && onDelete && (
            <View style={{ marginTop: 16, alignItems: "center" }}>
              {!confirmDelete ? (
                <Pressable
                  onPress={() => {
                    playStudioSfx("tap", soundEnabled);
                    setConfirmDelete(true);
                  }}
                  style={{ paddingVertical: 8 }}
                >
                  <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12.5, color: palette.tallyRed }}>
                    Delete Script
                  </Text>
                </Pressable>
              ) : (
                <View style={{ flexDirection: "row", gap: 10, alignItems: "center" }}>
                  <Pressable
                    onPress={() => {
                      playStudioSfx("error", soundEnabled);
                      onDelete(initialScript.id);
                    }}
                    style={[styles.delConfirmBtn, { backgroundColor: palette.tallyRed }]}
                  >
                    <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: palette.onTally }}>
                      Confirm Delete
                    </Text>
                  </Pressable>
                  <Pressable onPress={() => setConfirmDelete(false)} style={{ padding: 8 }}>
                    <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, color: palette.inkMuted }}>Cancel</Text>
                  </Pressable>
                </View>
              )}
            </View>
          )}
        </ScrollView>
      </KeyboardAvoidingView>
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
    paddingVertical: 11,
    borderBottomWidth: 1.5,
    gap: 8
  },
  backBtn: { borderWidth: 1.3, borderRadius: 9, paddingHorizontal: 11, paddingVertical: 7 },
  headerTitle: { fontFamily: STUDIO_FONTS.display, fontSize: 18, flex: 1, textAlign: "center" },
  rollTopBtn: {
    flexDirection: "row",
    alignItems: "center",
    gap: 5,
    borderRadius: 9,
    paddingHorizontal: 13,
    paddingVertical: 7
  },
  liveTimingBar: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 14,
    paddingVertical: 8,
    borderBottomWidth: 1,
    gap: 6
  },
  wpmMini: { flexDirection: "row", alignItems: "center", gap: 5 },
  wpmMiniBtn: {
    width: 24,
    height: 24,
    borderWidth: 1,
    borderRadius: 6,
    alignItems: "center",
    justifyContent: "center"
  },
  bodyWrap: { padding: 14, paddingBottom: 42 },
  label: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, letterSpacing: 1, marginBottom: 6 },
  titleInput: {
    borderWidth: 1.5,
    borderRadius: 11,
    paddingHorizontal: 13,
    paddingVertical: 11,
    fontFamily: STUDIO_FONTS.displaySemi,
    fontSize: 15.5
  },
  folderBtn: { borderWidth: 1.2, borderRadius: 9, paddingHorizontal: 11, paddingVertical: 7 },
  cueChip: { borderWidth: 1.2, borderRadius: 8, paddingHorizontal: 10, paddingVertical: 6 },
  bodyInput: {
    borderWidth: 1.5,
    borderRadius: 12,
    padding: 13,
    minHeight: 240,
    fontFamily: STUDIO_FONTS.sans,
    fontSize: 15,
    lineHeight: 23
  },
  bottomBtnRow: { flexDirection: "row", gap: 10, marginTop: 14 },
  saveOnlyBtn: {
    flex: 1,
    borderWidth: 1.4,
    borderRadius: 11,
    paddingVertical: 13,
    alignItems: "center"
  },
  saveRollBtn: {
    flex: 1.4,
    flexDirection: "row",
    gap: 7,
    borderRadius: 11,
    paddingVertical: 13,
    alignItems: "center",
    justifyContent: "center"
  },
  delConfirmBtn: { borderRadius: 9, paddingHorizontal: 14, paddingVertical: 8 }
});
