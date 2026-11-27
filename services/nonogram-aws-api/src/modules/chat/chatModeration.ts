const DEFAULT_BLOCKLIST = [
  "fuck",
  "shit",
  "bitch",
  "asshole",
  "bastard",
  "cunt",
  "dick",
  "slut",
  "whore",
  "nigger",
  "faggot",
  "retard",
  "kill yourself",
  "kys",
  "scam",
];

const EMAIL_RE = /\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b/gi;
const PHONE_RE = /(?:\+?\d[\d\s\-()]{8,}\d)/g;
const URL_RE = /\bhttps?:\/\/\S+|\bwww\.\S+/gi;

export interface ModerationOutcome {
  allowed: boolean;
  sanitizedText: string;
  flaggedReason?: string;
}

/**
 * Apple Guideline 1.2 & Google Play UGC-compliant chat sanitizer.
 * Masks profanity, strips raw PII (emails/phones/external URLs), and blocks severe abuse.
 */
export function moderateChatMessage(raw: string, strict = true): ModerationOutcome {
  const trimmed = raw.replace(/[\r\n\t]+/g, " ").trim().slice(0, 140);
  if (!trimmed) {
    return { allowed: false, sanitizedText: "", flaggedReason: "EMPTY_MESSAGE" };
  }

  let text = trimmed;
  let flaggedReason: string | undefined;

  if (EMAIL_RE.test(text) || PHONE_RE.test(text) || URL_RE.test(text)) {
    text = text.replace(EMAIL_RE, "[private]").replace(PHONE_RE, "[private]").replace(URL_RE, "[link removed]");
    flaggedReason = "PII_OR_LINK_REDACTED";
  }

  const lower = text.toLowerCase();
  for (const term of DEFAULT_BLOCKLIST) {
    if (lower.includes(term)) {
      if (strict && (term === "kill yourself" || term === "kys" || term === "nigger" || term === "faggot")) {
        return { allowed: false, sanitizedText: "", flaggedReason: "SEVERE_ABUSE_BLOCKED" };
      }
      const rx = new RegExp(term.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"), "gi");
      text = text.replace(rx, "***");
      flaggedReason = flaggedReason ?? "PROFANITY_MASKED";
    }
  }

  return { allowed: true, sanitizedText: text, flaggedReason };
}

export const SAFE_QUICK_CHAT_PRESETS = [
  "Good luck & fast clues!",
  "Anyone up for a 5x5 Room Race?",
  "Anyone up for a 10x10 Ranked Duel?",
  "GG! That speed was insane!",
  "Just unlocked a new 3D Ink Master!",
  "Rematch? First to solve wins!",
] as const;
