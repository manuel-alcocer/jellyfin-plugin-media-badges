# Manual de Media Badges

*[English version](MANUAL.en.md)*

[![Donar con PayPal](https://img.shields.io/badge/Donar-PayPal-00457C?logo=paypal&logoColor=white)](https://www.paypal.com/donate/?hosted_button_id=6BPHS8S9PSWD2) Si el plugin te resulta útil, puedes apoyarlo con una [donación](https://www.paypal.com/donate/?hosted_button_id=6BPHS8S9PSWD2).

Media Badges es un plugin de Jellyfin que pone **distintivos** (CD, Vinilo, 4K, HDR, Dolby Vision,
Atmos o el texto que quieras) en álbumes, películas, series, episodios y fotos del cliente web de
Jellyfin, y añade **botones de filtro** a las vistas de las bibliotecas. Así puedes tener una sola
biblioteca y distinguir de un vistazo qué álbumes son CD y cuáles vinilos digitalizados, o qué
películas son 4K.

La interfaz está en **español** e **inglés** y sigue el idioma de visualización configurado en
Jellyfin.

- [Instalación](#instalación)
- [Qué obtienes](#qué-obtienes)
- [Conceptos](#conceptos)
- [1. Configurar los distintivos](#1-configurar-los-distintivos)
- [2. Opciones de visualización](#2-opciones-de-visualización)
- [3. Guardar y aplicar](#3-guardar-y-aplicar)
- [Cuándo se actualizan los distintivos](#cuándo-se-actualizan-los-distintivos)
- [Valores de la información técnica](#valores-de-la-información-técnica)
- [Ejemplos](#ejemplos)
- [Unir bibliotecas](#unir-bibliotecas)
- [Clientes](#clientes)
- [Preguntas frecuentes](#preguntas-frecuentes)

## Instalación

Necesitas **Jellyfin 12.x** y una cuenta de administrador.

**Desde el repositorio de complementos (recomendado)**

1. *Panel de control → Complementos → Repositorios → +* y añade:
   `https://raw.githubusercontent.com/manuel-alcocer/jellyfin-plugin-media-badges/main/manifest.json`
2. Instala **Media Badges** desde el *Catálogo* y reinicia Jellyfin.

**A mano**

Descarga `media-badges_<versión>.zip` de las
[releases](https://github.com/manuel-alcocer/jellyfin-plugin-media-badges/releases), descomprímelo en
`<config de jellyfin>/plugins/MediaBadges_<versión>/` y reinicia Jellyfin.

Después de reiniciar, **recarga el cliente web una vez** (Ctrl+F5, o deslizar para refrescar en las
apps) para que cargue el script del plugin. La configuración aparece en el menú lateral del panel de
control como **Media Badges**.

## Qué obtienes

**Distintivos en las portadas.** Cada álbum, película, serie, episodio o foto con un distintivo lo
muestra en su portada, esté donde esté: inicio, vistas de biblioteca, listas, "Más de…", búsqueda.

![Álbumes con distintivos](images/es/01-albums.png)

![Películas con distintivos](images/es/03-movies.png)

**Botones de filtro.** Junto al título de la vista de una biblioteca hay un botón por cada distintivo
presente en esa biblioteca, más **Todos**. Pulsa uno para ver solo los elementos con ese distintivo;
pulsa **Todos** para volver.

![Álbumes filtrados por un distintivo](images/es/02-albums-filtered.png)

Funcionan en todas las vistas de biblioteca que tienen el botón de filtro de Jellyfin: álbumes,
películas, series, episodios, fotos, vídeos musicales y vídeos. Los distintivos de las series se ven
en la serie y, si el distintivo se aplica también a episodios, en la vista de episodios.

![Series](images/es/04-series.png)

![Fotos](images/es/05-photos.png)

**Distintivos en la página del elemento**, junto al título.

![Página del elemento](images/es/06-item-page.png)

**Filtro de etiquetas nativo.** Los distintivos se guardan como etiquetas normales de Jellyfin, así que
también aparecen en el menú *Filtro → Etiquetas* del propio Jellyfin, en las etiquetas de la página
del elemento y en la búsqueda.

![Filtro nativo de etiquetas](images/es/07-native-tags-filter.png)

## Conceptos

| Concepto | Qué es |
|---|---|
| **Distintivo** | Un texto con un color, los tipos de elemento a los que se aplica y un origen que decide qué elementos lo llevan. |
| **Origen** | De dónde sale el distintivo: una carpeta, la información técnica de los ficheros, una etiqueta del fichero de audio o una etiqueta de Jellyfin que pones tú. |
| **Etiqueta de Jellyfin** | Cada distintivo se guarda como una etiqueta en los elementos. Por defecto, la etiqueta es el texto del distintivo. |
| **Etiqueta gestionada** | La etiqueta de un distintivo cuyo origen no es "Etiqueta de Jellyfin". El plugin la pone en los elementos que encajan y la quita del resto. |

## 1. Configurar los distintivos

Abre *Panel de control → Media Badges*.

![Configuración](images/es/08-settings.png)

La primera vez se crean cuatro distintivos: **CD** y **Vinilo** para álbumes (etiqueta `MEDIA` del
fichero de audio), y **4K** y **HDR** para películas, series y episodios (información técnica). Sus
textos siguen el idioma del servidor. Cámbialos, quítalos o añade más con **Añadir distintivo**.

Cada distintivo tiene:

| Campo | Significado |
|---|---|
| **Activo** | Los distintivos inactivos no se muestran y sus etiquetas se quitan (salvo si el origen es *Etiqueta de Jellyfin*). |
| **Mostrar distintivo** | Pinta el distintivo en las portadas y en la página del elemento. Desmárcalo para dejarlo solo como botón de filtro (y etiqueta). |
| **Botón de filtro** | Ofrece un botón de filtro para el distintivo en las vistas de las bibliotecas. |
| **Texto** | Lo que se ve en el distintivo y en el botón de filtro. |
| **Color** | Color de fondo. La vista previa junto al origen muestra cómo queda. |
| **Origen** | *Carpeta*, *Etiqueta del fichero de audio*, *Etiqueta de Jellyfin*, *Información técnica*, *Fecha de alta* o *Fichero reemplazado* (ver abajo). |
| **Se aplica a** | Tipos de elemento que pueden llevar el distintivo: álbumes, películas, series, temporadas, episodios, vídeos musicales, vídeos, fotos y álbumes de fotos. |
| **Etiqueta de Jellyfin que se escribe** | Etiqueta que se guarda en los elementos. Vacía = el texto. Útil si quieres un texto corto (p. ej. `LP`) pero una etiqueta descriptiva (p. ej. `Vinilo`), o la misma etiqueta en dos distintivos. |

### Origen: Carpeta

Los elementos que están dentro de una carpeta llevan el distintivo. El campo sugiere las carpetas de
tus bibliotecas.

![Distintivo por carpeta](images/es/11-badge-folder.png)

En los álbumes el plugin mira también las carpetas de las pistas, así que un álbum con canciones
repartidas en varias carpetas también encaja.

### Origen: Etiqueta del fichero de audio (álbumes de música)

Los álbumes cuyos ficheros de audio tienen una etiqueta con un valor llevan el distintivo. Solo se lee
la **primera pista** de cada álbum. La etiqueta por defecto es `MEDIA`, que MusicBrainz Picard rellena
con el formato de la edición (`CD`, `Vinyl`, `12" Vinyl`, `SHM-CD`, `Digital Media`…).

![Distintivo por etiqueta del fichero](images/es/09-badge-file-tag.png)

- **Nombre de la etiqueta**: el campo que se lee. Se admiten FLAC/Ogg (comentarios Vorbis), MP3
  (marcos ID3v2 `TXXX`, y `TMED` para `MEDIA`), M4A (átomos libres de iTunes) y etiquetas APE.
- **Valor** y **Valor exacto**: marcado, el valor tiene que ser igual (sin distinguir mayúsculas); sin
  marcar, basta con que lo contenga (`Vinyl` encaja con `12" Vinyl`, `CD` con `SHM-CD`).

Los resultados se guardan en caché por fichero y fecha de modificación, así que los re-escaneos son
rápidos.

### Origen: Información técnica

Usa lo que Jellyfin ya sabe de los ficheros después de escanearlos, así que no hay que etiquetar ni
mover nada.

![Distintivo por información técnica](images/es/10-badge-media-info.png)

- **Propiedad**: resolución, rango dinámico (HDR), códec de vídeo, formato de audio o contenedor. El
  campo *Valor* sugiere los valores habituales; mira
  [Valores de la información técnica](#valores-de-la-información-técnica).
- **Valor exacto**: igual que arriba.
- **Todas las pistas / episodios**: solo para álbumes, series y temporadas. Sin marcar, basta con un
  episodio o pista (una serie es "4K" si lo es algún episodio); marcado, deben cumplirlo todos.

### Origen: Fecha de alta

Los elementos añadidos a Jellyfin en los últimos **días** llevan el distintivo; por ejemplo, un
distintivo verde **Nuevo** en las películas añadidas en los últimos 30 días. Los álbumes, series y
temporadas también son nuevos si se les añadió una pista o episodio en esos días. Se usa la *fecha de
alta* de Jellyfin (la fecha del fichero o la del escaneo, según *Panel de control → Bibliotecas →
Visualización → Comportamiento de la fecha de adición*).

Los elementos dejan de ser nuevos con el tiempo, así que la tarea programada **Aplicar distintivos**
se ejecuta **todos los días a las 04:00** por defecto para quitarles el distintivo.

### Origen: Fichero reemplazado

Títulos que ya tenías y cuyo fichero se ha cambiado por otro en los últimos **días**; por ejemplo, un
distintivo **Mejorada** en una película que has vuelto a descargar con más calidad, sin cortes o en
otro idioma. El plugin no juzga qué fichero es mejor: cuenta cualquier reemplazo.

- El fichero anterior tiene que haber desaparecido. Si conservas los dos, la segunda copia es
  simplemente un elemento nuevo.
- El fichero nuevo puede llegar hasta 30 días después de borrar el anterior.
- Renombrar o mover un fichero, o editar sus etiquetas, no es un reemplazo.
- Los ficheros reemplazados dejan de contar como nuevos en los distintivos de *Fecha de alta* para
  los mismos tipos de elemento.
- Los álbumes, series y temporadas llevan el distintivo si se reemplazó alguna pista o episodio.
- Solo se detectan los reemplazos posteriores a guardar el distintivo. El plugin recuerda los
  ficheros en `Jellyfin.Plugin.MediaBadges.history.json`, en la carpeta de configuración de plugins.

### Origen: Etiqueta de Jellyfin

El distintivo se muestra en los elementos que ya tienen esa etiqueta, por ejemplo etiquetas que has
puesto a mano en *Editar metadatos* o que escribe otra herramienta. El plugin nunca pone ni quita
estas etiquetas.

## 2. Opciones de visualización

![Opciones de visualización](images/es/12-display.png)

- **Distintivos en portadas y listas**
- **Distintivos en la página del elemento**
- **Botones de filtro en las vistas de las bibliotecas**
- **Posición en la portada**: arriba a la izquierda, arriba a la derecha, abajo a la izquierda o abajo
  a la derecha.

## 3. Guardar y aplicar

**Guardar y aplicar** guarda la configuración y actualiza en el momento las etiquetas de todos los
elementos; el mensaje junto al botón dice cuántos elementos han cambiado. Recarga el cliente web para
ver los distintivos nuevos.

## Cuándo se actualizan los distintivos

Las etiquetas de los distintivos de tipo *Carpeta*, *Etiqueta del fichero de audio* e *Información
técnica* se actualizan:

- después de cada **escaneo de la biblioteca** (como tarea posterior al escaneo),
- unos 10 segundos después de que se **añada o actualice** un elemento (por ejemplo al refrescar una
  película), incluidos su álbum, temporada y serie,
- al pulsar **Guardar y aplicar**,
- todos los días a las 04:00, con la tarea programada **Aplicar distintivos** (*Panel de control →
  Tareas programadas*, categoría *Media Badges*); ahí puedes cambiar la hora o lanzarla a mano.

El cliente web vuelve a cargar la lista de distintivos cada minuto.

## Valores de la información técnica

| Propiedad | Valores |
|---|---|
| Resolución | `8K`, `4K`, `1080p`, `720p`, `SD`. Primero decide la anchura, así que las películas recortadas (p. ej. 3840×1600) conservan su clase. |
| Rango dinámico | `SDR`, `HDR` (cualquier formato HDR), `HDR10`, `HDR10+`, `Dolby Vision`, `HLG`, y los nombres propios de Jellyfin como `DOVIWithHDR10`. |
| Códec de vídeo | Códec y perfil: `hevc`, `h264`, `av1`, `vp9`, `Main 10`… |
| Formato de audio | Códec, perfil y canales de **cualquier** pista de audio: `truehd`, `Dolby TrueHD`, `eac3`, `Dolby Digital Plus`, `ac3`, `Dolby Digital`, `dts`, `DTS-HD MA`, `Atmos` (con *Valor exacto* sin marcar), `flac`, `5.1`, `7.1`… |
| Contenedor | `mkv`, `mp4`, `avi`, `flac`, `mp3`… |

## Ejemplos

| Distintivo | Se aplica a | Origen | Ajustes |
|---|---|---|---|
| CD | Álbumes | Carpeta | `/media/musica/cd` |
| Vinilo | Álbumes | Etiqueta del fichero de audio | `MEDIA` contiene `Vinyl` |
| 4K | Películas, series, episodios | Información técnica | Resolución = `4K` |
| HDR | Películas, series, episodios | Información técnica | Rango dinámico = `HDR` |
| DV | Películas | Información técnica | Rango dinámico = `Dolby Vision` |
| Atmos | Películas | Información técnica | Formato de audio contiene `Atmos` (valor exacto sin marcar) |
| Hi-Res | Álbumes | Etiqueta de Jellyfin | etiqueta `Hi-Res` puesta a mano |
| Vacaciones | Fotos, álbumes de fotos | Carpeta | `/media/fotos/Vacaciones 2024` |
| Nuevo | Películas | Fecha de alta | últimos 30 días |
| Mejorada | Películas, episodios | Fichero reemplazado | últimos 30 días |
| 1080p | Películas | Información técnica | Resolución = `1080p`, *Mostrar distintivo* sin marcar (solo botón de filtro) |

## Unir bibliotecas

Una biblioteca de Jellyfin puede tener varias carpetas, así que ya no necesitas una biblioteca por
formato:

1. *Panel de control → Bibliotecas*, edita la biblioteca que te quedas (p. ej. *Música* o *Películas*).
2. Añade la carpeta de la otra biblioteca (p. ej. `/media/musica/vinilos`, `/media/Peliculas4k`).
3. Elimina la biblioteca que ya no necesitas.
4. Crea un distintivo que las distinga: por **carpeta** (la carpeta de la biblioteca antigua) o, para
   películas, por **información técnica** (4K).

Revisa después las listas de reproducción, las colecciones y los favoritos.

## Clientes

Los distintivos y los botones de filtro los pinta un pequeño script que el plugin añade al cliente web
**en memoria**: no se toca la carpeta web, así que funciona en Docker/Kubernetes, donde es de solo
lectura.

| Cliente | Distintivos y botones | Etiquetas |
|---|---|---|
| Cliente web | ✔ | ✔ |
| Jellyfin Media Player / Jellyfin de escritorio, Android, Android TV (usan el cliente web) | ✔ | ✔ |
| Clientes de terceros (Finamp, Symfonium, Infuse, Swiftfin, Kodi…) | ✘ | ✔ si muestran o filtran por etiquetas |

## Preguntas frecuentes

**No veo ningún distintivo.**
Recarga el cliente web con Ctrl+F5 después de instalar o actualizar. Si los elementos siguen sin
ninguno, pulsa **Guardar y aplicar** (o lanza un escaneo de la biblioteca) para que se escriban las
etiquetas. Comprueba que el distintivo está activo, que se aplica a ese tipo de elemento y que su
origen encaja (la etiqueta se ve en la página del elemento).

**Quité a mano la etiqueta de un distintivo y ha vuelto a aparecer.**
Las etiquetas de los distintivos de tipo *Carpeta*, *Etiqueta del fichero de audio* e *Información
técnica* las gestiona el plugin. Para controlar tú una etiqueta, usa un distintivo de tipo *Etiqueta
de Jellyfin*.

**He renombrado o borrado un distintivo. ¿Qué pasa con la etiqueta antigua?**
Se quita de todos los elementos en el siguiente *Guardar y aplicar*. Las etiquetas de los distintivos
de tipo *Etiqueta de Jellyfin* nunca se quitan.

**Una serie sale como "4K" pero solo lo son algunos episodios.**
Marca **Todas las pistas / episodios** en el distintivo si deben serlo todos.

**¿El plugin modifica mis ficheros?**
No. Solo los lee (etiquetas de los ficheros de audio) y escribe etiquetas de Jellyfin en la base de
datos de Jellyfin. Un refresco de metadatos con *Reemplazar todos los metadatos* puede borrar las
etiquetas; vuelven a aparecer a los pocos segundos.

**¿Cómo lo desinstalo limpiamente?**
Quita (o desactiva) todos los distintivos y pulsa **Guardar y aplicar** para que se quiten las
etiquetas gestionadas; después desinstala el plugin y reinicia Jellyfin.

**¿Funciona con una URL base o detrás de un proxy inverso?**
Sí. El script se carga con una ruta relativa al cliente web.
