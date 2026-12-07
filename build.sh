#!/usr/bin/env bash
# Builds the plugin with the .NET 10 SDK inside Docker and packages it into dist/.
#   dist/AlbumBadges_<version>/      -> copy this folder into <jellyfin config>/plugins/
#   dist/album-badges_<version>.zip  -> flat zip (dll + meta.json) used by the plugin repository
set -euo pipefail
cd "$(dirname "$0")"

VERSION="${VERSION:-0.1.0.0}"
TARGET_ABI="12.0.0.0"
OUT="dist/AlbumBadges_${VERSION}"
ZIP="dist/album-badges_${VERSION}.zip"

rm -rf "$OUT" "$ZIP" && mkdir -p "$OUT" "${HOME}/.cache/nuget-docker"

docker run --rm \
  -u "$(id -u):$(id -g)" -e HOME=/tmp -e DOTNET_CLI_HOME=/tmp \
  -v "$PWD":/src -v "${HOME}/.cache/nuget-docker":/tmp/.nuget \
  -w /src/Jellyfin.Plugin.AlbumBadges \
  mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet publish -c Release -o /src/bin/publish -nologo \
    -p:Version="${VERSION}" -p:AssemblyVersion="${VERSION}" -p:FileVersion="${VERSION}"

cp bin/publish/Jellyfin.Plugin.AlbumBadges.dll "$OUT/"

cat > "$OUT/meta.json" <<JSON
{
  "category": "General",
  "guid": "b7e3d2a1-5c4f-4b8e-9d6a-3f2e1c0b9a84",
  "name": "Album Badges",
  "description": "Shows configurable badges (CD, Vinyl...) on music albums in the web client, taken from a folder, an audio file tag or a Jellyfin tag, and lets you filter a music library by them.",
  "overview": "CD / Vinyl badges and filters for music albums",
  "owner": "manuel-alcocer",
  "targetAbi": "${TARGET_ABI}",
  "timestamp": "$(date -u +%Y-%m-%dT%H:%M:%SZ)",
  "version": "${VERSION}",
  "status": "Active",
  "autoUpdate": false,
  "assemblies": ["Jellyfin.Plugin.AlbumBadges.dll"]
}
JSON

(cd "$OUT" && zip -qj "../$(basename "$ZIP")" Jellyfin.Plugin.AlbumBadges.dll meta.json)
echo "Built $OUT and $ZIP (md5 $(md5sum "$ZIP" | cut -d' ' -f1))"
