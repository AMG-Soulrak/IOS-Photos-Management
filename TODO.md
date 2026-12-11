# TODO

Pendiente tras la ronda de pruebas y correcciones (nov. 2026). Lo ya corregido está fijado por `tests/IPhonePhotos.Tests/RegressionTests.cs`.

## Necesita decisión del propietario

- [ ] **Repositorio:** `origin/main` publica ≈13.000 archivos (SDK, caché NuGet, binarios) con rutas del perfil. Decidir: reescribir el historial o publicar un repo nuevo desde `main-limpio` (107 archivos).
- [ ] **Licencias:** pesos SCRFD/ArcFace (InsightFace) «solo investigación no comercial»: no redistribuirlos ni enlazarlos como parte del producto sin decidirlo. ImageSharp con licencia dividida (Six Labors). `readline.dll` (GPL-3) ya no se publica (ver bandeja). Completar la atribución de GeoNames (CC BY 4.0). Revisar con abogado la titularidad del código (art. 97.4 LPI).
- [x] **Integración (ciclo 1, rama `oficina/iosphotos-c1`):** la lista de ciudades GeoNames va embebida en la app (sin botón de descarga). `build-installer.ps1 -Personal` genera un instalador con los modelos de caras dentro (`-personal.exe`, 161 MB): solo uso propio, NO subir a GitHub. El instalador público sigue sin modelos.
- [x] **Ciclos 2-4 (rama `oficina/iosphotos-c1`, 2026-12-11):** «Prueba de humo (20 archivos)» en la ventana de copia y `iphotos humo` (20 archivos repartidos a una carpeta temporal, verifica y resume; probada con D:/Prueba fotos: 20 copiados, 20 idénticos, fechas y GPS de HEIC leídos). Pantalla **Inicio** (estado, última copia, sugerencias, primera vez). **Copia automática al conectar** (solo si ya hay una copia previa). **Segundo destino** (espejo con SHA-256, solo añade; aviso a los 30 días). Filtro de tipo en el Álbum (con/sin lugar, capturas, Live Photos). «Copiar registro». **Sin probar con un iPhone real.**
- [x] ~~Pendiente de la propuesta~~: hecho en las tandas 2 y 3 (ver líneas siguientes).
- [ ] **Privacidad:** README y aviso de Personas dicen «solo en este PC»; revisar el texto con `legal-privacidad` y valorar un aviso propio para Repetidas (ahora ya no analiza caras sin consentimiento).
- [x] **Congelación de funciones:** levantada para las Fases 1-2 (v1.6: copia, conexión, informe, fechas, JPG, ediciones). Álbumes, personas, repetidas y descartes siguen sin crecer.

## v1.6: pruebas manuales con el iPhone 13 (pendientes, nada de esto se ha probado en hardware)

- [ ] **Conexión WPD:** con el iPhone bloqueado, sin «Confiar», tras pulsar «No confiar» y sin Apple Devices: ¿el asistente da la causa correcta? (Con WPD solo se distingue «no se ve» / «no enseña fotos»; las causas finas salen de AFC.)
- [ ] **Copia completa** de la biblioteca real (≥ 1.000 elementos, con vídeos y Live Photos): tiempo, «X de Y · velocidad · tiempo restante» y lista «no copiados».
- [ ] **Corte de cable** a mitad y reanudación: espera, «Continuar», nada repetido (`CompletedCopies` solo lo comprueba en simulación).
- [ ] **iCloud optimizado** activado: ¿qué ve WPD/AFC de las fotos que solo están en iCloud? Hoy la app dice «no se pudo comprobar»; si alguna técnica da el recuento real, implementar `ICloudStateReporter` en ella.
- [ ] **Fechas reales:** falta confirmar con HEIC y MOV reales del iPhone 13 que «Año\Mes» sale por fecha de captura (el MOV ya lee `com.apple.quicktime.creationdate` con zona antes de `mvhd`; probado solo con MOV sintético).
- [ ] **HEIC → JPG** con y sin «Extensiones de imagen HEIF»; aviso tras copiar.
- [ ] **IMG_E / .AAE** reales: ¿el iPhone los entrega así por WPD con «Conservar originales»?
- [ ] **Ventanas nuevas** (no hay pruebas automáticas de interfaz): «Ayuda de conexión» (reintento cada 4 s, «Diagnóstico», Microsoft Store), panel de error con «Detalles», vista grande (zoom, F11, ← →, Esc, HEIC, memoria al cerrar), botón «ampliar» con ratón, teclado y lector de pantalla, modo oscuro.

## v1.6: pendiente

- [ ] La guía de iOS cita rutas de Ajustes sin verificarlas en la versión de iOS del usuario.
- [ ] En el álbum, Espacio sigue marcando la foto (no la abre) para no romper la selección con teclado; Intro y doble clic abren la vista grande.
- [x] La fecha de captura de vídeo lee `com.apple.quicktime.creationdate` (hora del lugar, con zona) antes de `mvhd` (prueba con MOV sintético; falta confirmarlo con un MOV real del iPhone 13).
- [x] Commits de la v1.6 agrupados por capa: no se rehace (reescribir el historial otra vez no compensa; el historial ya se limpió una vez). Cerrado sin hacer.

## Seguridad

- [x] **DLL de AFC (v1.7):** ya no se rastrea `%TEMP%\.net` ni `DOTNET_BUNDLE_EXTRACT_BASE_DIR`. Se toma la carpeta exacta de extracción (`NATIVE_DLL_SEARCH_DIRECTORIES`, comprobado con una app de un solo archivo), se copian a `%LOCALAPPDATA%\IPhonePhotos\native\1.3.17\` solo las DLL cuyo SHA-256 es el del paquete iMobileDevice-net 1.3.17, y se carga solo de ahí (con segunda comprobación justo antes). **Límite:** otro proceso del mismo usuario puede escribir en `%LOCALAPPDATA%` entre la comprobación y la carga (ventana mínima). Al cambiar de versión del paquete hay que regenerar los hashes de `NativeVault`.
- [x] **SQLitePCLRaw/SQLite:** actualizado a `Microsoft.Data.Sqlite` 8.0.34 + `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 (SQLite 3.54.0 en `e_sqlite3.dll`, ≥ 3.50.2: CVE-2025-6965). `dotnet list package --vulnerable --include-transitive` sin avisos en los 4 proyectos (en pruebas se fijaron `System.Net.Http` 4.3.4 y `System.Text.RegularExpressions` 4.3.1, que arrastraba `Microsoft.NET.Test.Sdk`). 132 pruebas en verde; falta ver la CI en GitHub y probar la lectura de una copia de seguridad real.
- [x] **CI (v1.7):** falla si `dotnet list package --vulnerable --include-transitive` encuentra paquetes vulnerables o no puede consultar. Si los avisos de NuGet marcan SQLitePCLRaw 2.1.6, el CI se pondrá en rojo hasta actualizarlo (no se pudo comprobar sin red).
- [x] **Modelos ONNX (v1.7):** SHA-256 al cargarlos contra los de los paquetes NuGet del README. Decisión: nombre conocido con otro contenido → no se carga (y se dice por qué); modelo con otro nombre (otro `arcface*.onnx`) → se usa y se muestra su hash en Personas y en el registro.
- [x] **`LocalRelativePath` (v1.7):** también se valida al leer: `ManifestStore` descarta rutas locales que salen de la carpeta (la copia elige otra dentro) e ignora registros con ruta de dispositivo insegura.
- [x] **Registro de errores (v1.7):** `iphotos-error.log` sustituye por defecto la carpeta temporal, la del perfil y el nombre de usuario. Las rutas fuera del perfil y los nombres de archivo se conservan.

## Rendimiento

Medido con `dotnet test --filter Category=Perf` (datos sintéticos, PC de 24 hilos, nov. 2026).

- [x] **Miniaturas (v1.7):** la cuadrícula del álbum solo guarda la imagen de las miniaturas visibles y 3 filas alrededor; las demás se sueltan y se vuelven a decodificar al acercarse. «Mostrar más» añade cuadros a la colección en vez de recrearlos todos. Los cuadros (sin imagen) siguen creándose todos: WPF no trae un panel envolvente virtualizado. **Memoria no medida** (no hay prueba de interfaz).
- [x] **Recarga tras cada operación (v1.7, medido, no se cambia):** `Album.Load` con la caché hecha tarda 12-14 ms con 1.200 fotos (frío 68-123 ms) y mover 50 fotos a un álbum 21-32 ms. Con las miniaturas soltadas fuera de la vista, recargar solo decodifica lo visible. Actualizar los datos en memoria sin releer no compensa el riesgo.
- [ ] **Personas:** medido 43-55 ms/foto con JPEG de 12 MP sin caras (decodificar + detector, `PeoplePerfTests`). Dos analizadores con modelos propios a la vez fueron ≈1,7 veces **más lentos** (ONNX Runtime ya reparte cada análisis entre núcleos), así que no se paraleliza. El ≈0,8 s/HEIC citado antes está sin medir en esta máquina: medir con HEIC reales con caras (WIC + ArcFace) antes de tocarlo.
- [x] **Repetidas:** medido y descartado el cambio de decodificar una vez (ver «Rendimiento: Repetidas» más abajo): la apertura extra solo de cabecera es el 1-4 % del coste.
- [x] **Renombrado de álbum (v1.7):** los cambios del manifiesto se preparan antes, se guardan en una sola transacción de LiteDB y, si fallan, la carpeta vuelve a su nombre. Un corte de luz entre renombrar la carpeta y guardar sigue pudiendo desparejarlos (la reconciliación de `FileMover` lo corrige al siguiente movimiento). La vuelta atrás no tiene prueba automática.

## Interfaz y accesibilidad

- [ ] Probar con teclado real (Tab, flechas, Espacio, Intro, tecla de menú) y con un lector de pantalla; las miniaturas ya tienen nombre accesible pero el `Border` contenedor no aparece como control.
- [x] **Alternativa de teclado (v1.7):** botón y opción de menú «Mover a álbum…» (menú con los álbumes, flechas e Intro); la tecla de menú o Mayús + F10 abre el menú de la miniatura y el de la lista de álbumes; F2 cambia el nombre del álbum. Sin probar con teclado real.
- [x] **Selección (v1.7):** marca ✓ además del borde; el borde y la marca usan el acento del modo (#5AA3F0 en oscuro) con `OnAccent` encima.
- [ ] Barras de desplazamiento y menús del sistema siguen claros en modo oscuro (los cuadros de mensaje ya son propios, `Dialog`). Restilarlos es un rediseño del tema.
- [x] **Barras de progreso (v1.7):** nombre accesible en todas; LiveSetting también en los estados de Copiar, Repetidas, Organizar y Descartar.
- [x] **Textos (v1.7):** ninguno por debajo de 12 px (etiquetas de miniatura, LIVE, Descartar). Estados vacío y de error del álbum más claros. Pendiente: tamaños de título inconsistentes.
- [x] **960×700 comprobado con captura** (prueba `A_960x700_...`, 2026-12-11): el filtro de tipo apretaba el título y los botones del Álbum («Selecc», «Quitar»); se pasó debajo del título. La sugerencia larga de Inicio se cortaba; ahora parte líneas. **Contraste del botón principal**: el estilo general del texto lo pintaba con el color de texto (2,4:1 en oscuro); ahora usa su propio color (≥ 4,5:1 en los dos modos, visto en captura). Efecto visible: los botones de texto («+ Nuevo álbum», «Buscar versión nueva…») salen en azul, como pedía su estilo.

## Calidad

- [x] Pruebas de interfaz (FlaUI, `Category=Ui`): 10 en verde en local (Inicio, Álbum, «Ampliar» + Esc, nombres accesibles, barra lateral, Revisar, Tab, ayuda de conexión, 960×700, asistente de primera vez). **Faltan:** asistente de conexión con dispositivo simulado (la app no permite inyectar uno) y arrastre. «Nuevo álbum → marcar todas → Mover a álbum» ya tiene prueba (`AlbumMoveTests`, comprueba en disco que las 6 fotos acaban en la carpeta del álbum). La CI de GitHub aún no las ha ejecutado. Con `IPHOTOS_UI_CAPTURES=<carpeta>` guardan capturas de Inicio (dos modos) y Álbum a 960×700.
- [ ] Sin probar: iPhone real (WPD/AFC), copia de seguridad con datos reales, teclado real, modo oscuro, DPI, instalador, rutas > 260 caracteres, «Organizar por lugar» de principio a fin (con fotos con GPS), detección de documentos con fotos reales, bibliotecas de 5.000+ fotos reales.
- [ ] Core depende de WPF (`UseWPF`). La regla «una operación a la vez» ya vive en Core (`LibraryGate`); en la interfaz solo quedan las dos líneas que piden el turno y muestran el mensaje en el estado de cada página (9 sitios). No se ha tocado en v1.7: juntarlas solo movería esas dos líneas.
- [x] Prueba inestable diagnosticada y arreglada: con la CPU saturada fallaba ~1 de cada 3 ejecuciones completas por una carrera de LiteDB al crear por primera vez el mapeo de `FileRecord` («Member RelativePath not found on BsonMapper»; afectaba a cualquier prueba que abriese el manifiesto). `ManifestStore` lo precalienta en un constructor estático. Tras el arreglo: 0 fallos en 16 ejecuciones con carga (antes 4 de 12 y 3 de 14). Sin prueba determinista propia: la carrera depende del reparto de hilos.
- [x] ADR-0001 escrito (`docs/adr/`, reconstruida a posteriori) y comentario desactualizado de `CaptureDate` corregido; revisados los demás comentarios de `shortcut`/versiones: siguen siendo ciertos.
- [x] «Organizar por lugar»: se ignoran los barrios y distritos de GeoNames (código `PPLX`, y `PPLQ`/`PPLW`/`PPLH`); Barcelona ya no sale como «Eixample» (prueba con datos sintéticos; sin probar con la lista real descargada).

## Rendimiento: Repetidas (medido 2026-12-01)
- [x] **Descartado: «decodificar una vez por archivo» en Repetidas.** `DuplicateService.Compute` abre cada archivo dos veces (una solo para leer ancho y alto, otra para decodificar a 256 px). Medido con 120 JPEG sintéticos de 4032×3024 (`DuplicatePerfTests`, `Category=Perf`, 3 ejecuciones): `Find` entero = 10,4 / 18,8 / 15,8 ms por foto (4 hilos); la apertura de solo cabecera, en serie, = 0,3 / 0,5 / 0,4 ms por foto, es decir, entre el 1 % y el 4 % del coste. Quitarla ahorraría eso como máximo y obligaría a escalar después de decodificar (más lento que `DecodePixelWidth`). No se cambió el código. **No medido:** HEIC real (aquí no hay HEIC de prueba ni se sabe cómo se comporta el códec HEIF al abrir solo la cabecera) y la segunda decodificación de `FaceAnalyzer` (solo con Personas activa y los modelos instalados).

## Compilación: Windows Defender borra `idevicerestore` (2026-12-01)
- [x] El paquete iMobileDevice-net trae binarios de macOS/Linux; Defender borra `runtimes/osx-x64/native/idevicerestore` (ThreatID 2147818681, detectado desde el 25-11) también de la caché de NuGet, y `dotnet build` fallaba con MSB4018/FileNotFoundException en `GenerateDepsFile` (y MSB3030 al copiar) para quien usa la caché de usuario `~/.nuget/packages`. `Directory.Build.targets` quita antes de generar el `.deps.json` y de copiar los binarios `runtimes/osx*` y `runtimes/linux*` de ese paquete. Comprobado: `dotnet test IPhonePhotos.sln -c Release --filter "Category!=Perf"` = 132 en verde con la caché de usuario rota y con la del proyecto (`NUGET_PACKAGES=.nuget\packages`). No se tocó la configuración de Defender.

- [x] **2.ª tanda (rama `oficina/iosphotos-c2`, 2026-12-11):** cuadros de mensaje propios (`Dialog`), asistente de primera vez (3 pasos), pestaña «Revisar», «Qué puedes liberar en el iPhone» (solo lista, `FreeUpReport`), exportar reducido, deshacer la última limpieza (`UndoJournal`), vídeos enormes (≥ 500 MB) en Inicio, «Instalar con winget» (con confirmación; id de la Store sin verificar). Sin hacer: miniatura y duración de vídeos, recibos como categoría, aviso en la bandeja del sistema, libheif, copias de iTunes cifradas, actualización vía Release, pruebas de interfaz de contraste/Tab/asistente de conexión. La lista «Por lugar» del Álbum ya da recuentos y miniaturas.
- [x] **3.ª tanda (rama `oficina/iosphotos-c3`, 2026-12-11):** recibos como categoría («¿Recibo?», papel ≥ 1,7 de alto/ancho), aviso de Windows (globo de la bandeja, `Notify`) al terminar la copia con la ventana en segundo plano, «Buscar versión nueva» (solo al pulsar y confirmar; consulta la última Release en GitHub), pestaña Vídeos en Revisar (miniatura, duración, enormes marcados), prueba de interfaz del orden de Tab. **Sin verificar a la vista:** el globo, las miniaturas de vídeo y el asistente (necesitan ver la pantalla). Siguen sin hacer: libheif y copias de iTunes cifradas (decisiones en la bandeja, puntos 18 y 19), la prueba de interfaz del asistente de conexión (la del asistente de primera vez ya existe; el contraste del modo oscuro ya tiene prueba: `ThemePaletteTests`).
- [x] **Vídeos vistos con archivos reales (2026-12-11):** con un MP4 y un MOV de `D:\Prueba fotos` (copiados a una carpeta temporal) la pestaña Vídeos saca miniatura y duración. **Arreglado:** los vídeos grabados en vertical salían girados 90° (el reproductor de Windows ignora el giro de «tkhd»); `CaptureDate.ReadRotation` lo lee y `LiveFrameGrabber` lo aplica, así que también sale bien el fotograma de Live Photos. Para repetirlo: `IPHOTOS_UI_VIDEOS=<vídeo1;vídeo2>` e `IPHOTOS_UI_CAPTURES=<carpeta>`.
- [x] Pruebas de interfaz que fallaban a veces («Ampliar + Esc», «960×700»): eran varias clases con su propia ventana ejecutándose a la vez y quitándose el foco. Se desactivó el paralelismo en `IPhonePhotos.UiTests` (`AssemblyInfo.cs`); 3 de 3 en verde con toda la solución.
