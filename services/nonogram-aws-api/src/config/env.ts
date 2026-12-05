import { z } from "zod";

const EnvSchema = z.object({
  NODE_ENV: z.enum(["development", "test", "staging", "production"]).default("development"),
  PORT: z.coerce.number().int().min(1).max(65535).default(4200),
  HOST: z.string().default("0.0.0.0"),
  JWT_SECRET: z.string().min(32).default("dev-only-inkclash-jwt-secret-must-be-32-chars-minimum-001"),
  GOOGLE_CLIENT_IDS: z.string().default(""),
  APPLE_CLIENT_IDS: z.string().default(""),
  FACEBOOK_APP_IDS: z.string().default(""),
  SNAPCHAT_CLIENT_ID: z.string().default(""),
  ADMIN_BOOTSTRAP_EMAIL: z.string().email().default("founder@inkclash.app"),
  ADMIN_BOOTSTRAP_KEY: z.string().min(8).default("dev-only-inkclash-founder-admin-2026"),
  CORS_ALLOWED_ORIGINS: z
    .string()
    .default(
      "http://127.0.0.1:4175,http://localhost:4175,http://127.0.0.1:4300,http://localhost:4300,https://nonogram.emperorsmartsolutions.com,https://admin.emperorsmartsolutions.com,https://play.inkclash.app,https://admin.inkclash.app"
    ),
  DATABASE_URL: z.string().optional(),
  REDIS_URL: z.string().optional(),
  ALLOW_DEV_OAUTH_TOKENS: z
    .string()
    .optional()
    .transform((v) => v === "true"),
  ADDRESSABLES_CDN_URL: z.string().default("https://cdn.inkclash.app/liveops/v3/catalog.json"),
  LIVEOPS_SEASON: z.string().default("Season 1: Kyoto Dawn"),
  MIN_BINARY_VERSION: z.string().default("2.0.0"),
  PLATFORM_CORE_URL: z.string().optional().default(""),
  ESS_INTERNAL_SERVICE_KEY: z.string().default("dev-only-ess-internal-pod-hmac-key-2026"),
});

export type AppEnv = z.infer<typeof EnvSchema>;

export function loadEnv(overrides?: Partial<Record<string, string>>): AppEnv {
  const merged = { ...process.env, ...overrides };
  const parsed = EnvSchema.parse(merged);

  if (parsed.NODE_ENV === "production") {
    if (parsed.JWT_SECRET.startsWith("dev-only-")) {
      throw new Error("FATAL: Production JWT_SECRET must be supplied via AWS Secrets Manager!");
    }
    if (parsed.ADMIN_BOOTSTRAP_KEY.startsWith("dev-only-")) {
      throw new Error("FATAL: Production ADMIN_BOOTSTRAP_KEY must be supplied via AWS Secrets Manager!");
    }
    if (parsed.ALLOW_DEV_OAUTH_TOKENS) {
      throw new Error("FATAL: ALLOW_DEV_OAUTH_TOKENS cannot be enabled in production!");
    }
  }
  return parsed;
}
