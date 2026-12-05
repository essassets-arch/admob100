# Hardened Multi-Stage Non-Root Monorepo Dockerfile for InkClash: Nonogram Duel AWS Pod
FROM node:22-alpine AS builder
WORKDIR /app
RUN corepack enable && corepack prepare pnpm@10.12.1 --activate
COPY package.json pnpm-workspace.yaml pnpm-lock.yaml tsconfig.base.json ./
COPY packages/ess-game-shared ./packages/ess-game-shared
COPY services/nonogram-aws-api ./services/nonogram-aws-api
RUN pnpm install --frozen-lockfile --filter @emperor/nonogram-aws-api...
RUN pnpm --filter @emperor/ess-game-shared run build
RUN pnpm --filter @emperor/nonogram-aws-api exec prisma generate
RUN pnpm --filter @emperor/nonogram-aws-api run build

FROM node:22-alpine AS runner
WORKDIR /app
RUN addgroup -S inkclash && adduser -S inkclash -G inkclash
ENV NODE_ENV=production
ENV PORT=4200
ENV HOST=0.0.0.0

COPY --from=builder --chown=inkclash:inkclash /app/node_modules ./node_modules
COPY --from=builder --chown=inkclash:inkclash /app/packages/ess-game-shared/node_modules ./packages/ess-game-shared/node_modules
COPY --from=builder --chown=inkclash:inkclash /app/packages/ess-game-shared/dist ./packages/ess-game-shared/dist
COPY --from=builder --chown=inkclash:inkclash /app/packages/ess-game-shared/package.json ./packages/ess-game-shared/package.json
COPY --from=builder --chown=inkclash:inkclash /app/services/nonogram-aws-api/node_modules ./services/nonogram-aws-api/node_modules
COPY --from=builder --chown=inkclash:inkclash /app/services/nonogram-aws-api/dist ./services/nonogram-aws-api/dist
COPY --from=builder --chown=inkclash:inkclash /app/services/nonogram-aws-api/package.json ./services/nonogram-aws-api/package.json
COPY --from=builder --chown=inkclash:inkclash /app/services/nonogram-aws-api/prisma ./services/nonogram-aws-api/prisma

USER inkclash
EXPOSE 4200

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD wget -qO- http://127.0.0.1:4200/health || exit 1

CMD ["node", "services/nonogram-aws-api/dist/index.js"]
