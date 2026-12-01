# ADR-0001: Acceso al iPhone solo de lectura y con varias técnicas de conexión

- Estado: aceptada (reconstruida a posteriori a partir del código y del historial; la decisión es de v1.5)
- Fecha: 2026-12-01

## Contexto
Copiar fotos de un iPhone a Windows falla por muchas causas (controlador, cable, «Confiar», iCloud optimizado). Hasta v1.4 la app
también borraba del iPhone tras verificar; eso fue lo más arriesgado del producto y se retiró.

## Decisión
1. **Solo lectura sobre el iPhone.** Ninguna técnica escribe ni borra en el teléfono. Una barandilla en CI (`git grep`) falla si
   aparece una API de borrado en los accesos al dispositivo.
2. **Varias técnicas detrás de una interfaz** (`IDeviceBackend` / `IDeviceBackendProvider`): WPD/MTP, AFC (iMobileDevice) y copia de
   seguridad de Apple Devices/iTunes, más una carpeta local para pruebas. La app prueba en orden y usa la primera que abre.
3. **Copia verificada y reanudable**: SHA-256 en flujo, escritura en `.part` y renombrado, y un manifiesto local (LiteDB,
   `.iphotos\manifest.db`). Lo adoptado por nombre, tamaño y fecha consta como «adoptado, sin verificar» hasta una verificación a fondo.
4. **Liberar espacio lo decide el usuario** en la app Fotos; la app solo informa de qué está a salvo.

## Consecuencias
- (+) Una causa de pérdida de fotos menos y una promesa clara: «nunca escribe ni borra en tu iPhone».
- (+) Si una técnica falla, otra puede funcionar; las pruebas usan dispositivos simulados con fallos.
- (−) Más código y más superficie de mantenimiento (tres técnicas que dependen de Apple).
- (−) Sin borrado, quien quiere liberar espacio tiene un paso manual.
- El estado `FileState.Deleted` queda solo para leer manifiestos antiguos (se migra a `Verified`).

## Alternativas descartadas
- Borrar del iPhone tras verificar (v1.4): riesgo alto y poco valor frente a que lo haga el usuario.
- Una única técnica (solo WPD): falla en más equipos y no ofrece alternativa.
