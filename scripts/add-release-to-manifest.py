#!/usr/bin/env python3
"""Adds (or replaces) a version entry in manifest.json for a built zip.

Usage:
  scripts/add-release-to-manifest.py VERSION ["changelog text"] [--tag TAG] [--changelog-file FILE]

VERSION is the 4-part plugin version (e.g. 1.1.0.0). The zip must exist at
dist/media-badges_VERSION.zip and be uploaded as an asset of the GitHub release TAG
(default: vVERSION).
"""
import argparse
import datetime
import hashlib
import json
import pathlib

REPO = "manuel-alcocer/jellyfin-plugin-media-badges"
GUID = "b7e3d2a1-5c4f-4b8e-9d6a-3f2e1c0b9a84"
TARGET_ABI = "12.0.0.0"

parser = argparse.ArgumentParser()
parser.add_argument("version")
parser.add_argument("changelog", nargs="?", default="")
parser.add_argument("--tag")
parser.add_argument("--changelog-file")
args = parser.parse_args()
version = args.version
tag = args.tag or f"v{version}"
changelog = args.changelog
if args.changelog_file:
    changelog = pathlib.Path(args.changelog_file).read_text().strip()
if not changelog:
    changelog = f"https://github.com/{REPO}/releases/tag/{tag}"
root = pathlib.Path(__file__).resolve().parent.parent
zip_path = root / "dist" / f"media-badges_{version}.zip"
manifest_path = root / "manifest.json"

checksum = hashlib.md5(zip_path.read_bytes()).hexdigest()
manifest = json.loads(manifest_path.read_text()) if manifest_path.exists() else [{
    "guid": GUID,
    "name": "Media Badges",
    "description": "Shows configurable badges (CD, Vinyl, 4K, HDR...) on albums, movies, series and photos in the web client and lets you filter a library by them.",
    "overview": "CD, Vinyl, 4K, HDR... badges and filters for your libraries",
    "owner": "manuel-alcocer",
    "category": "General",
    "versions": [],
}]

plugin = manifest[0]
plugin["versions"] = [v for v in plugin["versions"] if v["version"] != version]
plugin["versions"].insert(0, {
    "version": version,
    "changelog": changelog,
    "targetAbi": TARGET_ABI,
    "sourceUrl": f"https://github.com/{REPO}/releases/download/{tag}/media-badges_{version}.zip",
    "checksum": checksum,
    "timestamp": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
})
manifest_path.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n")
print(f"manifest.json updated: {version} md5={checksum}")
