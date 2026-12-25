# Serena — Experiencia de relajación inmersiva

**Serena** es una aplicación de realidad virtual (VR) y web inmersiva (WebXR) desarrollada en **Unity `6000.7.1f1`** como base tecnológica para la investigación doctoral en la **Universidad Abierta Interamericana (UAI)**:

> *¿La incorporación de feedback háptico mejora la efectividad de una intervención inmersiva de realidad virtual destinada a la relajación y reducción del estrés?*

Esta rama (`experiment/forest-assets`) incorpora la identidad visual **Serena**, una nueva pantalla de carga web y **seis escenarios naturales editables** (3 bosques estilizados y 3 paisajes low-poly) con un menú temporal de evaluación artística compatible con **computadora (Web Desktop)** y **Meta Quest 3 (WebXR)**, preservando intactas las escenas experimentales originales (`Scene_0_Calibracion` y `Scene_1_BosqueVR`), el protocolo y el registro CSV.

---

## 1. Requisitos y cómo abrir el proyecto

1. **Instalar Git y Git LFS** (necesario para fuentes/sprites de TextMeshPro):
   ```bash
   git lfs install
   git lfs pull
   ```
2. **Instalar Unity Hub y Unity `6000.7.1f1`** (versión exacta en `ProjectSettings/ProjectVersion.txt`) con los módulos:
   - **Web Build Support (`WebGLSupport`)** — obligatorio para compilar la versión web / GitHub Pages.
   - **Android Build Support** (OpenJDK, SDK y NDK) — necesario más adelante para compilar APKs nativos hacia Meta Quest 3.
3. **Abrir el proyecto**: en Unity Hub, seleccionar **Add > Add project from disk** y elegir la carpeta que contiene `Assets/`, `Packages/` y `ProjectSettings/`.

> **Convención de idioma del proyecto:** todo el código fuente propio (clases, métodos, variables, comentarios y logs) está escrito en **inglés**, mientras que toda la interfaz visible para el participante está en **español neutro**.

---

## 2. Cómo está organizado el proyecto

```text
.
├── docs/                                  # Build WebGL/WebXR listo para GitHub Pages (incluye .nojekyll)
├── ArtEvaluation/                         # Capturas y documentación de la exploración artística
├── Assets/
│   ├── _Project/                          # Base experimental original de Jeremías (intacta)
│   │   ├── Scenes/
│   │   │   ├── Scene_0_Calibracion.unity  # Escena original de inicio/calibración
│   │   │   └── Scene_1_BosqueVR.unity     # Escena original con protocolo 60s / 180s / 60s + CSV
│   │   ├── Scripts/                       # SessionManager, BreathingController, AudioManager, DataLogger, WebXR
│   │   ├── Editor/                        # Comando 1 clic: Project > Build Web for GitHub Pages
│   │   ├── Materials/ y Prefabs/          # Recursos originales del prototipo
│   │   └── Audio/                         # Carpeta reservada para clips del experimento formal
│   ├── _ArtExploration/                   # Escenarios Serena y menú temporal de evaluación artística
│   │   ├── Scenes/
│   │   │   ├── ArtEval_Menu.unity         # Menú principal de Serena (6 escenarios)
│   │   │   ├── ArtEval_C1.unity           # C1 — Bosque frondoso pictórico
│   │   │   ├── ArtEval_C2.unity           # C2 — Claro natural cálido
│   │   │   ├── ArtEval_C3.unity           # C3 — Paisaje estilizado suave
│   │   │   ├── ArtEval_A1.unity           # A1 — Claro de bosque luminoso
│   │   │   ├── ArtEval_A2.unity           # A2 — Bosque entre colinas y vegetación
│   │   │   └── ArtEval_A3.unity           # A3 — Jardín natural minimalista
│   │   ├── Scripts/Runtime/               # ArtEvalAppController, ArtEvalBreathingOrb, ArtEvalDesktopLook
│   │   ├── ArtEvalScenarioCatalog.asset   # Catálogo de los 6 escenarios mostrados en el menú
│   │   ├── Materials/                     # Materiales URP compartidos (terreno, vegetación, skyboxes, esfera)
│   │   ├── GeneratedMeshes/               # Mallas de terreno de cada escenario (A1–A3, C1–C3)
│   │   ├── Thumbnails/                    # Miniaturas 16:9 usadas en el menú principal
│   │   └── ImportedAssets/                # Packs 3D, skyboxes y audio ambiental (100 % CC0)
│   ├── WebGLTemplates/Serena/             # Pantalla de carga web, favicon y botón "Entrar en VR"
│   ├── Settings/                          # Perfiles URP (Mobile / PC) y Volume Profiles
│   └── XR/                                # Configuración de OpenXR y WebXR
├── Packages/manifest.json                 # Dependencias (URP 17.7, OpenXR 1.19, WebXR Export 0.25.0)
├── ProjectSettings/                       # Product Name = "Serena", plantilla WebGL = PROJECT:Serena
├── KNOWN_ISSUES.md                        # Problemas técnicos y tareas pendientes
└── README.md                              # Esta guía
```

---

## 3. Cómo editar los escenarios

Todos los escenarios (`ArtEval_C1.unity` a `ArtEval_C3.unity` y `ArtEval_A1.unity` a `ArtEval_A3.unity`) son **escenas Unity convencionales**, completamente independientes de scripts generadores. Para editar cualquiera:

1. Abrir la escena en `Assets/_ArtExploration/Scenes/`.
2. En la jerarquía encontrarás objetos estándar directamente editables:
   - `Environment` (terreno, árboles, arbustos, rocas, flores y pasto).
   - `Directional Light` (iluminación principal del escenario).
   - `BreathingOrb` (esfera respiratoria translúcida a `0.1 Hz`, ciclo de `10 s`).
   - `AmbientAudio` (pista ambiental de bosque en bucle).
   - `WebXRCameraSet` (posición sentada fija en el centro del claro; **no mover su altura ni añadir locomoción** para mantener comparabilidad entre escenarios).
3. Guardar la escena (`Cmd+S` / `Ctrl+S`).

### Cómo modificar materiales, vegetación e iluminación

- **Vegetación:** selecciona cualquier árbol, arbusto o roca en la escena para moverlo, rotarlo, escalarlo o duplicarlo (`Cmd+D` / `Ctrl+D`), o arrastra nuevos modelos desde `Assets/_ArtExploration/ImportedAssets/`.
  - *Consejo de rendimiento VR:* los árboles lejanos (`> 28 m` del centro) y la flora pequeña del suelo tienen `Cast Shadows = Off` para reducir el costo de sombras en Quest 3; conserva esa práctica al agregar elementos distantes.
- **Materiales:** se encuentran en `Assets/_ArtExploration/Materials/`. Son materiales compartidos (`URP/Lit` con `Enable GPU Instancing` activado) para reducir *draw calls*. Si editas el color o suavidad de un material, se actualizará de forma coherente en todos los objetos que lo utilicen.
  - *Importante en Unity `6000.7.1f1`:* utiliza el shader `Universal Render Pipeline/Lit` (evita `URP/Simple Lit` con GPU Instancing sobre varios materiales texturizados).
- **Iluminación y cielo (Skybox):**
  - Selecciona `Directional Light` en la escena para ajustar ángulo, color o intensidad de la luz solar.
  - Abre **Window > Rendering > Lighting > Environment** para cambiar el **Skybox Material** (disponibles en `Assets/_ArtExploration/Materials/Skyboxes/`), la luz ambiental (*Environment Lighting*) o el color/densidad de la niebla (*Fog*).

---

## 4. Cómo funciona el menú temporal de Serena

El menú principal (`ArtEval_Menu.unity`) es una herramienta temporal para comparar los 6 escenarios antes de elegir el definitivo para el experimento formal:

- **Agrupación:** muestra primero los candidatos principales (**Bosques naturales estilizados**: `C1`, `C2`, `C3`) y debajo las alternativas secundarias (**Paisajes low-poly**: `A1`, `A2`, `A3`).
- **Configuración:** el listado, los nombres visibles y las miniaturas se controlan desde `Assets/_ArtExploration/ArtEvalScenarioCatalog.asset` y el script `ArtEvalAppController.cs`.
- **Durante la observación:** la interfaz permanece oculta para no distraer al usuario.
  - **En computadora (Desktop):** arrastra con el mouse o usa las flechas/`WASD` para mirar alrededor; haz clic en el botón discreto **Menú** (esquina superior izquierda) o presiona **`M` / `Esc`** para abrir las opciones.
  - **En VR (Meta Quest 3):** presiona el botón **B / Y**, **Grip** o el clic del **Thumbstick** en los mandos, o mira hacia abajo (`-28°`) y apunta al botón discreto **Menú**.
- **Opciones del menú dentro de un escenario:** cambiar directamente a cualquiera de los 6 escenarios (`C1–C3`, `A1–A3`), avanzar/retroceder (`Anterior` / `Siguiente`), mostrar u ocultar la esfera respiratoria (`Esfera: Visible / Oculta`), activar o silenciar el sonido (`Audio: Activo / Silencio`), **Volver al menú** o **Salir de VR** (cuando estás en sesión inmersiva).

> **Separación con el experimento formal:** este menú no guarda registros de participantes ni altera `Scene_0_Calibracion`, `Scene_1_BosqueVR` ni `DataLogger.cs`. Una vez elegido el escenario definitivo, se integrará en el flujo experimental formal.

---

## 5. Cómo probar en computadora (Desktop) y en VR (Meta Quest 3)

### Prueba rápida en Unity Editor (macOS o Windows)
1. Abrir `Assets/_ArtExploration/Scenes/ArtEval_Menu.unity` y pulsar **Play**.
2. Hacer clic en cualquier escenario para probar la vista sentada, el audio, la esfera respiratoria y el menú.
3. Para probar el prototipo experimental original con registro CSV, abrir `Assets/_Project/Scenes/Scene_0_Calibracion.unity` y pulsar **Play** (ver ruta del archivo generado en la consola bajo `[DataLogger]`).

### Prueba del build WebGL en computadora (local)
1. Genera el build en `docs/` (ver sección 6).
2. Inicia un servidor HTTP simple desde la raíz del repositorio:
   ```bash
   python3 -m http.server 8080 --directory docs
   ```
3. Abre `http://localhost:8080/` en Chrome, Edge, Safari o Firefox.

### Prueba en Meta Quest 3 (WebXR)
WebXR exige **HTTPS** (salvo en `localhost`). Existen dos opciones recomendadas:
- **Opción A — GitHub Pages (recomendada):** publica `docs/` en GitHub Pages (ver sección 7) y abre la URL HTTPS directamente desde **Meta Quest Browser**:
  `https://davidcurras.github.io/vr-stress-reduction/`
  Al cargar el menú aparecerá el botón **Entrar en VR** en la esquina inferior derecha.
- **Opción B — Prueba local por túnel HTTPS (sin publicar):** con el servidor local corriendo en el puerto `8080`, expone temporalmente un enlace HTTPS desde tu laptop (por ejemplo con `cloudflared tunnel --url http://localhost:8080` o `ngrok http 8080`) y abre la URL `https://...` generada en Meta Quest Browser.

---

## 6. Cómo generar el build web (1 clic)

El editor incluye un comando propio que configura automáticamente el orden de escenas, la plantilla `PROJECT:Serena`, WebGL sin compresión (compatible con GitHub Pages), las rutas relativas y el archivo vacío `docs/.nojekyll`:

1. En Unity Editor, ir al menú superior: **`Project > Build Web for GitHub Pages`**.
2. Esperar a que finalice la compilación (el resultado se genera directamente en la carpeta `docs/` de la raíz del repositorio).
3. Verificar en la consola que el build finalizó sin errores y que ningún archivo en `docs/` supera los `100 MB`.

> **Nota para GitHub Desktop / Git:** la regla `docs/** -filter -diff -merge` en `.gitattributes` garantiza que los archivos compilados en `docs/` se suban directamente como archivos normales (no como punteros de Git LFS) y no sean ignorados por `.gitignore`.

---

## 7. Cómo publicar manualmente en GitHub Pages

El flujo de publicación es 100 % manual (sin CI/CD ni GitHub Actions) y compatible con **GitHub Desktop**:

1. Editar el proyecto en Unity y probar los cambios en Play Mode.
2. Ejecutar **`Project > Build Web for GitHub Pages`** para actualizar `docs/`.
3. Abrir **GitHub Desktop**, revisar los cambios en el código fuente y en `docs/`, escribir un mensaje de commit y hacer **Commit**.
4. Hacer **Push origin**.
5. Abrir `https://davidcurras.github.io/vr-stress-reduction/` tras 1–2 minutos (recargar con caché limpia si fuera necesario).

### Publicar temporalmente la rama de evaluación (`experiment/forest-assets`) sin modificar `main`

Si GitHub Pages está configurado actualmente para publicar desde `main /docs` y quieres evaluar Serena en Quest 3 sin mezclar esta rama con `main`:

1. Sube la rama `experiment/forest-assets` a GitHub (`Push` desde GitHub Desktop).
2. En el repositorio de GitHub, ir a **Settings > Pages**.
3. En **Build and deployment > Branch**, cambiar la rama de `main` a **`experiment/forest-assets`**, mantener la carpeta en **`/docs`** y hacer clic en **Save**.
4. Esperar 1–2 minutos y abrir `https://davidcurras.github.io/vr-stress-reduction/` desde computadora o Meta Quest 3 Browser.
5. **Para restaurar la versión anterior:** volver a **Settings > Pages**, seleccionar nuevamente **`main`** con carpeta **`/docs`** y hacer clic en **Save**.

---

## 8. Tecnologías, recursos externos y licencias

### Motor y paquetes principales (`Packages/manifest.json`)
- **Unity `6000.7.1f1`** (URP `17.7.0`, Input System `6.7.0`, UGUI / TextMeshPro `2.7.0`).
- **XR:** `com.unity.xr.management` `6.0.0`, `com.unity.xr.openxr` `1.19.0`, **`com.de-panther.webxr` `0.25.0`** (vía OpenUPM, licencia MIT).

### Recursos externos incorporados en `Assets/_ArtExploration/ImportedAssets/`

Todos los modelos 3D, skyboxes y pistas de audio incluidos en el proyecto están verificados bajo licencia **CC0 1.0 Universal** (dominio público: permiten uso, modificación y redistribución pública en GitHub sin atribución obligatoria):

| Recurso / Paquete | Autor | Escenarios | Licencia | Fuente |
| :--- | :--- | :---: | :--- | :--- |
| **Stylized Nature MegaKit [Standard]** | Quaternius (Tomás Laulhé) | C1, C2, C3 | CC0 1.0 Universal | `https://quaternius.com/` |
| **Ultimate Stylized Nature Pack** | Quaternius (Tomás Laulhé) | C1, C2, C3 | CC0 1.0 Universal | `https://quaternius.com/` |
| **Ultimate Nature Pack** | Quaternius (Tomás Laulhé) | A2, A3 | CC0 1.0 Universal | `https://quaternius.com/` |
| **KayKit Forest Nature Pack 1.0 (Free)** | Kay Lousberg (KayKit) | A1, A2, A3 | CC0 1.0 Universal | `https://kaylousberg.itch.io/` |
| **Kenney Nature Kit (v2.1)** | Kenney | A1, A2, A3 | CC0 1.0 Universal | `https://kenney.nl/assets/nature-kit` |
| **Low-Poly Forest Kit 1.0** | Toolbench | A1, A2, A3 | CC0 1.0 Universal | `https://toolbenchdev.com/gamedev/cc0-game-assets/` |
| **Low Poly Tree Sampler v1.0** | MistyStormRain | A2 | CC0 1.0 Universal | `https://mistystormrain.itch.io/` |
| **Soft Skies — CC0 Skyboxes (2K)** | Sheetwise Studio | Menú, C1–C3, A1–A3 | CC0 1.0 Universal | `https://sheetwise-studio.itch.io/` |
| **Ambiance Natural Forest Birds Wind Loop (`570492`)** | Nox_Sound (Freesound) | C1–C3, A1–A3 | CC0 1.0 Universal | `https://freesound.org/s/570492/` |
| **Forest Birds Ambient Seamless Loop (`723913`)** | Magnesus (Freesound) | Disponible en `Audio/` | CC0 1.0 Universal | `https://freesound.org/s/723913/` |

---

## 9. Nota sobre datos experimentales (`DataLogger`)

Las escenas originales (`Scene_0_Calibracion` y `Scene_1_BosqueVR`) conservan exactamente el protocolo de 5 minutos (`60 s` adaptación → `180 s` respiración guiada a `0.1 Hz` → `60 s` relajación libre) y el formato CSV de 4 columnas (`ElapsedSeconds,UtcIsoTime,EventName,Details`) con formato decimal invariante (`CultureInfo.InvariantCulture`).

> **Nota importante:** al actualizar el `Product Name` de Unity de `Tesis` a `Serena`, la carpeta local donde Unity guarda `Application.persistentDataPath` en escritorio/Android pasa a terminar en `Serena` en lugar de `Tesis`.

Para consultar las tareas técnicas pendientes antes de los pilotos formales en Meta Quest 3, revisa [KNOWN_ISSUES.md](KNOWN_ISSUES.md).
