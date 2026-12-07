# Album Badges — Jellyfin plugin

[🇪🇸 Leer en español](README.es.md)

Keep **one music library** and still see at a glance which albums are **CDs**, which are
**vinyl rips** (or anything else you want to tell apart), and filter the library by them.

![Albums view with badges](docs/images/albums.png)

- A **badge** on every album cover (and on the album page) in the Jellyfin web client.
- **Quick filter buttons** (`All · CD · Vinyl`) in the albums view of music libraries.
- Badges are **configurable**, each one from one of these sources:
  - **Folder** — albums stored below a folder (e.g. `/media/library/vinyl`).
  - **Audio file tag** — albums whose files carry a tag with a value, e.g. `MEDIA=Vinyl` or
    `MEDIA=CD` as written by MusicBrainz Picard (Vorbis/FLAC, ID3v2 `TMED`/`TXXX`, MP4, APE).
  - **Jellyfin tag** — albums that already have a Jellyfin tag you set by hand.
- Text, colour and position of every badge are configurable, and every display element
  (covers, album page, filter buttons) can be turned off.

Requires **Jellyfin 12.x**.

| Filtered by a badge | Album page |
|---|---|
| ![Filtered](docs/images/albums-filtered.png) | ![Album page](docs/images/album-page.png) |

## How it works

Every badge is stored as a regular **Jellyfin tag** on the album. For *Folder* and *Audio file tag*
badges the plugin adds the tag to the matching albums — and removes it from the ones that no longer
match — after every library scan, whenever an album is added or updated, and when you save the
settings. Because they are normal tags you can also use them in the native *Filter → Tags* menu and
in the search.

The badges and the filter buttons are drawn by a small script that the plugin adds to the web client
`index.html` **in memory** (the web folder is not modified, so it also works when it is read-only,
e.g. in Docker/Kubernetes). It therefore works in the web client and in the apps that embed it
(Jellyfin Media Player / desktop, Android, Android TV); third-party clients (Finamp, Symfonium…)
don't show the badges, but they can still use the tags.

> Tags written by *Folder* / *Audio file tag* badges are **managed** by the plugin: if you remove
> one by hand it comes back, and if you delete or rename the badge the old tag is removed from all
> albums. Use a *Jellyfin tag* badge if you want to manage the tag yourself.

## Installation

### From the plugin repository

1. In Jellyfin: *Dashboard → Plugins → Repositories → +* and add
   `https://raw.githubusercontent.com/manuel-alcocer/jellyfin-plugin-album-badges/main/manifest.json`
2. Install **Album Badges** from the *Catalog* and restart Jellyfin.

### Manually

Download `album-badges_<version>.zip` from the releases, extract it into
`<jellyfin config>/plugins/AlbumBadges_<version>/` and restart Jellyfin.

After restarting, **reload the web client** (Ctrl+F5) once so it loads the script.

## Configuration

*Dashboard → Album Badges* (its own entry in the dashboard side menu).

![Settings](docs/images/settings.png)

On first start two badges are created that read the `MEDIA` tag of the audio files:
**CD** (`MEDIA` contains `CD`, so `SHM-CD` or `HDCD` also match) and **Vinyl** (`MEDIA` contains `Vinyl`, so `12" Vinyl` also matches).
Change them or replace them with *Folder* badges if your files are not tagged. **Save and apply**
stores the settings and tags the albums straight away.

The *Audio file tag* source reads the **first track** of each album; results are cached per file
and modification time, so rescans are cheap.

### Merging two music libraries into one

Jellyfin lets a library have several folders. In *Dashboard → Libraries*, edit the music library
and add the other folder (e.g. `/media/library/cd` and `/media/library/vinyl`), then remove the old
library. Check your playlists and favourites afterwards.

## Building

Only Docker is needed (the build runs in the .NET 10 SDK image):

```sh
./build.sh                 # → dist/AlbumBadges_<version>/ and dist/album-badges_<version>.zip
VERSION=1.2.0.0 ./build.sh
```

Releases are automated with semantic-release on every push to `main` (Conventional Commits).

## License

GPL-3.0-only.
