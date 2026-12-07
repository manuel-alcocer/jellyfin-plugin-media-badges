# Media Badges — plugin para Jellyfin

[🇬🇧 Read in English](README.md)

**Distintivos** configurables (CD, Vinilo, 4K, HDR, Dolby Vision, Atmos o lo que quieras) en
álbumes, películas, series, episodios y fotos del cliente web de Jellyfin, y **botones de filtro
rápido** en las vistas de las bibliotecas. Ten una sola biblioteca y distingue igualmente los CD de
los vinilos, o las películas 4K del resto.

![Vista de películas con distintivos](docs/images/movies.png)

- Un **distintivo** en cada portada (inicio, vistas de biblioteca, listas) y en la página del elemento.
- **Botones de filtro** (`Todos · 4K · HDR · 1080p`) junto al título de la biblioteca. Usan el filtro
  *Etiquetas* del propio Jellyfin, así que la paginación, el orden y el contador siguen funcionando.
- Cada distintivo se aplica a los **tipos de elemento** que elijas: álbumes, películas, series,
  temporadas, episodios, vídeos musicales, vídeos, fotos y álbumes de fotos.
- Cada distintivo sale de un **origen**:
  - **Carpeta**: los elementos dentro de una carpeta (p. ej. `/media/library/vinyl`, `/media/Peliculas4k`).
  - **Información técnica**: lo que Jellyfin ya sabe de los ficheros: resolución (8K, 4K, 1080p,
    720p, SD), rango dinámico (HDR, HDR10, HDR10+, Dolby Vision, HLG, SDR), códec de vídeo, formato
    de audio (Atmos, TrueHD, DTS, Dolby Digital, 5.1, 7.1…) y contenedor. En series, temporadas y
    álbumes basta con un episodio o pista, u opcionalmente todos.
  - **Etiqueta del fichero de audio** (álbumes de música): p. ej. `MEDIA=Vinyl` o `MEDIA=CD` como
    las escribe MusicBrainz Picard (Vorbis/FLAC, ID3v2 `TMED`/`TXXX`, MP4, APE).
  - **Etiqueta de Jellyfin**: los elementos que ya tienen una etiqueta puesta a mano.
- El texto, el color y la posición de cada distintivo son configurables, y portadas, página del
  elemento y botones de filtro se pueden desactivar por separado.

Requiere **Jellyfin 12.x**.

## Cómo funciona

Cada distintivo se guarda como una **etiqueta de Jellyfin** normal en el elemento. En los de tipo
*Carpeta*, *Información técnica* y *Etiqueta del fichero de audio*, el plugin pone la etiqueta a los
elementos que encajan (y la quita de los que ya no) después de cada escaneo, cada vez que se añade o
actualiza un elemento (actualizando también su álbum, temporada y serie) y al guardar la
configuración. Como son etiquetas normales, también sirven en el menú nativo *Filtro → Etiquetas* y
en la búsqueda.

Los distintivos y los botones los pinta un pequeño script que el plugin añade al `index.html` del
cliente web **en memoria** (no se toca la carpeta web, así que funciona aunque sea de solo lectura,
como en Docker/Kubernetes). Funciona en el cliente web y en las apps que lo usan (Jellyfin Media
Player / escritorio, Android, Android TV); los clientes de terceros (Finamp, Infuse, Swiftfin…) no
muestran los distintivos, pero sí pueden usar las etiquetas.

> Las etiquetas de los distintivos de tipo *Carpeta* / *Información técnica* / *Etiqueta del
> fichero* las **gestiona** el plugin: si quitas una a mano vuelve a aparecer, y si borras o
> renombras el distintivo la etiqueta antigua se quita. Usa un distintivo de tipo *Etiqueta de
> Jellyfin* si prefieres gestionar tú la etiqueta.

## Instalación

1. En Jellyfin: *Panel de control → Complementos → Repositorios → +* y añade
   `https://raw.githubusercontent.com/manuel-alcocer/jellyfin-plugin-media-badges/main/manifest.json`
2. Instala **Media Badges** desde el *Catálogo* y reinicia Jellyfin.

O a mano: descomprime `media-badges_<versión>.zip` en
`<config de jellyfin>/plugins/MediaBadges_<versión>/` y reinicia.

Después de reiniciar, **recarga el cliente web** (Ctrl+F5) una vez para que cargue el script.

## Configuración

*Panel de control → Media Badges* (tiene su propia entrada en el menú lateral).

La primera vez se crean cuatro distintivos: **CD** y **Vinyl** para álbumes (la etiqueta `MEDIA` de
los ficheros contiene `CD` / `Vinyl`, así que `SHM-CD` o `12" Vinyl` también valen), y **4K** y
**HDR** para películas, series y episodios (información técnica). Cámbialos, añade más o sustitúyelos
por distintivos de tipo *Carpeta*. **Guardar y aplicar** guarda la configuración y etiqueta los
elementos en el momento.

### Unir bibliotecas

Una biblioteca de Jellyfin puede tener varias carpetas. Para unir, por ejemplo, *Películas* y
*Películas 4k*: edita la biblioteca de películas en *Panel de control → Bibliotecas*, añade la otra
carpeta y elimina la biblioteca antigua. Un distintivo *4K* (por información técnica o por la carpeta
antigua) las sigue distinguiendo. Revisa después listas, colecciones y favoritos.
