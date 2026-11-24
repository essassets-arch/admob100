import React, { useMemo, useState } from "react";
import { Platform, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from "react-native";
import { SafeAdBanner } from "../ads/AdController";
import { playStudioSfx } from "../audio/soundEngine";
import {
  ImportFileIcon,
  PlayIcon,
  PlusIcon,
  ScriptsTabIcon,
  SearchIcon,
  SettingsIcon,
  SoundIcon
} from "../components/StudioIcons";
import {
  countSpokenWords,
  estimateDurationSec,
  formatShortDuration,
  parseImportedTextFile
} from "../engine/scriptMath";
import { FOLDER_META } from "../engine/starterScripts";
import type { ScriptFolder, StudioProfile, TeleprompterScript } from "../engine/types";
import { STUDIO_FONTS, type MonitorPalette } from "../theme";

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
}

const FOLDER_TABS: Array<{ id: "all" | ScriptFolder; label: string }> = [
  { id: "all", label: "All" },
  { id: "youtube", label: "YouTube" },
  { id: "reels", label: "Reels" },
  { id: "pitch", label: "Pitch" },
  { id: "podcast", label: "Podcast" },
  { id: "custom", label: "Rig" }
];

function cleanPreviewText(body: string): string {
  return body
    .replace(/^#{1,3}\s+.*$/gm, " ")
    .replace(/\[[^\]]+\]/g, " ")
    .replace(/\s+/g, " ")
    .trim();
}

export const LibraryScreen: React.FC<Props> = ({
  profile,
  palette,
  onLaunchPrompter,
  onEditScript,
  onNewScript,
  onImportScript,
  onOpenSettings,
  onOpenGuide,
  onToggleSound
}) => {
  const [activeFolder, setActiveFolder] = useState<"all" | ScriptFolder>("all");
  const [query, setQuery] = useState("");
  const [importNotice, setImportNotice] = useState<string | null>(null);
  const sfxOn = profile.settings.soundEnabled;

  const filteredScripts = useMemo(() => {
    const q = query.trim().toLowerCase();
    return profile.scripts.filter((s) => {
      if (activeFolder !== "all" && s.folder !== activeFolder) return false;
      if (!q) return true;
      return s.title.toLowerCase().includes(q) || s.body.toLowerCase().includes(q);
    });
  }, [profile.scripts, activeFolder, query]);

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
            const parsed = parseImportedTextFile(file.name, String(reader.result || ""));
            playStudioSfx("take_saved", sfxOn);
            onImportScript(parsed.title, parsed.body);
            setImportNotice(`Imported "${parsed.title}"`);
            setTimeout(() => setImportNotice(null), 3000);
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
      setImportNotice(`Imported "${parsed.title}"`);
      setTimeout(() => setImportNotice(null), 3000);
    } catch {
      playStudioSfx("error", sfxOn);
      setImportNotice("Could not read file — use UTF-8 .txt or .md");
      setTimeout(() => setImportNotice(null), 3000);
    }
  };

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <View style={styles.shell}>
        {/* Minimalist Editorial Header — Zero Boxy Borders */}
        <View style={styles.topHeader}>
          <View style={{ flex: 1, minWidth: 0 }}>
            <Text style={[styles.pageTitle, { color: palette.ink }]}>Scripts</Text>
            <Text style={[styles.pageSub, { color: palette.inkMuted }]}>
              {profile.scripts.length} scripts · {profile.settings.defaultWpm} WPM pace
            </Text>
          </View>

          <View style={styles.headerActions}>
            <Pressable
              onPress={() => {
                playStudioSfx("tap", sfxOn);
                onOpenGuide();
              }}
              accessibilityLabel="Creator Quick-Start Guide"
              style={({ pressed }) => [
                styles.softIconBtn,
                { backgroundColor: palette.surfaceMuted, opacity: pressed ? 0.72 : 1 }
              ]}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.ink }}>?</Text>
            </Pressable>

            <Pressable
              onPress={onToggleSound}
              accessibilityLabel="Toggle Sound Effects"
              style={({ pressed }) => [
                styles.softIconBtn,
                { backgroundColor: palette.surfaceMuted, opacity: pressed ? 0.72 : 1 }
              ]}
            >
              <SoundIcon enabled={sfxOn} color={sfxOn ? palette.ink : palette.inkMuted} size={17} />
            </Pressable>

            <Pressable
              onPress={handleImportFile}
              accessibilityLabel="Import text or markdown script"
              style={({ pressed }) => [
                styles.softIconBtn,
                { backgroundColor: palette.surfaceMuted, opacity: pressed ? 0.72 : 1 }
              ]}
            >
              <ImportFileIcon color={palette.ink} size={17} />
            </Pressable>
          </View>
        </View>

        {/* Soft Borderless Pill Search */}
        <View style={styles.searchWrap}>
          <View style={[styles.searchPill, { backgroundColor: palette.surfaceMuted }]}>
            <SearchIcon color={palette.inkMuted} size={16} />
            <TextInput
              value={query}
              onChangeText={setQuery}
              placeholder="Search scripts..."
              placeholderTextColor={palette.inkMuted}
              style={[styles.searchInput, { color: palette.ink }]}
            />
            {query.length > 0 && (
              <Pressable onPress={() => setQuery("")} style={{ paddingHorizontal: 6 }}>
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13, color: palette.inkMuted }}>
                  ✕
                </Text>
              </Pressable>
            )}
          </View>
        </View>

        {/* Clean Underline Folder Tabs (Zero Pill Clutter) */}
        <View style={[styles.tabStripWrap, { borderBottomColor: palette.hairline }]}>
          <ScrollView
            horizontal
            showsHorizontalScrollIndicator={false}
            contentContainerStyle={styles.tabStripContent}
          >
            {FOLDER_TABS.map((tab) => {
              const active = activeFolder === tab.id;
              return (
                <Pressable
                  key={tab.id}
                  onPress={() => {
                    playStudioSfx("speed_tick", sfxOn);
                    setActiveFolder(tab.id);
                  }}
                  style={styles.folderTab}
                >
                  <Text
                    style={[
                      styles.folderTabText,
                      {
                        fontFamily: active ? STUDIO_FONTS.sansBold : STUDIO_FONTS.sansMedium,
                        color: active ? palette.ink : palette.inkMuted
                      }
                    ]}
                  >
                    {tab.label}
                  </Text>
                  <View
                    style={[
                      styles.folderUnderline,
                      { backgroundColor: active ? palette.ink : "transparent" }
                    ]}
                  />
                </Pressable>
              );
            })}
          </ScrollView>
        </View>

        {importNotice && (
          <View style={[styles.noticePill, { backgroundColor: palette.successBg }]}>
            <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12.5, color: palette.success }}>
              ✓ {importNotice}
            </Text>
          </View>
        )}

        {/* Generous Pure-White Borderless Script Cards */}
        <ScrollView contentContainerStyle={styles.listContent} showsVerticalScrollIndicator={false}>
          {filteredScripts.length === 0 ? (
            <View style={[styles.emptyCard, { backgroundColor: palette.surface }]}>
              <Text style={[styles.emptyTitle, { color: palette.ink }]}>No scripts found</Text>
              <Text style={[styles.emptySub, { color: palette.inkMuted }]}>
                Tap "+ New Script" below or import a .txt / .md file to get started.
              </Text>
            </View>
          ) : (
            filteredScripts.map((script) => {
              const meta = FOLDER_META[script.folder];
              const words = countSpokenWords(script.body);
              const durSec = estimateDurationSec(script.body, script.targetWpm);
              const excerpt = cleanPreviewText(script.body);

              return (
                <Pressable
                  key={script.id}
                  onPress={() => {
                    playStudioSfx("tap", sfxOn);
                    onEditScript(script);
                  }}
                  style={({ pressed }) => [
                    styles.scriptCard,
                    {
                      backgroundColor: palette.surface,
                      shadowColor: palette.cardShadow,
                      opacity: pressed ? 0.94 : 1
                    }
                  ]}
                >
                  <View style={styles.cardBody}>
                    <View style={styles.cardMetaLine}>
                      <View style={[styles.folderDot, { backgroundColor: meta.accent }]} />
                      <Text style={[styles.metaLabel, { color: palette.inkMuted }]}>
                        {meta.label}
                      </Text>
                      <Text style={[styles.metaSep, { color: palette.inkMuted }]}>·</Text>
                      <Text style={[styles.metaDuration, { color: palette.tungsten }]}>
                        {formatShortDuration(durSec)}
                      </Text>
                      {script.takesCount > 0 && (
                        <>
                          <Text style={[styles.metaSep, { color: palette.inkMuted }]}>·</Text>
                          <Text style={[styles.metaLabel, { color: palette.success }]}>
                            {script.takesCount} {script.takesCount === 1 ? "take" : "takes"}
                          </Text>
                        </>
                      )}
                    </View>

                    <Text numberOfLines={1} style={[styles.scriptTitle, { color: palette.ink }]}>
                      {script.title}
                    </Text>

                    <Text numberOfLines={2} style={[styles.scriptExcerpt, { color: palette.inkMuted }]}>
                      {excerpt}
                    </Text>

                    <Text style={[styles.wordFootnote, { color: palette.inkMuted }]}>
                      {words} words · {script.targetWpm} WPM · Tap to edit
                    </Text>
                  </View>

                  {/* Single Clean 1-Tap Circular Play Trigger */}
                  <Pressable
                    onPress={(e) => {
                      e.stopPropagation();
                      playStudioSfx("transport_click", sfxOn);
                      onLaunchPrompter(script);
                    }}
                    accessibilityLabel={`Launch teleprompter for ${script.title}`}
                    style={({ pressed }) => [
                      styles.playCircle,
                      {
                        backgroundColor: palette.accent,
                        opacity: pressed ? 0.84 : 1
                      }
                    ]}
                  >
                    <View style={{ marginLeft: 2 }}>
                      <PlayIcon color={palette.onAccent} size={17} />
                    </View>
                  </Pressable>
                </Pressable>
              );
            })
          )}
        </ScrollView>

        {/* Clean Native Bottom App Bar (Scripts | + New Script | Rig) */}
        <View
          style={[
            styles.bottomBar,
            { backgroundColor: palette.surface, borderTopColor: palette.hairline }
          ]}
        >
          <Pressable style={styles.navTab} onPress={() => playStudioSfx("tap", sfxOn)}>
            <ScriptsTabIcon color={palette.ink} size={20} />
            <Text style={[styles.navLabel, { color: palette.ink, fontFamily: STUDIO_FONTS.sansBold }]}>
              Scripts
            </Text>
          </Pressable>

          <Pressable
            onPress={() => {
              playStudioSfx("tap", sfxOn);
              onNewScript();
            }}
            style={({ pressed }) => [
              styles.fabPill,
              { backgroundColor: palette.accent, opacity: pressed ? 0.88 : 1 }
            ]}
          >
            <PlusIcon color={palette.onAccent} size={17} />
            <Text style={[styles.fabText, { color: palette.onAccent }]}>New Script</Text>
          </Pressable>

          <Pressable
            style={styles.navTab}
            onPress={() => {
              playStudioSfx("tap", sfxOn);
              onOpenSettings();
            }}
          >
            <SettingsIcon color={palette.inkMuted} size={20} />
            <Text style={[styles.navLabel, { color: palette.inkMuted }]}>Rig</Text>
          </Pressable>
        </View>

        <SafeAdBanner palette={palette} />
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1 },
  shell: { flex: 1, width: "100%", maxWidth: 480, alignSelf: "center" },
  topHeader: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 20,
    paddingTop: 18,
    paddingBottom: 12,
    gap: 12
  },
  pageTitle: {
    fontFamily: STUDIO_FONTS.display,
    fontSize: 30,
    lineHeight: 34,
    letterSpacing: -0.6
  },
  pageSub: {
    fontFamily: STUDIO_FONTS.sansMedium,
    fontSize: 13,
    marginTop: 2
  },
  headerActions: { flexDirection: "row", alignItems: "center", gap: 8 },
  softIconBtn: {
    width: 38,
    height: 38,
    borderRadius: 999,
    alignItems: "center",
    justifyContent: "center"
  },
  searchWrap: {
    paddingHorizontal: 20,
    paddingBottom: 10
  },
  searchPill: {
    flexDirection: "row",
    alignItems: "center",
    borderRadius: 13,
    paddingHorizontal: 13,
    paddingVertical: 10,
    gap: 9
  },
  searchInput: {
    flex: 1,
    fontFamily: STUDIO_FONTS.sansMedium,
    fontSize: 14.5,
    paddingVertical: 0
  },
  tabStripWrap: {
    borderBottomWidth: 1
  },
  tabStripContent: {
    paddingHorizontal: 20,
    gap: 20
  },
  folderTab: {
    paddingTop: 6,
    paddingBottom: 0,
    alignItems: "center"
  },
  folderTabText: {
    fontSize: 14,
    paddingBottom: 10
  },
  folderUnderline: {
    height: 2.5,
    width: "100%",
    borderRadius: 99
  },
  noticePill: {
    marginHorizontal: 20,
    marginTop: 12,
    borderRadius: 10,
    paddingHorizontal: 13,
    paddingVertical: 9
  },
  listContent: {
    paddingHorizontal: 18,
    paddingTop: 14,
    paddingBottom: 24,
    gap: 12
  },
  emptyCard: {
    borderRadius: 18,
    padding: 28,
    alignItems: "center"
  },
  emptyTitle: { fontFamily: STUDIO_FONTS.displaySemi, fontSize: 17 },
  emptySub: { fontFamily: STUDIO_FONTS.sans, fontSize: 13.5, textAlign: "center", marginTop: 6, lineHeight: 20 },
  scriptCard: {
    borderRadius: 18,
    padding: 16,
    flexDirection: "row",
    alignItems: "center",
    gap: 14,
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.06,
    shadowRadius: 12,
    elevation: 2
  },
  cardBody: { flex: 1, minWidth: 0 },
  cardMetaLine: {
    flexDirection: "row",
    alignItems: "center",
    gap: 6,
    marginBottom: 5
  },
  folderDot: { width: 7, height: 7, borderRadius: 99 },
  metaLabel: { fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12 },
  metaSep: { fontSize: 12 },
  metaDuration: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5 },
  scriptTitle: {
    fontFamily: STUDIO_FONTS.sansBold,
    fontSize: 16.5,
    lineHeight: 22,
    letterSpacing: -0.2
  },
  scriptExcerpt: {
    fontFamily: STUDIO_FONTS.sans,
    fontSize: 13,
    lineHeight: 19,
    marginTop: 4
  },
  wordFootnote: {
    fontFamily: STUDIO_FONTS.sansMedium,
    fontSize: 11.5,
    marginTop: 8,
    opacity: 0.78
  },
  playCircle: {
    width: 46,
    height: 46,
    borderRadius: 999,
    alignItems: "center",
    justifyContent: "center",
    shadowOffset: { width: 0, height: 3 },
    shadowOpacity: 0.16,
    shadowRadius: 6,
    elevation: 3
  },
  bottomBar: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 18,
    paddingTop: 10,
    paddingBottom: 10,
    borderTopWidth: 1
  },
  navTab: {
    width: 68,
    alignItems: "center",
    justifyContent: "center",
    gap: 3
  },
  navLabel: {
    fontFamily: STUDIO_FONTS.sansMedium,
    fontSize: 11.5
  },
  fabPill: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: 7,
    borderRadius: 999,
    paddingHorizontal: 22,
    paddingVertical: 12,
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.16,
    shadowRadius: 8,
    elevation: 4
  },
  fabText: {
    fontFamily: STUDIO_FONTS.sansBold,
    fontSize: 14
  }
});
