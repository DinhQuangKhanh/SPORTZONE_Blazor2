# SportZone API - Dockerfile for Render
# Build context = this repo root (SportZone_API/)
# SportZone.Shared is included as a local copy

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy everything (including SportZone.Shared inside this repo)
COPY . .

# Restore and publish
RUN dotnet restore SportZone_API.csproj
RUN dotnet publish SportZone_API.csproj -c Release -o /app/publish --no-restore

# ---------- Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

RUN mkdir -p wwwroot/FacilityImages wwwroot/ServiceImages

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "SportZone_API.dll"]
