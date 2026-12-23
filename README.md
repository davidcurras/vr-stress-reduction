# VR Stress Reduction

Base tecnológica en Unity para la investigación doctoral en la **Universidad Abierta Interamericana (UAI)** enfocada en evaluar:

> **¿La incorporación de feedback háptico mejora la efectividad de una intervención inmersiva de realidad virtual destinada a la relajación y reducción del estrés?**

El objetivo a mediano plazo es soportar experimentos controlados, medibles y reproducibles en **Meta Quest 3**, incorporando progresivamente dispositivos hápticos corporales (como **bHaptics** y **OWO**) y sincronización con registros externos.

---

## Estado actual del proyecto

El repositorio se encuentra en fase **Pre-Alpha (prototipo técnico / esqueleto funcional)**.

**Implementado actualmente:**
- Flujo básico de dos escenas (`Scene_0_Calibracion` -> `Scene_1_BosqueVR`).
- Orquestación secuencial de sesión de 5 minutos por defecto (`60 s` adaptación -> `180 s` respiración guiada -> `60 s` relajación libre) mediante `SessionManager`.
- Guía visual de respiración lenta a `0.1 Hz` (ciclo cosenoidal de `10 s`) mediante `BreathingController`.
- Entorno preliminar *graybox* de bosque (`Plane` + 16 instancias de `Tree.prefab`).
- Registro básico de eventos de sesión a CSV en `Application.persistentDataPath` mediante `DataLogger` (con formato decimal invariante y escapado RFC 4180).
- Alternancia básica de cámara VR / No-VR mediante `WebCameraFallback`.

**No implementado todavía (previsto para etapas posteriores):**
- Interacción VR operativa en `Scene_0_Calibracion` (requiere migración a `XROrigin` + `XR Interaction Toolkit` + UI en World Space).
- Calibración real (altura/recentrado, audio, umbrales hápticos) y panel de operador/participante en runtime.
- Clips de audio y espacialización binaural (la carpeta `Assets/_Project/Audio/` aún no contiene archivos).
- Cierre visual *fade-to-black* estereoscópico.
- Integración háptica (controladores Quest 3, bHaptics, OWO) y sincronización con sensores fisiológicos.

Para el detalle técnico de limitaciones y deuda pendiente, consultar [KNOWN_ISSUES.md](KNOWN_ISSUES.md).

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
        SM["SessionManager<br/>(60s -> 180s -> 60s)"]
        BC["BreathingController<br/>(Esfera 0.1 Hz)"]
        AM["AudioManager<br/>(Sin AudioSources asignados)"]
        DL["DataLogger<br/>(CSV en persistentDataPath)"]
        FB1["WebCameraFallback"] -.-> XR1["XRRig"]

        SM --> BC
        SM --> AM
        SM --> DL
    end
```

### Componentes principales (`Assets/_Project/Scripts/`)
- **`SessionManager.cs`:** Ejecuta el protocolo de 3 etapas (`Idle`, `Adaptation`, `GuidedBreathing`, `FreeRelaxation`, `Completed`), coordina `AudioManager`, `BreathingController` y `DataLogger`, y emite `OnStateChanged`.
- **`BreathingController.cs`:** Anima la escala de `breathingGuideTransform` siguiendo una curva cosenoidal de `cycleDurationSeconds` (`10 s` = `0.1 Hz`) y emite `OnBreathPhaseChanged` (`"Inhale"` / `"Exhale"`).
- **`AudioManager.cs`:** Encapsula el inicio y *fade-out* de `ambientLoopSource` y `spatialBirdsSource` (pendiente de asignación de `AudioSource` y clips en escena).
- **`DataLogger.cs`:** Registra eventos en memoria y los exporta a `SessionLog_<participantId>_<conditionGroup>_<yyyyMMdd_HHmmss>.csv` usando `CultureInfo.InvariantCulture`.
- **`CalibrationStart.cs`:** Carga `Scene_1_BosqueVR` desde el botón de inicio en `Scene_0_Calibracion`.
- **`WebCameraFallback.cs`:** Activa `xrOriginObject` cuando `XRSettings.isDeviceActive` es verdadero y `fallbackCamera` en caso contrario.
- **`SceneTransition.cs`:** Utilidad de cambio de escena actualmente sin referencias en las escenas.

---

## Tecnologías y dependencias

- **Motor:** Unity `6000.3.27f1 (672d562a42a7)` (Unity 6.3).
- **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.3.0`).
- **XR:**
  - `com.unity.xr.management` `4.7.0`
  - `com.unity.xr.openxr` `1.16.1` (con *Meta Quest Support* y *Oculus Touch Controller Profile* activos en Android)
  - `com.unity.xr.legacyinputhelpers` `2.1.13` (dependencia transitiva usada actualmente por `CameraOffset` y `TrackedPoseDriver`)
- **Entrada y UI:** `com.unity.inputsystem` `1.20.1` (*New Input System* únicamente), `com.unity.ugui` `2.0.0` (incluye TextMeshPro).
- **Otros paquetes declarados en `Packages/manifest.json`:** `com.unity.timeline` `1.8.13`, `com.unity.test-framework` `1.6.0`, `com.unity.ai.assistant` `2.21.0-pre.2`, `com.unity.ai.inference` `2.6.1`, `com.unity.ai.navigation` `2.0.16`, `com.unity.multiplayer.center` `1.0.1`, `com.unity.visualscripting` `1.9.12`, `com.unity.collab-proxy` `2.13.6`.
- **Android / Meta Quest 3 (configuración actual):** IL2CPP, ARM64, Vulkan prioritario (OpenGL ES 3 fallback), Linear Color Space, Single Pass Instanced.

---

## Estructura de archivos

```text
.
├── .gitattributes                 # Reglas de Unity YAML y Git LFS
├── .gitignore                     # Reglas de exclusión de Unity, SO e IDE
├── KNOWN_ISSUES.md                # Registro de problemas y deuda técnica pendiente
├── README.md                      # Documentación del proyecto
├── Assets/
│   ├── _Project/
│   │   ├── Materials/             # Grass.mat, TreeLeaves.mat, TreeTrunk.mat
│   │   ├── Prefabs/               # Tree.prefab
│   │   ├── Scenes/
│   │   │   ├── Scene_0_Calibracion.unity
│   │   │   └── Scene_1_BosqueVR.unity
│   │   └── Scripts/               # Los 7 scripts C# del proyecto
│   ├── Settings/                  # Perfiles URP (Mobile / PC) y Volume Profiles
│   ├── TextMesh Pro/              # Recursos esenciales de TMP (incluye fuentes/sprites en LFS)
│   ├── TutorialInfo/              # Artefactos heredados del template URP
│   ├── XR/                        # Configuración de XR Plug-in Management y OpenXR
│   └── Scenes/SampleScene.unity   # Escena de plantilla URP (fuera de Build Settings)
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
└── ProjectSettings/               # Configuración de Unity, Android, Graphics y Quality
```

---

## Instalación y requisitos previos

1. **Git y Git LFS:**
   Algunos archivos binarios están rastreados con Git LFS (`.png`, `.ttf`). Antes de abrir el proyecto en Unity, asegurate de tener instalado **Git LFS** y descargar los objetos reales:
   ```bash
   git lfs install
   git lfs pull
   ```
   *(Verificá que `Assets/TextMesh Pro/Fonts/LiberationSans.ttf`, `Assets/TextMesh Pro/Sprites/EmojiOne.png` y `Assets/TutorialInfo/Icons/URP.png` no sean archivos de texto de ~130 bytes).*

2. **Unity Hub y Unity Editor `6000.3.27f1`:**
   Instalá la versión exacta indicada en `ProjectSettings/ProjectVersion.txt` con los módulos:
   - **Android Build Support** (OpenJDK, Android SDK & NDK Tools) para compilar hacia Meta Quest 3.
   - **WebGL Build Support** (opcional, solo para previsualización web).

---

## Ejecución y pruebas

### En Unity Editor (macOS o Windows)
1. Abrir el directorio raíz del proyecto Unity en **Unity Hub** (*Add > Add project from disk*).
2. Abrir `Assets/_Project/Scenes/Scene_0_Calibracion.unity` y pulsar **Play**.
3. En ausencia de un visor XR activo, `WebCameraFallback` habilitará la cámara de respaldo. Hacer clic en **"Comenzar"** para cargar `Scene_1_BosqueVR`.
4. En `Scene_1_BosqueVR`, la sesión inicia automáticamente (`autoStartOnPlay = true`) y genera el archivo CSV al finalizar o al salir de Play Mode (ver ruta en la consola de Unity bajo `[DataLogger] Guardado en: ...`).

### Compilación para Meta Quest 3 (Android)
1. Activar el modo desarrollador en Meta Quest 3 y conectarlo vía USB-C (`adb devices`).
2. En Unity, ir a **File > Build Profiles**, seleccionar **Android** y hacer **Switch Platform**.
3. Ejecutar **Build and Run**.
   > **Nota:** En el estado actual del proyecto, el botón de `Scene_0_Calibracion` usa `Screen Space - Overlay` y no puede interactuar en VR (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)).
4. Para extraer los CSV generados en el visor:
   ```bash
   adb pull /sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/ ./logs_quest/
   ```

### Notas multiplataforma
- **macOS:** Permite editar escenas, ejecutar pruebas sin visor y compilar APKs para Meta Quest 3, pero no soporta Meta Quest Link (PCVR).
- **Windows:** Permite pruebas con PCVR/Link; para compilar un ejecutable Windows Standalone con OpenXR activo se requiere habilitar al menos un perfil de interacción en Standalone (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)).
- **WebGL:** Útil únicamente como previsualización visual sin VR; no dispone de control de cámara ni descarga directa del archivo CSV.

---

## Esquema de datos CSV (`DataLogger`)

Cada sesión genera un archivo UTF-8 con el siguiente esquema de 4 columnas:

```csv
ElapsedSeconds,UtcIsoTime,EventName,Details
0.000,2026-12-23T21:00:00.0000000Z,SessionInitialized,Participant=P001;Group=AulaA_VR
0.015,2026-12-23T21:00:00.0150000Z,StageStart,Adaptation_60s
60.020,2026-12-23T21:01:00.0200000Z,StageStart,GuidedBreathing_180s_0.1Hz
240.025,2026-12-23T21:04:00.0250000Z,StageStart,FreeRelaxation_60s
300.030,2026-12-23T21:05:00.0300000Z,SessionCompleted,TotalDigitalDuration_300s
```

- `ElapsedSeconds`: segundos desde el inicio de `DataLogger` (`Time.realtimeSinceStartup`), siempre con punto decimal (`CultureInfo.InvariantCulture`).
- `UtcIsoTime`: marca temporal UTC en formato ISO 8601 (`"o"`).
- `EventName` y `Details`: escapados según RFC 4180 con normalización de saltos de línea.

---

## Limitaciones conocidas

Consultá el registro completo y priorizado en [KNOWN_ISSUES.md](KNOWN_ISSUES.md). En particular, el proyecto **aún no está listo para ejecución de pruebas piloto en Meta Quest 3 ni para recolección científica definitiva** hasta resolver la interacción VR en `Scene_0_Calibracion`, la altura de `XRRig`, la configuración de audio/fade, los ajustes URP/OpenXR de Quest 3 y la gestión configurable de participantes/protocolos.
