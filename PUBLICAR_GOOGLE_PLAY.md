# Publicar el AAB de Android en Google Play

Guía para generar y verificar el Android App Bundle (`.aab`) de **Tiempo & Ubicación** con .NET 11.

## 1. Requisitos

- Windows con Visual Studio 2026 y la carga de trabajo .NET MAUI.
- .NET 11 SDK.
- JDK incluido con las herramientas de Android.
- Una clave de subida de Google Play.

Ejecuta los comandos desde la raíz del repositorio:

```text
C:\Proyectos\MAUI\TiempoUbicacionApp
```

No guardes ni publiques en Git la clave `.jks`, sus contraseñas o los archivos AAB firmados.

## 2. Actualizar la versión

Antes de cada subida nueva, incrementa siempre `ApplicationVersion`. Google Play exige que sea mayor que el de todos los App Bundles subidos anteriormente.

En `TiempoUbicacionApp\TiempoUbicacionApp.csproj`:

```xml
<ApplicationDisplayVersion>1.1.23</ApplicationDisplayVersion>
<ApplicationVersion>23</ApplicationVersion>
<PackageVersion>1.1.23</PackageVersion>
```

- `ApplicationDisplayVersion`: versión visible para el usuario.
- `ApplicationVersion`: código numérico interno, por ejemplo `22`, `23`, `24`.
- No reutilices un código de versión aunque el AAB anterior no llegue a publicarse.

El identificador de la aplicación debe permanecer sin cambios:

```xml
<ApplicationId>com.tubkala.tiempoubicacionapp</ApplicationId>
```

## 3. Crear la clave de subida

Este paso se realiza **una sola vez**. Si la clave ya existe, no la vuelvas a generar.

En este equipo, `keytool.exe` está instalado en:

```text
C:\Program Files\Android\openjdk\jdk-21.0.8\bin\keytool.exe
```

Genera la clave en el perfil del usuario, fuera del repositorio:

```powershell
& "C:\Program Files\Android\openjdk\jdk-21.0.8\bin\keytool.exe" `
  -genkeypair -v `
  -keystore "$HOME\upload-key.jks" `
  -alias tiempo-upload `
  -keyalg RSA `
  -keysize 2048 `
  -validity 10000
```

Guarda en un lugar seguro:

- El archivo `C:\Users\<usuario>\upload-key.jks`.
- El alias `tiempo-upload`.
- La contraseña del almacén.
- La contraseña de la clave.

Si se pierde esta clave, será necesario iniciar el procedimiento de sustitución de la clave de subida en Google Play. No se debe crear otra clave por costumbre en cada publicación.

## 4. Generar el AAB firmado en Release

Desde la raíz del repositorio, ejecuta:

```powershell
dotnet clean .\TiempoUbicacionApp\TiempoUbicacionApp.csproj `
  -f net11.0-android `
  -c Release

$env:AndroidKeyStore = "true"
$env:AndroidSigningKeyStore = "$HOME\upload-key.jks"
$env:AndroidSigningKeyAlias = "tiempo-upload"
$env:AndroidSigningStorePass = Read-Host "Contraseña del almacén"
$env:AndroidSigningKeyPass = Read-Host "Contraseña de la clave"

dotnet publish .\TiempoUbicacionApp\TiempoUbicacionApp.csproj `
  -f net11.0-android `
  -c Release `
  -p:AndroidPackageFormat=aab
```

Es importante publicar con `-c Release`. Un AAB generado o firmado en modo Debug será rechazado por Google Play.

Al terminar, elimina las contraseñas de la sesión de PowerShell:

```powershell
Remove-Item Env:AndroidSigningStorePass
Remove-Item Env:AndroidSigningKeyPass
```

También se pueden eliminar las demás variables temporales:

```powershell
Remove-Item Env:AndroidKeyStore
Remove-Item Env:AndroidSigningKeyStore
Remove-Item Env:AndroidSigningKeyAlias
```

## 5. Localizar el AAB recién generado

```powershell
$aab = Get-ChildItem `
  ".\TiempoUbicacionApp\bin\Release\net11.0-android\publish\*.aab" |
  Sort-Object LastWriteTime -Descending |
  Select-Object -First 1

$aab.FullName
```

El archivo esperado debe estar en una ruta similar a:

```text
TiempoUbicacionApp\bin\Release\net11.0-android\publish\com.tubkala.tiempoubicacionapp-Signed.aab
```

Comprueba la fecha de modificación para no subir accidentalmente un archivo antiguo de otra carpeta, por ejemplo `GooglePlayAssets`.

## 6. Verificar que no usa la firma de depuración

Antes de subir el archivo, inspecciona su certificado:

```powershell
& "C:\Program Files\Android\openjdk\jdk-21.0.8\bin\jarsigner.exe" `
  -verify -verbose -certs $aab.FullName 2>&1 |
  Select-String "X.509, CN=|jar verified" |
  Select-Object -Unique
```

Resultado correcto: aparece el firmante de la clave de publicación y termina con:

```text
jar verified.
```

Resultado incorrecto:

```text
X.509, CN=Android Debug, O=Android, C=US
```

No subas ese AAB. Repite la limpieza y la publicación con la clave `upload-key.jks`, asegurándote de que las variables `AndroidSigning...` están definidas durante `dotnet publish`.

## 7. Subirlo a Google Play Console

1. Entra en la ficha de la aplicación `com.tubkala.tiempoubicacionapp`.
2. Selecciona la pista correspondiente: prueba interna, prueba cerrada, prueba abierta o producción.
3. Crea una versión nueva.
4. Sube el AAB recién generado desde `bin\Release\net11.0-android\publish`.
5. Espera al análisis y revisa los posibles errores.
6. Confirma que el código de versión mostrado es el nuevo.
7. Completa las notas de la versión y finaliza o guarda el lanzamiento según corresponda.

Para el primer lanzamiento, habilita y configura **Play App Signing** cuando lo solicite la consola. La clave de este documento es la **clave de subida**, mientras Google gestiona la clave con la que distribuye finalmente la aplicación.

## 8. Avisos que no bloquean la publicación

### Optimización de código DEX baja / Porcentaje de ofuscación bajo

Desde esta versión, el proyecto publica Android en `Release` con **R8 + ProGuard** y genera `mapping.txt` automáticamente.

Si Play Console sigue mostrando métricas bajas, revisa que el AAB subido sea realmente el último `Release` y confirma que existe el mapeo:

```powershell
Get-ChildItem .\TiempoUbicacionApp\bin\Release\net11.0-android -Recurse -Filter mapping.txt
```

Después, comprime ese `mapping.txt` (zip) y súbelo como archivo de desofuscación en Play Console para mejorar la trazabilidad de fallos.

### No se han subido símbolos de depuración nativos

.NET MAUI incluye bibliotecas nativas, por lo que Google Play puede mostrar este aviso. No impide publicar, pero los símbolos ayudan a analizar fallos nativos y ANR.

Busca archivos de símbolos generados:

```powershell
Get-ChildItem .\TiempoUbicacionApp\bin\Release\net11.0-android -Recurse `
  -Include *symbols*.zip,*.symbols.zip
```

Si están disponibles, se pueden subir desde **Calidad y monitorización → Fallos y ANR → Símbolos de depuración** o desde la página de la versión correspondiente.

## 9. Error «firmados en modo de depuración»

Este error no depende del sufijo `-Signed` del nombre del archivo. Confirma que el certificado interno sea el correcto mediante `jarsigner.exe`.

Si aparece `CN=Android Debug`:

1. No subas el AAB.
2. Ejecuta `dotnet clean` en Release.
3. Verifica que `$HOME\upload-key.jks` existe y que el alias es `tiempo-upload`.
4. Define las propiedades o variables de firmado antes de publicar.
5. Genera otro AAB en modo Release.
6. Verifica el certificado con `jarsigner.exe`.

## 10. Lista de comprobación final

- [ ] `ApplicationVersion` incrementado.
- [ ] `ApplicationDisplayVersion` actualizada.
- [ ] Clave de subida existente; no se ha regenerado.
- [ ] Publicación ejecutada con `-c Release`.
- [ ] Formato configurado como `aab`.
- [ ] Archivo seleccionado desde la carpeta `publish` más reciente.
- [ ] Certificado verificado y no contiene `CN=Android Debug`.
- [ ] AAB subido a la pista correcta de Play Console.
- [ ] Variables con contraseñas eliminadas de la sesión.
- [ ] Clave `.jks` y contraseñas guardadas fuera del repositorio.
