# Guía de Compilación, Empaquetado Android APK y Despliegue

Esta guía describe paso a paso cómo ejecutar la versión Web y cómo compilar, firmar e instalar el paquete **Android APK** generado con **.NET 8 MAUI Blazor Hybrid**.

---

## 1. Requisitos Previos

- **.NET 8 SDK** (`8.0.x`, fijado en `global.json`).
- Para compilar la aplicación Android (`.apk`):
  - **Workload .NET MAUI Android:**
    ```bash
    dotnet workload install maui-android
    ```
  - **JDK 17 o 21** (OpenJDK configurado en `JAVA_HOME`).
  - **Android SDK** (API 34+ y Build-Tools 34+, configurado en `ANDROID_HOME`).

---

## 2. Ejecución y Publicación de la Versión Web (`ClubDeudas.Web`)

### Desarrollo local
```bash
dotnet restore ClubDeudas.sln
dotnet build ClubDeudas.sln --configuration Release
dotnet test ClubDeudas.sln --configuration Release
dotnet run --project src/ClubDeudas.Web
```

La base de datos SQLite local (`clubdeudas.db`) se crea y migra automáticamente al arrancar la aplicación. Puedes personalizar la ruta mediante `ConnectionStrings__DefaultConnection`:

```bash
ConnectionStrings__DefaultConnection="Data Source=/ruta/segura/clubdeudas.db" \
ASPNETCORE_URLS="http://0.0.0.0:5000" \
dotnet run --configuration Release --project src/ClubDeudas.Web
```

### Publicación para servidor
```bash
dotnet publish src/ClubDeudas.Web/ClubDeudas.Web.csproj \
  --configuration Release \
  --output ./publish/web
```

Luego inicia el servidor publicado desde `./publish/web`:
```bash
dotnet ClubDeudas.Web.dll --urls "http://0.0.0.0:5000"
```

---

## 3. Compilación de la Aplicación Android APK (`ClubDeudas.Maui`)

La aplicación móvil almacena su base de datos SQLite local en `FileSystem.AppDataDirectory/clubdeudas.db` (*offline-first*, sin requerir conexión a internet para registrar consumos o abonos).

### Compilación rápida (Debug / pruebas en dispositivo)
```bash
dotnet build src/ClubDeudas.Maui/ClubDeudas.Maui.csproj -f net8.0-android -c Debug
```

### Compilación Release (APK sin firma de producción)
```bash
dotnet publish src/ClubDeudas.Maui/ClubDeudas.Maui.csproj \
  -f net8.0-android \
  -c Release
```

El archivo `.apk` se genera en:
```text
src/ClubDeudas.Maui/bin/Release/net8.0-android/publish/
```

---

## 4. Generación de Keystore y Firma del APK de Producción

> **Importante:** Nunca subas archivos `.keystore` o `.jks` ni contraseñas al repositorio (están excluidos en `.gitignore`).

### Paso 1: Crear el Keystore (una sola vez)
```bash
keytool -genkeypair -v \
  -keystore clubdeudas-release.keystore \
  -alias clubdeudas \
  -keyalg RSA \
  -keysize 2048 \
  -validity 10000
```

### Paso 2: Publicar el APK firmado
```bash
dotnet publish src/ClubDeudas.Maui/ClubDeudas.Maui.csproj \
  -f net8.0-android \
  -c Release \
  -p:AndroidPackageFormat=apk \
  -p:AndroidKeyStore=true \
  -p:AndroidSigningKeyStore=./clubdeudas-release.keystore \
  -p:AndroidSigningKeyAlias=clubdeudas \
  -p:AndroidSigningKeyPass="<CLAVE_ALIAS>" \
  -p:AndroidSigningStorePass="<CLAVE_KEYSTORE>"
```

Se generará `com.clubnutricion.deudas-Signed.apk` listo para distribuir e instalar.

---

## 5. Instalación en Teléfono Android

### Opción A: Mediante cable USB (`adb`)
1. Activa **Depuración USB** en el teléfono Android.
2. Ejecuta:
   ```bash
   adb install -r src/ClubDeudas.Maui/bin/Release/net8.0-android/publish/com.clubnutricion.deudas-Signed.apk
   ```

### Opción B: Transferencia directa del APK
1. Copia el archivo `com.clubnutricion.deudas-Signed.apk` al teléfono (WhatsApp, Google Drive o cable USB).
2. Ábrelo desde el explorador de archivos del teléfono y autoriza *Instalar apps desconocidas*.

---

## 6. Operación Diaria y Respaldos

- **Respaldo preventivo:** Desde la pantalla **Configuración (`/configuracion`)**, presiona **Descargar Respaldo (`.db`)** periódicamente y guarda una copia en Google Drive o PC.
- **Restauración segura:** Desde la misma pantalla puedes importar un respaldo `.db`. El sistema valida integridad SQLite (`PRAGMA integrity_check`) y estructura de tablas antes de reemplazar la base activa, creando automáticamente una copia `.bak` preventiva.
- **Reportes:** Desde el detalle de cada cliente puedes exportar su **Estado de Cuenta en PDF** o sus movimientos en **CSV**.
