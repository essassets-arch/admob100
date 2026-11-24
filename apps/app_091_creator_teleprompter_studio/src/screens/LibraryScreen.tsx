import React, { useMemo, useState } from "react";
import { Platform, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from "react-native";
import {
  canClaimDailyReward,
  getRankInfo,
  toIsoDate,
  type AvatarId,
  type CosmeticItem
} from "@emperor/core-retention";
import {
  BrandTabBar,
  CustomizeStudioGrid,
  EDITORIAL_SHADOW,
  WeeklyRivalQueueView,
  type BrandTabItem
} from "@emperor/ui-kit";
import { SafeAdBanner } from "../ads/AdController";
import { playStudioSfx } from "../audio/soundEngine";
import { ImportFileIcon, PlayIcon, SearchIcon, SoundIcon } from "../components/StudioIcons";
import {
  TELEPROMPTER_FRAME_COSMETICS,
  TELEPROMPTER_HUD_COSMETICS,
  TELEPROMPTER_THEME_COSMETICS
} from "../engine/creatorCosmetics";
import {
  countSpokenWords,
  estimateDurationSec,
  formatShortDuration,
  parseImportedTextFile
} from "../engine/scriptMath";
import { FOLDER_META } from "../engine/starterScripts";
import type { PrompterSettings, ScriptFolder, StudioProfile, TeleprompterScript } from "../engine/types";
import { SettingsBackupScreen } from "./SettingsBackupScreen";
import { STUDIO_FONTS, toStudioEditorialPalette, type MonitorPalette } from "../theme";

export type StudioTabKey = "scripts" | "queue" | "takes" | "rig";

interface Props {
  profile: StudioProfile;
  palette: MonitorPalette;
  activeTab: StudioTabKey;
  onChangeTab: (tab: StudioTabKey) => void;
  onLaunchPrompter: (script: TeleprompterScript) => void;
  onLaunchShootQueue: () => void;
  onAddScriptToQueue: (script: TeleprompterScript) => void;
  onRemoveQueueItem: (queueItemId: string) => void;
  onMoveQueueItem: (queueItemId: string, dir: "up" | "down") => void;
  onEditScript: (script: TeleprompterScript) => void;
  onNewScript: () => void;
  onImportScript: (title: string, body: string) => void;
  onOpenDailyReward: () => void;
  onOpenGuide: () => void;
  onToggleSound: () => void;
  onUpdateSettings: (patch: Partial<PrompterSettings>) => void;
  onReplaceProfile: (next: StudioProfile) => void;
  onUpdateCreatorIdentity: (patch: { displayName?: string; avatarId?: AvatarId }) => void;
  onEquipCosmetic: (item: CosmeticItem) => void;
  onUnlockCosmeticWithCoins: (item: CosmeticItem) => void;
  onTryCosmeticWithAd: (item: CosmeticItem) => void;
  customizeNotice: string | null;
}

const FOLDER_TABS: Array<{ id: "all" | ScriptFolder; label: string }> = [
  { id: "all", label: "All" },
  { id: "youtube", label: "YouTube" },
  { id: "reels", label: "Reels" },
  { id: "pitch", label: "Pitch" },
  { id: "podcast", label: "Podcast" },
  { id: "custom", label: "Rig" }
];

const TAKES_PER_PAGE = 8;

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
  activeTab,
  onChangeTab,
  onLaunchPrompter,
  onLaunchShootQueue,
  onAddScriptToQueue,
  onRemoveQueueItem,
  onMoveQueueItem,
  onEditScript,
  onNewScript,
  onImportScript,
  onOpenDailyReward,
  onOpenGuide,
  onToggleSound,
  onUpdateSettings,
  onReplaceProfile,
  onUpdateCreatorIdentity,
  onEquipCosmetic,
  onUnlockCosmeticWithCoins,
  onTryCosmeticWithAd,
  customizeNotice
}) => {
  const [activeFolder, setActiveFolder] = useState<"all" | ScriptFolder>("all");
  const [query, setQuery] = useState("");
  const [takesPage, setTakesPage] = useState(0);
  const [importNotice, setImportNotice] = useState<string | null>(null);
  const sfxOn = profile.settings.soundEnabled;

  const todayIso = toIsoDate(new Date());
  const edPalette = useMemo(() => toStudioEditorialPalette(palette), [palette]);
  const rewardClaimable = canClaimDailyReward(profile.retention, todayIso);
  const rankInfo = useMemo(() => getRankInfo(profile.retention.profile.xp), [profile.retention.profile.xp]);

  const filteredScripts = useMemo(() => {
    const q = query.trim().toLowerCase();
    return profile.scripts.filter((s) => {
      if (activeFolder !== "all" && s.folder !== activeFolder) return false;
      if (!q) return true;
      return s.title.toLowerCase().includes(q) || s.body.toLowerCase().includes(q);
    });
  }, [profile.scripts, activeFolder, query]);

  const queueEntries = useMemo(() => {
    return profile.retention.domainQueue.items
      .map((item) => {
        const script = profile.scripts.find((s) => s.id === item.refId);
        return script ? { item, script } : null;
      })
      .filter((x): x is { item: typeof profile.retention.domainQueue.items[number]; script: TeleprompterScript } => x !== null);
  }, [profile.retention.domainQueue.items, profile.scripts]);

  const totalQueueSec = useMemo(
    () => queueEntries.reduce((sum, e) => sum + estimateDurationSec(e.script.body, e.script.targetWpm), 0),
    [queueEntries]
  );

  const avgWpm = useMemo(() => {
    if (profile.takesHistory.length === 0) return profile.settings.defaultWpm;
    const sum = profile.takesHistory.reduce((acc, t) => acc + t.wpmUsed, 0);
    return Math.round(sum / profile.takesHistory.length);
  }, [profile.takesHistory, profile.settings.defaultWpm]);

  const totalTakesPages = Math.max(1, Math.ceil(profile.takesHistory.length / TAKES_PER_PAGE));
  const pagedTakes = profile.takesHistory.slice(
    takesPage * TAKES_PER_PAGE,
    (takesPage + 1) * TAKES_PER_PAGE
  );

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

  const tabs: BrandTabItem[] = [
    { key: "scripts", label: "Scripts", icon: "▤" },
    {
      key: "queue",
      label: "Queue",
      icon: "☰",
      badgeCount: queueEntries.length > 0 ? queueEntries.length : undefined,
      badgeDot: rewardClaimable
    },
    { key: "takes", label: "Studio", icon: "✦" },
    { key: "rig", label: "Rig", icon: "⚙" }
  ];

  const headerTitle =
    activeTab === "scripts"
      ? "Scripts"
      : activeTab === "queue"
        ? "Shoot Queue"
        : activeTab === "takes"
          ? "Takes & Studio"
          : "Rig & Vault";

  return (
    <View style={[styles.root, { backgroundColor: palette.canvas }]}>
      <View style={styles.shell}>
        {/* Crisp Editorial Header (Direction A Approved White Minimalism) */}
        <View style={styles.topHeader}>
          <View style={{ flex: 1, minWidth: 0 }}>
            <Text style={[styles.pageTitle, { color: palette.ink }]}>{headerTitle}</Text>
            <Text style={[styles.pageSub, { color: palette.inkMuted }]}>
              Lv.{rankInfo.level} {rankInfo.title} · {profile.scripts.length} scripts · {profile.settings.defaultWpm} WPM
            </Text>
          </View>

          <View style={styles.headerActions}>
            <Pressable
              onPress={() => {
                playStudioSfx("tap", sfxOn);
                onOpenDailyReward();
              }}
              style={[styles.coinPill, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}
            >
              <Text style={[styles.coinText, { color: palette.ink }]}>
                🪙 {profile.retention.wallet.coins}
              </Text>
              {rewardClaimable && <View style={[styles.giftDot, { backgroundColor: palette.tallyRed }]} />}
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

            {activeTab === "scripts" ? (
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
            ) : (
              <Pressable
                onPress={() => {
                  playStudioSfx("tap", sfxOn);
                  onOpenGuide();
                }}
                style={[styles.softIconBtn, { backgroundColor: palette.surfaceMuted }]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.ink }}>?</Text>
              </Pressable>
            )}
          </View>
        </View>

        {/* ==================== TAB 1: SCRIPTS (CRISP WHITE EDITORIAL) ==================== */}
        {activeTab === "scripts" && (
          <>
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

            <ScrollView contentContainerStyle={styles.listContent} showsVerticalScrollIndicator={false}>
              {filteredScripts.length === 0 ? (
                <View style={[styles.emptyCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
                  <Text style={[styles.emptyTitle, { color: palette.ink }]}>No scripts found</Text>
                  <Text style={[styles.emptySub, { color: palette.inkMuted }]}>
                    Tap "+" below or import a .txt / .md file to create a new script.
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
                        { backgroundColor: palette.surface, opacity: pressed ? 0.94 : 1 },
                        EDITORIAL_SHADOW
                      ]}
                    >
                      <View style={styles.cardBody}>
                        <View style={styles.cardMetaLine}>
                          <View style={[styles.folderDot, { backgroundColor: meta.accent }]} />
                          <Text style={[styles.metaLabel, { color: palette.inkMuted }]}>{meta.label}</Text>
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

                        <View style={styles.cardFooterRow}>
                          <Text style={[styles.wordFootnote, { color: palette.inkMuted }]}>
                            {words} words · {script.targetWpm} WPM
                          </Text>
                          <Pressable
                            onPress={(e) => {
                              e.stopPropagation();
                              playStudioSfx("tap", sfxOn);
                              onAddScriptToQueue(script);
                              setImportNotice(`Added "${script.title}" to Shoot Queue`);
                              setTimeout(() => setImportNotice(null), 2200);
                            }}
                            style={[styles.queueAddChip, { backgroundColor: palette.surfaceMuted }]}
                          >
                            <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 11, color: palette.ink }}>
                              + Queue
                            </Text>
                          </Pressable>
                        </View>
                      </View>

                      <Pressable
                        onPress={(e) => {
                          e.stopPropagation();
                          playStudioSfx("transport_click", sfxOn);
                          onLaunchPrompter(script);
                        }}
                        accessibilityLabel={`Launch teleprompter for ${script.title}`}
                        style={({ pressed }) => [
                          styles.playCircle,
                          { backgroundColor: palette.accent, opacity: pressed ? 0.84 : 1 }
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
          </>
        )}

        {/* ==================== TAB 2: SHOOT QUEUE (PLAYLIST) + CREATOR LEAGUE ==================== */}
        {activeTab === "queue" && (
          <ScrollView contentContainerStyle={styles.listContent} showsVerticalScrollIndicator={false}>
            {/* Shoot Queue Playlist Card */}
            <View style={[styles.panelCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
              <View style={styles.panelHeader}>
                <View style={{ flex: 1 }}>
                  <Text style={[styles.kicker, { color: palette.tungsten }]}>BACK-TO-BACK PLAYLIST</Text>
                  <Text style={[styles.panelTitle, { color: palette.ink }]}>
                    Shoot Queue ({queueEntries.length} {queueEntries.length === 1 ? "Script" : "Scripts"})
                  </Text>
                  <Text style={[styles.panelSub, { color: palette.inkMuted }]}>
                    Total runtime {formatShortDuration(totalQueueSec)} · Rolls seamlessly into next script
                  </Text>
                </View>
              </View>

              {queueEntries.length === 0 ? (
                <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 13, color: palette.inkMuted }}>
                  Tap "+ Queue" on any script in the Scripts tab to build a multi-script filming playlist.
                </Text>
              ) : (
                <View style={{ gap: 8 }}>
                  {queueEntries.map(({ item, script }, idx) => (
                    <View
                      key={item.id}
                      style={[styles.queueRow, { backgroundColor: palette.canvas }]}
                    >
                      <View style={[styles.queueNumBadge, { backgroundColor: palette.accent }]}>
                        <Text style={{ color: palette.onAccent, fontFamily: STUDIO_FONTS.monoBold, fontSize: 11 }}>
                          {idx + 1}
                        </Text>
                      </View>
                      <View style={{ flex: 1, minWidth: 0 }}>
                        <Text numberOfLines={1} style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.ink }}>
                          {script.title}
                        </Text>
                        <Text style={{ fontFamily: STUDIO_FONTS.sansMedium, fontSize: 11.5, color: palette.inkMuted }}>
                          {formatShortDuration(estimateDurationSec(script.body, script.targetWpm))} · {script.targetWpm} WPM
                        </Text>
                      </View>
                      <View style={{ flexDirection: "row", gap: 4 }}>
                        <Pressable
                          disabled={idx === 0}
                          onPress={() => onMoveQueueItem(item.id, "up")}
                          style={[styles.miniQueueBtn, { backgroundColor: palette.surface, opacity: idx === 0 ? 0.35 : 1 }]}
                        >
                          <Text style={{ color: palette.ink, fontWeight: "800", fontSize: 12 }}>↑</Text>
                        </Pressable>
                        <Pressable
                          disabled={idx === queueEntries.length - 1}
                          onPress={() => onMoveQueueItem(item.id, "down")}
                          style={[styles.miniQueueBtn, { backgroundColor: palette.surface, opacity: idx === queueEntries.length - 1 ? 0.35 : 1 }]}
                        >
                          <Text style={{ color: palette.ink, fontWeight: "800", fontSize: 12 }}>↓</Text>
                        </Pressable>
                        <Pressable
                          onPress={() => onRemoveQueueItem(item.id)}
                          style={[styles.miniQueueBtn, { backgroundColor: palette.surface }]}
                        >
                          <Text style={{ color: palette.tallyRed, fontWeight: "800", fontSize: 12 }}>✕</Text>
                        </Pressable>
                      </View>
                    </View>
                  ))}

                  <Pressable
                    onPress={() => {
                      playStudioSfx("countdown_go", sfxOn);
                      onLaunchShootQueue();
                    }}
                    style={[styles.rollQueueBtn, { backgroundColor: palette.accent }]}
                  >
                    <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.onAccent }}>
                      ▶ Roll Full Shoot Queue ({queueEntries.length} Scripts)
                    </Text>
                  </Pressable>
                </View>
              )}
            </View>

            {/* Daily Creator Rewards Banner */}
            <Pressable
              onPress={() => {
                playStudioSfx("tap", sfxOn);
                onOpenDailyReward();
              }}
              style={[styles.rewardStrip, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}
            >
              <View style={{ flex: 1 }}>
                <Text style={[styles.kicker, { color: rewardClaimable ? palette.tallyRed : palette.success }]}>
                  {rewardClaimable ? "DAILY CREATOR GIFT READY" : "DAILY STREAK ACTIVE"}
                </Text>
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 15.5, color: palette.ink, marginTop: 2 }}>
                  Day {profile.retention.dailyRewards.cycleDay} Check-In · 🔥 {profile.retention.dailyRewards.streakCount}d Streak
                </Text>
                <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 12, color: palette.inkMuted, marginTop: 2 }}>
                  Claim daily coins to unlock broadcast themes &amp; prompter HUD reticles
                </Text>
              </View>
              <View style={[styles.claimPill, { backgroundColor: rewardClaimable ? palette.tungsten : palette.surfaceMuted }]}>
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: rewardClaimable ? "#FFFFFF" : palette.ink }}>
                  {rewardClaimable ? "Claim →" : "View"}
                </Text>
              </View>
            </Pressable>

            {/* 30-Name Weekly Creator League Queue */}
            <WeeklyRivalQueueView
              state={profile.retention}
              onUpdateProfile={onUpdateCreatorIdentity}
              palette={edPalette}
              pointsLabel="TAKE PTS"
            />
          </ScrollView>
        )}

        {/* ==================== TAB 3: TAKES HISTORY & DESIGN CUSTOMIZE STUDIO ==================== */}
        {activeTab === "takes" && (
          <ScrollView contentContainerStyle={styles.listContent} showsVerticalScrollIndicator={false}>
            {/* Creator Mastery Rank Card */}
            <View style={[styles.panelCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
              <Text style={[styles.kicker, { color: palette.tungsten }]}>CREATOR MASTERY RANK</Text>
              <Text style={[styles.panelTitle, { color: palette.ink }]}>
                Level {rankInfo.level} · {rankInfo.title}
              </Text>
              <View style={styles.kpiRow}>
                <View style={[styles.kpiBox, { backgroundColor: palette.canvas }]}>
                  <Text style={[styles.kpiVal, { color: palette.ink }]}>{profile.takesHistory.length}</Text>
                  <Text style={[styles.kpiLbl, { color: palette.inkMuted }]}>Takes Logged</Text>
                </View>
                <View style={[styles.kpiBox, { backgroundColor: palette.canvas }]}>
                  <Text style={[styles.kpiVal, { color: palette.tungsten }]}>{avgWpm}</Text>
                  <Text style={[styles.kpiLbl, { color: palette.inkMuted }]}>Avg WPM</Text>
                </View>
                <View style={[styles.kpiBox, { backgroundColor: palette.canvas }]}>
                  <Text style={[styles.kpiVal, { color: palette.success }]}>
                    {profile.retention.domainQueue.completedCount}
                  </Text>
                  <Text style={[styles.kpiLbl, { color: palette.inkMuted }]}>Queued Runs</Text>
                </View>
              </View>
              <View style={[styles.xpTrack, { backgroundColor: palette.surfaceMuted }]}>
                <View style={[styles.xpFill, { width: `${rankInfo.progressPct}%`, backgroundColor: palette.tungsten }]} />
              </View>
            </View>

            {customizeNotice ? (
              <View style={[styles.noticePill, { backgroundColor: palette.successBg, marginHorizontal: 0, marginTop: 0 }]}>
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: palette.success }}>
                  {customizeNotice}
                </Text>
              </View>
            ) : null}

            {/* Design Customize UI Studio */}
            <CustomizeStudioGrid
              title="Studio Workspace Themes"
              subtitle="Live prompter stays zero-glare black for glass readability"
              items={TELEPROMPTER_THEME_COSMETICS}
              equippedId={profile.settings.themeId}
              state={profile.retention}
              onEquip={onEquipCosmetic}
              onUnlockWithCoins={onUnlockCosmeticWithCoins}
              onTryWithRewardedAd={onTryCosmeticWithAd}
              palette={edPalette}
            />

            <CustomizeStudioGrid
              title="Prompter Eye-Line Reticles"
              subtitle="Customize your lens focus marker while rolling"
              items={TELEPROMPTER_HUD_COSMETICS}
              equippedId={profile.retention.customize.equippedHudId}
              state={profile.retention}
              onEquip={onEquipCosmetic}
              onUnlockWithCoins={onUnlockCosmeticWithCoins}
              onTryWithRewardedAd={onTryCosmeticWithAd}
              palette={edPalette}
            />

            <CustomizeStudioGrid
              title="Creator Queue Avatar Frames"
              subtitle="Personalize your creator badge in the Weekly Queue"
              items={TELEPROMPTER_FRAME_COSMETICS}
              equippedId={profile.retention.customize.equippedFrameId}
              state={profile.retention}
              onEquip={onEquipCosmetic}
              onUnlockWithCoins={onUnlockCosmeticWithCoins}
              onTryWithRewardedAd={onTryCosmeticWithAd}
              palette={edPalette}
            />

            {/* Paginated Takes History Log */}
            <View style={[styles.panelCard, { backgroundColor: palette.surface }, EDITORIAL_SHADOW]}>
              <Text style={[styles.panelTitle, { color: palette.ink }]}>Recent Filming Takes</Text>
              {profile.takesHistory.length === 0 ? (
                <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 13, color: palette.inkMuted }}>
                  No takes logged yet — finish a roll in the Prompter to record duration, WPM &amp; earn Creator XP!
                </Text>
              ) : (
                <>
                  {pagedTakes.map((t) => (
                    <View key={t.id} style={[styles.takeRow, { borderBottomColor: palette.hairline }]}>
                      <View style={{ flex: 1 }}>
                        <Text numberOfLines={1} style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 13.5, color: palette.ink }}>
                          {t.scriptTitle}
                        </Text>
                        <Text style={{ fontFamily: STUDIO_FONTS.sans, fontSize: 11.5, color: palette.inkMuted, marginTop: 1 }}>
                          {new Date(t.recordedAt).toLocaleDateString()} · {t.wpmUsed} WPM{t.mirrorRigUsed ? " · Mirror Rig" : ""}
                        </Text>
                      </View>
                      <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 12.5, color: palette.tungsten }}>
                        {formatShortDuration(t.durationSec)}
                      </Text>
                    </View>
                  ))}

                  {totalTakesPages > 1 && (
                    <View style={styles.pagerBar}>
                      <Pressable
                        disabled={takesPage === 0}
                        onPress={() => setTakesPage((p) => Math.max(0, p - 1))}
                        style={[styles.pagerBtn, { backgroundColor: palette.surfaceMuted, opacity: takesPage === 0 ? 0.4 : 1 }]}
                      >
                        <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12, color: palette.ink }}>← Prev</Text>
                      </Pressable>
                      <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5, color: palette.inkMuted }}>
                        {takesPage + 1} / {totalTakesPages}
                      </Text>
                      <Pressable
                        disabled={takesPage >= totalTakesPages - 1}
                        onPress={() => setTakesPage((p) => Math.min(totalTakesPages - 1, p + 1))}
                        style={[styles.pagerBtn, { backgroundColor: palette.surfaceMuted, opacity: takesPage >= totalTakesPages - 1 ? 0.4 : 1 }]}
                      >
                        <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12, color: palette.ink }}>Next →</Text>
                      </Pressable>
                    </View>
                  )}
                </>
              )}
            </View>
          </ScrollView>
        )}

        {/* ==================== TAB 4: RIG CALIBRATION & VAULT ==================== */}
        {activeTab === "rig" && (
          <SettingsBackupScreen
            profile={profile}
            palette={palette}
            embedded
            onOpenGuide={onOpenGuide}
            onUpdateSettings={onUpdateSettings}
            onReplaceProfile={onReplaceProfile}
          />
        )}

        <SafeAdBanner palette={palette} />

        <BrandTabBar
          tabs={tabs}
          activeKey={activeTab}
          onSelect={(k) => {
            playStudioSfx("tap", sfxOn);
            onChangeTab(k as StudioTabKey);
          }}
          palette={edPalette}
          centerAction={{
            label: "New Script",
            icon: "+",
            onPress: () => {
              playStudioSfx("tap", sfxOn);
              onNewScript();
            }
          }}
        />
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
    paddingTop: 14,
    paddingBottom: 10,
    gap: 10
  },
  pageTitle: { fontFamily: STUDIO_FONTS.display, fontSize: 26, lineHeight: 30, letterSpacing: -0.5 },
  pageSub: { fontFamily: STUDIO_FONTS.sansMedium, fontSize: 12, marginTop: 2 },
  headerActions: { flexDirection: "row", alignItems: "center", gap: 8 },
  coinPill: {
    flexDirection: "row",
    alignItems: "center",
    paddingHorizontal: 11,
    paddingVertical: 7,
    borderRadius: 999,
    position: "relative"
  },
  coinText: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 12.5 },
  giftDot: { position: "absolute", top: -1, right: -1, width: 9, height: 9, borderRadius: 99 },
  softIconBtn: { width: 36, height: 36, borderRadius: 999, alignItems: "center", justifyContent: "center" },
  searchWrap: { paddingHorizontal: 20, paddingBottom: 10 },
  searchPill: {
    flexDirection: "row",
    alignItems: "center",
    borderRadius: 13,
    paddingHorizontal: 13,
    paddingVertical: 10,
    gap: 9
  },
  searchInput: { flex: 1, fontFamily: STUDIO_FONTS.sansMedium, fontSize: 14.5, paddingVertical: 0 },
  tabStripWrap: { borderBottomWidth: 1 },
  tabStripContent: { paddingHorizontal: 20, gap: 20 },
  folderTab: { paddingTop: 6, alignItems: "center" },
  folderTabText: { fontSize: 14, paddingBottom: 10 },
  folderUnderline: { height: 2.5, width: "100%", borderRadius: 99 },
  noticePill: { marginHorizontal: 20, marginTop: 10, borderRadius: 10, paddingHorizontal: 13, paddingVertical: 9 },
  listContent: { paddingHorizontal: 18, paddingTop: 14, paddingBottom: 24, gap: 14 },
  emptyCard: { borderRadius: 18, padding: 28, alignItems: "center" },
  emptyTitle: { fontFamily: STUDIO_FONTS.displaySemi, fontSize: 17 },
  emptySub: { fontFamily: STUDIO_FONTS.sans, fontSize: 13.5, textAlign: "center", marginTop: 6, lineHeight: 20 },
  scriptCard: {
    borderRadius: 18,
    padding: 16,
    flexDirection: "row",
    alignItems: "center",
    gap: 14
  },
  cardBody: { flex: 1, minWidth: 0 },
  cardMetaLine: { flexDirection: "row", alignItems: "center", gap: 6, marginBottom: 5 },
  folderDot: { width: 7, height: 7, borderRadius: 99 },
  metaLabel: { fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12 },
  metaSep: { fontSize: 12 },
  metaDuration: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 11.5 },
  scriptTitle: { fontFamily: STUDIO_FONTS.sansBold, fontSize: 16, lineHeight: 21, letterSpacing: -0.2 },
  scriptExcerpt: { fontFamily: STUDIO_FONTS.sans, fontSize: 13, lineHeight: 18.5, marginTop: 4 },
  cardFooterRow: { flexDirection: "row", alignItems: "center", justifyContent: "space-between", marginTop: 9 },
  wordFootnote: { fontFamily: STUDIO_FONTS.sansMedium, fontSize: 11.5, opacity: 0.78 },
  queueAddChip: { paddingHorizontal: 9, paddingVertical: 4, borderRadius: 8 },
  playCircle: { width: 46, height: 46, borderRadius: 999, alignItems: "center", justifyContent: "center" },
  panelCard: { borderRadius: 20, padding: 16, gap: 12 },
  panelHeader: { flexDirection: "row", alignItems: "center", gap: 10 },
  kicker: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 0.9 },
  panelTitle: { fontFamily: STUDIO_FONTS.display, fontSize: 18, marginTop: 2 },
  panelSub: { fontFamily: STUDIO_FONTS.sans, fontSize: 12.5, marginTop: 2 },
  queueRow: { flexDirection: "row", alignItems: "center", gap: 10, borderRadius: 14, padding: 10 },
  queueNumBadge: { width: 26, height: 26, borderRadius: 13, alignItems: "center", justifyContent: "center" },
  miniQueueBtn: { width: 28, height: 28, borderRadius: 8, alignItems: "center", justifyContent: "center" },
  rollQueueBtn: { borderRadius: 14, paddingVertical: 13, alignItems: "center", marginTop: 4 },
  rewardStrip: { borderRadius: 20, padding: 16, flexDirection: "row", alignItems: "center", gap: 12 },
  claimPill: { paddingHorizontal: 13, paddingVertical: 9, borderRadius: 12 },
  kpiRow: { flexDirection: "row", gap: 8 },
  kpiBox: { flex: 1, borderRadius: 14, paddingVertical: 10, alignItems: "center" },
  kpiVal: { fontFamily: STUDIO_FONTS.display, fontSize: 18 },
  kpiLbl: { fontFamily: STUDIO_FONTS.sansMedium, fontSize: 11, marginTop: 1 },
  xpTrack: { height: 7, borderRadius: 99, overflow: "hidden" },
  xpFill: { height: "100%", borderRadius: 99 },
  takeRow: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingVertical: 10,
    borderBottomWidth: StyleSheet.hairlineWidth
  },
  pagerBar: { flexDirection: "row", alignItems: "center", justifyContent: "space-between", paddingTop: 6 },
  pagerBtn: { paddingHorizontal: 13, paddingVertical: 7, borderRadius: 9 }
});
