<#
.SYNOPSIS
    Tester Family Hub og starter den nye version i Docker på serveren – over SSH.

.DESCRIPTION
    1. Kører alle tests (intet sendes, hvis en test fejler).
    2. Pakker kildekoden – kun det, Docker skal bruge. Aldrig .env, secrets, data eller bin/obj.
    3. Kopierer pakken til serveren og pakker den ud i -RemoteDir. .env og data på serveren røres ikke.
    4. Kører deploy/server/update.sh på serveren: tilføjer appens navne i .env ud fra de gamle, bygger imaget,
       starter Family Hub og venter på svar.

    Første gang oprettes .env på serveren ud fra .env.example. Udfyld den bagefter og kør scriptet igen
    (se README.md). Serveren skal have Docker med compose-plugin; imaget bygges på serveren.

.EXAMPLE
    .\deploy\publish-server.ps1 -Server homelab.local -User <bruger>
    Første installation og alle opdateringer. Køkkenskærmen genindlæser selv.

.EXAMPLE
    .\deploy\publish-server.ps1 -SkipDeploy
    Byg kun pakken (familyhub-src.tar.gz i den midlertidige mappe, %TEMP%).
#>
param(
    [string]$Server = "homelab.local",
    [string]$User = $env:USERNAME,
    # Mappe på serveren – relativ til brugerens hjemmemappe, eller en absolut sti.
    [string]$RemoteDir = "familyhub",
    [switch]$SkipTests,
    [switch]$SkipDeploy
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
# Pakken lægges uden for løsningen, så den aldrig kan komme i git.
$archive = Join-Path ([System.IO.Path]::GetTempPath()) "familyhub-src.tar.gz"

# Testene er lokale (.tests/) og findes ikke i en frisk git clone. Så bygges løsningen kun.
$tests = Join-Path $root ".tests\web.tests"
if (-not $SkipTests) {
    if (Test-Path $tests) {
        Write-Host "==> Kører tests" -ForegroundColor Cyan
        dotnet test $tests --nologo -v q
        if ($LASTEXITCODE -ne 0) { throw "Tests fejlede - intet er sendt til serveren." }
    }
    else {
        Write-Host "==> Bygger (ingen lokale tests i .tests)" -ForegroundColor Cyan
        dotnet build (Join-Path $root "FamilyHub.slnx") --nologo -v q
        if ($LASTEXITCODE -ne 0) { throw "Build fejlede - intet er sendt til serveren." }
    }
}

Write-Host "==> Pakker kildekoden" -ForegroundColor Cyan
New-Item -ItemType Directory -Force (Split-Path $archive) | Out-Null
$include = @(
    "web", "deploy/server", "docker-compose.yml", ".dockerignore", ".env.example", "global.json"
)
# --no-fflags/--no-xattrs: Windows-filattributter giver ellers advarsler fra tar på Linux.
tar -czf $archive -C $root --no-fflags --no-xattrs --exclude bin --exclude obj --exclude node_modules --exclude "*.user" --exclude ".claude" --exclude "CLAUDE.md" --exclude "appsettings.Development.json" --exclude app_dbs --exclude app_files @include
if ($LASTEXITCODE -ne 0) { throw "Kunne ikke pakke filerne." }
Write-Host ("    Pakke: {0} ({1:N1} MB)" -f $archive, ((Get-Item $archive).Length / 1MB))

if ($SkipDeploy) { return }

$target = "$User@$Server"
$dir = if ($RemoteDir.StartsWith("/")) { $RemoteDir } else { "`$HOME/$RemoteDir" }

Write-Host "==> Kopierer til $target" -ForegroundColor Cyan
scp $archive "${target}:/tmp/familyhub-src.tar.gz"
if ($LASTEXITCODE -ne 0) { throw "scp fejlede - kan du logge ind med 'ssh $target'?" }

Write-Host "==> Bygger og starter på serveren (første gang tager det et par minutter)" -ForegroundColor Cyan
# Koden slettes først, så filer, der er fjernet lokalt, også forsvinder på serveren. .env og data bliver.
# src, Directory.*.props og Dockerfile i roden er den gamle opbygning fra før projektet blev samlet i web.
ssh -t $target "set -e; mkdir -p $dir; rm -rf $dir/src $dir/web $dir/Dockerfile $dir/Directory.Build.props $dir/Directory.Packages.props; tar -xzf /tmp/familyhub-src.tar.gz -C $dir; rm -f /tmp/familyhub-src.tar.gz; bash $dir/deploy/server/update.sh"
if ($LASTEXITCODE -ne 0) { throw "Opdateringen på serveren fejlede - se beskeden ovenfor." }

Write-Host "==> Færdig" -ForegroundColor Green
