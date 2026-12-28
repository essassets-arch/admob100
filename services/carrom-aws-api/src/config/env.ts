import { z } from "zod";

const EnvSchema = z.object({
  NODE_ENV: z.enum(["development", "test", "staging", "production"]).default("development"),
  PORT: z.coerce.number().int().min(1).max(65535).default(4201),
  HOST: z.string().default("0.0.0.0"),
  JWT_SECRET: z
    .string()
    .min(32)
    .default("dev-only-carrom-clash-jwt-secret-must-be-32-chars-minimum-021"),
  GOOGLE_CLIENT_IDS: z.string().default(""),
  GOOGLE_OAUTH_CLIENT_ID: z.string().default(""),
  GOOGLE_OAUTH_CLIENT_SECRET: z.string().default(""),
  APPLE_CLIENT_IDS: z.string().default(""),
  FACEBOOK_APP_ID: z.string().default(""),
  FACEBOOK_APP_SECRET: z.string().default(""),
  SNAPCHAT_CLIENT_ID: z.string().default(""),
  SNAPCHAT_CLIENT_SECRET: z.string().default(""),
  PUBLIC_API_BASE_URL: z.string().default("https://carrom.emperorsmartsolutions.com"),
  CORS_ALLOWED_ORIGINS: z
    .string()
    .default(
      "http://127.0.0.1:4176,http://localhost:4176,http://127.0.0.1:3310,http://localhost:3310,https://carrom.emperorsmartsolutions.com,https://carrom-admin.emperorsmartsolutions.com,https://admin.emperorsmartsolutions.com"
    ),
  DATABASE_URL: z.string().optional(),
  REDIS_URL: z.string().optional(),
  ALLOW_DEV_OAUTH_TOKENS: z
    .string()
    .optional()
    .transform((v) => v === "true"),
  ADDRESSABLES_CDN_URL: z.string().default("https://cdn.carromclash.app/liveops/v1/catalog.json"),
  LIVEOPS_SEASON: z.string().default("Season 1: Maple Pavilion"),
  MIN_BINARY_VERSION: z.string().default("1.0.5"),
  PLATFORM_CORE_URL: z.string().optional().default(""),
  ESS_INTERNAL_SERVICE_KEY: z.string().default("dev-only-ess-internal-pod-hmac-key-2026"),
  ADMOB_SSV_ENFORCE: z
    .string()
    .optional()
    .transform((v) => v === "true"),
  ADMIN_JWT_SECRET: z.string().optional().default(""),
  ADMIN_SUPER_EMAIL: z.string().email().optional().default("admin@emperorsmartsolutions.com"),
  ADMIN_SUPER_PASSWORD: z.string().optional().default(""),
  FCM_SERVICE_ACCOUNT_JSON: z.string().optional().default(""),
  ESS_PUSH_API_URL: z.string().optional().default(""),
  ESS_PUSH_ADMIN_TOKEN: z.string().optional().default(""),
  ESS_PUSH_GAME_ID: z.string().optional().default(""),
  ESS_PUSH_BRIDGE_EMAIL: z.string().optional().default(""),
  ESS_PUSH_BRIDGE_PASSWORD: z.string().optional().default(""),
  TRUST_PROXY_HOPS: z.coerce.number().int().min(0).max(5).default(1),
});

export type AppEnv = z.infer<typeof EnvSchema>;

export function loadEnv(overrides?: Partial<Record<string, string>>): AppEnv {
  const merged = { ...process.env, ...overrides };
  const parsed = EnvSchema.parse(merged);

  if (parsed.NODE_ENV === "production") {
    if (parsed.JWT_SECRET.startsWith("dev-only-")) {
      throw new Error("FATAL: Production JWT_SECRET must be supplied via secure env/Secrets Manager!");
    }
    if (parsed.ALLOW_DEV_OAUTH_TOKENS) {
      throw new Error("FATAL: ALLOW_DEV_OAUTH_TOKENS cannot be enabled in production!");
    }
    if (parsed.ESS_INTERNAL_SERVICE_KEY.startsWith("dev-only-")) {
      throw new Error("FATAL: Production ESS_INTERNAL_SERVICE_KEY cannot use dev-only default!");
    }
    if (!parsed.DATABASE_URL || !parsed.DATABASE_URL.trim()) {
      throw new Error("FATAL: Production DATABASE_URL is required (cannot boot volatile memory store)!");
    }
  }
  return parsed;
}
