# Stage 1: Build Standalone Carrom Clash Admin (React + Vite + TypeScript)
FROM node:22-alpine AS builder
WORKDIR /app
RUN corepack enable && corepack prepare pnpm@10.12.1 --activate
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY apps/carrom-admin/package.json ./apps/carrom-admin/
RUN pnpm install --frozen-lockfile --filter @emperor/carrom-admin...
COPY apps/carrom-admin ./apps/carrom-admin
ARG VITE_CARROM_API_URL=
ENV VITE_CARROM_API_URL=$VITE_CARROM_API_URL
RUN pnpm --filter @emperor/carrom-admin build

# Stage 2: Maintained non-root Nginx Alpine (Docker Hub verified 2026-12-21) serving on port 3310
FROM nginx/nginx-unprivileged:1-alpine3.24
COPY --from=builder /app/apps/carrom-admin/dist /usr/share/nginx/html
RUN printf 'server {\n  listen 3310;\n  server_name _;\n  root /usr/share/nginx/html;\n  index index.html;\n  add_header X-Frame-Options "DENY" always;\n  add_header X-Content-Type-Options "nosniff" always;\n  add_header Referrer-Policy "strict-origin-when-cross-origin" always;\n  location /assets/ { expires 30d; add_header Cache-Control "public, immutable"; }\n  location / { try_files $uri $uri/ /index.html; }\n}\n' > /etc/nginx/conf.d/default.conf
EXPOSE 3310
CMD ["nginx", "-g", "daemon off;"]
