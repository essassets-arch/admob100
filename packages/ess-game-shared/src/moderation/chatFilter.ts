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
  // Devanagari & Gujarati native scripts
  "मादरचोद",
  "बहनचोद",
  "चूतिया",
  "भोसड़ी",
  "गांडू",
  "हरामी",
  "ભડવો",
  "ચોદુ",
  "ગાંડો",
];

const EMAIL_RE = /\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b/gi;
const UPI_RE = /\b[a-z0-9._-]{2,}@(okaxis|okhdfcbank|okicici|oksbi|ybl|paytm|ibl|axl|upi|airtel|apl|fbl|jupiteraxis|sbi|icici|hdfcbank|kotak|indus|barodampay|freecharge|okbizaxis|ptyes|ptaxis|pthdfc|ptsbi)\b/gi;
const PHONE_RE = /(?:\+?\d[\d\s\-().]{8,}\d)/g;
const SCAM_MESSAGING_URL_RE = /\b(?:https?:\/\/)?(?:wa\.me\/\S+|t\.me\/\S+|chat\.whatsapp\.com\/\S+|telegram\.me\/\S+|bit\.ly\/\S+|tinyurl\.com\/\S+|rb\.gy\/\S+)/gi;
const GENERIC_URL_RE = /\b(?:https?:\/\/\S+|www\.\S+|[a-z0-9-]{2,}\.(?:com|in|org|net|xyz|io|app|co|me|ly)\/\S*)/gi;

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

function testAndReplace(input: string, rx: RegExp, replacement: string): { matched: boolean; text: string } {
  rx.lastIndex = 0;
  if (!rx.test(input)) return { matched: false, text: input };
  rx.lastIndex = 0;
  return { matched: true, text: input.replace(rx, replacement) };
}

export interface ChatModerationOptions {
  /**
   * When true (default when `strict` is true), generic http/www URLs hard-block the message.
   * When false, generic URLs are redacted to `[link removed]` while UPI IDs & WhatsApp/Telegram scam links remain hard-blocked.
   */
  blockGenericUrls?: boolean;
}

export interface ChatModerationResult {
  allowed: boolean;
  sanitizedText: string;
  flaggedReasons: string[];
  blockedForScamOrSevere: boolean;
}

export function moderateMultiLangChat(
  raw: string,
  strict = true,
  options?: ChatModerationOptions,
): ChatModerationResult {
  const cleaned = raw.replace(/[\r\n\t]+/g, " ").trim().slice(0, 140);
  if (!cleaned) {
    return { allowed: false, sanitizedText: "", flaggedReasons: ["EMPTY_MESSAGE"], blockedForScamOrSevere: false };
  }

  const blockGenericUrls = options?.blockGenericUrls ?? strict;
  const reasons: string[] = [];
  let text = cleaned;

  // Block UPI IDs, WhatsApp/Telegram scam links, generic external links, emails, and phone numbers
  const upiRes = testAndReplace(text, UPI_RE, "[blocked]");
  if (upiRes.matched) {
    reasons.push("UPI_SCAM_BLOCKED");
    text = upiRes.text;
  }
  const scamLinkRes = testAndReplace(text, SCAM_MESSAGING_URL_RE, "[link removed]");
  if (scamLinkRes.matched) {
    reasons.push("SCAM_LINK_BLOCKED");
    text = scamLinkRes.text;
  }
  const genericUrlRes = testAndReplace(text, GENERIC_URL_RE, "[link removed]");
  if (genericUrlRes.matched) {
    reasons.push("EXTERNAL_LINK_BLOCKED");
    text = genericUrlRes.text;
  }
  const emailRes = testAndReplace(text, EMAIL_RE, "[private]");
  if (emailRes.matched) {
    reasons.push("EMAIL_PII_REDACTED");
    text = emailRes.text;
  }
  const phoneRes = testAndReplace(text, PHONE_RE, "[private]");
  if (phoneRes.matched) {
    reasons.push("PHONE_PII_REDACTED");
    text = phoneRes.text;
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

  if (
    reasons.includes("UPI_SCAM_BLOCKED") ||
    reasons.includes("SCAM_LINK_BLOCKED") ||
    (strict && blockGenericUrls && reasons.includes("EXTERNAL_LINK_BLOCKED"))
  ) {
    return {
      allowed: false,
      sanitizedText: "",
      flaggedReasons: reasons,
      blockedForScamOrSevere: true,
    };
  }

  const collapsedSanitized = normalizeForScan(text);
  for (const term of PROFANITY_TERMS) {
    const compact = term.replace(/\s+/g, "");
    const escaped = term.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
    const isAscii = /^[\x00-\x7F]+$/.test(term);
    // Word-boundary match for ASCII prevents false-positive masking inside clean words (e.g. "mishit")
    const rx = isAscii ? new RegExp(`\\b${escaped}\\b`, "gi") : new RegExp(escaped, "gi");
    if (rx.test(text)) {
      rx.lastIndex = 0;
      text = text.replace(rx, "***");
      if (!reasons.includes("PROFANITY_MASKED")) reasons.push("PROFANITY_MASKED");
    } else if (isAscii && compact.length >= 5 && collapsedSanitized.includes(compact)) {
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
