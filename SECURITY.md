# Seguridad de WithNotch

WithNotch es una aplicación de escritorio que se ejecuta con los privilegios del
usuario y guarda todos sus datos en `%AppData%\WithNotch`. No hay cuentas, nube,
telemetría ni conexiones salientes.

## Modelo de amenazas

| Superficie | Riesgo | Mitigación |
| --- | --- | --- |
| API HTTP local | Una web cualquiera lee estado (canción, CPU, batería) o envía notificaciones | La API escucha solo en `127.0.0.1`, rechaza con `403` cualquier petición con `Origin` o `Sec-Fetch-Site` y no emite cabeceras CORS |
| DNS rebinding | Un dominio que resuelve a `127.0.0.1` alcanza la API | Se valida `Host`: solo `127.0.0.1`, `localhost` o `[::1]` |
| Token de la API | Deducción byte a byte por tiempos de respuesta | Comparación en tiempo constante (`CryptographicOperations.FixedTimeEquals`) |
| API: cuerpos grandes | Consumo de memoria o registros gigantes | Cabeceras limitadas a 32 KB, cuerpo a 64 KB y textos recortados (título 200, cuerpo 4000, origen 60, etiqueta 100) |
| Registro de diagnóstico | Inyección de líneas falsas en `withnotch.log` | Se eliminan saltos de línea y se recorta cada mensaje a 4000 caracteres |
| Portapapeles | Fuga de datos sensible a disco | Solo se persisten los elementos fijados, las imágenes con un máximo de 8 MB y se puede desactivar la captura |
| Arranque automático | Escritura en el registro | Solo `HKCU\...\Run`, valor `WithNotch`, con la ruta del ejecutable entre comillas |
| Instalador | Instalación con privilegios excesivos | Instalación por usuario por defecto; el binario se puede firmar con Authenticode en el CI |

## Buenas prácticas para usuarios

- Define un token en **Ajustes → API local** si otros usuarios comparten el equipo.
- No publiques el puerto de la API en la red: el socket está enlazado a loopback y debe seguir así.
- Descarga los binarios desde las releases del repositorio oficial.

## Reportar una vulnerabilidad

Escríbeme por [linktr.ee/iam_jmarc](https://linktr.ee/iam_jmarc) con los pasos para
reproducirlo. Evita abrir un issue público con detalles explotables. Respondo lo antes
posible y publico la corrección junto con el aviso correspondiente.
