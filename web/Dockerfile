# syntax=docker/dockerfile:1
#
# Family Hub: serveren som container. Bygges med løsningens rod som context:
#
#   docker compose up -d --build        (se docker-compose.yml og .env.example)
#
# Bygger til den maskine, der bygger (x64 eller arm64). Krydsbygning, fx fra en x64-pc til en arm64-server:
#   docker buildx build --platform linux/arm64 -f web/Dockerfile -t familyhub-web .

ARG DOTNET_VERSION=10.0

# ---------- Byg ----------
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
ARG TARGETARCH
WORKDIR /src

# Først kun projektfilen, så restore kun køres igen, når pakkerne ændres.
COPY global.json ./
COPY web/web.csproj web/
# NuGet-pakkerne gemmes mellem builds (cache-mount), så en opdatering kun henter det nye.
RUN --mount=type=cache,id=familyhub-nuget,target=/root/.nuget/packages \
    dotnet restore web/web.csproj -a "$TARGETARCH"

COPY . .
# Til sidst tjekkes, at Blazors script kom med. Uden det starter skærmen aldrig (den blinker bare), så buildet stopper i stedet.
RUN --mount=type=cache,id=familyhub-nuget,target=/root/.nuget/packages \
    dotnet publish web/web.csproj \
        -c Release -a "$TARGETARCH" --self-contained false --no-restore \
        -o /app/publish -p:DebugType=none -p:UseAppHost=false --nologo \
    && test -f /app/publish/wwwroot/_framework/blazor.web.js

# ---------- Kør ----------
# Det almindelige (Ubuntu-baserede) aspnet-image: har ICU (dansk dato- og talformat) og tzdata.
# Ikke chiseled eller Alpine, de mangler ICU.
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final

# curl bruges kun af healthchecken. libatomic1 skal bruges af Playwrights driver (dens Node), både når browseren installeres
# nedenfor, og når appen udfylder reklamationsblanketten. Den er ikke med i aspnet-imaget.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl libatomic1 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

# Browseren til reklamationsblanketten (services/ClaimForm/, Playwright): Chromium uden skærm og dens systempakker.
# Installeres af Playwrights egen driver fra publish-mappen, så browseren altid passer til pakkens version.
# Driveren kopieres først for sig, så laget kun bygges igen, når Playwright-pakken skifter version.
# Browseren ligger uden for /app og kan læses af appens bruger. Den bruges kun til at udfylde blanketten.
ENV PLAYWRIGHT_BROWSERS_PATH=/ms-playwright
COPY --from=build /app/publish/.playwright /app/.playwright
RUN case "$(dpkg --print-architecture)" in arm64) driver=linux-arm64 ;; *) driver=linux-x64 ;; esac \
    && chmod +x "/app/.playwright/node/$driver/node" \
    && "/app/.playwright/node/$driver/node" /app/.playwright/package/cli.js install --with-deps --only-shell chromium \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# app_dbs/ (app.db og log.db) og app_files/ er volumes (docker-compose.yml). Nye volumes arver ejer og rettigheder herfra:
# kun appens bruger kan skrive i dem og læse dem (databaserne og reklamationernes PDF'er er persondata).
RUN mkdir -p /app/app_dbs /app/app_files \
    && chown -R "$APP_UID:$APP_UID" /app/app_dbs /app/app_files \
    && chmod 700 /app/app_dbs /app/app_files

# Kør som den indbyggede, upriviligerede bruger "app" (UID 1654).
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_NOLOGO=1 \
    TZ=Europe/Copenhagen
EXPOSE 8080

# Docker tjekker selv, at /health svarer.
HEALTHCHECK --interval=10s --timeout=5s --start-period=60s --retries=3 \
    CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "web.dll"]
