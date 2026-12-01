# Bandeja «necesita al humano»

Formato: `n. [tipo] qué — por qué frena — recomendación — qué se necesita de ti`. Tipos: decisión · acción tuya · listo para fusionar · propuesta.
Actualizada: 2026-12-01.

## Listo para fusionar
1. [listo para fusionar] Rama `oficina/ios-001` (4 commits locales, sin push): fecha de captura de vídeo con `com.apple.quicktime.creationdate`; arreglo de la prueba inestable (carrera de LiteDB al mapear `FileRecord`); ADR-0001; SQLite 3.54.0 (Microsoft.Data.Sqlite 8.0.34, SQLitePCLRaw 2.1.14) y paquetes de pruebas fijados — por qué frena: no se hace push hasta decidir visibilidad/historial — recomendación: fusionar con `--ff-only` a `main` y dejar que la CI lo confirme — necesitas: decir «fusiona y sube» (hoy 132 pruebas en verde en local; la CI de GitHub aún no lo ha visto).

## Decisiones
2. [decisión] **Visibilidad del repositorio** — está **público temporalmente** desde 2026-11-27 (con la Release v1.6.0 y el instalador); GitHub puede conservar en caché commits antiguos (con correo y UDID real) — recomendación: volver a privado en cuanto termines de probar el instalador en el otro PC; si se publica de verdad, antes pedir a GitHub Support la purga de caché — necesitas: decir si vuelve a privado ya o cuándo.
3. [decisión] **Licencia de los pesos InsightFace (SCRFD/ArcFace)** — «solo investigación no comercial»; hoy no se distribuyen ni van en el instalador — recomendación: mantenerlos como descarga opcional del usuario y no enlazarlos como parte del producto; si algún día se vende, cambiar de modelo — necesitas: confirmar que sigue siendo proyecto personal sin venta.
4. [decisión] **ImageSharp (Six Labors, licencia dividida)** — gratis solo para código abierto/uso permitido por su licencia; el proyecto es MIT y personal — recomendación: aceptar la licencia dividida mientras sea abierto y no comercial; si se vende, comprar licencia o cambiar de librería — necesitas: aceptarlo explícitamente.
5. [decisión] **`readline.dll` GPL-3** — cuya presencia obliga a cumplir GPL si se distribuye — recomendación: comprobar de dónde viene y quitarla si no hace falta, o documentarlo en `THIRD-PARTY-NOTICES.md` — necesitas: decidir si se retira (lo compruebo si me lo pides).
6. [decisión] **Atribución GeoNames (CC BY 4.0)** — falta completarla en avisos y en la app — recomendación: añadirla (enlace + licencia + «cambios realizados») — necesitas: nada, salvo OK para tocar los textos públicos.
7. [decisión] **Titularidad del código (art. 97.4 LPI) y titular de la licencia MIT** — por si el desarrollo se hizo con medios de un empleador; el titular en `LICENSE` figura como «AMG-Soulrak» — recomendación: revisarlo con abogado antes de publicar de forma estable — necesitas: confirmar titular y consultar.
8. [decisión] **Texto de privacidad definitivo** — README y aviso de Personas dicen «solo en este PC» — recomendación: revisión con `legal-privacidad` antes de publicar — necesitas: aprobar el texto.

## Acciones tuyas (hardware o instalador)
9. [acción tuya] **Pruebas manuales con el iPhone 13** (lista en `TODO.md`): conexión WPD (bloqueado, sin «Confiar», «No confiar», sin Apple Devices), copia de ≥ 1.000 elementos con vídeos y Live Photos, corte de cable y reanudación, iCloud «Optimizar almacenamiento», MOV real para confirmar la fecha de captura — por qué frena: nada de esto se ha probado en hardware — recomendación: hacerlo antes de afirmar nada en README/marketing — necesitas: el iPhone y ~1 hora; pásame los resultados.
10. [acción tuya] **Probar el instalador v1.6.0** (Release del repo): instalar en el otro PC, abrir, ver el globo de ayuda en modo oscuro, que el asistente de conexión salga — por qué frena: no se ha instalado ni ejecutado el `.exe` generado — recomendación: probar antes de compartir el enlace — necesitas: instalarlo y decirme qué ves. Sin firmar: SmartScreen avisará.
11. [acción tuya] **Modo oscuro**: barras de desplazamiento, cuadros de mensaje y menús del sistema siguen claros — por qué frena: requiere ver la app en pantalla — recomendación: revisar con capturas — necesitas: tu visto bueno al criterio visual.
