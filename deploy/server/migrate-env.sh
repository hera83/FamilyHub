#!/usr/bin/env bash
# Family Hub: tilføjer appens egne navne i .env (fx Dexcom__ApiKey) ud fra de gamle navne (fx DEXCOM_API_KEY),
# som versionerne før app.db brugte. Bruges af update.sh og kan køres igen og igen:
#
#   bash deploy/server/migrate-env.sh [.env]
#
#   * Et nyt navn tilføjes kun, når det mangler, og det gamle navn har en værdi.
#   * De gamle linjer bliver stående, så en ældre version af Family Hub stadig kan startes.
#   * Før den første ændring laves en kopi af filen (.env.backup-<tidspunkt>). Værdierne skrives aldrig ud.
set -euo pipefail

file="${1:-.env}"
if [[ ! -f "$file" ]]; then
  echo "Fandt ikke $file" >&2
  exit 1
fi

# Gammelt navn og nyt navn.
mappings=(
  "FAMILYHUB_TIMEZONE FamilyHub__TimeZone"
  "GOOGLE_CLIENT_ID Google__ClientId"
  "GOOGLE_CLIENT_SECRET Google__ClientSecret"
  "RECIPES_API_URL RecipeBook__BaseUrl"
  "RECIPES_API_KEY RecipeBook__ApiKey"
  "PRINT_API_URL Print__BaseUrl"
  "PRINT_API_KEY Print__ApiKey"
  "PRINT_PRINTER_ID Print__PrinterId"
  "DEXCOM_API_URL Dexcom__BaseUrl"
  "DEXCOM_API_KEY Dexcom__ApiKey"
  "MAMBENO_API_URL Mambeno__BaseUrl"
  "MAMBENO_API_KEY Mambeno__ApiKey"
)

added=()
backup=""
for mapping in "${mappings[@]}"; do
  read -r old new <<<"$mapping"

  # Står det nye navn der allerede (også med en tom værdi), så er det valgt med vilje.
  if grep -q "^${new}=" "$file"; then
    continue
  fi

  line="$(grep -m1 "^${old}=" "$file" || true)"
  value="${line#*=}"
  trimmed="${value%$'\r'}"
  trimmed="${trimmed#"${trimmed%%[![:space:]]*}"}"
  # En tom værdi kopieres ikke: Navn= ville overskrive appens standardværdi (fx adressen) med ingenting.
  if [[ -z "$line" || -z "$trimmed" || "$trimmed" == \#* ]]; then
    continue
  fi

  if [[ -z "$backup" ]]; then
    backup="$file.backup-$(date +%Y%m%d-%H%M%S)"
    cp -p "$file" "$backup"
    chmod 600 "$backup"
    # Filen skal slutte med et linjeskift, før der tilføjes linjer.
    if [[ -n "$(tail -c1 "$file")" ]]; then
      echo >>"$file"
    fi
    printf '\n# Tilføjet af deploy/server/migrate-env.sh %s ud fra de gamle navne ovenfor.\n' "$(date +%Y-%m-%d)" >>"$file"
  fi

  printf '%s=%s\n' "$new" "$value" >>"$file"
  added+=("$old -> $new")
done

if ((${#added[@]} > 0)); then
  echo "==> .env: tilføjede appens navne ud fra de gamle (værdierne er kopieret og vises ikke):"
  printf '    %s\n' "${added[@]}"
  echo "    De gamle linjer står der stadig. Kopi af filen før ændringen: $backup"
fi
