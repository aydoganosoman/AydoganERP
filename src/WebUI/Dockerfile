# Build from the WebUI folder:
#   docker build -t aydoganerp-ui src/WebUI
# The container serves the SPA on port 8850 and proxies /api to API_URL (default http://aydoganerp-backend-a5fynr:5051).

FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json .npmrc ./
RUN npm ci
COPY . .
RUN npx vite build

FROM nginx:1.27-alpine AS final
ENV API_URL=https://demo-erp-api.aydogan-yazilim.com
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 8850
