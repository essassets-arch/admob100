/**
 * Canonical single source of truth for Carrom Clash City Club arenas & entry/prize economics.
 * Mirrored 1:1 with Unity `CarromClashApp.CityClubs`.
 */
export interface ClubStakeDef {
  id: string;
  name: string;
  boardId: string;
  entryCoins: number;
  prizeCoins: number;
  unlockLevel: number;
}

export const CLUB_STAKES: readonly ClubStakeDef[] = [
  {
    id: "mumbai",
    name: "MUMBAI GYMKHANA",
    boardId: "board_hinoki_maple",
    entryCoins: 100,
    prizeCoins: 200,
    unlockLevel: 1,
  },
  {
    id: "jaipur",
    name: "JAIPUR HAVELI",
    boardId: "board_kyoto_bamboo",
    entryCoins: 500,
    prizeCoins: 1000,
    unlockLevel: 1,
  },
  {
    id: "kolkata",
    name: "KOLKATA PARLOUR",
    boardId: "board_kolkata_parlour",
    entryCoins: 1500,
    prizeCoins: 3000,
    unlockLevel: 1,
  },
  {
    id: "delhi",
    name: "DELHI DURBAR",
    boardId: "board_delhi_durbar",
    entryCoins: 5000,
    prizeCoins: 10000,
    unlockLevel: 3,
  },
  {
    id: "london",
    name: "LONDON CLUB",
    boardId: "board_porcelain_studio",
    entryCoins: 15000,
    prizeCoins: 30000,
    unlockLevel: 5,
  },
  {
    id: "dubai",
    name: "DUBAI MAJLIS",
    boardId: "board_dubai_majlis",
    entryCoins: 50000,
    prizeCoins: 100000,
    unlockLevel: 8,
  },
] as const;

export function getClubStakeById(clubId?: string): ClubStakeDef {
  if (!clubId) return CLUB_STAKES[0];
  const clean = clubId.trim().toLowerCase();
  return CLUB_STAKES.find((c) => c.id === clean) ?? CLUB_STAKES[0];
}

export function isKnownClubId(clubId: string): boolean {
  const clean = clubId.trim().toLowerCase();
  return CLUB_STAKES.some((c) => c.id === clean);
}

/**
 * Canonical throwable in-match gifts (deducted atomically from server wallet when coinCost > 0).
 */
export interface TableGiftDef {
  giftId: string;
  label: string;
  coinCost: number;
}

export const TABLE_GIFT_CATALOG: readonly TableGiftDef[] = [
  { giftId: "gift_masala_chai", label: "Cutting Chai", coinCost: 25 },
  { giftId: "gift_brass_salute", label: "Club Salute", coinCost: 50 },
  { giftId: "gift_royal_crown", label: "Royal Crown", coinCost: 100 },
  { giftId: "gift_cutting_chai", label: "Cutting Chai", coinCost: 25 },
  { giftId: "gift_chai", label: "Cutting Chai", coinCost: 0 },
  { giftId: "gift_rose", label: "Royal Rose", coinCost: 25 },
  { giftId: "gift_crown", label: "Brass Crown", coinCost: 50 },
  { giftId: "gift_confetti", label: "Club Salute", coinCost: 25 },
] as const;

export function getTableGiftById(giftId: string): TableGiftDef | undefined {
  return TABLE_GIFT_CATALOG.find((g) => g.giftId === giftId);
}

/**
 * Default studio-approved audio meme & SFX clip IDs (mirrored 1:1 with Unity EssSocialChatEngine).
 * Live-Ops overrides & kill-switch are checked dynamically via Platform Core sync.
 */
export const DEFAULT_APPROVED_AUDIO_CLIPS = new Set<string>([
  "meme_rani_to_pappa_ni",
  "meme_wah_ustad",
  "meme_striker_gayo",
  "meme_jordaar_shot",
  "meme_chai_lao",
  "meme_cover_pakku",
  "sfx_sniper_shot",
  "sfx_oops_foul",
  "sfx_clutch_queen",
  "sfx_royal_fanfare",
  "sfx_coin_rain",
  "sfx_powder_flex",
  "clip_guj_rani_pappa_01",
]);
