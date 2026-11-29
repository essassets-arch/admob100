/**
 * Carrom Clash (#021) — 100-Profile Female Club Fallback Bot Roster
 * Used seamlessly when live 1v1 / 2v2 matchmaking queue has no human opponent after 5s
 * and mirrored in Unity offline "vs AI Bot" matches.
 */

export interface FemaleBotPersona {
  id: string;
  displayName: string;
  cityClub: string;
  baseElo: number;
  equippedStrikerId: string;
  avatarTintHex: string;
  thinkMinMs: number;
  thinkMaxMs: number;
  aimJitterMicro: number;
  quickChatOnGoodShot: string;
  memeIdOnQueen: string;
}

const STRIKERS = [
  "striker_cobalt_comet",
  "striker_crimson_lotus",
  "striker_kyoto_jade",
  "striker_brass_dynasty",
  "striker_obsidian_gold",
  "striker_royal_sapphire",
] as const;

const CITIES = [
  "Mumbai Club",
  "Jaipur Haveli",
  "Delhi Pavilion",
  "Ahmedabad Heritage",
  "Pune Lounge",
  "Bengaluru Royal",
  "Hyderabad Nizams",
  "Surat Silk",
  "Kolkata Classic",
  "Dubai Majlis",
] as const;

const AVATAR_TINTS = [
  "#E11D48",
  "#9333EA",
  "#2563EB",
  "#059669",
  "#D97706",
  "#DB2777",
  "#0891B2",
  "#7C3AED",
] as const;

const QUICK_CHATS = [
  "Nice Shot!",
  "Well Played!",
  "Good Luck!",
  "Watch This!",
  "GG!",
  "Rematch?",
] as const;

const FEMALE_HANDLES_100: ReadonlyArray<string> = [
  "Ananya_Striker", "Diya_Mumbai", "Riya_Queen", "Priya_Jaipur", "Kavya_Crown",
  "Neha_Flick", "Aisha_Dubai", "Meera_Lotus", "Tara_Club", "Sanya_Ace",
  "Ishita_Pro", "Pooja_Classic", "Shreya_Gold", "Nandini_Bank", "Aditi_Spark",
  "Tanvi_Royal", "Simran_Strike", "Kriti_Cut", "Mansi_Jade", "Divya_Pearl",
  "Roshni_Vibe", "Sneha_Pocket", "Aarohi_Star", "Jhanvi_Silk", "Palak_Swift",
  "Komal_Smooth", "Sakshi_Shot", "Ritika_Glow", "Khushi_Play", "Bhavna_Master",
  "Payal_Charm", "Vidhi_Board", "Nidhi_Edge", "Swati_Aim", "Preeti_Grace",
  "Kajal_Shine", "Radhika_Rim", "Sonal_Glide", "Ritu_Spin", "Meghna_Flash",
  "Trisha_Wave", "Anjali_Pure", "Nikita_Pulse", "Suhani_Bliss", "Shruti_Zen",
  "Garima_Peak", "Prerna_Touch", "Alisha_Nova", "Zoya_Mirage", "Sana_Velvet",
  "Kiara_Dazzle", "Vanya_Crest", "Myra_Aura", "Navya_Frost", "Avni_Bloom",
  "Ira_Horizon", "Inaya_Breeze", "Sara_Orbit", "Noor_Amber", "Fatima_Ruby",
  "Riddhi_Lucky", "Siddhi_Win", "Prachi_Clean", "Juhi_Sweet", "Kiran_Ray",
  "Mahima_Pride", "Rupali_Fine", "Chitra_Art", "Sejal_Surat", "Hetvi_Gujju",
  "Mitali_Hero", "Foram_Joy", "Binal_Crisp", "Kinjal_Swift", "Dhara_Flow",
  "Pankti_Line", "Jinal_Spot", "Hetal_Gold", "Vaishali_Gem", "Manisha_Bold",
  "Elena_Rose", "Sofia_Crown", "Maya_Breeze", "Chloe_Ace", "Zara_Spark",
  "Layla_Moon", "Nadia_Silk", "Hana_Sakura", "Yuki_Maple", "Mina_Jade",
  "Amina_Pearl", "Farah_Star", "Lina_Prism", "Aarya_Elite", "Reva_Strike",
  "charvi_Club", "Veda_Royal", "Sia_Pocket", "Nisha_Night", "Tanya_Queen",
];

// Normalize any casing cleanly and construct the immutable 100-persona roster
export const BOT_FEMALE_ROSTER_100: ReadonlyArray<FemaleBotPersona> = FEMALE_HANDLES_100.map(
  (rawName, idx) => {
    const displayName = rawName.charAt(0).toUpperCase() + rawName.slice(1);
    const eloBand = 1050 + ((idx * 37) % 630); // Spread across 1050..1679 ELO
    return {
      id: `bot_f_${String(idx + 1).padStart(3, "0")}`,
      displayName,
      cityClub: CITIES[idx % CITIES.length],
      baseElo: eloBand,
      equippedStrikerId: STRIKERS[idx % STRIKERS.length],
      avatarTintHex: AVATAR_TINTS[idx % AVATAR_TINTS.length],
      thinkMinMs: 1350 + (idx % 5) * 160,
      thinkMaxMs: 2250 + (idx % 6) * 180,
      aimJitterMicro: 8_000 + (idx % 7) * 3_500,
      quickChatOnGoodShot: QUICK_CHATS[idx % QUICK_CHATS.length],
      memeIdOnQueen: idx % 2 === 0 ? "meme_rani_to_pappa_ni" : "meme_wah_ustad",
    };
  }
);

/**
 * Selects `count` distinct female fallback bots matched near `anchorElo` with randomized variety
 * and zero duplicate display names in the same room.
 */
export function pickFemaleBotsForMatch(
  count: number,
  anchorElo: number,
  excludeIds: ReadonlySet<string> = new Set()
): FemaleBotPersona[] {
  const safeCount = Math.max(0, Math.min(count, BOT_FEMALE_ROSTER_100.length));
  const candidates = BOT_FEMALE_ROSTER_100.filter((b) => !excludeIds.has(b.id));

  // Prefer bots within ±180 ELO of the player, falling back to full pool if needed
  const near = candidates.filter((b) => Math.abs(b.baseElo - anchorElo) <= 180);
  const pool = near.length >= safeCount ? [...near] : [...candidates];

  // Fisher-Yates partial shuffle for crisp non-repeating variety
  const chosen: FemaleBotPersona[] = [];
  for (let i = 0; i < safeCount && pool.length > 0; i++) {
    const pickIdx = Math.floor(Math.random() * pool.length);
    const [bot] = pool.splice(pickIdx, 1);
    chosen.push(bot);
  }
  return chosen;
}
