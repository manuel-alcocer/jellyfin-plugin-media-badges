# Media Badges — Jellyfin plugin

[![Donate with PayPal](https://img.shields.io/badge/Donate-PayPal-00457C?logo=paypal&logoColor=white)](https://www.paypal.com/donate/?hosted_button_id=6BPHS8S9PSWD2)

If this plugin is useful to you, you can support its development with a
[donation via PayPal](https://www.paypal.com/donate/?hosted_button_id=6BPHS8S9PSWD2). Thank you!

[🇪🇸 Leer en español](README.es.md)

Configurable **badges** — CD, Vinyl, 4K, HDR, Dolby Vision, Atmos, or anything you want — on
albums, movies, series, episodes and photos in the Jellyfin web client, plus **quick filter buttons**
in the library views. Keep one library and still tell CDs from vinyl rips, or 4K films from the rest.

![Movies view with badges](docs/images/en/03-movies.png)

- A **badge** on every cover (home, library views, lists) and on the item page.
- **Filter buttons** (`All · 4K · HDR · 1080p`) next to the library title. They drive Jellyfin's
  own *Tags* filter, so paging, sorting and the item count keep working.
- Each badge applies to the **item kinds** you choose: albums, movies, series, seasons, episodes,
  music videos, videos, photos and photo albums.
- Each badge comes from one **source**:
  - **Folder** — items stored below a folder (e.g. `/media/library/vinyl`, `/media/Movies4K`).
  - **Technical information** — what Jellyfin already knows about the files: resolution (8K, 4K,
    1080p, 720p, SD), dynamic range (HDR, HDR10, HDR10+, Dolby Vision, HLG, SDR), video codec, audio
    format (Atmos, TrueHD, DTS, Dolby Digital, 5.1, 7.1…) and container. For series, seasons and
    albums, one episode/track is enough, or optionally all of them.
  - **Audio file tag** (music albums) — e.g. `MEDIA=Vinyl` or `MEDIA=CD` as written by MusicBrainz
    Picard (Vorbis/FLAC, ID3v2 `TMED`/`TXXX`, MP4, APE).
  - **Date added** — items added in the last N days (e.g. a *New* badge for the last month).
  - **File replaced** — titles you already had whose file was replaced by another one (e.g. an *Upgraded* badge).
  - **Jellyfin tag** — items that already have a tag you set by hand.
- Text, colour and position of every badge are configurable. Each badge can be shown on covers,
  offered as a filter button, or both; covers, item page and filter buttons can also be turned off
  globally.

Requires **Jellyfin 12.x**.

| Albums filtered by a badge | Item page |
|---|---|
| ![Filtered](docs/images/en/02-albums-filtered.png) | ![Item page](docs/images/en/06-item-page.png) |

## Documentation

- 📘 [User manual (English)](docs/MANUAL.en.md)
- 📗 [Manual de usuario (español)](docs/MANUAL.es.md)

## How it works

Every badge is stored as a regular **Jellyfin tag** on the item. For *Folder*, *Technical
information* and *Audio file tag* badges the plugin adds the tag to the matching items — and removes
it from the ones that no longer match — after every library scan, whenever an item is added or
updated (also updating its album, season and series), and when you save the settings. Being normal
tags, they also work in the native *Filter → Tags* menu and in the search.

The badges and the filter buttons are drawn by a small script that the plugin adds to the web client
`index.html` **in memory** (the web folder is not modified, so it also works when it is read-only,
e.g. in Docker/Kubernetes). It works in the web client and in the apps that embed it (Jellyfin Media
Player / desktop, Android, Android TV); third-party clients (Finamp, Infuse, Swiftfin…) don't show
the badges, but they can still use the tags.

> Tags written by *Folder* / *Technical information* / *Audio file tag* badges are **managed** by the
> plugin: if you remove one by hand it comes back, and if you delete or rename the badge the old tag
> is removed. Use a *Jellyfin tag* badge if you want to manage the tag yourself.

## Installation

### From the plugin repository

1. In Jellyfin: *Dashboard → Plugins → Repositories → +* and add
   `https://raw.githubusercontent.com/manuel-alcocer/jellyfin-plugin-media-badges/main/manifest.json`
2. Install **Media Badges** from the *Catalog* and restart Jellyfin.

### Manually

Download `media-badges_<version>.zip` from the releases, extract it into
`<jellyfin config>/plugins/MediaBadges_<version>/` and restart Jellyfin.

After restarting, **reload the web client** (Ctrl+F5) once so it loads the script.

## Configuration

*Dashboard → Media Badges* (its own entry in the dashboard side menu).

![Settings](docs/images/en/08-settings.png)

On first start four badges are created: **CD** and **Vinyl** for albums (the `MEDIA` tag of the
audio files contains `CD` / `Vinyl`, so `SHM-CD` or `12" Vinyl` also match), and **4K** and **HDR**
for movies, series and episodes (technical information). Change them, add more, or replace them with
*Folder* badges. **Save and apply** stores the settings and tags the items straight away.

### Merging libraries

A Jellyfin library can have several folders. To join, for example, *Movies* and *Movies 4K*: edit
the movie library in *Dashboard → Libraries*, add the other folder and remove the old library. A
*4K* badge (technical information, or the old folder) keeps them apart. Check playlists, collections
and favourites afterwards.

## Translations

The interface is available in **English** and **Spanish** and follows the Jellyfin display language
(Spanish for `es-*`, English otherwise). The default badge texts and the scheduled task name follow
the server language (*Dashboard → General → Preferred display language*).

To add a language, add an entry next to `en` and `es` in the `TEXT` dictionaries of
`Jellyfin.Plugin.MediaBadges/Configuration/configPage.html` (settings page) and
`Jellyfin.Plugin.MediaBadges/Web/mediaBadges.js` (badges and filter buttons).

## Building

Only Docker is needed (the build runs in the .NET 10 SDK image):

```sh
./build.sh                 # → dist/MediaBadges_<version>/ and dist/media-badges_<version>.zip
VERSION=1.2.0.0 ./build.sh
```

Releases are automated with semantic-release on every push to `main` (Conventional Commits).

## License

GPL-3.0-only.
