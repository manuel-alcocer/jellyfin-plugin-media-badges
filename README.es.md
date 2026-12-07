# Album Badges — plugin para Jellyfin

[🇬🇧 Read in English](README.md)

Ten **una sola biblioteca de música** y aun así distingue de un vistazo qué álbumes son **CD**,
cuáles son **vinilos digitalizados** (o lo que quieras distinguir), y filtra la biblioteca por ello.

![Vista de álbumes con distintivos](docs/images/albums.png)

- Un **distintivo** en la portada de cada álbum (y en la página del álbum) en el cliente web.
- **Botones de filtro rápido** (`Todos · CD · Vinilo`) en la vista de álbumes de las bibliotecas de música.
- Los distintivos son **configurables**, cada uno con uno de estos orígenes:
  - **Carpeta**: los álbumes que están dentro de una carpeta (p. ej. `/media/library/vinyl`).
  - **Etiqueta del fichero de audio**: los álbumes cuyos ficheros tienen una etiqueta con un valor,
    p. ej. `MEDIA=Vinyl` o `MEDIA=CD` como las escribe MusicBrainz Picard (Vorbis/FLAC, ID3v2
    `TMED`/`TXXX`, MP4, APE).
  - **Etiqueta de Jellyfin**: los álbumes que ya tienen una etiqueta de Jellyfin puesta a mano.
- El texto, el color y la posición de cada distintivo son configurables, y cada elemento (portadas,
  página del álbum, botones de filtro) se puede desactivar.

Requiere **Jellyfin 12.x**.

## Cómo funciona

Cada distintivo se guarda como una **etiqueta de Jellyfin** normal en el álbum. En los de tipo
*Carpeta* y *Etiqueta del fichero de audio*, el plugin pone la etiqueta a los álbumes que encajan
(y la quita de los que ya no encajan) después de cada escaneo, cada vez que se añade o actualiza un
álbum y al guardar la configuración. Como son etiquetas normales, también sirven en el menú nativo
*Filtro → Etiquetas* y en la búsqueda.

Los distintivos y los botones los pinta un pequeño script que el plugin añade al `index.html` del
cliente web **en memoria** (no se toca la carpeta web, así que funciona aunque sea de solo lectura,
como en Docker/Kubernetes). Funciona en el cliente web y en las apps que lo usan (Jellyfin Media
Player / escritorio, Android, Android TV); los clientes de terceros (Finamp, Symfonium…) no
muestran los distintivos, pero sí pueden usar las etiquetas.

> Las etiquetas de los distintivos de tipo *Carpeta* / *Etiqueta del fichero* las **gestiona** el
> plugin: si quitas una a mano vuelve a aparecer, y si borras o renombras el distintivo la etiqueta
> antigua se quita de todos los álbumes. Usa un distintivo de tipo *Etiqueta de Jellyfin* si
> prefieres gestionar tú la etiqueta.

## Instalación

1. En Jellyfin: *Panel de control → Complementos → Repositorios → +* y añade
   `https://raw.githubusercontent.com/manuel-alcocer/jellyfin-plugin-album-badges/main/manifest.json`
2. Instala **Album Badges** desde el *Catálogo* y reinicia Jellyfin.

O a mano: descomprime `album-badges_<versión>.zip` en
`<config de jellyfin>/plugins/AlbumBadges_<versión>/` y reinicia.

Después de reiniciar, **recarga el cliente web** (Ctrl+F5) una vez para que cargue el script.

## Configuración

*Panel de control → Album Badges* (tiene su propia entrada en el menú lateral).

La primera vez se crean dos distintivos que leen la etiqueta `MEDIA` de los ficheros:
**CD** (`MEDIA` contiene `CD`, así que `SHM-CD` o `HDCD` también valen) y **Vinyl** (`MEDIA` contiene `Vinyl`, así que `12" Vinyl` también vale).
Cámbialos o sustitúyelos por distintivos de tipo *Carpeta* si tus ficheros no están etiquetados.
**Guardar y aplicar** guarda la configuración y etiqueta los álbumes en el momento.

### Unir dos bibliotecas de música en una

Una biblioteca de Jellyfin puede tener varias carpetas. En *Panel de control → Bibliotecas*, edita
la biblioteca de música, añade la otra carpeta (p. ej. `/media/library/cd` y
`/media/library/vinyl`) y elimina la biblioteca antigua. Revisa después las listas de reproducción
y los favoritos.
