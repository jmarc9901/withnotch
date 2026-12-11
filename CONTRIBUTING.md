# Cómo contribuir a WithNotch

## Requisitos

- Windows 10 2004 o superior, o Windows 11.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- Visual Studio 2022 (17.8+) o VS Code con C# Dev Kit.

Si `dotnet --list-sdks` no muestra ningún SDK pese a tener el runtime instalado,
`global.json` pide 8.0.100 con `rollForward: latestFeature`: cualquier banda 8.0.4xx
sirve, pero hace falta el SDK completo.

## Compilar y probar

```powershell
dotnet build WithNotch.sln -c Release
dotnet test WithNotch.sln -c Release
```

La compilación debe quedar sin advertencias y las pruebas en verde. Si tocas
`WithNotch.Core`, añade o ajusta pruebas en `tests/WithNotch.Core.Tests`.

## Estilo

- `WithNotch.Core` no puede depender de WPF ni de Windows: es la parte portable y probada.
- MVVM propio (`ObservableObject`, `RelayCommand`); no añadas frameworks de MVVM.
- Los textos de la interfaz están en español y viven en XAML o en los ViewModels.
- Los ajustes se guardan con `SettingsStore.ScheduleSave()`; nunca escribas `settings.json` a mano.
- El registro (`Logger`) nunca debe lanzar: es diagnóstico, no lógica.
- Nada de telemetría ni conexiones salientes. La API escucha solo en `127.0.0.1`.

## Enviar cambios

1. Abre un issue antes de cambios grandes.
2. Crea una rama descriptiva (`fix/options-cors`, `feature/mixer`).
3. Asegúrate de que `dotnet build` y `dotnet test` pasan.
4. Rellena la plantilla de pull request explicando el problema y la solución.
