# syntax=docker/dockerfile:1
# ============================================================================
# Frontend SPA (React + Vite) servido por Nginx
# Puerto interno: 80  ->  publicado en el host como 3000
# ============================================================================

# ---------------------------------------------------------------------------
# Etapa 1: compilación
# ---------------------------------------------------------------------------
FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .

# URL pública del API Gateway que consumirá el navegador (no es DNS interno).
ARG VITE_API_GATEWAY_URL=http://localhost:5000
ENV VITE_API_GATEWAY_URL=$VITE_API_GATEWAY_URL

RUN npm run build

# ---------------------------------------------------------------------------
# Etapa 2: servidor estático
# ---------------------------------------------------------------------------
FROM nginx:1.27-alpine AS final

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -q -O /dev/null http://127.0.0.1/ || exit 1

CMD ["nginx", "-g", "daemon off;"]
