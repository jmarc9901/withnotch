# API local de WithNotch

WithNotch escucha peticiones HTTP en `http://127.0.0.1:43110` mientras esté en ejecución. La API es local, no requiere configuración y está pensada para scripts, automatizaciones y herramientas de desarrollo.

- **Host:** `127.0.0.1`
- **Puerto por defecto:** `43110` (configurable en Ajustes)
- **Formato:** JSON con `Content-Type: application/json`
- **Token:** opcional. Si configuras uno en **Ajustes → API local**, envía `X-WithNotch-Token: <token>` en todas las peticiones. Se compara en tiempo constante.

## Comprobación rápida

```powershell
Invoke-RestMethod http://127.0.0.1:43110/health
```

```json
{
  "ok": true,
  "app": "WithNotch",
  "version": "1.0.0",
  "port": 43110
}
```

## Endpoints

### `GET /state`

Devuelve el estado actual de la isla y sus módulos.

```json
{
  "app": "WithNotch",
  "version": "1.0.0",
  "page": "Home",
  "expanded": false,
  "media": {
    "title": "Midnight City",
    "artist": "M83",
    "album": "Hurry Up, We're Dreaming",
    "source": "Spotify",
    "playing": true,
    "positionSeconds": 84,
    "durationSeconds": 244
  },
  "system": {
    "cpuPercent": 18.4,
    "memoryPercent": 54.2,
    "batteryPercent": 82,
    "charging": false,
    "networkDownBytesPerSecond": 125000,
    "networkUpBytesPerSecond": 32000
  },
  "pomodoro": {
    "phase": "Focus",
    "status": "Running",
    "remainingSeconds": 1320,
    "completedSessions": 1
  },
  "timers": [
    { "label": "Té", "remainingSeconds": 120, "running": true }
  ],
  "notifications": 7,
  "unread": 2,
  "overlays": {
    "game": false,
    "spotlight": false
  }
}
```

> Los valores exactos dependen del hardware y de las aplicaciones abiertas. `batteryPercent` puede ser `null` si el equipo no tiene batería.

### `POST /notify`

Muestra una notificación en la isla y la añade al historial.

| Campo | Tipo | Obligatorio | Descripción |
| --- | --- | --- | --- |
| `title` | string | no | Título. Por defecto `WithNotch`. |
| `body` / `message` | string | no | Cuerpo del mensaje. |
| `source` | string | no | Origen mostrado. Por defecto `API`. |
| `level` | string | no | `info`, `success`, `warning` o `error`. |

```powershell
$payload = @{
  title  = "Compilación terminada"
  body   = "La solución se compiló sin errores."
  source = "CI"
  level  = "success"
} | ConvertTo-Json

Invoke-RestMethod http://127.0.0.1:43110/notify `
  -Method Post `
  -ContentType "application/json" `
  -Body $payload
```

También acepta texto plano:

```powershell
Invoke-RestMethod http://127.0.0.1:43110/notify `
  -Method Post `
  -ContentType "text/plain" `
  -Body "Mensaje rápido desde la terminal"
```

Respuesta: `{"ok": true}`.

### `POST /timer`

Crea un temporizador. Indica `seconds` o `minutes`.

| Campo | Tipo | Descripción |
| --- | --- | --- |
| `label` | string | Nombre visible. Por defecto `Temporizador`. |
| `seconds` | int | Duración en segundos (1–86400). |
| `minutes` | number | Duración en minutos; se convierte a segundos. |

```powershell
$payload = @{ label = "Sacar la comida"; minutes = 12 } | ConvertTo-Json
Invoke-RestMethod http://127.0.0.1:43110/timer `
  -Method Post -ContentType "application/json" -Body $payload
```

### `POST /pomodoro`

Controla el motor Pomodoro.

| `action` | Efecto |
| --- | --- |
| `start` / `resume` | Inicia o reanuda. |
| `pause` | Pausa. |
| `toggle` / `playpause` | Alterna entre marcha y pausa. |
| `skip` | Salta a la siguiente fase (sin contar la sesión de enfoque). |
| `reset` | Vuelve al primer enfoque. |
| `status` | No cambia nada; confirma que el motor está disponible. |

```powershell
$payload = @{ action = "start" } | ConvertTo-Json
Invoke-RestMethod http://127.0.0.1:43110/pomodoro `
  -Method Post -ContentType "application/json" -Body $payload
```

### `POST /media`

Controla el reproductor activo mediante SMTC.

| `action` | Efecto |
| --- | --- |
| `play` | Reproduce. |
| `pause` | Pausa. |
| `toggle` / `playpause` | Alterna reproducción. |
| `next` | Siguiente pista. |
| `previous` / `prev` | Pista anterior. |
| `seek` | Salta a `seconds` dentro de la pista. |

```powershell
$payload = @{ action = "seek"; seconds = 90 } | ConvertTo-Json
Invoke-RestMethod http://127.0.0.1:43110/media `
  -Method Post -ContentType "application/json" -Body $payload
```

## Códigos de estado

| Código | Significado |
| --- | --- |
| `200` | Operación correcta. |
| `204` | `OPTIONS` correcto (CORS). |
| `400` | Petición inválida o faltan datos. |
| `401` | Token ausente o incorrecto. |
| `403` | Petición de navegador o `Host` no permitido. |
| `404` | Ruta desconocida. |
| `500` | Error interno. |

## Acceso desde navegadores

La API **no** está pensada para navegadores y los rechaza a propósito: cualquier petición con cabecera `Origin` o `Sec-Fetch-Site` recibe `403`. Así una web cualquiera no puede leer tu estado (canción en reproducción, CPU, batería) ni enviar notificaciones en tu nombre. Usa `curl`, PowerShell, scripts o una aplicación de escritorio.

Tampoco se aceptan peticiones cuyo `Host` no sea `127.0.0.1`, `localhost` o `[::1]`, lo que bloquea los ataques de DNS rebinding. `OPTIONS` responde `204` a los clientes locales.

## Cliente incluido

`scripts/withnotch.ps1` envuelve los endpoints:

```powershell
.\scripts\withnotch.ps1 health
.\scripts\withnotch.ps1 state
.\scripts\withnotch.ps1 notify -Title "Hola" -Body "Mundo" -Level info
.\scripts\withnotch.ps1 timer -Label "Pausa" -Minutes 5
.\scripts\withnotch.ps1 pomodoro -Action toggle
.\scripts\withnotch.ps1 media -Action previous
.\scripts\withnotch.ps1 -Token "mi-token" health
```

Usa `-Port` si cambiaste el puerto en Ajustes.
