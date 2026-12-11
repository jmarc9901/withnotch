# Droneotch - Guía de Promoción

## Acerca de Droneotch

**Droneotch** es una aplicación de escritorio moderna y elegante construida con .NET 8 WPF que transforma la experiencia del usuario en Windows con una isla dinámica, overlays multimedia, controles de volumen, timers, pomodoro, y mucho más. Es ligera, rápida y realmente útil.

**Enlaces:**
- Repositorio GitHub: https://github.com/jmarc9901/withnotch.git
- Licencia: MIT © 2026 Juan Marcos Bravo Medina (JMarc)
- creador: Juan Marcos Bravo Medina - Santiago de Cuba
- Linktree: https://linktr.ee/iam_jmarc

## Características Principales

### Isla Dinámica de Windows
- Isla superior centrada transparente con acentos dinámicos
- Tres tamaños: colapsada (420×58), expandida (840×596), y dimensión intermedia
- Click-through: el área fuera de la isla es transparente al cursor
- Glass oscuro con opacidad 0.97 por defecto

### Módulos Complejos
1. **Multimedia**: Control de reproducción (play/pause/next/previous), seek, ecualizador visual
2. **Volumen**: Control maestro con P/Invoke, sin OSD al arrancar (_masterKnown)
3. **Dispositivo**: Cambio de sesión de audio, selección de dispositivos
4. **CPU/RAM/Red/Batería**: Monitoreo en tiempo real con sparklines
5. **Notificaciones**: Feed interno + API HTTP local (TcpListener en 127.0.0.1:43110)
6. **Timers**: Countdown timers configurables
7. **Clipboard Peek**: Historial del portapapeles con captura de imágenes
8. **Descargas**: Monitor de descargas activas
9. **Notas flotantes**: Ventanas de notas que quedan encima de otras aplicaciones
10. **Pomodoro**: Técnica pomodoro integrada con sesiones
11. **Overlay de Juego**: Superposición ligera para juegos (FPS contador, posiciones)
12. **Overlay de Accesibilidad**: Enfoque para usuarios con necesidades especiales

### Atajos Globales Fijos
- `Ctrl+Alt+Espacio`: Colapsar/expandir isla
- `Ctrl+Alt+N`: Crear nueva nota
- `Ctrl+Alt+T`: Abrir timers
- `Ctrl+Alt+P`: Abrir pomodoro
- `Ctrl+Alt+G`: Abrir overlay de juego
- `Ctrl+Alt+A`: Enfocar accesibilidad
- `Esc`: Contraer isla

### API Local
- `GET /health`: Estado de la aplicación
- `GET /state`: Estado completo (page, expanded, media, system, pomodoro, timers, notifications, overlays)
- `POST /notify`: Enviar notificación con peek
- `/timer`: Crear/gestionar timers
- `/pomodoro`: Sesiones pomodoro (start/resume/pause/toggle/skip/reset/status)
- `/media`: Control de medios (play/pause/next/previous/seek)
- Token opcional: `X-Notch-Token` en cabecera

### Configuraciones Visuales
- Opacidad glass por defecto: 0.97
- Tarjetas sólidas: `#F0121520`
- Hover: `#FF1A1E29`
- Strong: `#FF232837`
- Texto secundario: `#FFB6BDCA`
- Muted: `#FF8C95A6`

### Rutas de Datos
- `%AppData%\Notch\` para settings, notas, clipboard, logs y pins
- Sin cuentas, analítica ni conexiones salientes

## Pantallas y Capturas

La captura hero `docs/preview.png` muestra la interfaz con fondo de gradiente oscuro, navegación por todas las páginas y el estado expandido de la isla.

## Instalación

### Desde GitHub
1. Clona el repositorio: `git clone https://github.com/jmarc9901/withnotch.git`
2. O descarga el ejecutable publicado en la sección "Releases"

### Ejecutable Self-Contained
El proyecto puede publicarse como ejecutable self-contained para Windows x64:
```bash
dotnet publish src/WithNotch.App/WithNotch.App.csproj -c Release -r win-x64 \
  --self-contained true -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
  -o dist
```

## Desarrollo

### Prerrequisitos
- .NET 8 SDK (versión 8.0.100 con rollForward: latestFeature)
- Node.js (para herramientas de Flutter, si se compila la app companion)

### Compilación y Pruebas
```bash
dotnet restore
dotnet build           # 0 advertencias, 0 errores
dotnet test            # 47 tests xUnit pasando
dotnet publish         # Genera ejecutable en dist/
```

### Estructura del Proyecto
```
Notch/
├── src/                    # Código fuente principal
├── tests/                  # 47 tests xUnit
├── docs/                   # Documentación API y capturas
├── scripts/                # notch.ps1 y notch.cmd (clientes CLI)
├── .github/workflows/      # CI/CD build.yml
├── LICENSE                 # MIT (jmarc9901)
├── README.md               # Documentación en español
└── withnotch.sln           # Solución Visual Studio
```

## Promoción en Redes Sociales

### Twitter/X
```
🚀 Acabo de lanzar Droneotch, la mejor aplicación isla para Windows con! 🌟

Características:
✅ Isla dinámica transparente con acentos Segoe Fluent
✅ Multimedia, volumen, sistema y monitoreo en tiempo real
✅ Timers, pomodoro, clipboard peek y descargas
✅ Overlays de juego y accesibilidad
✅ API local con 10 endpoints
✅ Atajos globales Ctrl+Alt+[NTPGA]

Hecho en Santiago de Cuba por @jmarc9901

📦 Descarga: https://github.com/jmarc9901/withnotch.git
#Notch #Windows #WPF #DOTNET #Productividad #SoftwareLibre
```

### Reddit
- r/Windows10, r/Windows11, r/WPF, r/programming, r/FluentUI
- Título: "Droneotch: A beautiful and useful Windows island app built with .NET 8 WPF"
- Incluir capturas pantalla y destacar los atajos únicos

### Dev.to / Medium
- Título: "Building a production-ready Windows island app with .NET 8 WPF"
- Contenido: Viaje de desarrollo, retos superados (accessviolation, audio thread, migration schema), features principales

### YouTube
- Reseña en video de 10-15 minutos mostrando todas las features
- Enfocarse en la fluidez, rendimiento, y utilidad práctica
- Incluir demostración de atajos y API local

### LinkedIn
- Publicación profesional sobre la arquitectura técnica
- Énfasis en .NET 8 WPF, MVVM sin frameworks pesados, 47 tests pasando
- Ideal para conectar con otros desarrolladores .NET

## Recursos para Creadores

### Medios y Capturas
- `docs/preview.png`: Captura hero (fondo gradiente oscuro)
- `docs/API.md`: Documentación completa de endpoints JSON
- Screenshots de cada página (Media, System, Notifications, Timers, Pomodoro, etc.)

### Enlaces Útiles
- Repositorio: https://github.com/jmarc9901/withnotch.git
- Issue Tracker: GitHub Issues del repo
- Discussions: GitHub Discussions para preguntas y sugerencias

### Ecosistema
- .NET Community en Cuba y Latinoamérica
- Grupos de WPF y .NET en Meetup
- Twitter/X: seguir a @jmarc9901 para actualizaciones

## Próximos Pasos

1. **Release oficial**: Tags de versión en GitHub (v1.0.0, v1.1.0, etc.)
2. **Flutter companion**: Aplicación Flutter `com.jmarc.dronotch` para control remoto
3. **Temas adicionales**: Modos oscuros claros, personalización de colores
4. **Integración**: Posible integración con otros gestores de ventanas Windows
5. **Documentación adicional**: Videos tutoriales, FAQ, guía de migración de settings

---

"Hecho con ❤️ en Santiago de Cuba, para todos los usuarios de Windows que valoran la productividad y el buen diseño."