## Instrucción para subir el ejecutable al release

El ejecutable **ya está compilado** en:
`E:\Desarrollos de software\En Proceso\Ahora\Notch\dist\WithNotch.exe` (78.7 MB)

### Paso a paso para subirlo a GitHub:

1. **Ve al release en la web:**
   https://github.com/jmarc9901/withnotch/releases/tag/v1.0.0

2. **Haz clic en "Edit release" (lápiz/Editar)**

3. **Arrastra y suelta el archivo** `WithNotch.exe` en la sección "Drag and drop binary assets" o haz clic en "Upload assets from tab"

4. **Verifica** que el archivo aparezca con nombre `WithNotch.exe` y tamaño ~78 MB

5. **Haz clic en "Publish release"** si aún no está publicado, o "Update release" si ya estaba publicado

6. **Opcional:** Agrega notas al release si es necesario (ya vienen con la descripción que creamos antes)

### Alternativa rápida con gh CLI (si el timeout te falla):

Puedes intentar de nuevo más tarde con:
```powershell
gh release upload v1.0.0 "dist\WithNotch.exe" --clobber
```

O usar el API de subida en dos pasos:
```powershell
# Paso 1: Iniciar subida
gh release upload v1.0.0 --resume

# O subir manualmente mediante POST a la API de GitHub
```

### Verificación después de subir:

El release debería verse así:
- ✅ Title: "Notch 1.0.0 - Released! 🚀"
- ✅ Body: Descripción completa con features, tech stack, links
- ✅ Asset: `WithNotch.exe` (78.7 MB) disponible para descargar
- ✅ Tag: v1.0.0

### Nota importante:

El ejecutable es **self-contained** y no requiere .NET instalado en el usuario final. Al correr `Notch.exe` por primera vez:
- Creará la carpeta `%AppData%\Notch\`
- Inicializará la API local en `http://127.0.0.1:43110/`
- Mostrará la isla dinámica centrada en la pantalla

Los usuarios pueden ejecutarlo directamente o compilar desde fuente con:
```powershell
dotnet publish src\WithNotch.App\WithNotch.App.csproj -c Release -r win-x64 --self-contained true
```