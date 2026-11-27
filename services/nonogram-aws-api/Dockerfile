# Multi-stage hardened production Dockerfile for InkClash AWS ECS Fargate (ESS Manual 08)
FROM node:22-alpine AS builder
WORKDIR /app
RUN corepack enable && corepack prepare pnpm@10.0.0 --activate

COPY package.json tsconfig.json ./
COPY prisma ./prisma
RUN pnpm install --frozen-lockfile=false

COPY src ./src
RUN pnpm run prisma:generate && pnpm run build

FROM node:22-alpine AS runner
WORKDIR /app
ENV NODE_ENV=production

RUN addgroup -S inkclash && adduser -S inkclash -G inkclash
COPY --from=builder --chown=inkclash:inkclash /app/package.json ./
COPY --from=builder --chown=inkclash:inkclash /app/node_modules ./node_modules
COPY --from=builder --chown=inkclash:inkclash /app/dist ./dist
COPY --from=builder --chown=inkclash:inkclash /app/prisma ./prisma

USER inkclash
EXPOSE 4200
HEALTHCHECK --interval=15s --timeout=3s --start-period=10s --retries=3 \
  CMD wget -qO- http://127.0.0.1:4200/health || exit 1

CMD ["node", "dist/index.js"]
