FROM node:22.22.0-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN --mount=type=cache,id=integrationhub-npm,target=/root/.npm npm ci
COPY . .
RUN npm run build
FROM nginx:1.28.2-alpine
COPY nginx-main.conf /etc/nginx/nginx.conf
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/integration-hub-web/browser /usr/share/nginx/html
USER nginx
EXPOSE 8080
HEALTHCHECK --interval=15s CMD wget -q -O /dev/null http://127.0.0.1:8080/ || exit 1
