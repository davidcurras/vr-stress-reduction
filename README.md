# VR Stress Reduction

Base tecnológica en Unity para la investigación doctoral en la **Universidad Abierta Interamericana (UAI)** enfocada en evaluar:

> **¿La incorporación de feedback háptico mejora la efectividad de una intervención inmersiva de realidad virtual destinada a la relajación y reducción del estrés?**

El objetivo a mediano plazo es soportar experimentos controlados, medibles y reproducibles en **Meta Quest 3**, incorporando progresivamente **WebXR** (para demostración/acceso web) y dispositivos hápticos corporales (como **bHaptics** y **OWO**), además de sincronización con registros fisiológicos externos.

---

## Estado actual del proyecto

El repositorio se encuentra en fase **Pre-Alpha (prototipo técnico estabilizado en Unity `6000.7.1f1`)**, con compilación limpia, pruebas funcionales de núcleo verificadas y **build WebGL local operativo** en navegador.

**Implementado y verificado actualmente:**
- Migración completa a **Unity `6000.7.1f1`** con compilación C# libre de errores y advertencias.
- Flujo de dos escenas (`Scene_0_Calibracion` → `Scene_1_BosqueVR`) validado en Editor y en build WebGL local.
- Orquestación secuencial de sesión de 5 minutos por defecto (`60 s` adaptación → `180 s` respiración guiada → `60 s` relajación libre) en `SessionManager`, sincronizada mediante reloj en tiempo real (`WaitForSecondsRealtime`).
- Guía visual de respiración lenta a `0.1 Hz` (ciclo cosenoidal de `10 s`) en `BreathingController`, basada en tiempo real monotónico y con transición de cierre sin saltos de escala.
- Registro de eventos experimentales a CSV en `DataLogger` con:
  - Formato decimal invariante (`CultureInfo.InvariantCulture`).
  - Escapado RFC 4180 y sanitización multiplataforma de nombres de archivo.
  - Guardado al pausar la aplicación (`OnApplicationPause`) y bandera de datos pendientes para evitar sobrescrituras redundantes.
  - Registro automático de fases respiratorias (`BreathPhase`: `Inhale` / `Exhale`) suscrito desde `SessionManager`.
- Entorno preliminar *graybox* de bosque (`Plane` + 16 instancias de `Tree.prefab`) con `Mobile_RPAsset` ajustado para VR móvil y WebGL (`MSAA 4x`, `HDR Off`, `RenderScale 1.0`).
- Alternancia de cámara VR / No-VR en `WebCameraFallback` (asegurando tag `MainCamera` en modo fallback).
- OpenXR Android con `Meta Quest Support`, `Oculus Touch`, `Meta Quest Touch Plus` y `Foveated Rendering` habilitados.
- Telemetría de Unity Analytics desactivada (`submitAnalytics: 0`) y dependencias sin uso depuradas.

**Pendiente para etapas posteriores (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)):**
- Interacción VR operativa en `Scene_0_Calibracion` (migración a `XROrigin` + `XR Interaction Toolkit` + UI en World Space).
- Revisión de postura/altura en `XRRig` (`Scene_0` y `Scene_1`) y calibración real previa a la sesión.
- Clips de audio, asignación de `AudioSource` en escena y espacialización binaural HRTF.
- Cierre visual *fade-to-black* estereoscópico.
- Gestión en runtime de participantes, condiciones y protocolos configurables sin recompilar.
- Integración WebXR, backends hápticos (Quest Touch Plus, bHaptics, OWO) y sincronización con sensores fisiológicos externos.

---

## Arquitectura actual

```mermaid
flowchart LR
    subgraph Scene0["Scene_0_Calibracion.unity"]
        BTN["UI Button 'Comenzar'"] --> CAL["CalibrationStart"]
        FB0["WebCameraFallback"] -.-> XR0["XRRig"]
    end

    CAL -->|"LoadScene('Scene_1_BosqueVR')"| Scene1

    subgraph Scene1["Scene_1_BosqueVR.unity"]
        SM["SessionManager<br/>(60s -> 180s -> 60s, Realtime)"]
        BC["BreathingController<br/>(Esfera 0.1 Hz, Realtime)"]
        AM["AudioManager<br/>(Pendiente de AudioSources/clips)"]
        DL["DataLogger<br/>(CSV UTF-8 + OnApplicationPause)"]
        FB1["WebCameraFallback"] -.-> XR1["XRRig"]

        SM -->|"Begin/End"| BC
        BC -->|"OnBreathPhaseChanged"| SM
        SM -->|"Start/FadeOut"| AM
        SM -->|"StageStart / BreathPhase / SessionCompleted"| DL
    end
```

### Componentes principales (`Assets/_Project/Scripts/`)
- **`SessionManager.cs`:** Orquesta las etapas (`Idle`, `Adaptation`, `GuidedBreathing`, `FreeRelaxation`, `Completed`) con `WaitForSecondsRealtime`, coordina `AudioManager` y `BreathingController`, suscribe `OnBreathPhaseChanged` para registrar fases en `DataLogger` y emite `OnStateChanged`.
- **`BreathingController.cs`:** Anima la escala de `breathingGuideTransform` con curva cosenoidal de `cycleDurationSeconds` (`10 s` = `0.1 Hz`) derivada de `Time.realtimeSinceStartup`, emite `OnBreathPhaseChanged` y cierra con *fade* desde la última escala alcanzada.
- **`AudioManager.cs`:** Gestiona inicio y *fade-out* de `ambientLoopSource` y `spatialBirdsSource`, emitiendo advertencias explícitas si falta asignar fuentes o clips en la escena.
- **`DataLogger.cs`:** Registra eventos en memoria con `CultureInfo.InvariantCulture` y escapado RFC 4180, sanitiza nombres de archivo para compatibilidad Windows/macOS/Android y vuelca el CSV en `Application.persistentDataPath` al completar, pausar (`OnApplicationPause`) o cerrar.
- **`CalibrationStart.cs`:** Carga `Scene_1_BosqueVR` desde el botón de inicio en `Scene_0_Calibracion`.
- **`WebCameraFallback.cs`:** Alterna entre `xrOriginObject` y `fallbackCamera` según `XRSettings.isDeviceActive`, asegurando el tag `MainCamera` en modo fallback.

---

## Tecnologías y dependencias

- **Motor:** Unity `6000.7.1f1 (d6f3d73be958)` (Unity 6.7).
- **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.7.0`).
- **XR:**
  - `com.unity.xr.management` `6.0.0`
  - `com.unity.xr.openxr` `1.19.0` (Android: *Meta Quest Support*, *Oculus Touch*, *Meta Quest Touch Plus* y *Foveated Rendering* activos)
  - `com.unity.xr.legacyinputhelpers` `6.0.0` (dependencia transitiva usada actualmente por `CameraOffset` y `TrackedPoseDriver`)
- **Entrada y UI:** `com.unity.inputsystem` `6.7.0` (*New Input System* únicamente), `com.unity.ugui` `2.7.0` (incluye TextMeshPro).
- **Utilidades y testing:** `com.unity.timeline` `6.7.0`, `com.unity.test-framework` `1.9.0`, `com.unity.ide.rider` `3.1.2`, `com.unity.ide.visualstudio` `2.0.29`.
- **Android / Meta Quest 3 (configuración actual):** IL2CPP, ARM64, Vulkan prioritario (OpenGL ES 3 fallback), Linear Color Space, Single Pass Instanced, URP Mobile con MSAA 4x / HDR Off / RenderScale 1.0.

---

## Estructura de archivos

```text
.
├── .gitattributes                 # Reglas de Unity YAML y Git LFS
├── .gitignore                     # Reglas de exclusión de Unity, SO e IDE
├── KNOWN_ISSUES.md                # Registro actualizado de problemas pendientes
├── README.md                      # Documentación del proyecto
├── Assets/
│   ├── _Project/
│   │   ├── Audio/                 # Carpeta reservada para clips ambientales (.gitkeep)
│   │   ├── Materials/             # Grass.mat, TreeLeaves.mat, TreeTrunk.mat
│   │   ├── Prefabs/               # Tree.prefab
│   │   ├── Scenes/
│   │   │   ├── Scene_0_Calibracion.unity
│   │   │   └── Scene_1_BosqueVR.unity
│   │   └── Scripts/               # Los 6 scripts C# activos del proyecto
│   ├── Settings/                  # Perfiles URP (Mobile / PC) y Volume Profiles
│   ├── TextMesh Pro/              # Recursos esenciales de TMP (fuentes/sprites en LFS)
│   └── XR/                        # Configuración de XR Plug-in Management y OpenXR
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
└── ProjectSettings/               # Configuración de Unity, Android, Graphics y Quality
```

---

## Instalación y requisitos previos

1. **Git y Git LFS:**
   Algunos binarios (`LiberationSans.ttf`, `EmojiOne.png`) están rastreados con Git LFS. Antes de abrir el proyecto:
   ```bash
   git lfs install
   git lfs pull
   ```

2. **Unity Hub y Unity Editor `6000.7.1f1`:**
   Instalá la versión exacta indicada en `ProjectSettings/ProjectVersion.txt` con los módulos según el objetivo:
   - **Web Build Support (`WebGLSupport`):** requerido para compilar y probar el build WebGL local.
   - **Android Build Support (OpenJDK, Android SDK & NDK Tools):** requerido para compilar APKs hacia Meta Quest 3.

---

## Ejecución y pruebas

### En Unity Editor (macOS o Windows)
1. Abrir el directorio raíz del proyecto Unity en **Unity Hub** (*Add > Add project from disk*).
2. Abrir `Assets/_Project/Scenes/Scene_0_Calibracion.unity` y pulsar **Play**.
3. Sin visor XR conectado, `WebCameraFallback` activará la cámara de respaldo. Hacer clic en **"Comenzar"** para cargar `Scene_1_BosqueVR`.
4. En `Scene_1_BosqueVR`, la sesión inicia automáticamente (`autoStartOnPlay = true`) y genera el archivo CSV al finalizar, pausar o detener Play Mode (ver ruta en la consola bajo `[DataLogger] Guardado en: ...`).

### Build WebGL local y prueba en navegador
1. En Unity: **File > Build Profiles** → seleccionar **Web** → **Switch Platform** → **Build** (por ejemplo hacia `Builds/WebGL`, ya excluido en `.gitignore`).
2. Debido a que Unity comprime los artefactos WebGL en **Brotli (`.br`)**, serví la carpeta `Builds/WebGL` mediante un servidor HTTP local que envíe `Content-Encoding: br` (o usá **Build and Run** desde Unity Editor) y abrí la URL local en el navegador.

### Compilación para Meta Quest 3 (Android)
1. Verificar que el módulo **Android Build Support** esté instalado en Unity `6000.7.1f1`.
2. Activar Modo Desarrollador en Meta Quest 3 y conectar por USB-C (`adb devices`).
3. En Unity: **File > Build Profiles** → **Android** → **Switch Platform** → **Build and Run**.
   > **Nota:** Antes de pruebas reales con usuarios en Quest 3, es necesario resolver la UI World Space / XRI en `Scene_0_Calibracion` y la calibración de altura en `XRRig` (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)).
4. Para extraer los CSV generados en el visor:
   ```bash
   adb pull /sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/ ./logs_quest/
   ```

### Notas multiplataforma
- **macOS:** Soporta desarrollo, pruebas en fallback, builds WebGL y compilación de APKs Android (con el módulo Android instalado); no soporta Meta Quest Link (PCVR).
- **Windows:** Además permite pruebas con PCVR/Link; para builds Standalone Windows con OpenXR activo se requiere habilitar al menos un perfil de interacción Standalone (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)).
- **Web Desktop (WebGL):** Funcional para previsualización del flujo `Scene_0` → `Scene_1`; aún no cuenta con control de rotación de cámara, audio ni descarga directa del CSV desde navegador.

---

## Esquema de datos CSV (`DataLogger`)

Cada sesión genera un archivo UTF-8 con el siguiente esquema de 4 columnas:

```csv
ElapsedSeconds,UtcIsoTime,EventName,Details
0.000,2026-12-24T00:00:00.0000000Z,SessionInitialized,Participant=P001;Group=AulaA_VR
0.015,2026-12-24T00:00:00.0150000Z,StageStart,Adaptation_60s
60.020,2026-12-24T00:01:00.0200000Z,StageStart,GuidedBreathing_180s_0.1Hz
60.021,2026-12-24T00:01:00.0210000Z,BreathPhase,Inhale
65.022,2026-12-24T00:01:05.0220000Z,BreathPhase,Exhale
240.025,2026-12-24T00:04:00.0250000Z,StageStart,FreeRelaxation_60s
300.030,2026-12-24T00:05:00.0300000Z,SessionCompleted,TotalDigitalDuration_300s
```

- `ElapsedSeconds`: segundos desde la inicialización de `DataLogger` (`Time.realtimeSinceStartup`), siempre con punto decimal (`CultureInfo.InvariantCulture`).
- `UtcIsoTime`: marca temporal UTC en formato ISO 8601 (`"o"`).
- `EventName` y `Details`: escapados según RFC 4180 con normalización de saltos de línea.

---

## Limitaciones conocidas

Consultá el registro actualizado y priorizado en [KNOWN_ISSUES.md](KNOWN_ISSUES.md). Aunque la base en Unity `6000.7.1f1` y el build WebGL compilan y corren limpiamente, el proyecto **aún no está listo para ensayos piloto en Meta Quest 3 ni para recolección científica definitiva** hasta completar la interacción VR en `Scene_0_Calibracion`, la calibración de altura de `XRRig`, el audio/fade estereoscópico y la gestión configurable de participantes/protocolos.
