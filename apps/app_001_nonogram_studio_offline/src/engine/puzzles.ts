import { computeBoardClues } from "./solver";
import type { NonogramPuzzle, PackId } from "./types";

interface RawPuzzle {
  title: string;
  subtitle: string;
  pack: Exclude<PackId, "daily">;
  difficulty: 1 | 2 | 3 | 4 | 5;
  revealColor: string;
  rows: string[]; // '#' = ink, '.' = blank
}

const RAW_PUZZLES: RawPuzzle[] = [
  // =========================================================================
  // PACK 1: KYOTO 5x5 WARMUP (20 Handcrafted Iconic Pixel Artworks)
  // =========================================================================
  {
    title: "Temple Lantern",
    subtitle: "Stone Chōchin",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#D9482B",
    rows: [".###.", "#.#.#", "#####", ".#.#.", "#...#"]
  },
  {
    title: "Torii Gate",
    subtitle: "Shrine Entrance",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#C81E1E",
    rows: ["#####", ".#.#.", "#####", ".#.#.", ".#.#."]
  },
  {
    title: "Matcha Cup",
    subtitle: "Kyoto Tea Bowl",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#15803D",
    rows: [".#.#.", "#####", "#####", ".###.", "..#.."]
  },
  {
    title: "Origami Boat",
    subtitle: "Paper Craft",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#1D4E89",
    rows: ["..#..", ".###.", "#####", "#####", ".###."]
  },
  {
    title: "Sakura Petal",
    subtitle: "Spring Blossom",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#BE185D",
    rows: ["..#..", ".###.", "##.##", ".###.", "..#.."]
  },
  {
    title: "Mount Peak",
    subtitle: "Snowy Summit",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#1E3A8A",
    rows: ["..#..", ".###.", ".###.", "#####", "#####"]
  },
  {
    title: "Bamboo Stalk",
    subtitle: "Arashiyama Grove",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#166534",
    rows: [".####", "..###", "###..", "..#..", "#####"]
  },
  {
    title: "Temple Bell",
    subtitle: "Evening Bonshō",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#92400E",
    rows: ["..#..", ".###.", ".###.", "#####", "..#.."]
  },
  {
    title: "Crescent Moon",
    subtitle: "Night Sky",
    pack: "warmup_5",
    difficulty: 1,
    revealColor: "#4338CA",
    rows: [".###.", "##...", "##...", "##...", ".###."]
  },
  {
    title: "Folding Fan",
    subtitle: "Sensu Craft",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#B45309",
    rows: ["#####", "#####", ".###.", "..#..", "..#.."]
  },
  {
    title: "Star Crest",
    subtitle: "Kamon Emblem",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#1D4E89",
    rows: ["..#..", ".###.", "#####", ".###.", "..#.."]
  },
  {
    title: "Tea Kettle",
    subtitle: "Cast Iron Tetsubin",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#334155",
    rows: [".###.", "#...#", "#####", "#####", ".###."]
  },
  {
    title: "Wood Bridge",
    subtitle: "Garden Crossing",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#9A3412",
    rows: [".....", ".###.", "#####", "#...#", "#...#"]
  },
  {
    title: "Pine Bonsai",
    subtitle: "Courtyard Tray",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#15803D",
    rows: [".###.", "#####", "..#..", "..#..", ".###."]
  },
  {
    title: "Lucky Cat",
    subtitle: "Maneki-Neko",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#D97706",
    rows: ["#...#", "#####", "#.#.#", "#####", ".###."]
  },
  {
    title: "Rising Sun",
    subtitle: "Dawn Horizon",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#DC2626",
    rows: ["#.#.#", ".###.", "#####", "#####", "....."]
  },
  {
    title: "Stone Pagoda",
    subtitle: "Garden Tower",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#475569",
    rows: ["..#..", "#####", ".###.", "#####", ".###."]
  },
  {
    title: "Ink Brush",
    subtitle: "Calligraphy Fude",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#161614",
    rows: ["...##", "..###", ".####", "####.", "###.."]
  },
  {
    title: "Paper Scroll",
    subtitle: "Handwritten Note",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#0F766E",
    rows: ["#####", "#...#", "#####", "#...#", "#####"]
  },
  {
    title: "Koi Ripple",
    subtitle: "Garden Pond",
    pack: "warmup_5",
    difficulty: 2,
    revealColor: "#0369A1",
    rows: [".###.", "#####", "##.##", "#####", ".###."]
  },

  // =========================================================================
  // PACK 2: CLASSIC 10x10 EDITIONS (20 Handcrafted Iconic Artworks)
  // =========================================================================
  {
    title: "Grand Torii",
    subtitle: "Fushimi Inari",
    pack: "classic_10",
    difficulty: 2,
    revealColor: "#C81E1E",
    rows: [
      "##########",
      ".########.",
      "..##..##..",
      "##########",
      "..##..##..",
      "..##..##..",
      "..##..##..",
      "..##..##..",
      "..##..##..",
      ".###..###."
    ]
  },
  {
    title: "Mount Fuji",
    subtitle: "Dawn Over Hakone",
    pack: "classic_10",
    difficulty: 2,
    revealColor: "#1D4E89",
    rows: [
      "....##....",
      "...####...",
      "..##..##..",
      "..######..",
      ".########.",
      ".########.",
      "##########",
      "##########",
      "##########",
      "##########"
    ]
  },
  {
    title: "Ramen Bowl",
    subtitle: "Steaming Broth",
    pack: "classic_10",
    difficulty: 2,
    revealColor: "#B45309",
    rows: [
      "..#..#..#.",
      "...#..#...",
      "..#..#..#.",
      "..........",
      "##########",
      "##########",
      ".########.",
      "..######..",
      "...####...",
      "..######.."
    ]
  },
  {
    title: "Stone Lantern",
    subtitle: "Tōrō Shrine Light",
    pack: "classic_10",
    difficulty: 2,
    revealColor: "#475569",
    rows: [
      "....##....",
      "..######..",
      "##########",
      "..##..##..",
      "..##..##..",
      ".########.",
      "...####...",
      "...####...",
      "..######..",
      ".########."
    ]
  },
  {
    title: "Paper Umbrella",
    subtitle: "Kyoto Wagasa",
    pack: "classic_10",
    difficulty: 2,
    revealColor: "#BE185D",
    rows: [
      "....##....",
      "..######..",
      ".########.",
      "##########",
      "##########",
      "....##....",
      "....##....",
      "....##....",
      "....##..#.",
      "....#####."
    ]
  },
  {
    title: "Kyoto Pagoda",
    subtitle: "Five-Story Roofs",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#9A3412",
    rows: [
      "....##....",
      "..######..",
      "...####...",
      ".########.",
      "...####...",
      "##########",
      "..######..",
      "##########",
      "..######..",
      ".########."
    ]
  },
  {
    title: "Daruma Doll",
    subtitle: "Perseverance Charm",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#DC2626",
    rows: [
      "..######..",
      ".########.",
      "###....###",
      "##.#..#.##",
      "###....###",
      "##########",
      "##########",
      "##########",
      ".########.",
      "..######.."
    ]
  },
  {
    title: "Bonsai Pine",
    subtitle: "Zen Courtyard",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#15803D",
    rows: [
      "..######..",
      ".########.",
      "##########",
      ".########.",
      "....##....",
      "....##....",
      "...####...",
      ".########.",
      "..######..",
      "..######.."
    ]
  },
  {
    title: "Tea Ceremony",
    subtitle: "Matcha Whisk & Cup",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#166534",
    rows: [
      "...####...",
      "....##....",
      "..........",
      "##########",
      ".########.",
      ".#########",
      ".########.",
      "..######..",
      "...####...",
      ".########."
    ]
  },
  {
    title: "Samurai Kabuto",
    subtitle: "Crescent Helmet",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#1E293B",
    rows: [
      "##......##",
      "###.##.###",
      ".########.",
      "..######..",
      ".########.",
      "##########",
      "##########",
      "####..####",
      ".###..###.",
      "##......##"
    ]
  },
  {
    title: "Koi Pond",
    subtitle: "Swimming Goldfish",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#0284C7",
    rows: [
      "...####...",
      "..######..",
      ".########.",
      "###.######",
      "##########",
      ".########.",
      "..######..",
      "...####...",
      "..##..##..",
      ".###..###."
    ]
  },
  {
    title: "Wind Chime",
    subtitle: "Summer Fūrin",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#0F766E",
    rows: [
      "....##....",
      "..######..",
      ".########.",
      ".########.",
      ".########.",
      "....##....",
      "...####...",
      "...####...",
      "...####...",
      "...####..."
    ]
  },
  {
    title: "Fox Mask",
    subtitle: "Kitsune Festival",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#EA580C",
    rows: [
      "##......##",
      "###....###",
      "##########",
      "##########",
      "##..##..##",
      "##########",
      ".########.",
      "..######..",
      "...####...",
      "....##...."
    ]
  },
  {
    title: "Crescent Crest",
    subtitle: "Moon & Stars",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#3730A3",
    rows: [
      "...#####..",
      ".#######..",
      "#####.....",
      "####...#..",
      "####..###.",
      "####...#..",
      "####......",
      "#####.....",
      ".#######..",
      "...#####.."
    ]
  },
  {
    title: "Origami Crane",
    subtitle: "Folded Wings",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#0369A1",
    rows: [
      "........##",
      ".......###",
      "##....###.",
      "###..####.",
      ".########.",
      "..######..",
      "...####...",
      "..######..",
      ".###..###.",
      "##......##"
    ]
  },
  {
    title: "Tea House",
    subtitle: "Chashitsu Roof",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#78350F",
    rows: [
      "....##....",
      "..######..",
      ".########.",
      "##########",
      ".########.",
      ".##.##.##.",
      ".##.##.##.",
      ".########.",
      ".##....##.",
      "##########"
    ]
  },
  {
    title: "Golden Bell",
    subtitle: "Shrine Suzu",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#D97706",
    rows: [
      "...####...",
      "..######..",
      ".########.",
      "##########",
      "####..####",
      "##########",
      "##########",
      ".########.",
      "..######..",
      "....##...."
    ]
  },
  {
    title: "Zen Ripple",
    subtitle: "Raked Sand Circle",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#1D4E89",
    rows: [
      "..######..",
      ".########.",
      "###....###",
      "##.####.##",
      "##.####.##",
      "##.####.##",
      "##.####.##",
      "###....###",
      ".########.",
      "..######.."
    ]
  },
  {
    title: "Night Owl",
    subtitle: "Forest Watch",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#4338CA",
    rows: [
      "##......##",
      "##########",
      "##########",
      "##.#..#.##",
      "##########",
      ".########.",
      ".########.",
      "..######..",
      "..##..##..",
      ".###..###."
    ]
  },
  {
    title: "Ink Stamp",
    subtitle: "Hanko Artist Seal",
    pack: "classic_10",
    difficulty: 3,
    revealColor: "#C81E1E",
    rows: [
      "##########",
      "#........#",
      "#.######.#",
      "#.##..##.#",
      "#.######.#",
      "#...##...#",
      "#.######.#",
      "#...##...#",
      "#........#",
      "##########"
    ]
  },

  // =========================================================================
  // PACK 3: DEEP LOGIC 15x15 MASTERPIECES (10 Crisp Large Boards)
  // =========================================================================
  {
    title: "Great Torii Arch",
    subtitle: "Miyajima Sea Gate",
    pack: "deep_15",
    difficulty: 4,
    revealColor: "#C81E1E",
    rows: [
      "###############",
      ".#############.",
      "..###########..",
      "...##.....##...",
      "###############",
      ".#############.",
      "...##..#..##...",
      "...##..#..##...",
      "...##.....##...",
      "...##.....##...",
      "...##.....##...",
      "...##.....##...",
      "..####...####..",
      "..####...####..",
      "###############"
    ]
  },
  {
    title: "Fuji Sunrise",
    subtitle: "Thirty-Six Views",
    pack: "deep_15",
    difficulty: 4,
    revealColor: "#1D4E89",
    rows: [
      ".....#####.....",
      "....#######....",
      ".....#####.....",
      "...............",
      "......###......",
      ".....#####.....",
      "....##...##....",
      "...###...###...",
      "..###########..",
      ".#############.",
      ".#############.",
      "###############",
      "###############",
      "###############",
      "###############"
    ]
  },
  {
    title: "Five-Tier Pagoda",
    subtitle: "Kiyomizu Silhouette",
    pack: "deep_15",
    difficulty: 4,
    revealColor: "#9A3412",
    rows: [
      ".......#.......",
      "......###......",
      "....#######....",
      ".....#####.....",
      "...#########...",
      ".....#####.....",
      "..###########..",
      "....#######....",
      ".#############.",
      "....#######....",
      "###############",
      "...#########...",
      "...###...###...",
      "...###...###...",
      ".#############."
    ]
  },
  {
    title: "Imperial Lantern",
    subtitle: "Festival Night",
    pack: "deep_15",
    difficulty: 4,
    revealColor: "#D9482B",
    rows: [
      ".....#####.....",
      "....#######....",
      "..###########..",
      ".#############.",
      ".#############.",
      "####..###..####",
      "####..###..####",
      "###############",
      "####..###..####",
      "####..###..####",
      ".#############.",
      ".#############.",
      "..###########..",
      "....#######....",
      ".....#####....."
    ]
  },
  {
    title: "Zen Pavilion",
    subtitle: "Kinkaku-ji Mirror",
    pack: "deep_15",
    difficulty: 4,
    revealColor: "#B45309",
    rows: [
      "......###......",
      "....#######....",
      "..###########..",
      "###############",
      "...#########...",
      "...##.###.##...",
      "...##.###.##...",
      "..###########..",
      "###############",
      "..###########..",
      "..###..#..###..",
      "..###..#..###..",
      ".#############.",
      "###############",
      "###############"
    ]
  },
  {
    title: "Kamon Lotus",
    subtitle: "Kyoto Family Crest",
    pack: "deep_15",
    difficulty: 4,
    revealColor: "#0F766E",
    rows: [
      "....#######....",
      "..###########..",
      ".####.....####.",
      "####.#####.####",
      "###.#######.###",
      "###.#######.###",
      "###.###.###.###",
      "###############",
      "###.###.###.###",
      "###.#######.###",
      "###.#######.###",
      "####.#####.####",
      ".####.....####.",
      "..###########..",
      "....#######...."
    ]
  },
  {
    title: "Cast Iron Teapot",
    subtitle: "Artisan Tetsubin",
    pack: "deep_15",
    difficulty: 4,
    revealColor: "#334155",
    rows: [
      "....#######....",
      "...##.....##...",
      "..##.......##..",
      "..##..###..##..",
      "..###########..",
      ".#############.",
      "###############",
      "###############",
      "###############",
      "###############",
      ".#############.",
      ".#############.",
      "..###########..",
      "...#########...",
      "..###########.."
    ]
  },
  {
    title: "Bonsai Courtyard",
    subtitle: "Ancient Cedar",
    pack: "deep_15",
    difficulty: 5,
    revealColor: "#15803D",
    rows: [
      "....#######....",
      "..###########..",
      ".#############.",
      "###############",
      ".#############.",
      "..###########..",
      "......###......",
      "......###......",
      ".....#####.....",
      ".....#####.....",
      ".#############.",
      "..###########..",
      "..###########..",
      "...#########...",
      "..###########.."
    ]
  },
  {
    title: "Moon Gateway",
    subtitle: "Circular Garden Arch",
    pack: "deep_15",
    difficulty: 5,
    revealColor: "#1E3A8A",
    rows: [
      "###############",
      "#####.....#####",
      "###.........###",
      "##...........##",
      "##....###....##",
      "#....#####....#",
      "#....#####....#",
      "#....#####....#",
      "#.....###.....#",
      "##.....#.....##",
      "##....###....##",
      "###..#####..###",
      "#####.....#####",
      "###############",
      "###############"
    ]
  },
  {
    title: "Samurai Crest",
    subtitle: "Dual Crescent Seal",
    pack: "deep_15",
    difficulty: 5,
    revealColor: "#161614",
    rows: [
      "####.......####",
      "#####.....#####",
      ".#####.#.#####.",
      "..###########..",
      "...#########...",
      "..###########..",
      ".#############.",
      "###############",
      "###############",
      "###############",
      ".#############.",
      "..####...####..",
      "..####...####..",
      ".#####...#####.",
      "######...######"
    ]
  }
];

function parseRows(rows: string[]): number[][] {
  return rows.map((line) => [...line].map((ch) => (ch === "#" ? 1 : 0)));
}

export const CURATED_PUZZLES: NonogramPuzzle[] = RAW_PUZZLES.map((raw, idx) => {
  const solution = parseRows(raw.rows);
  const size = solution.length as 5 | 10 | 15;
  const { rowClues, colClues } = computeBoardClues(solution);
  return {
    id: `${raw.pack}_${String(idx + 1).padStart(3, "0")}`,
    number: idx + 1,
    title: raw.title,
    subtitle: raw.subtitle,
    pack: raw.pack,
    size,
    difficulty: raw.difficulty,
    revealColor: raw.revealColor,
    solution,
    rowClues,
    colClues
  };
});

export const PACK_METADATA: Array<{
  id: Exclude<PackId, "daily">;
  title: string;
  subtitle: string;
  gridLabel: string;
  accent: string;
}> = [
  {
    id: "warmup_5",
    title: "Kyoto 5×5 Warmup",
    subtitle: "Crisp 2-minute paper ink studies",
    gridLabel: "5×5",
    accent: "#1D4E89"
  },
  {
    id: "classic_10",
    title: "Classic 10×10 Editions",
    subtitle: "Balanced Nikoli-style deductive art",
    gridLabel: "10×10",
    accent: "#0F766E"
  },
  {
    id: "deep_15",
    title: "Deep Logic 15×15",
    subtitle: "Pure deduction masterpieces, zero guessing",
    gridLabel: "15×15",
    accent: "#9A3412"
  }
];

export function getPuzzlesByPack(pack: Exclude<PackId, "daily">): NonogramPuzzle[] {
  return CURATED_PUZZLES.filter((p) => p.pack === pack);
}

export function getPuzzleById(id: string): NonogramPuzzle | undefined {
  return CURATED_PUZZLES.find((p) => p.id === id);
}
