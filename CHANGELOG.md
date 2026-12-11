# Changelog

Todas las modificaciones relevantes de WithNotch. El formato sigue
[Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y el proyecto usa
[Versionado Semántico](https://semver.org/lang/es/).

## [1.0.0] — 2026-12-11

### Añadido

- Isla dinámica con estados colapsado y expandido, click-through, multimonitor y ocultado en pantalla completa.
- Multimedia por SMTC (carátula, título, artista, álbum, progreso y seek), volumen maestro y mezclador por aplicación con WASAPI.
- Monitorización de CPU, RAM, red, batería y tiempo encendido con sparklines.
- Notificaciones internas con niveles, contador de no leídas y globos opcionales de la bandeja.
- API HTTP local en `127.0.0.1` (`/health`, `/state`, `/notify`, `/timer`, `/pomodoro`, `/media`) y cliente `scripts/withnotch.ps1`.
- Temporizadores múltiples y Pomodoro con fases, ciclos y autoarranque.
- Historial de portapapeles con texto, imágenes y archivos, fijados persistentes.
- Detección de descargas en curso y recientes.
- Notas con autoguardado y ventanas flotantes restaurables.
- Overlay de juego con mira y HUD, y foco accesible con radio, intensidad y anillo.
- Ajustes en vivo: acentos, opacidad del vidrio, animaciones, monitor, arranque con Windows y API local.
- Instalador con Inno Setup y workflow de release por etiqueta.

### Cambiado

- El producto pasa de llamarse **Notch** a **WithNotch**: ensamblados, espacios de nombres, carpeta de datos (`%AppData%\WithNotch`, con migración automática desde `%AppData%\Notch`), icono, registro de arranque, tareas, endpoints y scripts (`scripts\withnotch.ps1`).
- La cabecera del token pasa a `X-WithNotch-Token`.
- About muestra a Juan Marcos Bravo Medina (JMarc), creado desde Santiago de Cuba, con enlace a [linktr.ee/iam_jmarc](https://linktr.ee/iam_jmarc).

### Seguridad

- La API local rechaza (`403`) las peticiones con `Origin` o `Sec-Fetch-Site`: una página web ya no puede leer el estado ni enviar notificaciones.
- Se valida el `Host` de cada petición para bloquear el DNS rebinding.
- El token se compara en tiempo constante (`CryptographicOperations.FixedTimeEquals`).
- Límites de longitud en título, cuerpo, origen y etiquetas recibidos por la API.
- El registro elimina saltos de línea y recorta los textos de origen externo para que no se puedan falsificar entradas.
- Nuevo `SECURITY.md` con el modelo de amenazas y el canal de reporte.

### Corregido

- El token de la API ahora se puede definir y borrar desde **Ajustes → API local**; antes solo existía en `settings.json`.
- El preflight `OPTIONS` responde `204` aunque haya token configurado, en lugar de `401`.
- Las descargas interrumpidas se marcan como tales y aparecen en "Recientes" en lugar de desaparecer sin rastro.
- Se eliminó el aviso duplicado de "API local no disponible".
- `ApiServer.Restart` ya no bloquea el hilo de la interfaz al cambiar de puerto.
- Se eliminó `ClipboardTextHistory`, un motor de textos sin uso real que solo mantenía sus propias pruebas.
- Se corrigió la documentación: se quitó `downloads.json` (nunca existió), se documentó `%AppData%\WithNotch\clipboard` y se actualizó el recuento de pruebas.
