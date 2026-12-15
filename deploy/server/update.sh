#!/usr/bin/env bash
# Family Hub: bygger og starter serveren i Docker. Køres på serveren fra projektmappen (den med docker-compose.yml):
#
#   bash deploy/server/update.sh
#
# Bruges af deploy/publish-server.ps1, men kan også køres direkte, fx efter "git pull".
#   * første gang: opretter .env ud fra .env.example (udfyld den bagefter)
#   * tilføjer appens navne i .env ud fra de gamle navne (migrate-env.sh), med en kopi af .env først
#   * bygger imaget, fjerner containeren fra før app.db (familyhub) og starter servicen web. Data og volumes røres ikke
#   * venter, til Family Hub svarer. Køkkenskærmen genindlæser selv.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../.."

# Brug sudo, hvis brugeren ikke er i docker-gruppen.
DOCKER=(docker)
if ! docker info >/dev/null 2>&1; then
  DOCKER=(sudo docker)
fi

if [[ ! -f .env ]]; then
  cp .env.example .env
  chmod 600 .env
  echo "==> Oprettede .env ud fra .env.example i $(pwd)"
  echo "    Udfyld nøglerne (fx Google__ClientId og Google__ClientSecret, se .env.example), og kør scriptet igen."
fi

bash deploy/server/migrate-env.sh .env

echo "==> Bygger Family Hub"
"${DOCKER[@]}" compose build

# Før app.db hed containeren "familyhub" (servicen familyhub med container_name). Den fjernes, så port 8080 bliver fri.
# Dens volumen (familyhub_familyhub-data) røres ikke: den nye container læser den skrivebeskyttet og flytter dataene.
if [[ -n "$("${DOCKER[@]}" ps -aq --filter 'name=^familyhub$')" ]]; then
  echo "==> Stopper og fjerner den gamle container familyhub (dens data bliver liggende)"
  "${DOCKER[@]}" rm -f familyhub >/dev/null
fi

echo "==> Starter Family Hub"
"${DOCKER[@]}" compose up -d --remove-orphans

# Ryd gamle, ubrugte udgaver af imaget op, så disken ikke fyldes.
"${DOCKER[@]}" image prune -f --filter "label=com.docker.compose.project=familyhub" >/dev/null 2>&1 || true

container="$("${DOCKER[@]}" compose ps -q web)"
echo -n "==> Venter på svar"
for _ in $(seq 1 60); do
  status="$("${DOCKER[@]}" inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{end}}' "$container" 2>/dev/null || true)"
  if [[ "$status" == "healthy" ]]; then
    echo " – Family Hub kører."
    exit 0
  fi
  echo -n "."
  sleep 2
done

echo
echo "Family Hub svarer ikke. Se loggen:  docker compose logs --tail 80 web" >&2
exit 1
