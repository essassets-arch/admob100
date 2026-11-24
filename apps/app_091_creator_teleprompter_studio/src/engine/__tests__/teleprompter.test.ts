import { describe, expect, it } from "vitest";
import {
  computeLiveProgress,
  computeScrollSpeedPxPerSec,
  countDirectorCues,
  countSpokenWords,
  estimateDurationSec,
  formatShortDuration,
  formatTimecode,
  parseImportedTextFile,
  parseScriptLines,
  sumExplicitPauseSeconds
} from "../scriptMath";
import { createStarterScripts } from "../starterScripts";
import {
  createDefaultStudioProfile,
  estimateStudioBackupHealth,
  parseStudioBackup,
  serializeStudioBackup
} from "../../storage/teleprompterStorage.web";

describe("Creator Teleprompter Studio (#091) — Script Math, Cues & Vault Engine", () => {
  it("strips director cues & markdown headings from spoken word count while adding explicit [PAUSE Xs] seconds", () => {
    const sample = `
# OPENING HOOK
[SMILE]
One two three four five six seven eight nine ten.
[PAUSE 2s]
Eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen twenty.
[PAUSE 1.5s]
`;
    expect(countSpokenWords(sample)).toBe(20);
    expect(countDirectorCues(sample)).toBe(3);
    expect(sumExplicitPauseSeconds(sample)).toBe(3.5);
    // 20 words @ 120 WPM = 10s + 3.5s pause = 13.5 -> 14s
    expect(estimateDurationSec(sample, 120)).toBe(14);
    expect(formatTimecode(14)).toBe("00:14");
    expect(formatTimecode(3665)).toBe("1:01:05");
    expect(formatShortDuration(102)).toBe("1m 42s");
  });

  it("computes monotonic 60fps scroll velocity (px/s) across WPM, font size, and horizontal margins", () => {
    const slow = computeScrollSpeedPxPerSec({
      wpm: 100,
      fontSize: 32,
      lineHeightMultiplier: 1.45,
      viewportWidth: 390,
      marginHorizontal: 22
    });
    const fast = computeScrollSpeedPxPerSec({
      wpm: 180,
      fontSize: 32,
      lineHeightMultiplier: 1.45,
      viewportWidth: 390,
      marginHorizontal: 22
    });
    const largerFont = computeScrollSpeedPxPerSec({
      wpm: 140,
      fontSize: 48,
      lineHeightMultiplier: 1.45,
      viewportWidth: 390,
      marginHorizontal: 22
    });
    const smallerFont = computeScrollSpeedPxPerSec({
      wpm: 140,
      fontSize: 28,
      lineHeightMultiplier: 1.45,
      viewportWidth: 390,
      marginHorizontal: 22
    });

    expect(fast).toBeGreaterThan(slow * 1.6);
    expect(largerFont).toBeGreaterThan(smallerFont * 1.8);
  });

  it("parses all 6 starter creator scripts cleanly into headings, director cues, and spoken paragraphs", () => {
    const scripts = createStarterScripts();
    expect(scripts.length).toBe(6);
    const ids = new Set(scripts.map((s) => s.id));
    expect(ids.size).toBe(6);

    for (const s of scripts) {
      const words = countSpokenWords(s.body);
      const lines = parseScriptLines(s.body);
      expect(words).toBeGreaterThan(40);
      expect(lines.some((l) => l.kind === "speech")).toBe(true);
      expect(estimateDurationSec(s.body, s.targetWpm)).toBeGreaterThan(15);
    }
  });

  it("imports .md / .txt scripts cleanly and computes live scroll remaining timecode", () => {
    const imported = parseImportedTextFile("launch_keynote.md", "# Keynote Opening\n\nWelcome everyone to the stage.");
    expect(imported.title).toBe("Keynote Opening");
    expect(imported.body).toBe("Welcome everyone to the stage.");

    const txtImported = parseImportedTextFile("my-daily-reel.txt", "Hook in three seconds flat.");
    expect(txtImported.title).toBe("my daily reel");

    const prog = computeLiveProgress(500, 1000, 120);
    expect(prog.pct).toBe(50);
    expect(prog.remainingSec).toBe(60);
  });

  it("encrypts and restores the entire Studio Script Vault via .essbackup with passphrase", () => {
    const profile = createDefaultStudioProfile(1700000000000);
    profile.settings.mirrorX = true;
    profile.settings.defaultWpm = 165;
    profile.takesHistory.push({
      id: "take_1",
      scriptId: profile.scripts[0].id,
      scriptTitle: profile.scripts[0].title,
      durationSec: 64,
      wpmUsed: 165,
      mirrorRigUsed: true,
      recordedAt: new Date().toISOString()
    });

    const health = estimateStudioBackupHealth(profile);
    expect(health.androidAutoBackupSafe).toBe(true);

    const encrypted = serializeStudioBackup(profile, "studio-pass-2026");
    const restored = parseStudioBackup(encrypted, "studio-pass-2026");
    expect(restored.settings.mirrorX).toBe(true);
    expect(restored.settings.defaultWpm).toBe(165);
    expect(restored.scripts.length).toBe(profile.scripts.length);
    expect(restored.takesHistory[0].durationSec).toBe(64);
    expect(restored.retention.domainQueue.items.length).toBeGreaterThanOrEqual(2);
  });
});
