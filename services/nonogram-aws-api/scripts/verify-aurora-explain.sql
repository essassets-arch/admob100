-- =============================================================================
-- InkClash: Live Logic Duel — Aurora PostgreSQL 16 EXPLAIN (ANALYZE, BUFFERS)
-- ESS Manual 02 Gate 2 Verification Script
--
-- Usage (against provisioned AWS Aurora PostgreSQL 16 cluster):
--   psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f scripts/verify-aurora-explain.sql
--
-- Expected Outcomes on Production/Seeded Data (>= 10k profiles, >= 50k ledger rows):
--   1. Global ELO Leaderboard  -> Index Scan using player_profiles_elo_rating_user_id_idx
--   2. Country ELO Leaderboard -> Index Scan using player_profiles_country_code_elo_rating_idx
--   3. Global BSI Leaderboard  -> Index Scan using player_profiles_bsi_user_id_idx (migration) / player_profiles_brain_speed_index_user_id_idx
--   4. Wallet Idempotency Check-> Index Scan using wallet_ledger_user_id_idempotency_key_key
--   5. Wallet Currency Sum     -> Index Only / Index Scan using wallet_ledger_user_id_currency_created_at_idx
--   6. Daily UTC Claim Check   -> Index Scan using daily_reward_claims_user_id_utc_claim_date_key
--   7. Refresh Token Lookup    -> Index Scan using refresh_tokens_token_hash_key
-- =============================================================================

\echo '=== 0. Table Row Counts & Index Inventory ==='
SELECT
  relname AS table_name,
  n_live_tup AS live_rows,
  seq_scan,
  idx_scan
FROM pg_stat_user_tables
WHERE relname IN (
  'users', 'player_profiles', 'wallet_ledger', 'daily_reward_claims',
  'character_unlocks', 'saga_progress', 'matches', 'match_participants', 'refresh_tokens'
)
ORDER BY relname;

SELECT
  tablename,
  indexname,
  indexdef
FROM pg_indexes
WHERE schemaname = 'public'
  AND tablename IN ('player_profiles', 'wallet_ledger', 'daily_reward_claims', 'refresh_tokens')
ORDER BY tablename, indexname;

\echo ''
\echo '=== 1. Global ELO Leaderboard (Expected: Index Scan on elo_rating DESC, user_id) ==='
EXPLAIN (ANALYZE, BUFFERS)
SELECT p.user_id, p.display_name, p.country_code, p.player_level, p.elo_rating, p.brain_speed_index, p.equipped_char_id
FROM player_profiles p
INNER JOIN users u ON u.id = p.user_id
WHERE u.status = 'ACTIVE' AND u.deleted_at IS NULL
ORDER BY p.elo_rating DESC, p.user_id ASC
LIMIT 25 OFFSET 0;

\echo ''
\echo '=== 2. Country ELO Leaderboard (Expected: Index Scan on country_code, elo_rating DESC) ==='
EXPLAIN (ANALYZE, BUFFERS)
SELECT p.user_id, p.display_name, p.country_code, p.player_level, p.elo_rating, p.brain_speed_index, p.equipped_char_id
FROM player_profiles p
INNER JOIN users u ON u.id = p.user_id
WHERE u.status = 'ACTIVE' AND u.deleted_at IS NULL AND p.country_code = 'IN'
ORDER BY p.elo_rating DESC
LIMIT 25 OFFSET 0;

\echo ''
\echo '=== 3. Global Brain Speed Index (BSI) Leaderboard (Expected: Index Scan on brain_speed_index DESC, user_id) ==='
EXPLAIN (ANALYZE, BUFFERS)
SELECT p.user_id, p.display_name, p.country_code, p.player_level, p.elo_rating, p.brain_speed_index, p.equipped_char_id
FROM player_profiles p
INNER JOIN users u ON u.id = p.user_id
WHERE u.status = 'ACTIVE' AND u.deleted_at IS NULL
ORDER BY p.brain_speed_index DESC, p.user_id ASC
LIMIT 25 OFFSET 0;

\echo ''
\echo '=== 4. Append-Only Wallet Ledger Idempotency Lookup (Expected: Index Scan on user_id, idempotency_key) ==='
EXPLAIN (ANALYZE, BUFFERS)
SELECT id, currency, delta_amount, reason, created_at
FROM wallet_ledger
WHERE user_id = (SELECT id FROM users LIMIT 1)
  AND idempotency_key = 'hint_consume:probe-key-001';

\echo ''
\echo '=== 5. Wallet Currency Balance Aggregation (Expected: Index Scan on user_id, currency, created_at DESC) ==='
EXPLAIN (ANALYZE, BUFFERS)
SELECT COALESCE(SUM(delta_amount), 0) AS balance
FROM wallet_ledger
WHERE user_id = (SELECT id FROM users LIMIT 1)
  AND currency = 'hints';

\echo ''
\echo '=== 6. Daily Reward UTC Idempotency Check (Expected: Index Scan on user_id, utc_claim_date) ==='
EXPLAIN (ANALYZE, BUFFERS)
SELECT id, streak_day, doubled
FROM daily_reward_claims
WHERE user_id = (SELECT id FROM users LIMIT 1)
  AND utc_claim_date = TO_CHAR(NOW() AT TIME ZONE 'UTC', 'YYYY-MM-DD');

\echo ''
\echo '=== 7. Refresh Token SHA-256 Lookup (Expected: Unique Index Scan on token_hash) ==='
EXPLAIN (ANALYZE, BUFFERS)
SELECT id, user_id, family_id, expires_at, revoked_at, used_at
FROM refresh_tokens
WHERE token_hash = repeat('a', 64);
