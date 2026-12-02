import { z } from "zod";

const EnvSchema = z.object({
  NODE_ENV: z.enum(["development", "test", "production"]).default("development"),
  PORT: z.coerce.number().int().min(1000).max(65535).default(4250),
  HOST: z.string().default("127.0.0.1"),
  TRUST_PROXY_HOPS: z.coerce.number().int().min(0).max(5).default(1),
  CORS_ALLOWED_ORIGINS: z
    .string()
    .default("http://127.0.0.1:3300,http://localhost:3300,http://127.0.0.1:4175,http://127.0.0.1:4176"),
  JWT_ACCESS_SECRET: z.string().min(24).default("dev-only-ess-platform-access-secret-change-in-aws-secrets-manager"),
  JWT_REFRESH_SECRET: z.string().min(24).default("dev-only-ess-platform-refresh-secret-change-in-aws-secrets-manager"),
  ADMIN_JWT_SECRET: z.string().min(24).default("dev-only-ess-super-admin-jwt-secret-change-in-aws-secrets-manager"),
  ESS_INTERNAL_SERVICE_KEY: z.string().min(16).default("dev-only-ess-internal-pod-hmac-key-2026"),
  ADMIN_SUPER_EMAIL: z.string().email().default("founder@emperorsmartsolutions.com"),
  ADMIN_SUPER_PASSWORD: z.string().min(8).default("EssFounder#2026!"),
  DATABASE_URL: z.string().optional().default(""),
  REDIS_URL: z.string().optional().default(""),
  CDN_BASE_URL: z.string().default("https://cdn.emperorsmartsolutions.com"),
});

export type PlatformEnv = z.infer<typeof EnvSchema>;

export function loadPlatformEnv(overrides?: Partial<Record<string, string>>): PlatformEnv {
  const merged = { ...process.env, ...overrides };
  const parsed = EnvSchema.parse(merged);

  if (parsed.NODE_ENV === "production") {
    const devTokens = [
      parsed.JWT_ACCESS_SECRET,
      parsed.JWT_REFRESH_SECRET,
      parsed.ADMIN_JWT_SECRET,
      parsed.ESS_INTERNAL_SERVICE_KEY,
    ];
    if (devTokens.some((v) => v.includes("dev-only"))) {
      throw new Error("SECURITY FATAL: Production boot refused because dev-only secret detected.");
    }
    if (parsed.ADMIN_SUPER_PASSWORD === "EssFounder#2026!" || parsed.ADMIN_SUPER_PASSWORD.length < 12) {
      throw new Error("SECURITY FATAL: Production ADMIN_SUPER_PASSWORD must be rotated (>=12 chars, non-default).");
    }
    if (!parsed.DATABASE_URL || !parsed.REDIS_URL) {
      throw new Error("SECURITY FATAL: DATABASE_URL and REDIS_URL are mandatory in production.");
    }
  }
  return parsed;
}
