# Problemas Conocidos y Deuda Técnica Pendiente (`KNOWN_ISSUES.md`)

Este documento registra los problemas técnicos, configuraciones incompletas y limitaciones científicas identificadas en la auditoría inicial del proyecto (`09e6a93`) que **permanecen pendientes** tras la etapa de mantenimiento correctivo no invasivo.

> **Nota:** Estos elementos quedaron fuera de la etapa de mantenimiento no invasivo porque requieren cambios en escenas, prefabs, `ProjectSettings`, dependencias, arquitectura o eliminación de archivos.

---

## Críticos (Bloqueantes para Meta Quest 3 y pilotos científicos)

1. **`Scene_0_Calibracion` no es operable en VR (Meta Quest 3)**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_0_Calibracion.unity` (`Canvas` con `m_RenderMode: 0`, `GraphicRaycaster`, `EventSystem` sin tracking origin XR).
   - **Problema:** Un `Canvas` en modo `Screen Space - Overlay` no es utilizable en renderizado estereoscópico VR y no existe `XR Interaction Toolkit` ni raycasters/controladores configurados para presionar el botón `"Comenzar"`.
   - **Acción futura:** Instalar `com.unity.xr.interaction.toolkit`, migrar el `Canvas` a `World Space` con `TrackedDeviceGraphicRaycaster` y agregar interacción por controladores (o botón físico / gaze).

2. **Altura incorrecta de `XRRig` y uso de componentes XR deprecados**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`XRRig` en `y = 1.84`), `Assets/_Project/Scenes/Scene_0_Calibracion.unity` (`XRRig` en `y = 0.61`), ambos con `UnityEditor.XR.LegacyInputHelpers.CameraOffset` y `UnityEngine.SpatialTracking.TrackedPoseDriver`.
   - **Problema:** Con tracking a nivel de suelo (*Floor*), el desplazamiento vertical en `XRRig` se suma a la altura real del participante (~1.2–1.7 m), situando la cámara a ~3.0–3.5 m en `Scene_1_BosqueVR`. Además, `LegacyInputHelpers` está deprecado.
   - **Acción futura:** Migrar a `XROrigin` + `UnityEngine.InputSystem.XR.TrackedPoseDriver` en `y = 0` e implementar calibración real de postura/altura.

3. **Riesgo de pérdida total de datos ante cierre abrupto en Android / Quest 3 y WebGL**
   - **Ubicación:** `Assets/_Project/Scripts/DataLogger.cs` (`FlushToDisk`, `OnApplicationQuit`, `OnDestroy`).
   - **Problema:** Los eventos se acumulan en memoria (`StringBuilder`) y solo se escriben al finalizar la sesión o en `OnApplicationQuit`/`OnDestroy`. En Android/Horizon OS, `OnApplicationQuit` no está garantizado y falta `OnApplicationPause(bool)`. En WebGL, escribir en `Application.persistentDataPath` no ofrece descarga directa. Además, `FlushToDisk()` puede ejecutarse múltiples veces sobrescribiendo el archivo.
   - **Acción futura:** Implementar escritura incremental (*append* o flush periódico + `OnApplicationPause(true)`) y mecanismo de exportación explícito.

4. **Identificador de paquete Android y SDK mínimo de plantilla**
   - **Ubicación:** `ProjectSettings/ProjectSettings.asset` (`applicationIdentifier.Android: com.UnityTechnologies.com.unity.template.urpblank`, `AndroidMinSdkVersion: 25`, `companyName: DefaultCompany`).
   - **Acción futura:** Asignar un identificador institucional propio y elevar `AndroidMinSdkVersion` a API 29/32 según requisitos de Meta Quest 3.

---

## Altos (Calidad visual VR, sincronización y rigor científico)

5. **Audio inoperante (referencias nulas y sin archivos de audio)**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`AudioManager.ambientLoopSource` y `spatialBirdsSource` en `null`); `Assets/_Project/Audio.meta` huérfano sin carpeta ni clips; `ProjectSettings/AudioManager.asset` sin `m_SpatializerPlugin`.
   - **Problema:** La experiencia se ejecuta en silencio y falla silenciosamente sin advertencia en consola.
   - **Acción futura:** Crear carpeta de audio con clips licenciados, asignar `AudioSource`s, agregar advertencias ante configuración faltante y evaluar un spatializer HRTF (ej. Meta XR Audio SDK).

6. **Transición *fade-to-black* inoperante y no apta para VR**
   - **Ubicación:** `Assets/_Project/Scenes/Scene_1_BosqueVR.unity` (`SessionManager.fadeToBlackGroup` en `null`); `Assets/_Project/Scripts/SessionManager.cs` (`FadeToBlackRoutine`).
   - **Problema:** No existe `CanvasGroup` en la escena y, en VR, el oscurecimiento debe hacerse mediante un quad/esfera estereoscópica frente a la cámara o Render Feature en URP, acompañado de carga asíncrona (`LoadSceneAsync`).

7. **Eventos de respiración no registrados y defectos de transición en `BreathingController`**
   - **Ubicación:** `Assets/_Project/Scripts/BreathingController.cs` y `Assets/_Project/Scenes/Scene_1_BosqueVR.unity`.
   - **Problemas:**
     - `OnBreathPhaseChanged` no tiene ningún suscriptor, por lo que `DataLogger` no registra inhalaciones/exhalaciones.
     - `BreathingController` se auto-desactiva en `Awake()` (`breathingGuideTransform` apunta a su propio GameObject `Sphere`), lo cual es frágil ante llamadas en estado inactivo.
     - El fade inicial de 3 s corre en paralelo con el primer ciclo de inhalación (distorsionando el inicio) y al finalizar (`FadeVisibilityRoutine` con `!_isRunning`) la escala salta abruptamente al punto medio antes de desvanecerse.
     - El ciclo está fijado a simetría 50/50 y acumula `Time.deltaTime`.

8. **Desacople de relojes entre protocolo y logger**
   - **Ubicación:** `Assets/_Project/Scripts/SessionManager.cs` (`WaitForSeconds`) vs `Assets/_Project/Scripts/DataLogger.cs` (`Time.realtimeSinceStartup` y `DateTime.UtcNow`).
   - **Problema:** Pausas del visor o caídas severas de frame rate desalinean la duración lógica del protocolo respecto al tiempo real registrado y a sensores fisiológicos externos.

9. **Configuración gráfica y OpenXR subóptima para Meta Quest 3**
   - **Ubicación:** `Assets/Settings/Mobile_RPAsset.asset` (`m_MSAA: 1`, `m_SupportsHDR: 1`, `m_RenderScale: 0.8`), `Assets/XR/Settings/OpenXRPackageSettings.asset` (`MetaQuestTouchPlusControllerProfile Android` y `FoveatedRenderingFeature Android` deshabilitados), cámaras VR con `near clip plane: 0.01`.
   - **Acción futura:** Activar MSAA 4x, desactivar HDR en Mobile URP, llevar `RenderScale` a `1.0`, habilitar Touch Plus y Foveated Rendering, y ajustar `near clip plane` a `0.05`–`0.1`.

10. **Falta de gestión de participantes, protocolos, háptica y sensores externos**
    - **Ubicación:** `DataLogger.cs` (`participantId = "P001"`, `conditionGroup = "AulaA_VR"` fijos en escena).
    - **Problema:** No es posible cambiar participante o condición (`Control` vs `Háptica`) sin editar/recompilar, ni existe capa háptica (`IHapticBackend` para Quest/bHaptics/OWO), ni manifest de reproducibilidad, ni registro de telemetría de confusión (FPS, drops, HMD unmounted), ni salida de marcadores (LSL / UDP-OSC) para sensores fisiológicos.

---

## Medios (Multiplataforma, higiene de dependencias y repositorio)

11. **Recursos de Git LFS pendientes de hidratar en el checkout local**
    - **Archivos afectados:**
      - `Assets/TextMesh Pro/Fonts/LiberationSans.ttf`
      - `Assets/TextMesh Pro/Sprites/EmojiOne.png`
      - `Assets/TutorialInfo/Icons/URP.png`
    - **Estado:** En el entorno donde se ejecutó el mantenimiento correctivo no estaba instalado `git-lfs`, por lo que no se pudo ejecutar `git lfs pull`. Deben descargarse con `git lfs install && git lfs pull` en un entorno con Git LFS instalado antes de compilar.

12. **OpenXR en Standalone (Windows/macOS) sin perfiles de interacción**
    - **Ubicación:** `Assets/XR/XRGeneralSettingsPerBuildTarget.asset` y `Assets/XR/Settings/OpenXRPackageSettings.asset`.
    - **Problema:** `OpenXRLoader` está activo para Standalone, pero ningún perfil de interacción Standalone está habilitado, lo que provoca errores de validación al compilar Standalone (y conflictos en macOS donde no hay runtime OpenXR para Quest).

13. **Limitaciones de `WebCameraFallback` en modo no-VR**
    - **Ubicación:** `Assets/_Project/Scripts/WebCameraFallback.cs` y ambas escenas.
    - **Problema:** La cámara fallback no tiene el tag `MainCamera` (`Camera.main` será `null`), no posee control de rotación/vista en Desktop/WebGL y evalúa `XRSettings.isDeviceActive` una única vez en `Awake()`.

14. **Paquetes innecesarios/pre-release y telemetría activa**
    - **Ubicación:** `Packages/manifest.json` (`com.unity.ai.assistant: 2.21.0-pre.2`, `com.unity.ai.inference: 2.6.1`, `visualscripting`, `multiplayer.center`, `ai.navigation`, `collab-proxy`); `ProjectSettings/ProjectSettings.asset` (`submitAnalytics: 1`, `SENTIS_ANALYTICS_ENABLED`).
    - **Acción futura:** Depurar paquetes no utilizados y desactivar analíticas para cumplir con estándares de privacidad en investigación con participantes humanos.

15. **Componentes faltantes en `DefaultVolumeProfile.asset`**
    - **Ubicación:** `Assets/Settings/DefaultVolumeProfile.asset` (líneas 56, 251, 426: `CopyPasteTestComponent2`, `CopyPasteTestComponent3`, `VolumeComponentSupportedEverywhere` con `m_Script: {fileID: 0}`).

---

## Bajos (Limpieza, ingeniería y evolución futura)

16. **Código y archivos residuales sin uso**
    - `Assets/_Project/Scripts/SceneTransition.cs` (duplicado funcional de `CalibrationStart.cs`, sin referencias en escenas).
    - `Assets/save.unity` (escena vacía en la raíz de `Assets/`).
    - `Assets/_Project/Audio.meta` (archivo `.meta` huérfano).
    - `Assets/TutorialInfo/`, `Assets/Readme.asset`, `Assets/Scenes/SampleScene.unity`, `Assets/TextMesh Pro/Sprites/EmojiOne.*` (artefactos del template URP / TMP).
17. **Organización de código y testing:** Ausencia de archivos `.asmdef`, `namespace`s en los scripts del proyecto, pruebas automatizadas (`EditMode`/`PlayMode`) y archivo `LICENSE` en la raíz del repositorio.
18. **Optimización futura del entorno 3D:** Los 16 árboles y el plano en `Scene_1_BosqueVR.unity` no están marcados como `Static` y los árboles incluyen colliders (`BoxCollider` + `SphereCollider`) innecesarios para una experiencia sin física/locomoción.
