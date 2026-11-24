import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
  Modal,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  useWindowDimensions,
  View
} from "react-native";
import { showRewardedCameraUnlockAd, tryShowPostTakeInterstitial } from "../ads/AdController";
import { playStudioSfx } from "../audio/soundEngine";
import { CameraBackdrop } from "../components/CameraBackdrop";
import {
  CameraLensIcon,
  ClapperIcon,
  MirrorHIcon,
  MirrorVIcon,
  PauseIcon,
  PlayIcon,
  RewindIcon
} from "../components/StudioIcons";
import {
  computeLiveProgress,
  computeScrollSpeedPxPerSec,
  estimateDurationSec,
  formatTimecode,
  parseScriptLines
} from "../engine/scriptMath";
import type { PrompterSettings, TeleprompterScript } from "../engine/types";
import { STUDIO_FONTS, type MonitorPalette } from "../theme";

interface Props {
  script: TeleprompterScript;
  settings: PrompterSettings;
  cameraOverlayUnlocked: boolean;
  palette: MonitorPalette;
  hudStyle?: string;
  nextQueuedTitle?: string;
  onExit: () => void;
  onUpdateSettings: (patch: Partial<PrompterSettings>) => void;
  onUnlockCameraOverlay: () => void;
  onTakeLogged: (durationSec: number, wpmUsed: number, mirrorUsed: boolean) => void;
}

async function triggerHaptic(enabled: boolean) {
  if (!enabled || Platform.OS === "web") return;
  try {
    const Haptics = await import("expo-haptics");
    await Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
  } catch {
    // Non-fatal
  }
}

export const PrompterScreen: React.FC<Props> = ({
  script,
  settings,
  cameraOverlayUnlocked,
  palette,
  hudStyle = "standard_hud",
  nextQueuedTitle,
  onExit,
  onUpdateSettings,
  onUnlockCameraOverlay,
  onTakeLogged
}) => {
  const { width: winWidth, height: winHeight } = useWindowDimensions();
  const [wpm, setWpm] = useState(script.targetWpm || settings.defaultWpm);
  const [fontSize, setFontSize] = useState(settings.fontSize);
  const [mirrorX, setMirrorX] = useState(settings.mirrorX);
  const [mirrorY, setMirrorY] = useState(settings.mirrorY);
  const [cameraOn, setCameraOn] = useState(settings.cameraOverlayEnabled && cameraOverlayUnlocked);
  const [rolling, setRolling] = useState(false);
  const [countdown, setCountdown] = useState<number | null>(null);
  const [scrollY, setScrollY] = useState(0);
  const [contentHeight, setContentHeight] = useState(1);
  const [viewportHeight, setViewportHeight] = useState(Math.max(300, winHeight - 200));
  const [takeElapsedSec, setTakeElapsedSec] = useState(0);
  const [finishedTakeBanner, setFinishedTakeBanner] = useState(false);
  const [showCamUnlockModal, setShowCamUnlockModal] = useState(false);
  const [unlockStatusMsg, setUnlockStatusMsg] = useState<string | null>(null);

  const scrollRef = useRef<ScrollView | null>(null);
  const scrollYRef = useRef(0);
  const maxScrollYRef = useRef(1);
  const rafRef = useRef<number | null>(null);
  const lastFrameMsRef = useRef<number | null>(null);

  const lines = useMemo(() => parseScriptLines(script.body), [script.body]);
  const totalEstSec = useMemo(() => estimateDurationSec(script.body, wpm), [script.body, wpm]);
  const maxScrollY = Math.max(1, contentHeight - viewportHeight);
  maxScrollYRef.current = maxScrollY;

  const sfxPlayable = settings.soundEnabled && !(rolling && settings.muteWhileRolling);

  // Keep phone screen awake while teleprompter monitor is open
  useEffect(() => {
    if (Platform.OS === "web") return;
    let active = true;
    void (async () => {
      try {
        const KeepAwake = await import("expo-keep-awake");
        if (active) await KeepAwake.activateKeepAwakeAsync("teleprompter_monitor");
      } catch {
        // Non-fatal
      }
    })();
    return () => {
      active = false;
      void (async () => {
        try {
          const KeepAwake = await import("expo-keep-awake");
          KeepAwake.deactivateKeepAwake("teleprompter_monitor");
        } catch {
          // Non-fatal
        }
      })();
    };
  }, []);

  // Track rolling take duration in seconds
  useEffect(() => {
    if (!rolling) return;
    const t = setInterval(() => {
      setTakeElapsedSec((s) => s + 1);
    }, 1000);
    return () => clearInterval(t);
  }, [rolling]);

  // Countdown sequence (3... 2... 1... ROLL!)
  useEffect(() => {
    if (countdown === null) return;
    if (countdown <= 0) {
      setCountdown(null);
      setRolling(true);
      setFinishedTakeBanner(false);
      playStudioSfx("countdown_go", settings.soundEnabled && !settings.muteWhileRolling);
      void triggerHaptic(settings.hapticsEnabled);
      return;
    }
    playStudioSfx("countdown_tick", settings.soundEnabled);
    void triggerHaptic(settings.hapticsEnabled);
    const id = setTimeout(() => {
      setCountdown((c) => (c !== null ? c - 1 : null));
    }, 850);
    return () => clearTimeout(id);
  }, [countdown, settings.soundEnabled, settings.muteWhileRolling, settings.hapticsEnabled]);

  // Silky 60fps calibrated WPM requestAnimationFrame scroller
  const pxPerSec = useMemo(
    () =>
      computeScrollSpeedPxPerSec({
        wpm,
        fontSize,
        lineHeightMultiplier: settings.lineHeightMultiplier,
        viewportWidth: Math.min(winWidth, 560),
        marginHorizontal: settings.marginHorizontal
      }),
    [wpm, fontSize, settings.lineHeightMultiplier, winWidth, settings.marginHorizontal]
  );

  const pxPerSecRef = useRef(pxPerSec);
  pxPerSecRef.current = pxPerSec;

  useEffect(() => {
    if (!rolling) {
      if (rafRef.current !== null) cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
      lastFrameMsRef.current = null;
      return;
    }

    const tick = (nowMs: number) => {
      if (lastFrameMsRef.current === null) {
        lastFrameMsRef.current = nowMs;
      }
      const dtSec = Math.min(0.1, Math.max(0, (nowMs - lastFrameMsRef.current) / 1000));
      lastFrameMsRef.current = nowMs;

      const nextY = scrollYRef.current + pxPerSecRef.current * dtSec;
      if (nextY >= maxScrollYRef.current) {
        scrollYRef.current = maxScrollYRef.current;
        scrollRef.current?.scrollTo({ y: maxScrollYRef.current, animated: false });
        setScrollY(maxScrollYRef.current);
        setRolling(false);
        setFinishedTakeBanner(true);
        playStudioSfx("take_saved", settings.soundEnabled);
        return;
      }

      scrollYRef.current = nextY;
      scrollRef.current?.scrollTo({ y: nextY, animated: false });
      setScrollY(nextY);
      rafRef.current = requestAnimationFrame(tick);
    };

    rafRef.current = requestAnimationFrame(tick);
    return () => {
      if (rafRef.current !== null) cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
    };
  }, [rolling, settings.soundEnabled]);

  const handlePlayPause = useCallback(() => {
    if (countdown !== null) {
      setCountdown(null);
      playStudioSfx("transport_click", settings.soundEnabled);
      return;
    }
    if (rolling) {
      setRolling(false);
      playStudioSfx("transport_click", settings.soundEnabled);
      void triggerHaptic(settings.hapticsEnabled);
      return;
    }
    // If already at end, rewind cleanly before starting
    if (scrollYRef.current >= maxScrollYRef.current - 6) {
      scrollYRef.current = 0;
      setScrollY(0);
      scrollRef.current?.scrollTo({ y: 0, animated: false });
      setTakeElapsedSec(0);
    }
    setFinishedTakeBanner(false);
    if (settings.countdownSec > 0 && scrollYRef.current < 16) {
      setCountdown(settings.countdownSec);
    } else {
      setRolling(true);
      playStudioSfx("transport_click", settings.soundEnabled && !settings.muteWhileRolling);
    }
    void triggerHaptic(settings.hapticsEnabled);
  }, [countdown, rolling, settings.countdownSec, settings.soundEnabled, settings.muteWhileRolling, settings.hapticsEnabled]);

  const handleRewind = useCallback(() => {
    setRolling(false);
    setCountdown(null);
    setFinishedTakeBanner(false);
    setTakeElapsedSec(0);
    scrollYRef.current = 0;
    setScrollY(0);
    scrollRef.current?.scrollTo({ y: 0, animated: true });
    playStudioSfx("transport_click", settings.soundEnabled);
    void triggerHaptic(settings.hapticsEnabled);
  }, [settings.soundEnabled, settings.hapticsEnabled]);

  const handleToggleMirrorH = useCallback(() => {
    setMirrorX((prev) => {
      const next = !prev;
      onUpdateSettings({ mirrorX: next });
      return next;
    });
    playStudioSfx("mirror_flip", sfxPlayable);
    void triggerHaptic(settings.hapticsEnabled);
  }, [onUpdateSettings, sfxPlayable, settings.hapticsEnabled]);

  const handleToggleMirrorV = useCallback(() => {
    setMirrorY((prev) => {
      const next = !prev;
      onUpdateSettings({ mirrorY: next });
      return next;
    });
    playStudioSfx("mirror_flip", sfxPlayable);
    void triggerHaptic(settings.hapticsEnabled);
  }, [onUpdateSettings, sfxPlayable, settings.hapticsEnabled]);

  const handleToggleCamera = () => {
    playStudioSfx("tap", sfxPlayable);
    if (cameraOn) {
      setCameraOn(false);
      onUpdateSettings({ cameraOverlayEnabled: false });
      return;
    }
    if (cameraOverlayUnlocked || Platform.OS === "web") {
      setCameraOn(true);
      onUpdateSettings({ cameraOverlayEnabled: true });
      return;
    }
    setShowCamUnlockModal(true);
  };

  const handleRewardedCameraUnlock = async () => {
    setUnlockStatusMsg("Loading optional rewarded preview…");
    const res = await showRewardedCameraUnlockAd();
    if (res === "rewarded" || res === "offline_fallback") {
      playStudioSfx("take_saved", settings.soundEnabled);
      onUnlockCameraOverlay();
      setCameraOn(true);
      onUpdateSettings({ cameraOverlayEnabled: true });
      setUnlockStatusMsg(
        res === "rewarded"
          ? "Front-Camera Overlay unlocked for 24 hours!"
          : "Offline courtesy unlock enabled for Front-Camera Overlay!"
      );
      setTimeout(() => {
        setShowCamUnlockModal(false);
        setUnlockStatusMsg(null);
      }, 900);
    } else {
      setUnlockStatusMsg("Video dismissed before completion.");
    }
  };

  const handleLogTakeAndExit = async () => {
    setRolling(false);
    setCountdown(null);
    playStudioSfx("take_saved", settings.soundEnabled);
    onTakeLogged(Math.max(1, takeElapsedSec || totalEstSec), wpm, mirrorX || mirrorY);
    if (!nextQueuedTitle) {
      await tryShowPostTakeInterstitial();
      onExit();
    }
  };

  // Bluetooth Pedal / External Keyboard Shortcuts on Web
  useEffect(() => {
    if (Platform.OS !== "web" || typeof window === "undefined") return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.code === "Space") {
        e.preventDefault();
        handlePlayPause();
      } else if (e.code === "ArrowUp") {
        e.preventDefault();
        setWpm((v) => Math.min(240, v + 10));
        playStudioSfx("speed_tick", sfxPlayable);
      } else if (e.code === "ArrowDown") {
        e.preventDefault();
        setWpm((v) => Math.max(60, v - 10));
        playStudioSfx("speed_tick", sfxPlayable);
      } else if (e.key.toLowerCase() === "r") {
        handleRewind();
      } else if (e.key.toLowerCase() === "m") {
        handleToggleMirrorH();
      } else if (e.code === "Escape") {
        onExit();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [handlePlayPause, handleRewind, handleToggleMirrorH, onExit, sfxPlayable]);

  const liveProg = computeLiveProgress(scrollY, maxScrollY, totalEstSec);
  const eyeLineTopPx = Math.round((viewportHeight * settings.eyeLinePct) / 100);
  const topLeadSpacer = Math.max(64, eyeLineTopPx - 14);
  const bottomTrailSpacer = Math.max(160, Math.round(viewportHeight * 0.65));

  const mirrorTransform = [
    ...(mirrorX ? [{ scaleX: -1 }] : []),
    ...(mirrorY ? [{ scaleY: -1 }] : [])
  ];

  return (
    <View style={[styles.root, { backgroundColor: palette.prompterBg }]}>
      {/* Optional Real Front-Camera Framing Preview Behind Transparent Script */}
      <CameraBackdrop
        enabled={cameraOn}
        dimOpacity={settings.cameraDimOpacity}
        palette={palette}
      />

      {/* Top Director Monitor HUD Bar */}
      <View style={[styles.topHud, { borderBottomColor: "rgba(255,255,255,0.12)" }]}>
        <Pressable
          onPress={() => {
            setRolling(false);
            playStudioSfx("tap", settings.soundEnabled);
            onExit();
          }}
          style={styles.hudExitBtn}
        >
          <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: "#F8FAFC" }}>
            ✕ Exit
          </Text>
        </Pressable>

        <View style={styles.hudCenter}>
          <View style={styles.statusRow}>
            <View
              style={[
                styles.liveDot,
                { backgroundColor: rolling ? palette.tallyRed : countdown !== null ? palette.tungsten : "#64748B" }
              ]}
            />
            <Text
              style={{
                fontFamily: STUDIO_FONTS.monoBold,
                fontSize: 10.5,
                letterSpacing: 1,
                color: rolling ? "#FCA5A5" : "#CBD5E1"
              }}
            >
              {rolling ? "ROLLING" : countdown !== null ? `CUE ${countdown}` : "STANDBY"}
            </Text>
            {(mirrorX || mirrorY) && (
              <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 10, color: palette.tungsten }}>
                · {mirrorX ? "MIR-H" : ""}{mirrorX && mirrorY ? "+" : ""}{mirrorY ? "MIR-V" : ""}
              </Text>
            )}
          </View>
          <Text numberOfLines={1} style={{ fontFamily: STUDIO_FONTS.sansMedium, fontSize: 11.5, color: "#94A3B8" }}>
            {script.title}
          </Text>
        </View>

        <View style={{ alignItems: "flex-end" }}>
          <Text style={{ fontFamily: STUDIO_FONTS.monoBold, fontSize: 13, color: palette.tungsten }}>
            -{formatTimecode(liveProg.remainingSec)}
          </Text>
          <Text style={{ fontFamily: STUDIO_FONTS.mono, fontSize: 10, color: "#94A3B8" }}>
            {liveProg.pct}% · {wpm} WPM
          </Text>
        </View>
      </View>

      {/* Progress Hairline */}
      <View style={{ width: "100%", height: 3, backgroundColor: "rgba(255,255,255,0.1)" }}>
        <View style={{ width: `${liveProg.pct}%`, height: "100%", backgroundColor: rolling ? palette.tallyRed : palette.tungsten }} />
      </View>

      {/* Main Scrolling Prompter Stage (Tap Anywhere to Play/Pause) */}
      <View
        style={styles.stageWrap}
        onLayout={(e) => setViewportHeight(e.nativeEvent.layout.height)}
      >
        {/* Customizable Lens Eye-Line Focus Band (Standard / Broadcast Chevrons / Director Gold Rail) */}
        <View
          pointerEvents="none"
          style={[
            styles.eyeLineBand,
            {
              top: eyeLineTopPx,
              borderColor:
                hudStyle === "broadcast_chevrons"
                  ? "rgba(56, 189, 248, 0.55)"
                  : hudStyle === "gold_director"
                    ? "rgba(250, 204, 21, 0.72)"
                    : "rgba(245, 158, 11, 0.34)",
              backgroundColor:
                hudStyle === "broadcast_chevrons"
                  ? "rgba(56, 189, 248, 0.08)"
                  : hudStyle === "gold_director"
                    ? "rgba(250, 204, 21, 0.11)"
                    : "rgba(245, 158, 11, 0.06)"
            }
          ]}
        >
          {hudStyle === "broadcast_chevrons" ? (
            <>
              <Text style={{ position: "absolute", left: 6, top: 14, color: "#38BDF8", fontWeight: "800", fontSize: 16 }}>
                ▶
              </Text>
              <Text style={{ position: "absolute", right: 6, top: 14, color: "#38BDF8", fontWeight: "800", fontSize: 16 }}>
                ◀
              </Text>
            </>
          ) : (
            <>
              <View
                style={[
                  styles.eyeArrowLeft,
                  { backgroundColor: hudStyle === "gold_director" ? "#FACC15" : palette.tungsten }
                ]}
              />
              <View
                style={[
                  styles.eyeArrowRight,
                  { backgroundColor: hudStyle === "gold_director" ? "#FACC15" : palette.tungsten }
                ]}
              />
            </>
          )}
        </View>

        {/* Scrollable Script Container (Mirrors cleanly for Beam-Splitter Glass Rigs) */}
        <View style={[styles.mirrorLayer, mirrorTransform.length > 0 ? { transform: mirrorTransform } : undefined]}>
          <ScrollView
            ref={scrollRef}
            scrollEventThrottle={16}
            showsVerticalScrollIndicator={false}
            onContentSizeChange={(_w, h) => setContentHeight(Math.max(1, h))}
            onScroll={(e) => {
              const y = e.nativeEvent.contentOffset.y;
              scrollYRef.current = y;
              if (!rolling) setScrollY(y);
            }}
            contentContainerStyle={{
              paddingTop: topLeadSpacer,
              paddingBottom: bottomTrailSpacer,
              paddingHorizontal: settings.marginHorizontal,
              maxWidth: 560,
              width: "100%",
              alignSelf: "center"
            }}
          >
            <Pressable onPress={handlePlayPause}>
              {lines.map((line, idx) => {
                if (line.kind === "blank") {
                  return <View key={idx} style={{ height: Math.round(fontSize * 0.55) }} />;
                }
                if (line.kind === "heading") {
                  return (
                    <Text
                      key={idx}
                      style={{
                        fontFamily: STUDIO_FONTS.display,
                        fontSize: Math.max(16, Math.round(fontSize * 0.62)),
                        lineHeight: Math.round(fontSize * 0.85),
                        color: palette.prompterHeading,
                        letterSpacing: 1.2,
                        marginTop: 10,
                        marginBottom: 8
                      }}
                    >
                      {line.displayText}
                    </Text>
                  );
                }
                if (line.kind === "cue") {
                  return (
                    <View
                      key={idx}
                      style={[
                        styles.inlineCuePill,
                        { backgroundColor: "rgba(245, 158, 11, 0.18)" }
                      ]}
                    >
                      <Text
                        style={{
                          fontFamily: STUDIO_FONTS.monoBold,
                          fontSize: Math.max(13, Math.round(fontSize * 0.44)),
                          color: "#FDE68A",
                          letterSpacing: 0.8
                        }}
                      >
                        ★ {line.displayText}
                      </Text>
                    </View>
                  );
                }
                return (
                  <Text
                    key={idx}
                    style={{
                      fontFamily: STUDIO_FONTS.sansSemi,
                      fontSize,
                      lineHeight: Math.round(fontSize * settings.lineHeightMultiplier),
                      color: palette.prompterText,
                      marginBottom: Math.round(fontSize * 0.35)
                    }}
                  >
                    {line.displayText}
                  </Text>
                );
              })}
            </Pressable>
          </ScrollView>
        </View>

        {/* 3-2-1 SMPTE Countdown Overlay */}
        {countdown !== null && (
          <View pointerEvents="none" style={styles.countdownOverlay}>
            <View style={[styles.countdownRing, { borderColor: palette.tungsten }]}>
              <Text style={[styles.countdownNum, { color: palette.tungsten }]}>{countdown}</Text>
              <Text style={styles.countdownSub}>EYES ON LENS</Text>
            </View>
          </View>
        )}

        {/* Take Complete Clapboard Strip */}
        {finishedTakeBanner && (
          <View style={[styles.finishedBanner, { backgroundColor: "#141821" }]}>
            <View style={{ flexDirection: "row", alignItems: "center", gap: 8 }}>
              <ClapperIcon color="#4ADE80" size={18} />
              <Text style={{ fontFamily: STUDIO_FONTS.displaySemi, fontSize: 15, color: "#FFFFFF" }}>
                End of Script · Take Ready ({formatTimecode(takeElapsedSec || totalEstSec)})
              </Text>
            </View>
            <View style={{ flexDirection: "row", gap: 8, marginTop: 10 }}>
              <Pressable
                onPress={handleRewind}
                style={[styles.finishBtn, { backgroundColor: "#242B3A" }]}
              >
                <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: "#F8FAFC" }}>
                  ↺ Rewind Take
                </Text>
              </Pressable>
              <Pressable
                onPress={handleLogTakeAndExit}
                style={[styles.finishBtn, { backgroundColor: "#F59E0B" }]}
              >
                <Text numberOfLines={1} style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: "#090702" }}>
                  {nextQueuedTitle ? `✓ Next: ${nextQueuedTitle} →` : "✓ Log Take & Done"}
                </Text>
              </Pressable>
            </View>
          </View>
        )}
      </View>

      {/* Machined Bottom Studio Transport Dock (ZERO Ads During Filming!) */}
      <View style={[styles.transportDock, { backgroundColor: "#0E1118", borderTopColor: "rgba(255,255,255,0.14)" }]}>
        <View style={styles.dockInner}>
          {/* Row 1: Precision Speed, Font & Hardware Rig Controls */}
          <View style={styles.tuningRow}>
            {/* WPM Stepper */}
            <View style={styles.stepperGroup}>
              <Pressable
                onPress={() => {
                  playStudioSfx("speed_tick", sfxPlayable);
                  setWpm((v) => {
                    const nxt = Math.max(60, v - 10);
                    onUpdateSettings({ defaultWpm: nxt });
                    return nxt;
                  });
                }}
                style={styles.stepBtn}
              >
                <Text style={styles.stepBtnTxt}>-</Text>
              </Pressable>
              <View style={{ alignItems: "center", minWidth: 46 }}>
                <Text style={styles.stepVal}>{wpm}</Text>
                <Text style={styles.stepLbl}>WPM</Text>
              </View>
              <Pressable
                onPress={() => {
                  playStudioSfx("speed_tick", sfxPlayable);
                  setWpm((v) => {
                    const nxt = Math.min(240, v + 10);
                    onUpdateSettings({ defaultWpm: nxt });
                    return nxt;
                  });
                }}
                style={styles.stepBtn}
              >
                <Text style={styles.stepBtnTxt}>+</Text>
              </Pressable>
            </View>

            {/* Font Size Stepper */}
            <View style={styles.stepperGroup}>
              <Pressable
                onPress={() => {
                  playStudioSfx("speed_tick", sfxPlayable);
                  setFontSize((v) => {
                    const nxt = Math.max(22, v - 3);
                    onUpdateSettings({ fontSize: nxt });
                    return nxt;
                  });
                }}
                style={styles.stepBtn}
              >
                <Text style={styles.stepBtnTxt}>A-</Text>
              </Pressable>
              <View style={{ alignItems: "center", minWidth: 32 }}>
                <Text style={styles.stepVal}>{fontSize}</Text>
                <Text style={styles.stepLbl}>PT</Text>
              </View>
              <Pressable
                onPress={() => {
                  playStudioSfx("speed_tick", sfxPlayable);
                  setFontSize((v) => {
                    const nxt = Math.min(60, v + 3);
                    onUpdateSettings({ fontSize: nxt });
                    return nxt;
                  });
                }}
                style={styles.stepBtn}
              >
                <Text style={styles.stepBtnTxt}>A+</Text>
              </Pressable>
            </View>

            {/* Rig Mirror H / V & Front Camera Preview */}
            <Pressable
              onPress={handleToggleMirrorH}
              style={[
                styles.rigKey,
                mirrorX && { backgroundColor: palette.tungsten, borderColor: palette.tungsten }
              ]}
            >
              <MirrorHIcon color={mirrorX ? palette.onTungsten : "#E2E8F0"} size={16} />
            </Pressable>

            <Pressable
              onPress={handleToggleMirrorV}
              style={[
                styles.rigKey,
                mirrorY && { backgroundColor: palette.tungsten, borderColor: palette.tungsten }
              ]}
            >
              <MirrorVIcon color={mirrorY ? palette.onTungsten : "#E2E8F0"} size={16} />
            </Pressable>

            <Pressable
              onPress={handleToggleCamera}
              style={[
                styles.rigKey,
                cameraOn && { backgroundColor: palette.tallyRed, borderColor: palette.tallyRed }
              ]}
            >
              <CameraLensIcon color={cameraOn ? "#FFFFFF" : "#E2E8F0"} size={16} />
            </Pressable>
          </View>

          {/* Row 2: Main Hardware Transport Switches */}
          <View style={styles.mainTransportRow}>
            <Pressable onPress={handleRewind} style={styles.rewindBtn}>
              <RewindIcon color="#F8FAFC" size={16} />
              <Text style={styles.transportSubTxt}>Rewind</Text>
            </Pressable>

            <Pressable
              onPress={handlePlayPause}
              style={[
                styles.playMainBtn,
                { backgroundColor: rolling ? palette.tallyRed : palette.tungsten }
              ]}
            >
              {rolling ? (
                <PauseIcon color="#FFFFFF" size={18} />
              ) : (
                <PlayIcon color={palette.onTungsten} size={18} />
              )}
              <Text
                style={{
                  fontFamily: STUDIO_FONTS.display,
                  fontSize: 15.5,
                  letterSpacing: 0.6,
                  color: rolling ? "#FFFFFF" : palette.onTungsten
                }}
              >
                {rolling ? "PAUSE" : countdown !== null ? "CANCEL" : "ROLL"}
              </Text>
            </Pressable>

            <Pressable onPress={handleLogTakeAndExit} style={styles.logTakeBtn}>
              <ClapperIcon color="#4ADE80" size={16} />
              <Text style={[styles.transportSubTxt, { color: "#4ADE80" }]}>Log Take</Text>
            </Pressable>
          </View>
        </View>
      </View>

      {/* Optional Rewarded Video Unlock Modal for Front-Camera Overlay */}
      <Modal visible={showCamUnlockModal} transparent animationType="fade">
        <View style={styles.modalBackdrop}>
          <View style={[styles.modalCard, { backgroundColor: palette.surface }]}>
            <Text style={[styles.modalTag, { color: palette.tungsten }]}>CAMERA FRAMING OVERLAY</Text>
            <Text style={[styles.modalTitle, { color: palette.ink }]}>Preview Yourself Behind Script</Text>
            <Text style={[styles.modalSub, { color: palette.inkMuted }]}>
              Unlock live front-camera framing with Rule-of-Thirds guides behind your transparent script for 24 hours via 1 short optional video.
            </Text>
            {unlockStatusMsg && (
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, fontSize: 12.5, color: palette.success, marginBottom: 12, textAlign: "center" }}>
                {unlockStatusMsg}
              </Text>
            )}
            <Pressable
              onPress={handleRewardedCameraUnlock}
              style={[styles.modalPrimaryBtn, { backgroundColor: palette.accent }]}
            >
              <Text style={{ fontFamily: STUDIO_FONTS.sansBold, fontSize: 14, color: palette.onAccent }}>
                ▶ Watch 1 Short Video → Unlock 24h
              </Text>
            </Pressable>
            <Pressable onPress={() => setShowCamUnlockModal(false)} style={{ paddingVertical: 11 }}>
              <Text style={{ fontFamily: STUDIO_FONTS.sansSemi, color: palette.inkMuted }}>Not Now</Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1 },
  topHud: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingHorizontal: 12,
    paddingVertical: 10,
    backgroundColor: "rgba(9, 11, 16, 0.92)",
    borderBottomWidth: 1,
    gap: 8,
    zIndex: 10
  },
  hudExitBtn: {
    backgroundColor: "#1E2534",
    borderWidth: 1,
    borderColor: "#475569",
    borderRadius: 8,
    paddingHorizontal: 11,
    paddingVertical: 7
  },
  hudCenter: { flex: 1, minWidth: 0, alignItems: "center" },
  statusRow: { flexDirection: "row", alignItems: "center", gap: 6 },
  liveDot: { width: 7, height: 7, borderRadius: 99 },
  stageWrap: { flex: 1, position: "relative", overflow: "hidden" },
  mirrorLayer: { flex: 1 },
  eyeLineBand: {
    position: "absolute",
    left: 0,
    right: 0,
    height: 54,
    borderTopWidth: 1,
    borderBottomWidth: 1,
    zIndex: 4,
    justifyContent: "center"
  },
  eyeArrowLeft: {
    position: "absolute",
    left: 0,
    width: 7,
    height: 22,
    borderTopRightRadius: 4,
    borderBottomRightRadius: 4
  },
  eyeArrowRight: {
    position: "absolute",
    right: 0,
    width: 7,
    height: 22,
    borderTopLeftRadius: 4,
    borderBottomLeftRadius: 4
  },
  inlineCuePill: {
    alignSelf: "flex-start",
    borderWidth: 1.2,
    borderRadius: 8,
    paddingHorizontal: 10,
    paddingVertical: 5,
    marginVertical: 8
  },
  countdownOverlay: {
    ...StyleSheet.absoluteFillObject,
    backgroundColor: "rgba(5, 7, 12, 0.72)",
    alignItems: "center",
    justifyContent: "center",
    zIndex: 20
  },
  countdownRing: {
    width: 156,
    height: 156,
    borderRadius: 999,
    borderWidth: 3,
    backgroundColor: "rgba(15, 19, 28, 0.92)",
    alignItems: "center",
    justifyContent: "center"
  },
  countdownNum: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 64, lineHeight: 72 },
  countdownSub: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 1.4, color: "#E2E8F0", marginTop: 2 },
  finishedBanner: {
    position: "absolute",
    left: 14,
    right: 14,
    bottom: 14,
    maxWidth: 440,
    alignSelf: "center",
    borderWidth: 1.8,
    borderRadius: 14,
    padding: 14,
    zIndex: 15
  },
  finishBtn: { flex: 1, borderRadius: 9, paddingVertical: 10, alignItems: "center" },
  transportDock: {
    borderTopWidth: 1,
    paddingHorizontal: 10,
    paddingTop: 10,
    paddingBottom: 14
  },
  dockInner: { width: "100%", maxWidth: 480, alignSelf: "center", gap: 9 },
  tuningRow: { flexDirection: "row", alignItems: "center", justifyContent: "space-between", gap: 6 },
  stepperGroup: {
    flexDirection: "row",
    alignItems: "center",
    backgroundColor: "#171D2A",
    borderWidth: 1,
    borderColor: "#2E3A4F",
    borderRadius: 9,
    padding: 3,
    gap: 3
  },
  stepBtn: {
    width: 28,
    height: 28,
    borderRadius: 6,
    backgroundColor: "#242E42",
    alignItems: "center",
    justifyContent: "center"
  },
  stepBtnTxt: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 12, color: "#F8FAFC" },
  stepVal: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 12.5, color: "#F8FAFC" },
  stepLbl: { fontFamily: STUDIO_FONTS.mono, fontSize: 8.5, color: "#94A3B8" },
  rigKey: {
    width: 36,
    height: 36,
    borderRadius: 9,
    backgroundColor: "#171D2A",
    borderWidth: 1.2,
    borderColor: "#334155",
    alignItems: "center",
    justifyContent: "center"
  },
  mainTransportRow: { flexDirection: "row", gap: 8 },
  rewindBtn: {
    flex: 1,
    flexDirection: "row",
    gap: 6,
    backgroundColor: "#1B2232",
    borderWidth: 1.2,
    borderColor: "#3B4A66",
    borderRadius: 11,
    paddingVertical: 12,
    alignItems: "center",
    justifyContent: "center"
  },
  playMainBtn: {
    flex: 1.7,
    flexDirection: "row",
    gap: 8,
    borderRadius: 11,
    paddingVertical: 12,
    alignItems: "center",
    justifyContent: "center"
  },
  logTakeBtn: {
    flex: 1,
    flexDirection: "row",
    gap: 6,
    backgroundColor: "#13241E",
    borderWidth: 1.2,
    borderColor: "#22C55E",
    borderRadius: 11,
    paddingVertical: 12,
    alignItems: "center",
    justifyContent: "center"
  },
  transportSubTxt: { fontFamily: STUDIO_FONTS.sansBold, fontSize: 12.5, color: "#F8FAFC" },
  modalBackdrop: {
    flex: 1,
    backgroundColor: "rgba(5, 7, 12, 0.78)",
    alignItems: "center",
    justifyContent: "center",
    padding: 20
  },
  modalCard: {
    width: "100%",
    maxWidth: 360,
    borderWidth: 1.8,
    borderRadius: 16,
    padding: 20,
    alignItems: "center"
  },
  modalTag: { fontFamily: STUDIO_FONTS.monoBold, fontSize: 10.5, letterSpacing: 1 },
  modalTitle: { fontFamily: STUDIO_FONTS.display, fontSize: 20, marginTop: 6, textAlign: "center" },
  modalSub: { fontFamily: STUDIO_FONTS.sans, fontSize: 13, textAlign: "center", marginVertical: 10, lineHeight: 19 },
  modalPrimaryBtn: { width: "100%", borderRadius: 10, paddingVertical: 13, alignItems: "center", marginTop: 4 }
});
