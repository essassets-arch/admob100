-- Emperor Smart Solutions — #011 Block Grid Zen: Live 1v1 Battle + Solo Saga
-- Cloudflare D1 (SQLite) Initial Production Schema

CREATE TABLE IF NOT EXISTS users (
  id TEXT PRIMARY KEY,
  display_name TEXT NOT NULL DEFAULT 'Zen Player',
  avatar_id TEXT NOT NULL DEFAULT 'crown',
  frame_id TEXT NOT NULL DEFAULT 'studio',
  equipped_skin_id TEXT NOT NULL DEFAULT 'hinoki_alabaster',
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
  coins INTEGER NOT NULL DEFAULT 120,
  gems INTEGER NOT NULL DEFAULT 0,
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

CREATE TABLE IF NOT EXISTS user_cosmetics (
  user_id TEXT NOT NULL,
  cosmetic_id TEXT NOT NULL,
  cosmetic_type TEXT NOT NULL CHECK (cosmetic_type IN ('tile_skin', 'avatar_ring', 'emote')),
  trial_expires_at TEXT,
  unlocked_at TEXT NOT NULL,
  PRIMARY KEY (user_id, cosmetic_id),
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

CREATE TABLE IF NOT EXISTS matches (
  id TEXT PRIMARY KEY,
  mode TEXT NOT NULL CHECK (mode IN ('duel_90s', 'friend_room')),
  match_seed TEXT NOT NULL,
  player1_id TEXT NOT NULL,
  player2_id TEXT NOT NULL,
  is_ghost_opponent INTEGER NOT NULL DEFAULT 0,
  player1_score INTEGER NOT NULL DEFAULT 0,
  player2_score INTEGER NOT NULL DEFAULT 0,
  winner_id TEXT,
  p1_elo_delta INTEGER NOT NULL DEFAULT 0,
  p2_elo_delta INTEGER NOT NULL DEFAULT 0,
  finished_at TEXT NOT NULL,
  FOREIGN KEY (player1_id) REFERENCES users(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS ghost_replays (
  id TEXT PRIMARY KEY,
  elo_bucket INTEGER NOT NULL,
  match_seed TEXT NOT NULL,
  final_score INTEGER NOT NULL,
  display_name TEXT NOT NULL,
  avatar_id TEXT NOT NULL,
  frame_id TEXT NOT NULL,
  skin_id TEXT NOT NULL DEFAULT 'kyoto_jade',
  timeline_json TEXT NOT NULL,
  created_at TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS solo_progress (
  user_id TEXT PRIMARY KEY,
  highest_saga_level INTEGER NOT NULL DEFAULT 1,
  infinite_best_score INTEGER NOT NULL DEFAULT 0,
  completed_daily_dates_json TEXT NOT NULL DEFAULT '[]',
  last_sync_event_id TEXT NOT NULL DEFAULT '',
  updated_at TEXT NOT NULL,
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

-- Indexes for fast global leaderboard, matchmaking ghost selection & history lookups
CREATE INDEX IF NOT EXISTS idx_users_elo_desc ON users(elo_rating DESC, total_wins DESC);
CREATE INDEX IF NOT EXISTS idx_ghost_replays_elo_bucket ON ghost_replays(elo_bucket, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_matches_player1 ON matches(player1_id, finished_at DESC);
CREATE INDEX IF NOT EXISTS idx_win_chests_user ON win_chest_slots(user_id, slot_index);

-- Day-1 Seeded Baseline Ghost Replays (guarantees instant <5s matchmaking from launch minute #1)
INSERT OR IGNORE INTO ghost_replays (id, elo_bucket, match_seed, final_score, display_name, avatar_id, frame_id, skin_id, timeline_json, created_at)
VALUES
  (
    'seed_ghost_950_a',
    950,
    'zen-seed-alpha-950',
    760,
    'Hana W.',
    'sparkle',
    'studio',
    'hinoki_alabaster',
    '[{"t":4,"score":24,"combo":0,"attack":0},{"t":10,"score":68,"combo":0,"attack":0},{"t":17,"score":152,"combo":1,"attack":0},{"t":25,"score":210,"combo":0,"attack":0},{"t":34,"score":318,"combo":1,"attack":0},{"t":45,"score":412,"combo":0,"attack":0},{"t":56,"score":528,"combo":1,"attack":0},{"t":68,"score":632,"combo":0,"attack":0},{"t":80,"score":760,"combo":1,"attack":0}]',
    '2026-11-24T00:00:00.000Z'
  ),
  (
    'seed_ghost_1050_a',
    1050,
    'zen-seed-beta-1050',
    1120,
    'Kenji T.',
    'sparkle',
    'jade',
    'kyoto_jade',
    '[{"t":3,"score":32,"combo":0,"attack":0},{"t":8,"score":96,"combo":1,"attack":0},{"t":15,"score":188,"combo":1,"attack":0},{"t":23,"score":344,"combo":2,"attack":1},{"t":33,"score":440,"combo":0,"attack":0},{"t":42,"score":592,"combo":1,"attack":0},{"t":53,"score":748,"combo":2,"attack":1},{"t":64,"score":896,"combo":1,"attack":0},{"t":75,"score":1012,"combo":0,"attack":0},{"t":86,"score":1120,"combo":1,"attack":0}]',
    '2026-11-24T00:00:00.000Z'
  ),
  (
    'seed_ghost_1250_a',
    1250,
    'zen-seed-gamma-1250',
    1540,
    'Maya R.',
    'crown',
    'emperor',
    'gold_kintsugi',
    '[{"t":3,"score":40,"combo":0,"attack":0},{"t":7,"score":124,"combo":1,"attack":0},{"t":13,"score":284,"combo":2,"attack":1},{"t":20,"score":428,"combo":1,"attack":0},{"t":28,"score":604,"combo":2,"attack":1},{"t":37,"score":760,"combo":1,"attack":0},{"t":46,"score":948,"combo":2,"attack":1},{"t":56,"score":1124,"combo":1,"attack":0},{"t":67,"score":1316,"combo":2,"attack":1},{"t":79,"score":1440,"combo":1,"attack":0},{"t":87,"score":1540,"combo":1,"attack":0}]',
    '2026-11-24T00:00:00.000Z'
  ),
  (
    'seed_ghost_1500_a',
    1500,
    'zen-seed-delta-1500',
    1980,
    'Lucas V.',
    'trophy',
    'cobalt',
    'obsidian_gem',
    '[{"t":2,"score":44,"combo":0,"attack":0},{"t":6,"score":164,"combo":1,"attack":0},{"t":12,"score":356,"combo":2,"attack":1},{"t":18,"score":548,"combo":2,"attack":1},{"t":26,"score":740,"combo":1,"attack":0},{"t":35,"score":984,"combo":3,"attack":2},{"t":45,"score":1196,"combo":1,"attack":0},{"t":55,"score":1420,"combo":2,"attack":1},{"t":66,"score":1652,"combo":2,"attack":1},{"t":77,"score":1828,"combo":1,"attack":0},{"t":86,"score":1980,"combo":2,"attack":1}]',
    '2026-11-24T00:00:00.000Z'
  );
