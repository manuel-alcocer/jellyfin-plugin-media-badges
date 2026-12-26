# Media Badges manual

*[Versión en español](MANUAL.es.md)*

[![Donate with PayPal](https://img.shields.io/badge/Donate-PayPal-00457C?logo=paypal&logoColor=white)](https://www.paypal.com/donate/?hosted_button_id=6BPHS8S9PSWD2) If you find the plugin useful, you can support it with a [donation](https://www.paypal.com/donate/?hosted_button_id=6BPHS8S9PSWD2).

Media Badges is a Jellyfin plugin that puts **badges** — CD, Vinyl, 4K, HDR, Dolby Vision, Atmos, or
any text you want — on albums, movies, series, episodes and photos in the Jellyfin web client, and
adds **filter buttons** to the library views. It lets you keep a single library and still tell, at a
glance, which albums are CDs and which are vinyl rips, or which films are 4K.

The interface is available in **English** and **Spanish** and follows the display language set in
Jellyfin.

- [Installation](#installation)
- [What you get](#what-you-get)
- [Concepts](#concepts)
- [1. Configuring badges](#1-configuring-badges)
- [2. Display options](#2-display-options)
- [3. Save and apply](#3-save-and-apply)
- [When badges are updated](#when-badges-are-updated)
- [Technical information values](#technical-information-values)
- [Examples](#examples)
- [Merging libraries](#merging-libraries)
- [Clients](#clients)
- [FAQ](#faq)

## Installation

You need **Jellyfin 12.x** and an administrator account.

**From the plugin repository (recommended)**

1. *Dashboard → Plugins → Repositories → +* and add:
   `https://raw.githubusercontent.com/manuel-alcocer/jellyfin-plugin-media-badges/main/manifest.json`
2. Install **Media Badges** from the *Catalog* and restart Jellyfin.

**Manually**

Download `media-badges_<version>.zip` from the
[releases](https://github.com/manuel-alcocer/jellyfin-plugin-media-badges/releases), extract it into
`<jellyfin config>/plugins/MediaBadges_<version>/` and restart Jellyfin.

After restarting, **reload the web client once** (Ctrl+F5 / pull to refresh in the apps) so it loads
the plugin script. The settings appear in the dashboard side menu as **Media Badges**.

## What you get

**Badges on covers.** Every album, film, series, episode or photo with a badge shows it on its cover,
wherever the cover appears: home screen, library views, lists, "More from…", search.

![Albums with badges](images/en/01-albums.png)

![Movies with badges](images/en/03-movies.png)

**Filter buttons.** Next to the title of a library view there is one button per badge present in that
library, plus **All**. Click one to see only the items with that badge; click **All** to go back.

![Albums filtered by a badge](images/en/02-albums-filtered.png)

They work in every library view that has Jellyfin's filter button: albums, movies, shows, episodes,
photos, music videos and videos. Series badges are shown on the series and, if the badge also
applies to episodes, in the episodes view.

![Shows](images/en/04-series.png)

![Photos](images/en/05-photos.png)

**Badges on the item page**, next to the title.

![Item page](images/en/06-item-page.png)

**Native tag filter.** Badges are stored as ordinary Jellyfin tags, so they also appear in Jellyfin's
own *Filter → Tags* menu, in the tags of the item page and in the search.

![Native Tags filter](images/en/07-native-tags-filter.png)

## Concepts

| Concept | What it is |
|---|---|
| **Badge** | A text with a colour, the item kinds it applies to and a source that decides which items get it. |
| **Source** | Where the badge comes from: a folder, the technical information of the files, an audio file tag, or a Jellyfin tag you set yourself. |
| **Jellyfin tag** | Every badge is stored as a tag on the items. By default the tag is the badge text. |
| **Managed tag** | The tag of a badge whose source is not "Jellyfin tag". The plugin adds it to the matching items and removes it from the rest. |

## 1. Configuring badges

Open *Dashboard → Media Badges*.

![Settings](images/en/08-settings.png)

On first start four badges are created: **CD** and **Vinyl** for albums (audio file tag `MEDIA`),
and **4K** and **HDR** for movies, series and episodes (technical information). Their texts follow
the server language. Change them, remove them or add more with **Add badge**.

Every badge has:

| Field | Meaning |
|---|---|
| **Enabled** | Disabled badges are not shown and their tags are removed (unless the source is *Jellyfin tag*). |
| **Show badge** | Draw the badge on covers and on the item page. Untick it to keep the badge only as a filter button (and a tag). |
| **Filter button** | Offer a filter button for the badge in the library views. |
| **Label** | Text shown on the badge and on the filter button. |
| **Colour** | Background colour. The preview next to the source shows how it looks. |
| **Source** | *Folder*, *Audio file tag*, *Jellyfin tag*, *Technical information*, *Date added* or *File replaced* (see below). |
| **Applies to** | Item kinds that can get the badge: albums, movies, series, seasons, episodes, music videos, videos, photos, photo albums. |
| **Jellyfin tag to write** | Tag stored on the items. Empty = the label. Useful if you want a short label (e.g. `LP`) but a descriptive tag (e.g. `Vinyl`), or the same tag on two badges. |

### Source: Folder

Items stored below a folder get the badge. The field suggests the folders of your libraries.

![Folder badge](images/en/11-badge-folder.png)

For albums the plugin also looks at the folders of the tracks, so an album whose songs are spread
over several folders still matches.

### Source: Audio file tag (music albums)

Albums whose audio files carry a tag with a value get the badge. Only the **first track** of each album
is read. The default tag is `MEDIA`, which MusicBrainz Picard fills with the release format (`CD`,
`Vinyl`, `12" Vinyl`, `SHM-CD`, `Digital Media`…).

![Audio file tag badge](images/en/09-badge-file-tag.png)

- **Tag name** — the field to read. FLAC/Ogg (Vorbis comments), MP3 (ID3v2 `TXXX` frames, and `TMED`
  for `MEDIA`), M4A (iTunes freeform atoms) and APE tags are supported.
- **Value** and **Exact value** — ticked, the value must be the same (case does not matter); unticked,
  it only has to contain it (`Vinyl` matches `12" Vinyl`, `CD` matches `SHM-CD`).

Results are cached per file and modification time, so rescans are cheap.

### Source: Technical information

Uses what Jellyfin already knows about the files after scanning them, so nothing has to be tagged or
moved.

![Technical information badge](images/en/10-badge-media-info.png)

- **Property** — resolution, dynamic range (HDR), video codec, audio format or container. The *Value*
  field suggests the usual values; see [Technical information values](#technical-information-values).
- **Exact value** — as above.
- **Every track / episode** — only for albums, series and seasons. Unticked, one episode or track is
  enough (a series is "4K" if any episode is); ticked, all of them must match.

### Source: Date added

Items added to Jellyfin in the last **days** get the badge — for example a green **New** badge on the
films added in the last 30 days. Albums, series and seasons are also new when a track or episode was
added in those days. Jellyfin's *date added* is used (the file date or the scan date, depending on
*Dashboard → Libraries → Display → Date added behavior*).

Items stop being new as time passes, so the scheduled task **Apply media badges** runs **every day at
04:00** by default to remove the badge from them.

### Source: File replaced

Titles you already had whose file was replaced by another one in the last **days** — for example an
**Upgraded** badge on a film you downloaded again in better quality, uncut or with another language.
The plugin does not judge which file is better: any replacement counts.

- The former file has to be gone. If you keep both, the second copy is just a new item.
- The new file can arrive up to 30 days after the former one was removed.
- Renaming or moving a file, or editing its tags, is not a replacement.
- Replaced files no longer count as new for *Date added* badges on the same kinds of item.
- Albums, series and seasons get the badge when one of their tracks or episodes was replaced.
- Only replacements made after the badge is saved are detected. The plugin remembers the files in
  `Jellyfin.Plugin.MediaBadges.history.json`, in the plugin configuration folder.

### Source: Jellyfin tag

The badge is shown on the items that already have that tag — for example tags you set by hand in
*Edit metadata*, or written by another tool. The plugin never adds or removes these tags.

## 2. Display options

![Display options](images/en/12-display.png)

- **Badges on covers and lists**
- **Badges on the item page**
- **Filter buttons in the library views**
- **Position on the cover** — top left, top right, bottom left or bottom right.

## 3. Save and apply

**Save and apply** stores the settings and updates the tags of all items straight away; the message
next to the button tells how many items changed. Reload the web client to see the new badges.

## When badges are updated

The tags of *Folder*, *Audio file tag* and *Technical information* badges are updated:

- after every **library scan** (as a post-scan task),
- about 10 seconds after an item is **added or updated** (for example when you refresh a single film),
  including its album, season and series,
- when you click **Save and apply**,
- every day at 04:00, with the scheduled task **Apply media badges** (*Dashboard → Scheduled tasks*,
  category *Media Badges*); you can change the time or run it by hand there.

The web client reloads the badge list every minute.

## Technical information values

| Property | Values |
|---|---|
| Resolution | `8K`, `4K`, `1080p`, `720p`, `SD`. Width decides first, so cropped films (e.g. 3840×1600) keep their class. |
| Dynamic range | `SDR`, `HDR` (any HDR format), `HDR10`, `HDR10+`, `Dolby Vision`, `HLG`, and Jellyfin's own names such as `DOVIWithHDR10`. |
| Video codec | Codec and profile: `hevc`, `h264`, `av1`, `vp9`, `Main 10`… |
| Audio format | Codec, profile and channel layout of **any** audio track: `truehd`, `Dolby TrueHD`, `eac3`, `Dolby Digital Plus`, `ac3`, `Dolby Digital`, `dts`, `DTS-HD MA`, `Atmos` (with *Exact value* unticked), `flac`, `5.1`, `7.1`… |
| Container | `mkv`, `mp4`, `avi`, `flac`, `mp3`… |

## Examples

| Badge | Applies to | Source | Settings |
|---|---|---|---|
| CD | Albums | Folder | `/media/music/cd` |
| Vinyl | Albums | Audio file tag | `MEDIA` contains `Vinyl` |
| 4K | Movies, series, episodes | Technical information | Resolution = `4K` |
| HDR | Movies, series, episodes | Technical information | Dynamic range = `HDR` |
| DV | Movies | Technical information | Dynamic range = `Dolby Vision` |
| Atmos | Movies | Technical information | Audio format contains `Atmos` (exact value unticked) |
| Hi-Res | Albums | Jellyfin tag | tag `Hi-Res` set by hand |
| Holidays | Photos, photo albums | Folder | `/media/photos/2024 Holidays` |
| New | Movies | Date added | last 30 days |
| Upgraded | Movies, episodes | File replaced | last 30 days |
| 1080p | Movies | Technical information | Resolution = `1080p`, *Show badge* unticked (filter button only) |

## Merging libraries

A Jellyfin library can have several folders, so you no longer need one library per format:

1. *Dashboard → Libraries*, edit the library you keep (e.g. *Music* or *Movies*).
2. Add the folder of the other library (e.g. `/media/music/vinyl`, `/media/Movies4K`).
3. Remove the library you no longer need.
4. Create a badge that tells them apart: by **folder** (the old library folder) or, for films, by
   **technical information** (4K).

Check playlists, collections and favourites afterwards.

## Clients

The badges and the filter buttons are drawn by a small script that the plugin adds to the web client
**in memory** — the web folder is not modified, so it works in Docker/Kubernetes where it is read-only.

| Client | Badges and buttons | Tags |
|---|---|---|
| Web client | ✔ | ✔ |
| Jellyfin Media Player / Jellyfin desktop, Android, Android TV (embed the web client) | ✔ | ✔ |
| Third-party clients (Finamp, Symfonium, Infuse, Swiftfin, Kodi…) | ✘ | ✔ where they show or filter by tags |

## FAQ

**I don't see any badge.**
Reload the web client with Ctrl+F5 after installing or updating. If items still have none, click
**Save and apply** (or run a library scan) so the tags are written. Check that the badge is enabled,
applies to that item kind and that its source matches (the tag is visible on the item page).

**I removed a badge tag by hand and it came back.**
Tags of *Folder*, *Audio file tag* and *Technical information* badges are managed by the plugin. To
control a tag yourself, use a *Jellyfin tag* badge.

**I renamed or deleted a badge. What happens to the old tag?**
It is removed from all items on the next *Save and apply*. Tags of *Jellyfin tag* badges are never
removed.

**A series shows "4K" but only some episodes are 4K.**
Tick **Every track / episode** in the badge if all of them must be 4K.

**Does the plugin change my files?**
No. It only reads them (audio file tags) and writes Jellyfin tags in Jellyfin's database. An NFO or
metadata refresh with *Replace all metadata* may clear the tags; they come back a few seconds later.

**How do I uninstall it cleanly?**
Remove (or disable) all badges and click **Save and apply** so the managed tags are removed, then
uninstall the plugin and restart Jellyfin.

**Does it work with a base URL or behind a reverse proxy?**
Yes. The script is loaded with a path relative to the web client.
