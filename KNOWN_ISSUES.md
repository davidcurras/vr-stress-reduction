# Problemas Conocidos y Deuda Técnica Pendiente (`KNOWN_ISSUES.md`)

Este documento registra los problemas técnicos, configuraciones incompletas y limitaciones científicas que **permanecen pendientes** en la rama `upgrade/unity-6.7` (Unity `6000.7.1f1`).

---

## Resueltos recientemente (referencia)
- Migración completa a **Unity `6000.7.1f1`** con compilación limpia (`0` errores / `0` advertencias C#) y build WebGL verificado en navegador.
- Eliminación de 6 paquetes directos sin uso (`com.unity.ai.assistant`, `com.unity.ai.inference`/Sentis, `com.unity.ai.navigation`, `com.unity.collab-proxy`, `com.unity.multiplayer.center`, `com.unity.visualscripting`) y 4 dependencias transitivas — reduciendo las advertencias del build WebGL de **149 a 3** (-98 %) y eliminando `SENTIS_ANALYTICS_ENABLED`.
- Corrección de formato CSV (`CultureInfo.InvariantCulture`, escapado RFC 4180, sanitización multiplataforma de nombres de archivo, bandera de datos pendientes y guardado en `OnApplicationPause`).
- Sincronización en tiempo real (`WaitForSecondsRealtime` + `Time.realtimeSinceStartup`) entre `SessionManager`, `BreathingController` y `DataLogger`, registro de eventos `BreathPhase`, eliminación del salto de escala al finalizar la guía respiratoria y guarda segura de `EndGuidedBreathing()` en estado inactivo.
- Advertencias explícitas en `AudioManager` y `SessionManager` ante referencias nulas o clips faltantes, y asignación de tag `MainCamera` en `WebCameraFallback`.
- Optimización de `Mobile_RPAsset` (`MSAA 4x`, `HDR Off`, `RenderScale 1.0`) y activación de `MetaQuestTouchPlusControllerProfile` y `FoveatedRenderingFeature` en OpenXR Android.
- Limpieza de archivos residuales sin uso (`SceneTransition.cs`, `save.unity`, `SampleScene.unity`, `Readme.asset`, `TutorialInfo/`), restauración de `Assets/_Project/Audio/.gitkeep`, limpieza de 5 sub-objetos rotos en `DefaultVolumeProfile.asset`, corrección del pragma deprecado en `TMP_SDF-Mobile.shader` y desactivación de `submitAnalytics`.

---

## Críticos (Bloqueantes para Meta Quest 3 y pilotos científicos)

1. **`Scene_0_Calibracion` no es operable en VR (Meta Quest 3)**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_0_Calibracion.unity` (`Canvas` con `m_RenderMode: 0`, `GraphicRaycaster`, `EventSystem` sin tracking origin XR).
   - **Problema:** Un `Canvas` en modo `Screen Space - Overlay` no es utilizable en renderizado estereoscópico VR y no existe `XR Interaction Toolkit` ni raycasters/controladores configurados para presionar el botón `"Comenzar"`.
   - **Acción futura:** Instalar `com.unity.xr.interaction.toolkit`, migrar el `Canvas` a `World Space` con `TrackedDeviceGraphicRaycaster` y agregar interacción por controladores (o botón físico / gaze). *(Requiere decisión de diseño UX y nueva dependencia).*

2. **Altura incorrecta de `XRRig` y uso de componentes XR deprecados**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`XRRig` en `y = 1.84`), `Assets/_Project/Scenes/Scene_0_Calibracion.unity` (`XRRig` en `y = 0.61`), ambos con `UnityEditor.XR.LegacyInputHelpers.CameraOffset` y `UnityEngine.SpatialTracking.TrackedPoseDriver`.
   - **Problema:** Con tracking a nivel de suelo (*Floor*), el desplazamiento vertical en `XRRig` se suma a la altura real del participante (~1.2–1.7 m), situando la cámara a ~3.0–3.5 m en `Scene_1_BosqueVR`. Además, `LegacyInputHelpers` está deprecado.
   - **Acción futura:** Definir si el protocolo es sentado o de pie, migrar a `XROrigin` + `UnityEngine.InputSystem.XR.TrackedPoseDriver` en `y = 0` e implementar calibración real de postura/altura.

3. **Identificador de paquete Android y SDK mínimo de plantilla**
   - **Ubicación:** `ProjectSettings/ProjectSettings.asset` (`applicationIdentifier.Android: com.UnityTechnologies.com.unity.template.urpblank`, `AndroidMinSdkVersion: 25`, `companyName: DefaultCompany`, `productName: Tesis`).
   - **Problema:** Siguen los identificadores de plantilla URP (cambiar `companyName`/`productName` modifica la ruta `Application.persistentDataPath`) y `AndroidMinSdkVersion: 25` es inferior al recomendado para Meta Quest 3 (API 29/32).
   - **Acción futura:** Acordar identificador institucional definitivo (ej. `ar.edu.uai.vrstressreduction`) y elevar `AndroidMinSdkVersion` antes de desplegar builds de estudio en Quest 3.

4. **Compilación Android / Meta Quest 3 pendiente de verificación en Unity `6000.7.1f1`**
   - **Estado:** En la instalación local actual de Unity `6000.7.1f1` no está instalado el módulo **Android Build Support**, por lo que la compatibilidad de OpenXR `1.19.0` + `xr.management` `6.0.0` en build APK y en visor Meta Quest 3 físico todavía debe validarse.

---

## Altos (Audio, cierre visual, persistencia y rigor científico)

5. **Audio inoperante (referencias nulas y sin archivos de audio)**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`AudioManager.ambientLoopSource` y `spatialBirdsSource` en `null`); `Assets/_Project/Audio/` contiene solo `.gitkeep`; `ProjectSettings/AudioManager.asset` sin `m_SpatializerPlugin`.
   - **Acción futura:** Incorporar clips ambientales con licencia documentada, asignar los `AudioSource` en escena y configurar un spatializer HRTF (ej. Meta XR Audio SDK).

6. **Transición *fade-to-black* inoperante y no apta para VR**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`SessionManager.fadeToBlackGroup` en `null`); `Assets/_Project/Scripts/SessionManager.cs` (`FadeToBlackRoutine`).
   - **Acción futura:** Implementar un oscurecimiento estereoscópico VR (quad/esfera frente a la cámara o URP Render Feature) y carga asíncrona (`SceneManager.LoadSceneAsync`).

7. **Persistencia incremental y descarga de CSV en WebGL**
   - **Ubicación:** `Assets/_Project/Scripts/DataLogger.cs`.
   - **Problema:** Aunque ahora guarda en `OnApplicationPause(true)`, los eventos siguen acumulándose en `StringBuilder` y reescribiéndose completos en disco; ante un fallo de batería o crash severo se pierden los eventos desde el último flush. En WebGL, `Application.persistentDataPath` escribe en el sistema de archivos en memoria de Emscripten y no dispara descarga directa para el investigador.
   - **Acción futura:** Incorporar escritura incremental (*append* o flush periódico) y exportación vía descarga del navegador si se requiere recolectar datos desde WebGL.

8. **Separación lógica/visual y simetría fija en `BreathingController`**
   - **Ubicación:** `Assets/_Project/Scripts/BreathingController.cs` y `Assets/_Project/Scenes/Scene_1_BosqueVR.unity`.
   - **Problema:** `BreathingController` está adjunto al mismo GameObject (`Sphere`) que desactiva en `Awake()`, el fade inicial de 3 s corre simultáneamente con la primera inhalación y la relación inhalación/exhalación es fija 50/50.
   - **Acción futura:** Separar el controlador lógico del objeto visual en la jerarquía de escena, coordinar el inicio del primer ciclo tras el fade-in y soportar ratios configurables + señal continua (`0..1`) para sincronización háptica.

9. **Falta de gestión de participantes, protocolos, WebXR, háptica y sensores externos**
   - **Ubicación:** `DataLogger.cs` (`participantId = "P001"`, `conditionGroup = "AulaA_VR"` fijos en escena).
   - **Acción futura:** Implementar `ExperimentProtocolSO`/JSON externo, panel de operador/calibración, `session_manifest.json` de reproducibilidad, registro de telemetría de confusión (FPS, drops, HMD unmounted), soporte WebXR, abstracción `IHapticBackend` (Quest Touch Plus / bHaptics / OWO) y marcadores LSL/UDP-OSC para sensores fisiológicos.

---

## Medios (Multiplataforma y advertencias menores de paquetes)

10. **OpenXR en Standalone (Windows/macOS) sin perfiles de interacción**
    - **Ubicación:** `Assets/XR/XRGeneralSettingsPerBuildTarget.asset` y `Assets/XR/Settings/OpenXRPackageSettings.asset`.
    - **Problema:** `OpenXRLoader` está habilitado para Standalone sin ningún perfil de interacción activo, lo que puede provocar errores de validación al compilar Standalone Windows (y conflicto en macOS sin runtime PCVR).

11. **Limitaciones de `WebCameraFallback` en Web Desktop**
    - **Ubicación:** `Assets/_Project/Scripts/WebCameraFallback.cs` y ambas escenas.
    - **Problema:** La cámara fallback no dispone de control de rotación/vista con mouse o teclado en WebGL/Desktop y evalúa `XRSettings.isDeviceActive` una única vez en `Awake()`. En `Scene_0_Calibracion.unity` ambas cámaras arrancan activas antes de `Awake()`.

12. **3 advertencias informativas de IL2CPP en `Unity.TextMeshPro` durante build WebGL**
    - **Detalle:** `TMP_TextParsingUtilities::.cctor()`, `TextMeshPro::GenerateTextMesh()` y `TextMeshProUGUI::GenerateTextMesh()` generan avisos informativos de IL2CPP (`Method was given it's own cpp file because it is large and costly to compile`). Son internos al paquete oficial `com.unity.ugui` (`2.7.0`) y no afectan el funcionamiento.

13. **`near clip plane: 0.01` en cámaras VR**
    - **Ubicación:** `Scene_0_Calibracion.unity` y `Scene_1_BosqueVR.unity` (`Main Camera`).
    - **Acción futura:** Elevar a `0.05`–`0.1` al refactorizar las escenas para mejorar la precisión del depth buffer en Quest 3.

---

## Bajos (Ingeniería, licencias y optimización futura)

14. **Organización de código y pruebas automatizadas persistentes:** Ausencia de archivos `.asmdef`, `namespace`s en `Assets/_Project/Scripts/`, suite permanente de tests `EditMode`/`PlayMode` en el repositorio y archivo `LICENSE` en la raíz.
15. **Optimización futura del entorno 3D:** Los 16 árboles y el plano en `Scene_1_BosqueVR.unity` no están marcados como `Static` y los árboles incluyen colliders (`BoxCollider` + `SphereCollider`) innecesarios sin locomoción/física.
16. **Residuo menor de paquete de servidor dedicado:** `ProjectSettings/Packages/com.unity.dedicated-server/ContentSelectionSettings.asset` puede regenerarse automáticamente al construir con Unity 6.7 (sin impacto funcional).
