/**
 * Universal Multi-Language Profanity & Scam Filter for @ess/game-social-hud.
 * Covers English, Hindi, Gujarati, and Hinglish (including leetspeak & spaced evasion),
 * plus automatic blocking of phone numbers, UPI IDs, WhatsApp links, emails, and external URLs.
 */

const SEVERE_BLOCK_TERMS = [
  "kill yourself",
  "kys",
  "nigger",
  "faggot",
  "rape",
  "terrorist",
];

const PROFANITY_TERMS = [
  // English
  "fuck",
  "shit",
  "bitch",
  "asshole",
  "bastard",
  "cunt",
  "dick",
  "slut",
  "whore",
  "retard",
  // Hindi / Hinglish transliterations
  "madarchod",
  "behenchod",
  "bhenchod",
  "bhosdike",
  "bhosdi",
  "chutiya",
  "chutiye",
  "gandu",
  "harami",
  "kamina",
  "randi",
  "lauda",
  "lavda",
  "mc bc",
  // Gujarati transliterations
  "bhadwa",
  "bhadvo",
  "gando",
  "lodoo",
  "pikina",
  "ghochu",
  "chodu",
];

const EMAIL_RE = /\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b/gi;
const UPI_RE = /\b[a-z0-9._-]{2,}@(okaxis|okhdfcbank|okicici|oksbi|ybl|paytm|ibl|axl|upi|airtel|apl|fbl|jupiteraxis)\b/gi;
const PHONE_RE = /(?:\+?\d[\d\s\-().]{8,}\d)/g;
const URL_RE = /\b(?:https?:\/\/\S+|www\.\S+|wa\.me\/\S+|t\.me\/\S+|chat\.whatsapp\.com\/\S+)/gi;

function normalizeForScan(input: string): string {
  return input
    .toLowerCase()
    .replace(/[@4]/g, "a")
    .replace(/[3]/g, "e")
    .replace(/[1!|]/g, "i")
    .replace(/[0]/g, "o")
    .replace(/[$5]/g, "s")
    .replace(/[\s._\-*]+/g, "");
}

export interface ChatModerationResult {
  allowed: boolean;
  sanitizedText: string;
  flaggedReasons: string[];
  blockedForScamOrSevere: boolean;
}

export function moderateMultiLangChat(raw: string, strict = true): ChatModerationResult {
  const cleaned = raw.replace(/[\r\n\t]+/g, " ").trim().slice(0, 140);
  if (!cleaned) {
    return { allowed: false, sanitizedText: "", flaggedReasons: ["EMPTY_MESSAGE"], blockedForScamOrSevere: false };
  }

  const reasons: string[] = [];
  let text = cleaned;

  // Block UPI IDs, WhatsApp/external links, emails, and phone numbers immediately
  if (UPI_RE.test(text)) {
    reasons.push("UPI_SCAM_BLOCKED");
    text = text.replace(UPI_RE, "[blocked]");
  }
  if (URL_RE.test(text)) {
    reasons.push("EXTERNAL_LINK_BLOCKED");
    text = text.replace(URL_RE, "[link removed]");
  }
  if (EMAIL_RE.test(text)) {
    reasons.push("EMAIL_PII_REDACTED");
    text = text.replace(EMAIL_RE, "[private]");
  }
  if (PHONE_RE.test(text)) {
    reasons.push("PHONE_PII_REDACTED");
    text = text.replace(PHONE_RE, "[private]");
  }

  const collapsed = normalizeForScan(cleaned);
  for (const severe of SEVERE_BLOCK_TERMS) {
    const compact = severe.replace(/\s+/g, "");
    if (cleaned.toLowerCase().includes(severe) || collapsed.includes(compact)) {
      return {
        allowed: false,
        sanitizedText: "",
        flaggedReasons: [...reasons, "SEVERE_ABUSE_BLOCKED"],
        blockedForScamOrSevere: true,
      };
    }
  }

  if (strict && (reasons.includes("UPI_SCAM_BLOCKED") || reasons.includes("EXTERNAL_LINK_BLOCKED"))) {
    return {
      allowed: false,
      sanitizedText: "",
      flaggedReasons: reasons,
      blockedForScamOrSevere: true,
    };
  }

  for (const term of PROFANITY_TERMS) {
    const compact = term.replace(/\s+/g, "");
    const rx = new RegExp(term.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"), "gi");
    if (rx.test(text)) {
      text = text.replace(rx, "***");
      if (!reasons.includes("PROFANITY_MASKED")) reasons.push("PROFANITY_MASKED");
    } else if (compact.length >= 4 && collapsed.includes(compact)) {
      if (!reasons.includes("PROFANITY_OBFUSCATED_BLOCKED")) reasons.push("PROFANITY_OBFUSCATED_BLOCKED");
      return {
        allowed: false,
        sanitizedText: "",
        flaggedReasons: reasons,
        blockedForScamOrSevere: true,
      };
    }
  }

  return {
    allowed: true,
    sanitizedText: text,
    flaggedReasons: reasons,
    blockedForScamOrSevere: false,
  };
}
