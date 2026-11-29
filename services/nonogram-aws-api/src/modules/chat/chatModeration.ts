import { moderateMultiLangChat } from "@emperor/ess-game-shared";

export interface ModerationOutcome {
  allowed: boolean;
  sanitizedText: string;
  flaggedReason?: string;
}

/**
 * Apple Guideline 1.2 & Google Play UGC-compliant chat sanitizer.
 * Delegates to shared @emperor/ess-game-shared EN/HI/GU/Hinglish filter + UPI/scam blocker,
 * redacting generic URLs/emails/phone numbers while hard-blocking UPI scams, wa.me links, and severe abuse.
 */
export function moderateChatMessage(raw: string, strict = true): ModerationOutcome {
  const res = moderateMultiLangChat(raw, strict, { blockGenericUrls: false });
  return {
    allowed: res.allowed,
    sanitizedText: res.sanitizedText,
    flaggedReason: res.flaggedReasons[0],
  };
}

export const SAFE_QUICK_CHAT_PRESETS = [
  "Good luck & fast clues!",
  "Anyone up for a 5x5 Room Race?",
  "Anyone up for a 10x10 Ranked Duel?",
  "GG! That speed was insane!",
  "Just unlocked a new 3D Ink Master!",
  "Rematch? First to solve wins!",
] as const;
