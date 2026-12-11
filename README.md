# WithNotch

**La isla dinámica de Windows que sí hace algo.**

WithNotch vive en la parte superior de tu pantalla como una isla discreta. Se expande cuando la necesitas y desaparece cuando no. Reúne multimedia, volumen, rendimiento del sistema, notificaciones, temporizadores, Pomodoro, portapapeles, descargas, notas y overlays en una sola interfaz rápida, ligera y sin telemetría.

<p align="center">
  <img src="docs/preview.png" alt="WithNotch expandido" width="900" />
</p>

<p align="center">
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows" />
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet" />
  <img alt="WPF" src="https://img.shields.io/badge/WPF-escritorio-5C2D91?style=flat-square" />
  <img alt="MIT" src="https://img.shields.io/badge/licencia-MIT-22C55E?style=flat-square" />
</p>

---

## Por qué WithNotch

- **Rápido de verdad.** WPF + .NET 8, servicios en segundo plano y renderizado ligero. Sin Electron, sin frameworks pesados, sin procesos web.
- **Hecho para Windows.** SMTC, WASAPI, RegisterHotKey, DWM, monitorización nativa y bandeja del sistema.
- **Privado por diseño.** Todo se queda en tu equipo: `%AppData%\WithNotch`. Sin cuentas, sin nube, sin telemetría.
- **Útil, no decorativo.** Cada módulo resuelve algo: cambiar de canción, ver la CPU, lanzar un temporizador, recuperar algo copiado, mantener una nota encima o jugar con una mira limpia.

## Características

### Isla dinámica
- Isla colapsada de 420 × 58 y expandida de 840 × 596, con vidrio oscuro, acentos y animaciones suaves.
- **Click-through** fuera de la isla: puedes seguir trabajando detrás de la ventana transparente.
- Siempre visible por encima de las demás ventanas, con soporte multimonitor y posición configurable.
- Se oculta automáticamente en pantalla completa si lo activas.
- Instancia única: abrir WithNotch de nuevo trae la isla al frente en lugar de duplicarla.
- Atajo global `Ctrl + Alt + Espacio` para abrir/cerrar. `Esc` para contraer.

### Multimedia y audio
- Control de reproducción mediante **SMTC** (Spotify, navegadores, YouTube Music, VLC, etc.).
- Carátula, título, artista, álbum, progreso y búsqueda dentro de la pista.
- Reproducir/pausar, anterior, siguiente y seek.
- Volumen maestro, silencio y medidor de picos en tiempo real.
- **Mezclador por aplicación** con volumen y mute individuales (WASAPI).

### Sistema
- CPU, RAM, red de subida/bajada, batería y carga, tiempo de actividad.
- Gráficas sparkline y actualizaciones periódicas de bajo coste.
- Aviso visual de batería baja y estado de carga.
- Accesos rápidos a Administrador de tareas y ajustes de red, energía y sonido.

### Notificaciones
- Historial interno con niveles (info, éxito, aviso, error), contador de no leídas y feed filtrable.
- **API HTTP local** para que cualquier script o herramienta envíe notificaciones a la isla.
- Globos opcionales de la bandeja del sistema.
- Peek automático al recibir una notificación, cambiar de canción, ajustar el volumen o copiar algo.

### Temporizadores y Pomodoro
- Varios temporizadores simultáneos, con etiqueta, pausa, reanudación y reinicio.
- Chips rápidos de 1, 3, 5, 10, 15, 25, 45 minutos.
- Pomodoro con enfoque, pausa corta y pausa larga, ciclos configurables, salto y autoarranque opcional.
- Avisos al terminar cada fase.

### Portapapeles
- Historial de textos e imágenes con vista previa.
- Duplicados que se mueven arriba en lugar de repetirse.
- Fijado de elementos que sobreviven al reinicio.
- Copia de vuelta al portapapeles con un clic.
- Límite configurable y captura desactivable.

### Descargas
- Detecta archivos temporales de descarga de Chrome/Edge, Firefox, Opera y uTorrent (`.crdownload`, `.part`, `.opdownload`, `.!ut`…).
- Muestra nombre limpio, progreso y carpeta de destino.
- Abre la carpeta de descargas desde la isla.

### Notas
- Notas rápidas dentro de la isla y **ventanas flotantes** que puedes dejar encima de otras apps.
- Colores, edición en vivo, persistencia automática y restauración de ventanas flotantes.
- Atajo `Ctrl + Alt + N` para crear una nota al instante.

### Overlays
- **Overlay de juego** ligero: mira personalizable, HUD opcional y click-through, en el monitor principal.
- **Foco accesible**: oscurece la pantalla y resalta una zona alrededor del cursor con radio, intensidad y anillo configurables.
- Atajos `Ctrl + Alt + G` y `Ctrl + Alt + A`.

### Ajustes
- Acentos (Aurora, Neon, Ember y más), opacidad del vidrio, animaciones.
- Inicio con Windows, abrir expandida, ocultar en pantalla completa.
- Monitor donde vive la isla, avisos del sistema, puerto y token de la API.
- Duraciones de Pomodoro, límite del portapapeles y restauración de valores.

---

## Instalación

### Opción 1: compilar desde el código

Requisitos:

- Windows 10 2004 o superior / Windows 11.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/jmarc9901/notch.git
cd notch
dotnet restore
dotnet build WithNotch.sln -c Release
dotnet run --project src/WithNotch.App/WithNotch.App.csproj
```

### Opción 2: generar un ejecutable autónomo

No requiere .NET instalado en el equipo destino:

```powershell
dotnet publish src/WithNotch.App/WithNotch.App.csproj -c Release -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o dist
```

El ejecutable queda en `dist\WithNotch.exe`. La primera vez crea su carpeta de datos en `%AppData%\WithNotch`.

### Opción 3: instalador

Con el ejecutable ya publicado en `dist`, genera un instalador con [Inno Setup 6](https://jrsoftware.org/isdl.php):

```powershell
ISCC.exe /DAppVersion=1.0.0 installer\withnotch.iss
```

Queda en `artifacts\WithNotch-Setup-x64.exe`, crea los accesos directos y permite arrancar con Windows. Una etiqueta `v*` dispara `.github/workflows/release.yml`, que compila, ejecuta las pruebas, firma el binario si existen los secretos `SIGNING_CERT_BASE64` y `SIGNING_CERT_PASSWORD`, y publica el ZIP portable y el instalador como release.

## Uso

| Acción | Atajo |
| --- | --- |
| Abrir o cerrar la isla | `Ctrl + Alt + Espacio` |
| Nueva nota flotante | `Ctrl + Alt + N` |
| Temporizadores | `Ctrl + Alt + T` |
| Iniciar o pausar Pomodoro | `Ctrl + Alt + P` |
| Overlay de juego | `Ctrl + Alt + G` |
| Foco accesible | `Ctrl + Alt + A` |
| Contraer la isla | `Esc` |
| Ocultar a la bandeja | botón de cerrar o icono de bandeja |

La ventana es transparente y **solo captura el ratón dentro de la isla**. Fuera de ella, los clics pasan a la aplicación que tengas detrás.

## API local

WithNotch expone una API HTTP en `http://127.0.0.1:43110` para automatizar notificaciones, temporizadores, Pomodoro y multimedia.

```powershell
# Salud
Invoke-RestMethod http://127.0.0.1:43110/health

# Notificación
$body = @{
  title  = "Build terminado"
  body   = "La compilación de WithNotch fue correcta."
  source = "CI"
  level  = "success"
} | ConvertTo-Json

Invoke-RestMethod http://127.0.0.1:43110/notify `
  -Method Post -ContentType "application/json" -Body $body
```

Endpoints:

| Método | Ruta | Descripción |
| --- | --- | --- |
| `GET` | `/health` | Estado básico, versión y puerto. |
| `GET` | `/state` | Estado actual de la isla, multimedia, sistema, Pomodoro y timers. |
| `POST` | `/notify` | Envía una notificación a la isla. |
| `POST` | `/timer` | Crea un temporizador (`minutes` o `seconds`). |
| `POST` | `/pomodoro` | `start`, `pause`, `toggle`, `skip`, `reset` o `status`. |
| `POST` | `/media` | `play`, `pause`, `toggle`, `next`, `previous` o `seek`. |

Detalles, ejemplos con `curl` y el esquema de `/state` en [docs/API.md](docs/API.md).

También incluye un cliente de línea de comandos:

```powershell
.\scripts\withnotch.ps1 notify -Title "Hola" -Body "Desde PowerShell" -Level success
.\scripts\withnotch.ps1 timer -Label "Té" -Minutes 3
.\scripts\withnotch.ps1 pomodoro -Action start
.\scripts\withnotch.ps1 media -Action next
```

## Arquitectura

```text
WithNotch.sln
├─ src/
│  ├─ WithNotch.Core/          Modelos, motores y utilidades sin UI
│  │  ├─ Models/           Ajustes, notas, notificaciones, media, sistema
│  │  ├─ Engines/          CountdownTimer, PomodoroEngine
│  │  └─ Utilities/        Formatters, CPU, red, historial, heurísticas
│  └─ WithNotch.App/           Aplicación WPF
│     ├─ Infrastructure/   SMTC, WASAPI, API, hotkeys, monitores, bandeja
│     ├─ ViewModels/       MVVM ligero, sin frameworks externos
│     ├─ Views/            Isla, páginas, notas y overlays
│     ├─ Controls/         Equalizer y mira personalizada
│     └─ Themes/           Sistema visual completo
└─ tests/
   └─ WithNotch.Core.Tests/    xUnit: 66 pruebas de lógica
```

- **Core** no depende de WPF y está cubierto por pruebas.
- **App** compone servicios en `AppHost`, mantiene la UI reactiva y usa P/Invoke solo donde Windows lo exige.
- **MVVM propio** (`ObservableObject`, `RelayCommand`) para evitar dependencias innecesarias.
- Los ajustes se guardan de forma atómica y con debounce.
- La API usa `TcpListener` en `127.0.0.1`, sin permisos de URL de Windows.

## Desarrollo

```powershell
# Compilar
dotnet build WithNotch.sln -c Release

# Ejecutar pruebas
dotnet test WithNotch.sln -c Release

# Solo el núcleo
dotnet test tests/WithNotch.Core.Tests/WithNotch.Core.Tests.csproj
```

Requisitos de desarrollo: Visual Studio 2022 (17.8+) o VS Code con C# Dev Kit, y .NET 8 SDK.

La interfaz está íntegramente en español; todavía no hay sistema de traducciones.

## Datos y privacidad

WithNotch guarda todo en `%AppData%\WithNotch`:

| Archivo | Contenido |
| --- | --- |
| `settings.json` | Preferencias y ajustes. |
| `notes.json` | Notas y posición de ventanas flotantes. |
| `clipboard.json` | Elementos fijados del portapapeles. |
| `clipboard\` | Imágenes fijadas del portapapeles, en PNG. |
| `logs/withnotch.log` | Diagnóstico local. |

No hay cuentas, analítica ni conexiones salientes. La API escucha únicamente en `127.0.0.1`. Puedes añadir un token en **Ajustes → API local** y enviarlo en la cabecera `X-WithNotch-Token`.

La API solo atiende a procesos del propio equipo: rechaza con `403` las peticiones que llegan desde un navegador (`Origin` o `Sec-Fetch-Site`) y las que usan un `Host` distinto de `localhost`/`127.0.0.1`, lo que bloquea el DNS rebinding. El detalle está en [SECURITY.md](SECURITY.md).

## Licencia

MIT © 2026 Juan Marcos Bravo Medina — [JMarc](https://linktr.ee/iam_jmarc). Consulta [LICENSE](LICENSE).

---

Hecho con cariño desde Santiago de Cuba. Si WithNotch te resulta útil, deja una estrella en el repositorio y pásate por [linktr.ee/iam_jmarc](https://linktr.ee/iam_jmarc).
