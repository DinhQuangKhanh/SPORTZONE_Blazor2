# SportZone Blazor WASM - Dockerfile for Render
# Build context = this repo root (SportZone_Blazor/)
# SportZone.Shared is included as a local copy

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY . .

RUN dotnet restore SportZone_Blazor.csproj
RUN dotnet publish SportZone_Blazor.csproj -c Release -o /app/publish --no-restore

# ---------- Serve with nginx ----------
FROM nginx:alpine
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html

# SPA fallback + port 10000 for Render
RUN printf 'server {\n\
    listen 10000;\n\
    root /usr/share/nginx/html;\n\
    index index.html;\n\
    location / {\n\
        try_files $uri $uri/ /index.html;\n\
    }\n\
    location /_framework/ {\n\
        add_header Cache-Control "public, max-age=31536000, immutable";\n\
    }\n\
}\n' > /etc/nginx/conf.d/default.conf

EXPOSE 10000
CMD ["nginx", "-g", "daemon off;"]
