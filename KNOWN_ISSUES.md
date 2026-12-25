# Problemas Conocidos y Deuda Técnica Pendiente (`KNOWN_ISSUES.md`)

Este documento registra los problemas técnicos, configuraciones incompletas y limitaciones científicas que **permanecen pendientes** en la rama `experiment/forest-assets` (Unity `6000.7.1f1`, identidad visual **Serena**).

---

## Estado actual y mejoras aplicadas recientemente
- Migración completa a **Unity `6000.7.1f1`** con compilación C# limpia (`0` errores) y build WebGL/WebXR verificado en navegador.
- Incorporación de soporte **WebXR** (`com.de-panther.webxr` `0.25.0`) y comando de compilación de 1 clic **`Project > Build Web for GitHub Pages`** hacia `docs/` (con `docs/.nojekyll`, rutas relativas y exclusión de Git LFS).
- Identidad visual **Serena** (*Experiencia de relajación inmersiva*), nueva pantalla de carga web HTML/CSS y menú temporal en español con los **6 escenarios seleccionados** (`C1–C3` estilizados y `A1–A3` low-poly), eliminando los 6 escenarios descartados (`B1–B3`, `D1–D3`) y sus assets exclusivos (`-72.8 %` en `Assets/_ArtExploration/`).
- Estandarización del código propio a inglés (manteniendo GUIDs, campos serializados, esquema CSV y escenas originales intactas) y separación estricta con la experiencia de usuario en español neutro.
- Optimización de sombras URP en los 6 escenarios (`632` árboles lejanos y flora pequeña sin proyección de sombras, reduciendo entre `35 %` y `70 %` los triángulos del pase de sombras).
- Endurecimiento de `DataLogger` (`CultureInfo.InvariantCulture`, escapado RFC 4180, sanitización multiplataforma y guardado en `OnApplicationPause`) y sincronización en tiempo real (`WaitForSecondsRealtime` + `Time.realtimeSinceStartup`) en `SessionManager` y `BreathingController`.

---

## Críticos (Bloqueantes para ensayos formales en Meta Quest 3)

1. **Validación en hardware físico Meta Quest 3 pendiente**
   - **Estado:** La versión web **Serena** (`docs/`) fue probada en Web Desktop y mediante emulación WebXR (2 ciclos completos de entrada/salida VR), pero **todavía no se ha medido rendimiento (FPS/frame time) ni probado la ergonomía de los mandos en un visor Meta Quest 3 físico**.
   - **Acción:** Publicar temporalmente `experiment/forest-assets /docs` en GitHub Pages (o túnel HTTPS) y evaluar los 6 escenarios directamente en Meta Quest 3 Browser.

2. **`Scene_0_Calibracion` (prototipo nativo OpenXR) pendiente de migración a XRI**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_0_Calibracion.unity` (`Canvas` en modo `Screen Space - Overlay`).
   - **Problema:** Para builds nativos Android/OpenXR en Meta Quest 3, la escena original de calibración todavía necesita migrar su interfaz a World Space con `XR Interaction Toolkit` (el menú temporal de Serena ya soporta puntero de mandos en WebXR).

3. **Altura de `XRRig` y componentes XR deprecados en escenas originales**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`XRRig` en `y = 1.84`), `Assets/_Project/Scenes/Scene_0_Calibracion.unity` (`XRRig` en `y = 0.61`), con `CameraOffset` y `TrackedPoseDriver` de `LegacyInputHelpers`.
   - **Acción futura:** Al integrar el escenario definitivo seleccionado en el flujo experimental formal, migrar a `XROrigin` + `UnityEngine.InputSystem.XR.TrackedPoseDriver` en `y = 0` con calibración real de postura sentada.

4. **Identificador de paquete Android y SDK mínimo**
   - **Ubicación:** `ProjectSettings/ProjectSettings.asset` (`applicationIdentifier.Android: com.UnityTechnologies.com.unity.template.urpblank`, `AndroidMinSdkVersion: 25`, `companyName: DefaultCompany`, `productName: Serena`).
   - **Nota:** Al cambiar `productName` a `Serena`, `Application.persistentDataPath` cambia de ruta en escritorio/Android. Antes de distribuir APKs de estudio en Quest 3, definir el `applicationIdentifier` institucional (ej. `ar.edu.uai.serena`) y elevar `AndroidMinSdkVersion` (API 29/32).
   - **Compilación Android:** El módulo **Android Build Support** debe verificarse al compilar el primer APK nativo en Unity `6000.7.1f1`.

---

## Altos (Integración experimental, audio, persistencia y rigor científico)

5. **Integración del escenario elegido con el protocolo experimental formal**
   - **Estado:** Los 6 escenarios de `Assets/_ArtExploration/` funcionan en el menú temporal de evaluación artística sin recolectar datos de participantes. Una vez elegido el escenario definitivo (`C1`, `C2` u otro), deberá conectarse con `SessionManager`, `BreathingController`, `AudioManager` y `DataLogger`.

6. **Audio y *fade-to-black* en la escena experimental original (`Scene_1_BosqueVR`)**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`AudioManager.ambientLoopSource`, `spatialBirdsSource` y `SessionManager.fadeToBlackGroup` continúan en `null` para no modificar la escena original de Jeremías).
   - **Nota:** Los 6 escenarios de Serena sí incluyen audio ambiental CC0 en bucle (`570492__nox_sound__...wav`). Para el experimento formal conviene agregar espacialización HRTF y un *fade* estereoscópico VR.

7. **Persistencia incremental y descarga de CSV en WebGL**
   - **Ubicación:** `Assets/_Project/Scripts/DataLogger.cs`.
   - **Problema:** Los eventos se acumulan en memoria (`StringBuilder`) hasta el guardado al finalizar/pausar, y en WebGL `Application.persistentDataPath` escribe en el sistema de archivos del navegador sin disparar descarga automática para el investigador.

8. **Gestión de participantes, protocolos configurables, háptica y sensores fisiológicos**
   - **Ubicación:** `DataLogger.cs` (`participantId = "P001"`, `conditionGroup = "AulaA_VR"` fijos en `Scene_1_BosqueVR`).
   - **Acción futura:** Incorporar configuración externa de protocolo, asignación/aleatorización de condiciones, `session_manifest.json`, telemetría de confusión (FPS/drops/HMD), abstracción `IHapticBackend` (Quest Touch Plus / bHaptics / OWO) y marcadores LSL/UDP para sensores fisiológicos.

---

## Medios (Multiplataforma y advertencias menores de paquetes)

9. **OpenXR en Standalone (Windows/macOS) sin perfiles de interacción**
   - **Ubicación:** `Assets/XR/XRGeneralSettingsPerBuildTarget.asset` y `Assets/XR/Settings/OpenXRPackageSettings.asset`.
   - **Problema:** `OpenXRLoader` está habilitado en Standalone sin perfiles activos, lo que puede exigir configuración antes de compilar ejecutables Windows PCVR.

10. **3 advertencias informativas de IL2CPP en `Unity.TextMeshPro` durante el build WebGL**
    - **Detalle:** Avisos internos del paquete oficial `com.unity.ugui` (`2.7.0`) sobre métodos grandes de `TextMeshPro` (`Method was given it's own cpp file...`). No afectan la ejecución ni el tamaño funcional del build.

11. **Compatibilidad Emscripten 4 con `com.de-panther.webxr` `0.25.0`**
    - **Detalle:** Unity `6000.7.1f1` usa Emscripten 4 y requiere `Assets/_Project/Plugins/WebGL/WebXREmscripten4Compat.jspre` y `PlayerSettings.WebGL.webAssemblyTable = true` (ambos ya configurados y aplicados automáticamente por `GitHubPagesWebGLBuilder`). Conviene revalidar esta compatibilidad si se actualiza `com.de-panther.webxr` en el futuro.

---

## Bajos (Ingeniería y mantenimiento)

12. **Suite permanente de pruebas automatizadas y archivo `LICENSE` del código:** Conviene agregar pruebas `EditMode`/`PlayMode` persistentes para `SessionManager`/`DataLogger` y un archivo `LICENSE` en la raíz del repositorio para el código fuente propio.
13. **Residuo menor de paquete de servidor dedicado:** `ProjectSettings/Packages/com.unity.dedicated-server/ContentSelectionSettings.asset` puede generarse al compilar en Unity 6.7 (sin impacto funcional).
