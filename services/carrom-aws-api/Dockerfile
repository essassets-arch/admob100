# Hardened Multi-Stage Non-Root Monorepo Dockerfile for AWS ECS Fargate (Carrom Clash API)
FROM node:22-alpine AS builder
WORKDIR /app
RUN corepack enable && corepack prepare pnpm@10.12.1 --activate
COPY package.json pnpm-workspace.yaml pnpm-lock.yaml tsconfig.base.json ./
COPY packages/ess-game-shared ./packages/ess-game-shared
COPY services/carrom-aws-api ./services/carrom-aws-api
RUN pnpm install --frozen-lockfile --filter @emperor/carrom-aws-api...
RUN pnpm --filter @emperor/ess-game-shared run build
RUN pnpm --filter @emperor/carrom-aws-api exec prisma generate
RUN pnpm --filter @emperor/carrom-aws-api run build

FROM node:22-alpine AS runner
WORKDIR /app
RUN addgroup -S carrom && adduser -S carrom -G carrom
ENV NODE_ENV=production
ENV PORT=4201
ENV HOST=0.0.0.0

COPY --from=builder --chown=carrom:carrom /app/node_modules ./node_modules
COPY --from=builder --chown=carrom:carrom /app/packages/ess-game-shared/node_modules ./packages/ess-game-shared/node_modules
COPY --from=builder --chown=carrom:carrom /app/packages/ess-game-shared/dist ./packages/ess-game-shared/dist
COPY --from=builder --chown=carrom:carrom /app/packages/ess-game-shared/package.json ./packages/ess-game-shared/package.json
COPY --from=builder --chown=carrom:carrom /app/services/carrom-aws-api/node_modules ./services/carrom-aws-api/node_modules
COPY --from=builder --chown=carrom:carrom /app/services/carrom-aws-api/dist ./services/carrom-aws-api/dist
COPY --from=builder --chown=carrom:carrom /app/services/carrom-aws-api/package.json ./services/carrom-aws-api/package.json
COPY --from=builder --chown=carrom:carrom /app/services/carrom-aws-api/prisma ./services/carrom-aws-api/prisma

USER carrom
EXPOSE 4201

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD wget -qO- http://127.0.0.1:4201/health || exit 1

CMD ["node", "services/carrom-aws-api/dist/index.js"]
