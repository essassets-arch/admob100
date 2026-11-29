FROM node:22-alpine AS builder
WORKDIR /app
RUN corepack enable && corepack prepare pnpm@10.12.1 --activate
COPY package.json pnpm-workspace.yaml pnpm-lock.yaml tsconfig.base.json ./
COPY packages/ess-game-shared ./packages/ess-game-shared
COPY packages/game-social-hud ./packages/game-social-hud
COPY services/ess-platform-core-api ./services/ess-platform-core-api
RUN pnpm install --frozen-lockfile --filter @emperor/ess-platform-core-api...
RUN pnpm --filter @emperor/ess-game-shared run build && pnpm --filter @ess/game-social-hud run build
RUN pnpm --filter @emperor/ess-platform-core-api exec prisma generate
RUN pnpm --filter @emperor/ess-platform-core-api run build

FROM node:22-alpine AS runner
WORKDIR /app
RUN addgroup -S ess && adduser -S ess -G ess
ENV NODE_ENV=production
ENV HOST=0.0.0.0
ENV PORT=4250
COPY --from=builder --chown=ess:ess /app/node_modules ./node_modules
COPY --from=builder --chown=ess:ess /app/packages/ess-game-shared/node_modules ./packages/ess-game-shared/node_modules
COPY --from=builder --chown=ess:ess /app/packages/ess-game-shared/dist ./packages/ess-game-shared/dist
COPY --from=builder --chown=ess:ess /app/packages/ess-game-shared/package.json ./packages/ess-game-shared/package.json
COPY --from=builder --chown=ess:ess /app/packages/game-social-hud/node_modules ./packages/game-social-hud/node_modules
COPY --from=builder --chown=ess:ess /app/packages/game-social-hud/dist ./packages/game-social-hud/dist
COPY --from=builder --chown=ess:ess /app/packages/game-social-hud/package.json ./packages/game-social-hud/package.json
COPY --from=builder --chown=ess:ess /app/services/ess-platform-core-api/node_modules ./services/ess-platform-core-api/node_modules
COPY --from=builder --chown=ess:ess /app/services/ess-platform-core-api/dist ./services/ess-platform-core-api/dist
COPY --from=builder --chown=ess:ess /app/services/ess-platform-core-api/package.json ./services/ess-platform-core-api/package.json
COPY --from=builder --chown=ess:ess /app/services/ess-platform-core-api/prisma ./services/ess-platform-core-api/prisma
COPY --chown=ess:ess registry ./registry
USER ess
EXPOSE 4250
HEALTHCHECK --interval=30s --timeout=5s --retries=3 CMD wget -qO- http://127.0.0.1:4250/health || exit 1
CMD ["node", "services/ess-platform-core-api/dist/index.js"]
