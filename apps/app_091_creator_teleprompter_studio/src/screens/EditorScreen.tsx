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
    const cleanTitle = title.trim() || "Untitled Script";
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
    <View style={[styles.root, { backgroundColor: palette.surface }]}>
      <KeyboardAvoidingView
        style={styles.shell}
        behavior={Platform.OS === "ios" ? "padding" : undefined}
      >
        {/* Crisp Distraction-Free Top Bar */}
        <View style={[styles.header, { borderBottomColor: palette.hairline }]}>
          <Pressable
            onPress={() => {
              playStudioSfx("tap", soundEnabled);
              onCancel();
            }}
            style={{ paddingVertical: 6, paddingRight: 8 }}
          >
            <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 15, color: palette.inkMuted }}>
              ← Scripts
            </Text>
          </Pressable>

          <View style={[styles.timingPill, { backgroundColor: palette.surfaceMuted }]}>
            <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5, color: palette.tungsten }}>
              {formatShortDuration(stats.durationSec)}
            </Text>
            <Text style={{ fontFamily: STUDIO_FONTS.sansMedium, fontSize: 11.5, color: palette.inkMuted }}>
              · {stats.words}w
            </Text>
          </View>

          <Pressable
            onPress={() => handleCommit(true)}
            style={[styles.rollPill, { backgroundColor: palette.accent }]}
          >
            <PlayIcon color={palette.onAccent} size={12} />
            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.onAccent }}>
              Roll
            </Text>
          </Pressable>
        </View>

        <ScrollView contentContainerStyle={styles.bodyWrap} keyboardShouldPersistTaps="handled">
          {/* Editorial Title Input */}
          <TextInput
            value={title}
            onChangeText={setTitle}
            placeholder="Script Title..."
            placeholderTextColor={palette.inkMuted}
            style={[styles.titleInput, { color: palette.ink }]}
          />

          {/* Compact Folder & WPM Strip */}
          <View style={styles.metaBar}>
            <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 6 }}>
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
                      styles.folderChip,
                      { backgroundColor: active ? palette.accent : palette.surfaceMuted }
                    ]}
                  >
                    <Text
                      style={{
                        fontFamily: active ? STUDIO_FONTS.sansBold : STUDIO_FONTS.sansMedium,
                        fontSize: 12,
                        color: active ? palette.onAccent : palette.inkMuted
                      }}
                    >
                      {FOLDER_META[fid].label}
                    </Text>
                  </Pressable>
                );
              })}
            </ScrollView>

            <View style={[styles.wpmPill, { backgroundColor: palette.surfaceMuted }]}>
              <Pressable
                onPress={() => {
                  playStudioSfx("speed_tick", soundEnabled);
                  setTargetWpm((w) => Math.max(70, w - 10));
                }}
                style={styles.wpmStep}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.monoBold, color: palette.ink }}>−</Text>
              </Pressable>
              <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5, color: palette.ink }}>
                {targetWpm}
              </Text>
              <Pressable
                onPress={() => {
                  playStudioSfx("speed_tick", soundEnabled);
                  setTargetWpm((w) => Math.min(230, w + 10));
                }}
                style={styles.wpmStep}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.monoBold, color: palette.ink }}>+</Text>
              </Pressable>
            </View>
          </View>

          {/* Subtle Director Cue Quick-Insert Bar */}
          <ScrollView
            horizontal
            showsHorizontalScrollIndicator={false}
            contentContainerStyle={{ gap: 7, paddingVertical: 10 }}
          >
            {CUE_CHIPS.map((c) => (
              <Pressable
                key={c.label}
                onPress={() => {
                  playStudioSfx("cue_marker", soundEnabled);
                  setBody((prev) => `${prev}${prev.endsWith("\n") || prev.length === 0 ? "" : "\n"}${c.snippet.trim()}\n`);
                }}
                style={[styles.cueChip, { backgroundColor: palette.cueBg }]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 11.5, color: palette.cueText }}>
                  {c.label}
                </Text>
              </Pressable>
            ))}
          </ScrollView>

          <View style={{ height: 1, backgroundColor: palette.hairline, marginBottom: 12 }} />

          {/* Clean Borderless Writing Sheet */}
          <TextInput
            value={body}
            onChangeText={setBody}
            multiline
            textAlignVertical="top"
            placeholder="Write or paste your script here... Tap cue pills above to insert [PAUSE 2s] or # SECTION markers."
            placeholderTextColor={palette.inkMuted}
            style={[styles.bodyInput, { color: palette.ink }]}
          />

          <View style={styles.bottomActions}>
            <Pressable
              onPress={() => handleCommit(false)}
              style={[styles.secondaryBtn, { backgroundColor: palette.secondaryBtnBg }]}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.secondaryBtnText }}>
                Save Draft
              </Text>
            </Pressable>

            <Pressable
              onPress={() => handleCommit(true)}
              style={[styles.primaryBtn, { backgroundColor: palette.accent }]}
            >
              <PlayIcon color={palette.onAccent} size={14} />
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.onAccent }}>
                Save &amp; Prompt
              </Text>
            </Pressable>
          </View>

          {initialScript && canDelete && onDelete && (
            <View style={{ marginTop: 18, alignItems: "center" }}>
              {!confirmDelete ? (
                <Pressable onPress={() => setConfirmDelete(true)} style={{ paddingVertical: 8 }}>
                  <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 13, color: palette.tallyRed }}>
                    Delete Script
                  </Text>
                </Pressable>
              ) : (
                <View style={{ flexDirection: "row", gap: 12, alignItems: "center" }}>
                  <Pressable
                    onPress={() => {
                      playStudioSfx("error", soundEnabled);
                      onDelete(initialScript.id);
                    }}
                    style={[styles.delBtn, { backgroundColor: palette.tallyRed }]}
                  >
                    <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.onTally }}>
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
    paddingHorizontal: 18,
    paddingVertical: 12,
    borderBottomWidth: 1,
    gap: 8
  },
  timingPill: {
    flexDirection: "row",
    alignItems: "center",
    gap: 4,
    borderRadius: 99,
    paddingHorizontal: 11,
    paddingVertical: 5
  },
  rollPill: {
    flexDirection: "row",
    alignItems: "center",
    gap: 6,
    borderRadius: 99,
    paddingHorizontal: 15,
    paddingVertical: 8
  },
  bodyWrap: { paddingHorizontal: 20, paddingTop: 16, paddingBottom: 48 },
  titleInput: {
    fontFamily: STUDIO_FONTS.display,
    fontSize: 23,
    lineHeight: 28,
    paddingVertical: 4,
    marginBottom: 10
  },
  metaBar: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: 10
  },
  folderChip: { borderRadius: 99, paddingHorizontal: 12, paddingVertical: 6 },
  wpmPill: {
    flexDirection: "row",
    alignItems: "center",
    borderRadius: 99,
    paddingHorizontal: 6,
    paddingVertical: 3,
    gap: 6
  },
  wpmStep: { width: 24, height: 24, alignItems: "center", justifyContent: "center" },
  cueChip: { borderRadius: 8, paddingHorizontal: 10, paddingVertical: 6 },
  bodyInput: {
    minHeight: 260,
    fontFamily: STUDIO_FONTS.sans,
    fontSize: 16,
    lineHeight: 26
  },
  bottomActions: { flexDirection: "row", gap: 10, marginTop: 18 },
  secondaryBtn: { flex: 1, borderRadius: 12, paddingVertical: 13, alignItems: "center" },
  primaryBtn: {
    flex: 1.4,
    flexDirection: "row",
    gap: 7,
    borderRadius: 12,
    paddingVertical: 13,
    alignItems: "center",
    justifyContent: "center"
  },
  delBtn: { borderRadius: 10, paddingHorizontal: 16, paddingVertical: 9 }
});
