-- InkClash: Live Logic Duel — Initial Normalized 3NF Aurora PostgreSQL Migration
-- ESS Manual 02 Compliant: Surrogate UUID PKs, Explicit FK Cascades, NOT NULL, UNIQUE, CHECK constraints, and Query-Aligned Indexes.
-- Rollback Strategy: Drop schema objects in reverse dependency order or restore pre-migration Aurora snapshot.

CREATE EXTENSION IF NOT EXISTS "pgcrypto";

CREATE TABLE "users" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "status" VARCHAR(24) NOT NULL DEFAULT 'ACTIVE',
    "role" VARCHAR(24) NOT NULL DEFAULT 'PLAYER',
    "created_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updated_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "deleted_at" TIMESTAMPTZ(6),
    CONSTRAINT "users_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "users_status_check" CHECK ("status" IN ('ACTIVE', 'SUSPENDED', 'DELETED')),
    CONSTRAINT "users_role_check" CHECK ("role" IN ('PLAYER', 'MODERATOR', 'ADMIN'))
);
CREATE INDEX "users_status_created_at_idx" ON "users"("status", "created_at" DESC);
CREATE INDEX "users_active_partial_idx" ON "users"("id") WHERE "deleted_at" IS NULL;

CREATE TABLE "oauth_identities" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "user_id" UUID NOT NULL,
    "provider" VARCHAR(16) NOT NULL,
    "provider_subject" VARCHAR(255) NOT NULL,
    "email_masked" VARCHAR(255),
    "created_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "oauth_identities_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "oauth_identities_provider_check" CHECK ("provider" IN ('guest', 'google', 'apple')),
    CONSTRAINT "oauth_identities_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE
);
CREATE UNIQUE INDEX "oauth_identities_provider_provider_subject_key" ON "oauth_identities"("provider", "provider_subject");
CREATE INDEX "oauth_identities_user_id_idx" ON "oauth_identities"("user_id");

CREATE TABLE "refresh_tokens" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "user_id" UUID NOT NULL,
    "family_id" UUID NOT NULL,
    "token_hash" VARCHAR(64) NOT NULL,
    "device_info" VARCHAR(160),
    "expires_at" TIMESTAMPTZ(6) NOT NULL,
    "revoked_at" TIMESTAMPTZ(6),
    "used_at" TIMESTAMPTZ(6),
    "created_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "refresh_tokens_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "refresh_tokens_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE
);
CREATE UNIQUE INDEX "refresh_tokens_token_hash_key" ON "refresh_tokens"("token_hash");
CREATE INDEX "refresh_tokens_user_id_revoked_at_idx" ON "refresh_tokens"("user_id", "revoked_at");
CREATE INDEX "refresh_tokens_family_id_idx" ON "refresh_tokens"("family_id");

CREATE TABLE "player_profiles" (
    "user_id" UUID NOT NULL,
    "display_name" VARCHAR(40) NOT NULL,
    "country_code" CHAR(2) NOT NULL DEFAULT 'US',
    "player_level" INTEGER NOT NULL DEFAULT 1,
    "player_xp" INTEGER NOT NULL DEFAULT 0,
    "elo_rating" INTEGER NOT NULL DEFAULT 1200,
    "brain_speed_index" INTEGER NOT NULL DEFAULT 100,
    "win_streak" INTEGER NOT NULL DEFAULT 0,
    "best_win_streak" INTEGER NOT NULL DEFAULT 0,
    "total_matches" INTEGER NOT NULL DEFAULT 0,
    "total_wins" INTEGER NOT NULL DEFAULT 0,
    "equipped_char_id" VARCHAR(64) NOT NULL DEFAULT 'char_01_kitsune_hiro',
    "equipped_tile_skin" VARCHAR(64) NOT NULL DEFAULT 'tile_cobalt_ceramic',
    "updated_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "player_profiles_pkey" PRIMARY KEY ("user_id"),
    CONSTRAINT "player_profiles_level_check" CHECK ("player_level" >= 1),
    CONSTRAINT "player_profiles_xp_check" CHECK ("player_xp" >= 0),
    CONSTRAINT "player_profiles_elo_check" CHECK ("elo_rating" >= 400 AND "elo_rating" <= 4000),
    CONSTRAINT "player_profiles_bsi_check" CHECK ("brain_speed_index" >= 50 AND "brain_speed_index" <= 200),
    CONSTRAINT "player_profiles_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE
);
CREATE INDEX "player_profiles_elo_rating_user_id_idx" ON "player_profiles"("elo_rating" DESC, "user_id");
CREATE INDEX "player_profiles_country_code_elo_rating_idx" ON "player_profiles"("country_code", "elo_rating" DESC);
CREATE INDEX "player_profiles_bsi_user_id_idx" ON "player_profiles"("brain_speed_index" DESC, "user_id");

CREATE TABLE "wallet_ledger" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "user_id" UUID NOT NULL,
    "currency" VARCHAR(16) NOT NULL,
    "delta_amount" INTEGER NOT NULL,
    "reason" VARCHAR(64) NOT NULL,
    "idempotency_key" VARCHAR(128) NOT NULL,
    "created_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "wallet_ledger_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "wallet_ledger_currency_check" CHECK ("currency" IN ('coins', 'hints', 'freezes')),
    CONSTRAINT "wallet_ledger_nonzero_check" CHECK ("delta_amount" <> 0),
    CONSTRAINT "wallet_ledger_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE RESTRICT ON UPDATE CASCADE
);
CREATE UNIQUE INDEX "wallet_ledger_user_id_idempotency_key_key" ON "wallet_ledger"("user_id", "idempotency_key");
CREATE INDEX "wallet_ledger_user_id_currency_created_at_idx" ON "wallet_ledger"("user_id", "currency", "created_at" DESC);

CREATE TABLE "character_unlocks" (
    "user_id" UUID NOT NULL,
    "character_id" VARCHAR(64) NOT NULL,
    "unlocked_at_level" INTEGER NOT NULL,
    "unlocked_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "character_unlocks_pkey" PRIMARY KEY ("user_id", "character_id"),
    CONSTRAINT "character_unlocks_level_check" CHECK ("unlocked_at_level" >= 1),
    CONSTRAINT "character_unlocks_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE "saga_progress" (
    "user_id" UUID NOT NULL,
    "level_number" INTEGER NOT NULL,
    "stars" SMALLINT NOT NULL,
    "best_time_ms" INTEGER NOT NULL,
    "mistakes" INTEGER NOT NULL,
    "synced_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "saga_progress_pkey" PRIMARY KEY ("user_id", "level_number"),
    CONSTRAINT "saga_progress_level_check" CHECK ("level_number" >= 1 AND "level_number" <= 1050),
    CONSTRAINT "saga_progress_stars_check" CHECK ("stars" >= 1 AND "stars" <= 3),
    CONSTRAINT "saga_progress_time_check" CHECK ("best_time_ms" >= 1000),
    CONSTRAINT "saga_progress_mistakes_check" CHECK ("mistakes" >= 0),
    CONSTRAINT "saga_progress_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE
);
CREATE INDEX "saga_progress_user_id_synced_at_idx" ON "saga_progress"("user_id", "synced_at" DESC);

CREATE TABLE "daily_reward_claims" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "user_id" UUID NOT NULL,
    "utc_claim_date" CHAR(10) NOT NULL,
    "streak_day" SMALLINT NOT NULL,
    "doubled" BOOLEAN NOT NULL DEFAULT false,
    "claimed_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "daily_reward_claims_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "daily_reward_claims_streak_check" CHECK ("streak_day" >= 1 AND "streak_day" <= 7),
    CONSTRAINT "daily_reward_claims_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE
);
CREATE UNIQUE INDEX "daily_reward_claims_user_id_utc_claim_date_key" ON "daily_reward_claims"("user_id", "utc_claim_date");
CREATE INDEX "daily_reward_claims_user_id_claimed_at_idx" ON "daily_reward_claims"("user_id", "claimed_at" DESC);

CREATE TABLE "win_chests" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "user_id" UUID NOT NULL,
    "slot_index" SMALLINT NOT NULL,
    "rarity" VARCHAR(24) NOT NULL,
    "unlocks_at" TIMESTAMPTZ(6) NOT NULL,
    "opened_at" TIMESTAMPTZ(6),
    "created_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "win_chests_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "win_chests_slot_check" CHECK ("slot_index" >= 0 AND "slot_index" <= 3),
    CONSTRAINT "win_chests_rarity_check" CHECK ("rarity" IN ('ceramic', 'jade', 'kintsugi', 'emperor')),
    CONSTRAINT "win_chests_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE CASCADE ON UPDATE CASCADE
);
CREATE INDEX "win_chests_user_id_opened_at_idx" ON "win_chests"("user_id", "opened_at");

CREATE TABLE "matches" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "mode" VARCHAR(24) NOT NULL,
    "room_code" VARCHAR(16),
    "puzzle_seed" VARCHAR(96) NOT NULL,
    "board_size" SMALLINT NOT NULL,
    "difficulty_score" SMALLINT NOT NULL,
    "winner_user_id" UUID,
    "started_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "finished_at" TIMESTAMPTZ(6),
    CONSTRAINT "matches_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "matches_board_size_check" CHECK ("board_size" IN (5, 7, 10, 15, 20)),
    CONSTRAINT "matches_diff_check" CHECK ("difficulty_score" >= 1 AND "difficulty_score" <= 100)
);
CREATE INDEX "matches_room_code_idx" ON "matches"("room_code");
CREATE INDEX "matches_mode_started_at_idx" ON "matches"("mode", "started_at" DESC);

CREATE TABLE "match_participants" (
    "match_id" UUID NOT NULL,
    "user_id" UUID NOT NULL,
    "final_score" INTEGER NOT NULL,
    "solve_time_ms" INTEGER NOT NULL,
    "mistakes" INTEGER NOT NULL,
    "progress_pct" SMALLINT NOT NULL,
    "elo_before" INTEGER NOT NULL,
    "elo_delta" INTEGER NOT NULL,
    "bsi_sample" INTEGER NOT NULL,
    CONSTRAINT "match_participants_pkey" PRIMARY KEY ("match_id", "user_id"),
    CONSTRAINT "match_participants_progress_check" CHECK ("progress_pct" >= 0 AND "progress_pct" <= 100),
    CONSTRAINT "match_participants_match_id_fkey" FOREIGN KEY ("match_id") REFERENCES "matches"("id") ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT "match_participants_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE RESTRICT ON UPDATE CASCADE
);
CREATE INDEX "match_participants_user_id_idx" ON "match_participants"("user_id");

CREATE TABLE "remote_configs" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "environment" VARCHAR(24) NOT NULL,
    "brand_name" VARCHAR(64) NOT NULL DEFAULT 'InkClash',
    "min_binary_version" VARCHAR(24) NOT NULL DEFAULT '2.0.0',
    "liveops_season" VARCHAR(96) NOT NULL,
    "addressables_catalog_url" VARCHAR(512) NOT NULL,
    "feature_flags_json" JSONB NOT NULL,
    "updated_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "remote_configs_pkey" PRIMARY KEY ("id")
);
CREATE UNIQUE INDEX "remote_configs_environment_key" ON "remote_configs"("environment");

CREATE TABLE "audit_logs" (
    "id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "user_id" UUID,
    "action" VARCHAR(64) NOT NULL,
    "entity_type" VARCHAR(48) NOT NULL,
    "entity_id" VARCHAR(96),
    "meta_json" JSONB,
    "ip_hash" VARCHAR(64),
    "created_at" TIMESTAMPTZ(6) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "audit_logs_pkey" PRIMARY KEY ("id"),
    CONSTRAINT "audit_logs_user_id_fkey" FOREIGN KEY ("user_id") REFERENCES "users"("id") ON DELETE SET NULL ON UPDATE CASCADE
);
CREATE INDEX "audit_logs_user_id_created_at_idx" ON "audit_logs"("user_id", "created_at" DESC);
CREATE INDEX "audit_logs_action_created_at_idx" ON "audit_logs"("action", "created_at" DESC);
