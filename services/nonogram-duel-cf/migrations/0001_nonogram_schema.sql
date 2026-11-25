-- Emperor Smart Solutions — #001 Nonogram Duel Studio: Live 1v1 + 20 Ink Masters
-- Isolated Cloudflare D1 (SQLite) Schema (100% separate from #011 Block Grid Zen)

CREATE TABLE IF NOT EXISTS users (
  id TEXT PRIMARY KEY,
  display_name TEXT NOT NULL DEFAULT 'Ink Master',
  equipped_character_id TEXT NOT NULL DEFAULT 'char_01_kitsune_hiro',
  equipped_skin_id TEXT NOT NULL DEFAULT 'tile_cobalt_ceramic',
  elo_rating INTEGER NOT NULL DEFAULT 1000,
  division_index INTEGER NOT NULL DEFAULT 1,
  win_streak INTEGER NOT NULL DEFAULT 0,
  best_win_streak INTEGER NOT NULL DEFAULT 0,
  xp INTEGER NOT NULL DEFAULT 0,
  total_wins INTEGER NOT NULL DEFAULT 0,
  total_matches INTEGER NOT NULL DEFAULT 0,
  created_at TEXT NOT NULL,
  last_seen_at TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS auth_identities (
  id TEXT PRIMARY KEY,
  user_id TEXT NOT NULL,
  provider TEXT NOT NULL CHECK (provider IN ('guest', 'google', 'apple')),
  provider_sub TEXT NOT NULL UNIQUE,
  secret_hash TEXT,
  linked_at TEXT NOT NULL,
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS wallets (
  user_id TEXT PRIMARY KEY,
  coins INTEGER NOT NULL DEFAULT 250,
  streak_freezes INTEGER NOT NULL DEFAULT 1,
  daily_cycle_day INTEGER NOT NULL DEFAULT 1,
  last_daily_claim_date TEXT NOT NULL DEFAULT '',
  daily_streak INTEGER NOT NULL DEFAULT 0,
  best_daily_streak INTEGER NOT NULL DEFAULT 0,
  season_xp INTEGER NOT NULL DEFAULT 0,
  season_tier_claimed INTEGER NOT NULL DEFAULT 0,
  updated_at TEXT NOT NULL,
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS user_characters (
  user_id TEXT NOT NULL,
  character_id TEXT NOT NULL,
  unlocked_via TEXT NOT NULL DEFAULT 'starter',
  unlocked_at TEXT NOT NULL,
  PRIMARY KEY (user_id, character_id),
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS user_skins (
  user_id TEXT NOT NULL,
  skin_id TEXT NOT NULL,
  trial_expires_at TEXT,
  unlocked_at TEXT NOT NULL,
  PRIMARY KEY (user_id, skin_id),
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS win_chest_slots (
  id TEXT PRIMARY KEY,
  user_id TEXT NOT NULL,
  slot_index INTEGER NOT NULL CHECK (slot_index BETWEEN 0 AND 3),
  rarity TEXT NOT NULL CHECK (rarity IN ('bronze', 'silver', 'gold', 'emperor')),
  status TEXT NOT NULL CHECK (status IN ('locked', 'unlocking', 'ready')),
  duration_sec INTEGER NOT NULL,
  unlock_ready_at TEXT,
  coins_min INTEGER NOT NULL,
  coins_max INTEGER NOT NULL,
  created_at TEXT NOT NULL,
  UNIQUE (user_id, slot_index),
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS nonogram_matches (
  id TEXT PRIMARY KEY,
  mode TEXT NOT NULL CHECK (mode IN ('duel_5x5', 'duel_10x10', 'friend_room')),
  board_size INTEGER NOT NULL DEFAULT 5,
  match_seed TEXT NOT NULL,
  player1_id TEXT NOT NULL,
  player2_id TEXT NOT NULL,
  is_ghost_opponent INTEGER NOT NULL DEFAULT 0,
  player1_progress_pct INTEGER NOT NULL DEFAULT 0,
  player2_progress_pct INTEGER NOT NULL DEFAULT 0,
  player1_score INTEGER NOT NULL DEFAULT 0,
  player2_score INTEGER NOT NULL DEFAULT 0,
  winner_id TEXT,
  p1_elo_delta INTEGER NOT NULL DEFAULT 0,
  p2_elo_delta INTEGER NOT NULL DEFAULT 0,
  finished_at TEXT NOT NULL,
  FOREIGN KEY (player1_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS nonogram_ghost_replays (
  id TEXT PRIMARY KEY,
  elo_bucket INTEGER NOT NULL,
  board_size INTEGER NOT NULL DEFAULT 5,
  match_seed TEXT NOT NULL,
  final_score INTEGER NOT NULL,
  final_progress_pct INTEGER NOT NULL DEFAULT 100,
  display_name TEXT NOT NULL,
  character_id TEXT NOT NULL,
  skin_id TEXT NOT NULL DEFAULT 'tile_kyoto_jade',
  timeline_json TEXT NOT NULL,
  created_at TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS solo_progress (
  user_id TEXT PRIMARY KEY,
  highest_saga_level INTEGER NOT NULL DEFAULT 1,
  completed_daily_dates_json TEXT NOT NULL DEFAULT '[]',
  last_sync_event_id TEXT NOT NULL DEFAULT '',
  updated_at TEXT NOT NULL,
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_nono_users_elo ON users(elo_rating DESC, total_wins DESC);
CREATE INDEX IF NOT EXISTS idx_nono_ghosts_elo ON nonogram_ghost_replays(board_size, elo_bucket, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_nono_matches_p1 ON nonogram_matches(player1_id, finished_at DESC);
CREATE INDEX IF NOT EXISTS idx_nono_chests_user ON win_chest_slots(user_id, slot_index);

-- Day-1 Seeded Baseline Nonogram Ghost Replays across 4 ELO tiers (both 5x5 Sprint & 10x10 Ranked)
INSERT OR IGNORE INTO nonogram_ghost_replays (id, elo_bucket, board_size, match_seed, final_score, final_progress_pct, display_name, character_id, skin_id, timeline_json, created_at)
VALUES
  (
    'nono_ghost_950_5',
    950,
    5,
    'nono-seed-alpha-950',
    680,
    92,
    'Mochi Hana',
    'char_02_mochi_tanuki',
    'tile_kyoto_jade',
    '[{"t":3,"progressPct":14,"score":80,"linesCleared":1,"attack":0},{"t":8,"progressPct":32,"score":190,"linesCleared":2,"attack":0},{"t":15,"progressPct":52,"score":340,"linesCleared":4,"attack":1},{"t":24,"progressPct":74,"score":510,"linesCleared":6,"attack":0},{"t":35,"progressPct":92,"score":680,"linesCleared":8,"attack":1}]',
    '2026-11-25T00:00:00.000Z'
  ),
  (
    'nono_ghost_1050_5',
    1050,
    5,
    'nono-seed-beta-1050',
    920,
    100,
    'Sakura Yuki',
    'char_08_sakura_yuki',
    'tile_cobalt_ceramic',
    '[{"t":2,"progressPct":20,"score":120,"linesCleared":1,"attack":0},{"t":6,"progressPct":44,"score":290,"linesCleared":3,"attack":1},{"t":12,"progressPct":68,"score":520,"linesCleared":5,"attack":1},{"t":19,"progressPct":88,"score":740,"linesCleared":7,"attack":0},{"t":26,"progressPct":100,"score":920,"linesCleared":10,"attack":1}]',
    '2026-11-25T00:00:00.000Z'
  ),
  (
    'nono_ghost_1250_10',
    1250,
    10,
    'nono-seed-gamma-1250',
    1480,
    96,
    'Tengu Raijin',
    'char_13_tengu_raijin',
    'tile_gold_kintsugi',
    '[{"t":4,"progressPct":12,"score":140,"linesCleared":1,"attack":0},{"t":12,"progressPct":28,"score":360,"linesCleared":3,"attack":1},{"t":24,"progressPct":48,"score":690,"linesCleared":6,"attack":1},{"t":38,"progressPct":68,"score":1020,"linesCleared":10,"attack":1},{"t":56,"progressPct":84,"score":1280,"linesCleared":14,"attack":1},{"t":76,"progressPct":96,"score":1480,"linesCleared":17,"attack":0}]',
    '2026-11-25T00:00:00.000Z'
  ),
  (
    'nono_ghost_1550_10',
    1550,
    10,
    'nono-seed-delta-1550',
    1940,
    100,
    'Emperor Ryu',
    'char_18_emperor_ryu',
    'tile_hinoki_wood',
    '[{"t":3,"progressPct":15,"score":190,"linesCleared":2,"attack":0},{"t":10,"progressPct":34,"score":480,"linesCleared":5,"attack":1},{"t":20,"progressPct":56,"score":890,"linesCleared":9,"attack":1},{"t":34,"progressPct":76,"score":1320,"linesCleared":13,"attack":1},{"t":48,"progressPct":91,"score":1650,"linesCleared":17,"attack":1},{"t":62,"progressPct":100,"score":1940,"linesCleared":20,"attack":1}]',
    '2026-11-25T00:00:00.000Z'
  );
