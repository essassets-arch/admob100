# Stage 1: Build ESS Master Super Admin (React + Vite + TypeScript)
FROM node:22-alpine AS builder
WORKDIR /app
RUN corepack enable && corepack prepare pnpm@10.12.1 --activate
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY apps/ess-super-admin/package.json ./apps/ess-super-admin/
RUN pnpm install --frozen-lockfile --filter @emperor/ess-super-admin...
COPY apps/ess-super-admin ./apps/ess-super-admin
ARG VITE_PLATFORM_CORE_API_URL=https://api.emperorsmartsolutions.com
ENV VITE_PLATFORM_CORE_API_URL=$VITE_PLATFORM_CORE_API_URL
RUN pnpm --filter @emperor/ess-super-admin build

# Stage 2: Minimal hardened Nginx serving on port 3300
FROM nginxinc/nginx-unprivileged:1.27-alpine
COPY --from=builder /app/apps/ess-super-admin/dist /usr/share/nginx/html
RUN printf 'server {\n  listen 3300;\n  server_name _;\n  root /usr/share/nginx/html;\n  index index.html;\n  add_header X-Frame-Options "DENY" always;\n  add_header X-Content-Type-Options "nosniff" always;\n  add_header Referrer-Policy "strict-origin-when-cross-origin" always;\n  location /assets/ { expires 30d; add_header Cache-Control "public, immutable"; }\n  location / { try_files $uri $uri/ /index.html; }\n}\n' > /etc/nginx/conf.d/default.conf
EXPOSE 3300
CMD ["nginx", "-g", "daemon off;"]
