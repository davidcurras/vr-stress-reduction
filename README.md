# VR Stress Reduction

Base tecnológica en Unity para la investigación doctoral en la **Universidad Abierta Interamericana (UAI)** enfocada en evaluar:

> **¿La incorporación de feedback háptico mejora la efectividad de una intervención inmersiva de realidad virtual destinada a la relajación y reducción del estrés?**

El objetivo a mediano plazo es soportar experimentos controlados, medibles y reproducibles en **Meta Quest 3**, incorporando progresivamente **WebXR** (para demostración/acceso web) y dispositivos hápticos corporales (como **bHaptics** y **OWO**), además de sincronización con registros fisiológicos externos.

---

## Estado actual del proyecto

El repositorio se encuentra en fase **Pre-Alpha (prototipo técnico estabilizado en Unity `6000.7.1f1` con soporte WebXR y publicación manual en GitHub Pages)**.

**Implementado y verificado actualmente:**
- Migración completa a **Unity `6000.7.1f1`** con compilación C# limpia (`0` errores).
- **Soporte WebXR y publicación en GitHub Pages (`docs/`):**
  - Integración de **Unity WebXR Export** (`com.de-panther.webxr` `0.25.0` vía OpenUPM) junto con compatibilidad Emscripten 4 / Unity 6.7 (`WebXREmscripten4Compat.jspre`).
  - Inicio siempre en modo **Web Desktop no inmersivo**; botón discreto **«Entrar en VR»** en pantalla únicamente cuando el navegador y el dispositivo soportan sesiones WebXR `immersive-vr`.
  - Transición limpia entre Web Desktop y WebXR en posición sentada (`local` reference space, sin locomoción artificial), permitiendo entrar y salir de VR repetidamente sin recargar la página y sin duplicar cámaras, `SessionManager` ni `DataLogger`.
  - Accesibilidad en modo inmersivo WebXR tanto del botón **«Comenzar»** (conmutado dinámicamente a World Space con collider en `Scene_0_Calibracion`) como del botón **«Salir de VR»** (World Space visible únicamente en VR) mediante puntero láser de los mandos (`WebXRControllerPointer`).
  - Plantilla WebGL dedicada (`Assets/WebGLTemplates/WebXRPages/`) con rutas relativas, build sin compresión compatible con GitHub Pages (sin encabezados HTTP personalizados) y `docs/.nojekyll`.
  - Acción de un clic en Unity Editor: **`Project > Build Web for GitHub Pages`**.
- Flujo de dos escenas (`Scene_0_Calibracion` → `Scene_1_BosqueVR`) validado en Editor, en build WebGL local sobre HTTP plano y en pruebas de emulación WebXR.
- Orquestación secuencial de sesión de 5 minutos por defecto (`60 s` adaptación → `180 s` respiración guiada → `60 s` relajación libre) en `SessionManager`, sincronizada mediante reloj en tiempo real (`WaitForSecondsRealtime`).
- Guía visual de respiración lenta a `0.1 Hz` (ciclo cosenoidal de `10 s`) en `BreathingController`, basada en tiempo real monotónico y con transición de cierre sin saltos de escala.
- Registro de eventos experimentales a CSV en `DataLogger` con:
  - Formato decimal invariante (`CultureInfo.InvariantCulture`).
  - Escapado RFC 4180 y sanitización multiplataforma de nombres de archivo.
  - Guardado al pausar la aplicación (`OnApplicationPause`) y bandera de datos pendientes para evitar sobrescrituras redundantes.
  - Registro automático de fases respiratorias (`BreathPhase`: `Inhale` / `Exhale`) suscrito desde `SessionManager`.
- Entorno preliminar *graybox* de bosque (`Plane` + 16 instancias de `Tree.prefab`) con `Mobile_RPAsset` ajustado para VR móvil y WebGL (`MSAA 4x`, `HDR Off`, `RenderScale 1.0`).
- OpenXR Android preservado intacto (`Meta Quest Support`, `Oculus Touch`, `Meta Quest Touch Plus` y `Foveated Rendering`) para futuras compilaciones nativas de Meta Quest 3.
- Telemetría de Unity Analytics desactivada (`submitAnalytics: 0`) y dependencias sin uso depuradas.

**Pendiente para etapas posteriores (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)):**
- Validación en hardware real con **Meta Quest 3 Browser** (WebXR) y compilación APK nativa (Android OpenXR).
- Interacción VR nativa en `Scene_0_Calibracion` para builds Android OpenXR (migración a `XROrigin` + `XR Interaction Toolkit` + UI World Space nativa).
- Revisión de postura/altura en `XRRig` para builds nativos Android y calibración real previa a la sesión.
- Clips de audio, asignación de `AudioSource` en escena y espacialización binaural HRTF.
- Cierre visual *fade-to-black* estereoscópico.
- Gestión en runtime de participantes, condiciones y protocolos configurables sin recompilar.
- Backends hápticos (Quest Touch Plus, bHaptics, OWO) y sincronización con sensores fisiológicos externos.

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
- **`WebCameraFallback.cs`:** En builds nativos/Editor alterna entre `xrOriginObject` y `fallbackCamera` según `XRSettings.isDeviceActive`, asegurando el tag `MainCamera` en modo fallback. En builds WebGL mantiene unificado `XRRig` (desactivando `fallbackCamera`) para que WebXR reutilice siempre una única cámara y un único `AudioListener`.
- **`WebXR/WebXRSessionCoordinator.cs`:** Singleton (`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` en WebGL) que coordina las transiciones `NORMAL ↔ VR` con `WebXRManager`: conserva posición sentada (`local`) neutralizando `CameraOffset` en WebGL, instancia un único par de controladores `WebXRController` + `WebXRControllerPointer`, conmuta dinámicamente el botón **«Comenzar»** de `Scene_0_Calibracion` entre `ScreenSpaceOverlay` (Desktop) y `WorldSpace` con `BoxCollider` (VR), muestra el botón World Space **«Salir de VR»** exclusivamente dentro de VR, restaura pose/FOV al salir de VR y notifica el estado al DOM mediante `WebXRBridge.jslib`.
- **`WebXR/WebXRControllerPointer.cs`:** Puntero láser liviano (`LineRenderer` con shader `Sprites/Default`) activo únicamente en modo VR que detecta colisiones contra botones World Space (`Comenzar` y `Salir de VR`) y ejecuta `onClick` al presionar el gatillo (`Trigger`) o botón `A`.
- **`Editor/GitHubPagesWebGLBuilder.cs`:** Implementa el menú **`Project > Build Web for GitHub Pages`**, que configura automáticamente la plantilla `WebXRPages`, WebGL sin compresión, `WebGL 2 (OpenGLES3)`, `webAssemblyTable = true`, `WebXRSettings` (`local`) y `WebXRLoader` solo en WebGL (sin modificar Android/OpenXR), compila en `docs/`, crea `docs/.nojekyll` y verifica que ningún archivo alcance los `100 MB`.

---

## Tecnologías y dependencias

- **Motor:** Unity `6000.7.1f1 (d6f3d73be958)` (Unity 6.7).
- **Render Pipeline:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.7.0`).
- **XR:**
  - `com.unity.xr.management` `6.0.0`
  - `com.unity.xr.openxr` `1.19.0` (Android: *Meta Quest Support*, *Oculus Touch*, *Meta Quest Touch Plus* y *Foveated Rendering* activos)
  - `com.de-panther.webxr` `0.25.0` (vía OpenUPM `https://package.openupm.com`, asignado únicamente a WebGL en `XR Plug-in Management`) + shim Emscripten 4 en `Assets/_Project/Plugins/WebGL/WebXREmscripten4Compat.jspre`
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
│   │   ├── Editor/                # GitHubPagesWebGLBuilder.cs (menú 1-clic) + .asmdef
│   │   ├── Materials/             # Grass.mat, TreeLeaves.mat, TreeTrunk.mat
│   │   ├── Plugins/WebGL/         # WebXRBridge.jslib y WebXREmscripten4Compat.jspre
│   │   ├── Prefabs/               # Tree.prefab
│   │   ├── Scenes/
│   │   │   ├── Scene_0_Calibracion.unity
│   │   │   └── Scene_1_BosqueVR.unity
│   │   └── Scripts/               # Scripts C# del protocolo + subcarpeta WebXR/
│   ├── Settings/                  # Perfiles URP (Mobile / PC) y Volume Profiles
│   ├── TextMesh Pro/              # Recursos esenciales de TMP (fuentes/sprites en LFS)
│   ├── WebGLTemplates/WebXRPages/ # Plantilla HTML/CSS responsiva para GitHub Pages + WebXR
│   └── XR/                        # XR Plug-in Management, OpenXR (Android) y WebXR (WebGL)
├── docs/                          # Build WebGL/WebXR estático listo para GitHub Pages (+ .nojekyll)
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
└── ProjectSettings/               # Configuración de Unity, Android, WebGL, Graphics y Quality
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

### Generar y publicar una nueva versión web en GitHub Pages (Windows y macOS)

La publicación en GitHub Pages (`https://davidcurras.github.io/vr-stress-reduction/`) es **100 % manual** (sin CI/CD ni GitHub Actions) a partir de la carpeta raíz `docs/`, sin compresión de servidor y con rutas relativas.

#### Paso 1: Generar el build desde Unity (un solo clic)
1. Abrir el proyecto en **Unity `6000.7.1f1`** (con el módulo **Web Build Support** instalado).
2. Realizar y guardar los cambios deseados en escenas o scripts.
3. En la barra superior del editor, ejecutar:
   **`Project > Build Web for GitHub Pages`**
4. Esperar a que finalice el proceso. El comando automáticamente:
   - Selecciona la plantilla `PROJECT:WebXRPages`, desactiva la compresión WebGL (evitando dependencias de encabezados HTTP en GitHub Pages), fuerza `WebGL 2 (OpenGLES3)` y habilita `webAssemblyTable`.
   - Mantiene configurado `WebXRSettings` (`local` sentado) y `WebXRLoader` solo en WebGL, sin alterar la configuración OpenXR de Android.
   - Regenera limpiamente la carpeta `docs/` (incluyendo `docs/index.html`, `docs/Build/*`, `docs/TemplateData/*` y `docs/.nojekyll`).
   - Verifica en consola que ningún archivo individual supere el límite de `100 MB` de GitHub.

> **Alternativa por línea de comandos (opcional):**
> - **macOS:**
>   ```bash
>   /Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath . -executeMethod GitHubPagesWebGLBuilder.BuildWebForGitHubPagesBatch
>   ```
> - **Windows (PowerShell):**
>   ```powershell
>   & "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod GitHubPagesWebGLBuilder.BuildWebForGitHubPagesBatch
>   ```

#### Paso 2: Probar localmente antes de publicar (servidor HTTP plano)
Antes de subir los cambios, probá la carpeta `docs/` con un servidor HTTP convencional (sin encabezados personalizados, igual que GitHub Pages):

- **macOS (Terminal):**
  ```bash
  python3 -m http.server 8000 --bind 127.0.0.1 --directory docs
  ```
- **Windows (PowerShell o CMD):**
  ```powershell
  py -m http.server 8000 --bind 127.0.0.1 --directory docs
  ```
  *(Si `py` no está disponible, usá `python -m http.server 8000 --bind 127.0.0.1 --directory docs` o `npx http-server docs -p 8000`).*

Abrí `http://127.0.0.1:8000/` en el navegador y verificá que:
- Carga `Scene_0_Calibracion` sin errores en consola.
- En escritorio convencional, el botón **«Entrar en VR»** permanece oculto.
- Al hacer clic en **«Comenzar»**, se carga `Scene_1_BosqueVR` con el bosque y el protocolo activo.

#### Paso 3: Hacer commit y push a GitHub (Windows y macOS)
Verificá que no haya archivos experimentales/personales en `docs/` y subí tanto el código fuente como el nuevo build:

```bash
git status
git add .
git commit -m "Update web build for GitHub Pages"
git push origin main
```

*(Los archivos de `docs/` están excluidos de Git LFS mediante `.gitattributes` y no están ignorados por `.gitignore`, por lo que GitHub Pages los servirá directamente.)*

#### Paso 4: Configuración única de GitHub Pages (primera publicación)
1. En el repositorio de GitHub (`https://github.com/davidcurras/vr-stress-reduction`), ir a **Settings > Pages**.
2. En **Build and deployment > Source**, seleccionar **Deploy from a branch**.
3. Seleccionar rama **`main`** y carpeta **`/docs`**, y hacer clic en **Save**.
4. Al cabo de 1–3 minutos, la versión publicada quedará disponible en:
   `https://davidcurras.github.io/vr-stress-reduction/`
5. Para probar en **Meta Quest 3**, abrir esa URL HTTPS directamente desde **Meta Quest Browser** y pulsar **«Entrar en VR»** (WebXR exige contexto seguro HTTPS, provisto automáticamente por GitHub Pages).

### Compilación para Meta Quest 3 (Android)
1. Verificar que el módulo **Android Build Support** esté instalado en Unity `6000.7.1f1`.
2. Activar Modo Desarrollador en Meta Quest 3 y conectar por USB-C (`adb devices`).
3. En Unity: **File > Build Profiles** → **Android** → **Switch Platform** → **Build and Run**.
   > **Nota:** Antes de pruebas reales con usuarios en builds **nativos Android** de Quest 3, es necesario resolver la UI World Space / XRI nativa en `Scene_0_Calibracion` y la calibración de altura en `XRRig` (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)).
4. Para extraer los CSV generados en el visor:
   ```bash
   adb pull /sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/ ./logs_quest/
   ```

### Notas multiplataforma
- **macOS:** Soporta desarrollo, pruebas en fallback, builds WebGL/WebXR para GitHub Pages y compilación de APKs Android (con el módulo Android instalado); no soporta Meta Quest Link (PCVR).
- **Windows:** Soporta desarrollo, builds WebGL/WebXR para GitHub Pages y además pruebas con PCVR/Link; para builds Standalone Windows con OpenXR activo se requiere habilitar al menos un perfil de interacción Standalone (ver [KNOWN_ISSUES.md](KNOWN_ISSUES.md)).
- **Web Desktop y WebXR (GitHub Pages):** Inicia siempre en modo Web Desktop no inmersivo y muestra **«Entrar en VR»** solo cuando el navegador reporta soporte `immersive-vr`. Dentro de VR, los botones **«Comenzar»** y **«Salir de VR»** se accionan con el puntero de los mandos. En WebGL aún no cuenta con control de rotación de cámara en escritorio, audio ni descarga directa del CSV desde navegador.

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

Consultá el registro actualizado y priorizado en [KNOWN_ISSUES.md](KNOWN_ISSUES.md). Aunque la base en Unity `6000.7.1f1`, el build WebGL/WebXR en `docs/` y los flujos de emulación WebXR funcionan sin errores, el proyecto **todavía requiere validación en hardware real con Meta Quest 3** (tanto en Meta Quest Browser WebXR como en build nativo Android) y **aún no está listo para recolección científica definitiva** hasta completar el audio, el fade estereoscópico, la gestión configurable de participantes/protocolos y la exportación directa de datos en web si corresponde.
