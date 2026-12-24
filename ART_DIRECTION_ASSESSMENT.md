# Evaluación Artística y Técnica de Escenarios VR (`ART_DIRECTION_ASSESSMENT.md`)

**Proyecto:** VR Stress Reduction — Investigación doctoral (Universidad Abierta Interamericana, UAI)  
**Rama:** `experiment/forest-assets` (creada desde `main` en `1db5780`, sin modificar `docs/`, las escenas originales de Jeremías ni el protocolo experimental)  
**Motor y stack:** Unity `6000.7.1f1` · URP `17.7.0` · WebGL 2 / WebXR (`com.de-panther.webxr@0.25.0`) · Meta Quest 3  
**Fecha:** 2026-12-24  

---

## 1. Resumen ejecutivo y metodología

Para definir la dirección artística definitiva del entorno de relajación sin comprometer rigor científico ni rendimiento en **WebXR sobre Meta Quest 3**, se construyeron **12 escenarios completos y funcionales (`A1`–`D3`)** organizados en cuatro familias artísticas, integrados en una **aplicación web WebGL/WebXR independiente de evaluación** (`Builds/WebXR-ArtEval/`).

### Condiciones experimentales comunes garantizadas en los 12 escenarios
- **Perspectiva sentada idéntica:** Ojos en `(0, 1.35, 0)` mirando `+Z`, sin locomoción artificial y con observación libre por movimiento natural de cabeza (y arrastre suave en escritorio para evaluación sin visor).
- **Esfera respiratoria unificada:** Mismo prefab y shader URP personalizado (`Assets/_ArtExploration/Shaders/ArtEval_BreathingOrb.shader`, translúcido suave con halo Fresnel y soporte *Single Pass Instanced*), ubicada en `(0, 1.35, 2.6)` con exactamente la misma animación cosenoidal de **`0.1 Hz` (`10 s` = `5 s` inhalación / `5 s` exhalación)** y estructura de protocolo de 5 minutos (`60 s / 180 s / 60 s`).
- **Corredor visual protegido:** En los 12 escenarios se despejó el eje frontal (`|x| < 4 m`, `z < 21 m` para árboles altos) para que la esfera respiratoria se integre limpiamente sobre un claro con profundidad natural y nunca quede tapada por troncos o rocas.
- **Audio ambiental idéntico (100 % CC0):** Mismo loop estéreo de viento y bosque (`570492__nox_sound`, `48 kHz`) + capa espacializada en mono de aves (`723913__magnesus`, `48 kHz`), comprimidos a Vorbis/AAC.
- **Suelo orgánico unificado sin texturas pesadas:** Terreno procedural esculpido por escenario (`72×72` vértices, `150×150 m`, con claro central plano de `6.5–8.8 m` y colinas perimetrales suaves) + shader URP liviano (`ArtEval_ForestGround.shader`) que genera variaciones naturales de musgo, claro y pendiente con `0` texturas externas.
- **Licencias 100 % Verde (CC0 1.0):** No se importó ningún paquete clasificado como Amarillo, Rojo o Gris en [ASSETS_INVENTORY.md](../assets/ASSETS_INVENTORY.md).

### Distinción estricta de evidencia
En este informe se separan explícitamente tres niveles de información:
1. **Mediciones reales:** Métricas geométricas, materiales, texturas y memoria medidas directamente en Unity `6000.7.1f1` (`ArtEvaluation/metrics.json`), tamaños reales del build WebGL (`Builds/WebXR-ArtEval/`) y FPS/frame time medidos en navegador de escritorio (`Web Desktop`).
2. **Estimaciones técnicas:** Proyección de comportamiento y holgura hacia `90 FPS` en **Meta Quest 3 Browser (WebXR)** basada en carga estereoscópica, *draw calls*, `MSAA 4x` y *alpha-cutout overdraw*. **No se ejecutaron mediciones en un visor Meta Quest 3 físico**; el objetivo de `90 FPS` en visor **no se declara alcanzado** hasta medirlo en el dispositivo.
3. **Valoraciones artísticas subjetivas:** Puntuaciones de adecuación para relajación y calidad artística basadas en inspección visual de las 12 capturas y pruebas de navegación, concebidas como referencia inicial para la decisión conjunta de David y Jeremías dentro del visor.

---

## 2. Galería comparativa y capturas individuales

- **Galería comparativa 4×3 (2452×2308 PNG):** [ArtEvaluation/Gallery_12_Scenarios.png](ArtEvaluation/Gallery_12_Scenarios.png)
- **Métricas completas en JSON:** [ArtEvaluation/metrics.json](ArtEvaluation/metrics.json)
- **Capturas individuales `1280×720` (perspectiva exacta del participante sentado):**
  - Familia A: [A1.png](ArtEvaluation/Screenshots/A1.png) · [A2.png](ArtEvaluation/Screenshots/A2.png) · [A3.png](ArtEvaluation/Screenshots/A3.png)
  - Familia B: [B1.png](ArtEvaluation/Screenshots/B1.png) · [B2.png](ArtEvaluation/Screenshots/B2.png) · [B3.png](ArtEvaluation/Screenshots/B3.png)
  - Familia C: [C1.png](ArtEvaluation/Screenshots/C1.png) · [C2.png](ArtEvaluation/Screenshots/C2.png) · [C3.png](ArtEvaluation/Screenshots/C3.png)
  - Familia D: [D1.png](ArtEvaluation/Screenshots/D1.png) · [D2.png](ArtEvaluation/Screenshots/D2.png) · [D3.png](ArtEvaluation/Screenshots/D3.png)

![Galería comparativa de los 12 escenarios](ArtEvaluation/Gallery_12_Scenarios.png)

---

## 3. Mediciones técnicas reales por escenario

> **Fuente:** Medición directa en Unity `6000.7.1f1` (`ArtEvalCaptureAndMetrics`, `ArtEvaluation/metrics.json`) y pruebas reales del build `Builds/WebXR-ArtEval/` en navegador Chromium de escritorio (`1280×800`, HTTP plano).
> - *Draw Calls (sin batching)*: submeshes activos + skybox.
> - *Draw Calls (instanciados)*: lotes estimados por `(Mesh, Material)` con `GPU Instancing` activo en todos los materiales del entorno.
> - *Memoria de texturas*: reportada por `Profiler.GetRuntimeMemorySizeLong()` sobre las texturas referenciadas por cada escena (con perfiles de importación WebGL activos).

| Código | Escenario | Triángulos (medido) | Objetos / Renderers | LODGroups | Materiales (Inst. / Cutout) | Draw Calls (Sin Batch / Inst.) | Texturas (Res. máx. WebGL) | Memoria Texturas (medida) | FPS Web Desktop (medido) | Estimación Quest 3 WebXR *(proyección)* |
| :-: | :--- | ---: | :---: | :---: | :---: | :---: | :---: | ---: | :---: | :--- |
| **A1** | Claro de bosque luminoso | `132,564` | `254 / 248` | `0` | `3` (`2` / `0`) | `249 / 27` | `2` (`2048×1024`) | `3.34 MB` | **60 FPS** (`16.7 ms`)* | **Muy alta holgura** (candidato sólido a 72–90 FPS; 0 cutout) |
| **A2** | Bosque entre colinas y vegetación | `218,482` | `631 / 261` | `100` | `20` (`19` / `0`) | `423 / 42` | `2` (`2048×1024`) | `2.06 MB` | *No muestreado** | **Alta holgura** (LODs en perímetro; 0 cutout) |
| **A3** | Jardín natural minimalista | **`60,220`** | `519 / 206` | **`153`** | `18` (`17` / `0`) | `466 / 40` | **`1`** (`2048×1024`) | **`2.00 MB`** | *No muestreado** | **Máxima holgura** (menor polycount + LOD0/1; 0 cutout) |
| **B1** | Bosque templado de mañana | `101,125` | `322 / 247` | `17` | `7` (`6` / `0`) | `248 / 21` | `6` (`2048×1024`) | `7.45 MB` | **60–61 FPS** (`16.5–16.6 ms`)* | **Muy alta holgura** (`21` batches, 0 cutout, follaje sólido) |
| **B2** | Claro con iluminación difusa | `99,685` | `230 / 224` | `0` | `9` (`8` / `0`) | `225 / 21` | `8` (`2048×1024`) | `8.68 MB` | *No muestreado** | **Muy alta holgura** (`21` batches, 0 cutout, baja sombra) |
| **B3** | Bosque cálido con profundidad | `87,136` | `412 / 219` | `44` | `8` (`7` / `0`) | `220 / 22` | `7` (`2048×1024`) | `7.73 MB` | *No muestreado** | **Muy alta holgura** (`22` batches, LODs otoño, 0 cutout) |
| **C1** | Bosque frondoso pictórico | `418,530` | `188 / 181` | `0` | `12` (`11` / `5`) | `252 / 44` | `12` (`2048×1024`) | `7.35 MB` | *No muestreado** | **Moderada** (418K tris + 5 materiales *alpha-cutout* doble cara) |
| **C2** | Claro natural cálido abundante | `368,541` | `173 / 167` | `0` | `18` (`17` / `11`) | `259 / 46` | `20` (`2048×1024`) | `12.69 MB` | **60 FPS** (`16.7 ms`)* | **Moderada / exigente** (11 materiales *alpha-cutout* + 20 texturas) |
| **C3** | Paisaje estilizado suave y profundo | `364,814` | `159 / 153` | `0` | `14` (`13` / `7`) | `227 / 33` | `17` (`2048×1024`) | `10.68 MB` | *No muestreado** | **Moderada** (365K tris + 7 cutout, menos draw calls que C1/C2) |
| **D1** | Mossy Forest (HDRI) | `372,637` | `253 / 166` | `20` | `16` (`15` / `7`) | `225 / 34` | `18` (`2048×1024`) | `12.46 MB` | *No muestreado** | **Moderada** (372K tris + 7 cutout + skybox HDRI 2K) |
| **D2** | Nature Reserve Forest (HDRI) | `314,977` | `169 / 162` | `0` | `15` (`14` / `8`) | `242 / 37` | `16` (`2048×1024`) | `12.02 MB` | **60 FPS** (`16.6 ms`)* | **Moderada** (315K tris + 8 cutout + HDRI 2K) |
| **D3** | Forest Slope (HDRI) | `290,312` | `239 / 160` | `18` | `13` (`12` / `6`) | `221 / 31` | `13` (`2048×1024`) | `9.79 MB` | *No muestreado** | **Moderada-Alta** (más liviano de familias C/D: 290K tris, 31 batches) |

*\* En navegador de escritorio los FPS están limitados por VSync del monitor a `60 Hz` (`16.6 ms`). Las mediciones directas en navegador validaron una variante representativa de cada familia (`A1`, `B1`, `C2`, `D2`), todas estables a `60 FPS` sin caídas ni errores de consola.*  
*\*\* Escenarios sin muestreo individual de FPS en navegador de escritorio, pero compilados, empaquetados e inspeccionados visualmente con sus métricas reales de Unity.*

### Tamaño real del build WebGL/WebXR de evaluación (`Builds/WebXR-ArtEval/`)
- **Total (13 escenas: Menú + 12 escenarios + 12 miniaturas + audio CC0 + 3 HDRI + 6 Soft Skies):** **`74.34 MB`** (`6` archivos, compresión desactivada para máxima compatibilidad HTTP/HTTPS sin encabezados especiales):
  - `Build/WebXR-ArtEval.wasm`: `42.17 MB`
  - `Build/WebXR-ArtEval.data`: **`31.71 MB`** *(nota: los assets importados curados pesaban `208 MB` en disco antes de compresión de Unity; el empaquetado final de los 12 escenarios completos ocupa solo `31.71 MB`, por lo que al seleccionar **1 solo escenario definitivo** para `docs/` el `.data` bajará a ~`13–18 MB`)*
  - `Build/WebXR-ArtEval.framework.js`: `0.43 MB`
  - `Build/WebXR-ArtEval.loader.js`: `0.03 MB`
  - `index.html` + `TemplateData/style.css`: `0.01 MB`
- **Errores de compilación:** `0` (`3` advertencias informativas preexistentes de IL2CPP en `TMPro`).
- **Memoria en tiempo de ejecución en visor:** No medida en Meta Quest 3 físico (en navegador de escritorio las texturas activas oscilan entre `2.00 MB` en `A3` y `12.69 MB` en `C2`, más heap WASM compartido).

---

## 4. Evaluación ponderada y ranking de los 12 escenarios

### Rúbrica aplicada (escala 1–10)
- **Rendimiento y estabilidad potencial en VR (`30 %`):** Basado en mediciones reales de triángulos, draw calls instanciados, LODs y presencia de *alpha-cutout* (más estimación técnica de fill-rate en Quest 3).
- **Adecuación visual para relajación (`25 %`):** *(Valoración artística subjetiva)* Armonía cromática, ausencia de deslumbre o distracciones, legibilidad de la esfera respiratoria y sensación de refugio/calma.
- **Calidad artística, naturalidad y coherencia (`20 %`):** *(Valoración artística subjetiva)* Coherencia entre árboles, terreno, cielo e iluminación, naturalidad orgánica y profundidad espacial.
- **Facilidad de mantenimiento y desarrollo (`15 %`):** Cantidad de materiales/texturas, ausencia de dependencias frágiles (rotaciones Z-up, múltiples packs mezclados, normal maps) y sencillez para que Jeremías itere en Unity.
- **Tamaño y eficiencia de recursos (`10 %`):** Tamaño real de los packs importados y memoria de texturas por escena.

### Tabla comparativa y ranking

| Pos. | Código | Escenario | Familia | Rend. VR (30%) | Relajación (25%) | Calidad Art. (20%) | Manten. (15%) | Tamaño/Efic. (10%) | **Puntaje Final** |
| :-: | :-: | :--- | :--- | :-: | :-: | :-: | :-: | :-: | :-: |
| **#1** | **B1** | Bosque templado de mañana | B. Hand-painted | 9.5 | 8.8 | 8.5 | 9.2 | 9.3 | **9.06** |
| **#2** | **A1** | Claro de bosque luminoso | A. Low-poly | 9.5 | 8.2 | 8.0 | 9.6 | 9.8 | **8.92** |
| **#3** | **A3** | Jardín natural minimalista | A. Low-poly | 9.8 | 8.3 | 7.6 | 9.0 | 9.8 | **8.87** |
| **#4** | **B3** | Bosque cálido con profundidad | B. Hand-painted | 9.3 | 8.3 | 8.1 | 8.5 | 9.1 | **8.67** |
| **#5** | **B2** | Claro con iluminación difusa | B. Hand-painted | 9.4 | 8.4 | 7.6 | 8.8 | 9.0 | **8.66** |
| **#6** | **C1** | Bosque frondoso pictórico | C. Pictórico | 6.9 | 9.3 | 9.4 | 8.4 | 8.2 | **8.35** |
| **#7** | **A2** | Bosque entre colinas y vegetación | A. Low-poly | 8.6 | 8.0 | 7.6 | 8.2 | 9.4 | **8.27** |
| **#8** | **D3** | Forest Slope (HDRI) | D. Híbrido | 7.6 | 9.0 | 8.9 | 8.0 | 7.3 | **8.24** |
| **#9** | **D2** | Nature Reserve Forest (HDRI) | D. Híbrido | 7.3 | 9.1 | 9.2 | 7.8 | 6.4 | **8.12** |
| **#10** | **C2** | Claro natural cálido abundante | C. Pictórico | 6.7 | 9.4 | 9.3 | 7.6 | 7.4 | **8.10** |
| **#11** | **C3** | Paisaje estilizado suave y profundo | C. Pictórico | 7.1 | 8.8 | 8.6 | 8.2 | 7.7 | **8.05** |
| **#12** | **D1** | Mossy Forest (HDRI) | D. Híbrido | 7.2 | 8.6 | 8.5 | 7.8 | 7.0 | **7.88** |

> **Lectura clave del ranking:** El peso de `55 %` combinado en criterios técnicos (`Rendimiento VR 30 % + Mantenimiento 15 % + Tamaño 10 %`) favorece con claridad a las familias **B** y **A** (geometría sólida cerrada, `0` materiales *alpha-cutout*, `60K–132K` triángulos). En contrapartida, si se ordena exclusivamente por **Adecuación para relajación + Calidad artística (`45 %`)**, lideran **`C1` (`9.35`)**, **`C2` (`9.35`)**, **`D2` (`9.15`)** y **`D3` (`8.95`)**.

---

## 5. Recomendación fundamentada de las tres mejores alternativas

Para la evaluación final en Meta Quest 3 junto con Jeremías, se recomiendan **tres finalistas complementarios** que representan los tres mejores puntos de equilibrio entre inmersión, rendimiento y mantenibilidad:

### 1. **B1 — Bosque templado de mañana** *(Recomendación principal equilibrada — #1 ponderado: `9.06`)*
- **Por qué destaca:** Combina la calidez orgánica de los árboles *hand-painted* de **Riclmbr** (abedules blancos, pinos, robles, arbustos, tronco caído y luz pintada en solo 3 atlas) con el presupuesto técnico de un kit ultra-liviano (`101,125` tris, solo **`21` draw calls instanciados**, **`0` materiales alpha-cutout** y `3.64 MB` en disco).
- **Valor para la investigación:** Transmite calma matinal luminosa y natural sin estética excesivamente "de juguete", evita completamente el *alpha overdraw* en WebXR/Quest 3 y deja máximo margen de GPU/CPU para futuros módulos (háptica bHaptics/OWO, telemetría fisiológica y audio binaural HRTF).

### 2. **C1 — Bosque frondoso pictórico** *(Recomendación de máxima inmersión artística — #1 en calidad artística: `9.4`, #6 ponderado: `8.35`)*
- **Por qué destaca:** Utilizando únicamente **Quaternius Stylized Nature MegaKit** (con `FBX (Unity)` dedicado y mapas normales en troncos), ofrece la estética más envolvente y terapéutica (bosque frondoso verde, sendero de piedra musgoso, helechos y nubes suaves) con una sola familia coherente de assets (`12` materiales, `7.35 MB` de texturas).
- **Condición técnica a verificar en Quest 3:** Con `418,530` triángulos y `5` materiales *alpha-cutout*, debe probarse directamente en Meta Quest 3 Browser. Si los FPS bajan de `72–90` en el visor, es sencillo optimizarlo reduciendo en ~`25–30 %` los árboles del anillo exterior o reemplazando las siluetas lejanas (`>30 m`) por árboles con LOD sin perder la calidad del primer plano. *(Si en el visor prefieren iluminación de atardecer en lugar de día, **C2** logra el mismo nivel artístico en clave cálida).*

### 3. **D3 — Forest Slope (HDRI)** *(Alternativa semirrealista más eficiente — #1 de Familia D: `8.24`)* — *y mención a **A1** (`8.92`) como respaldo ultra-liviano*
- **Por qué destaca `D3`:** Entre los tres híbridos fotográficos, **Forest Slope** logra el mejor compromiso entre realismo envolvente (`forest_slope_4k.exr` con luz matinal filtrada entre pinos altos y musgo, `29.45 MB` frente a los `87.66 MB` de `D2`) y carga 3D controlada (`290,312` tris, `31` draw calls, `9.79 MB` de texturas). *(En el visor, vale la pena compararlo directamente con **D2 — Nature Reserve Forest**, que obtuvo la mayor valoración visual dentro de la familia D por su claro luminoso con sendero).*
- **Respaldo de máxima simplicidad (`A1` — `#2` ponderado, `8.92`):** Si el equipo prioriza **cero complejidad de mantenimiento** y peso mínimo para descargas móviles rápidas (`3` materiales totales, `1` único atlas de `1024×1024`, `3.34 MB` de texturas, `0` cutout), **A1** (o **A3** si buscan minimalismo zen con `60K` tris y `153` LODs) es la base más robusta del conjunto.

---

## 6. Problemas técnicos detectados y resueltos durante la exploración

Durante el desarrollo iterativo (pilotos `A1/B1/C1/D1` → 12 escenarios → build WebXR → prueba real en navegador) se detectaron y resolvieron **seis problemas técnicos reales**:

1. **Bug de `URP/Simple Lit` con `GPU Instancing` en Unity `6000.7.1f1`:** Al usar `URP/Simple Lit` con `enableInstancing = true` sobre los 3 atlas de *Riclmbr* en `B1`, Unity enlazó la textura de `Atlas2` sobre objetos asignados a `Atlas1` y `Atlas3`. **Resolución:** Unificación sobre `URP/Lit` mate (`smoothness = 0.06`, `enableInstancing = true`), eliminando el problema al 100 %.
2. **Detección errónea de mapas normales por nombre de archivo:** Los albedos `Bark_NormalTree.png` y `Leaves_NormalTree_C.png` de *Quaternius Stylized MegaKit* contienen `"_Normal"` en el nombre y se importaron inicialmente como `NormalMap`. **Resolución:** Filtro estricto `EndsWith("_Normal.png")`.
3. **Pixelado de skyboxes HDRI en `TextureCube` para WebGL:** Al limitar `TextureCube` a `1024` en WebGL, cada cara del cubemap se degradaba a `256×256`. **Resolución:** Cambio a `Texture2D` equirectangular (`Skybox/Panoramic`) a `2048×1024` en WebGL / `4096×2048` en Android, multiplicando por 4–8× la nitidez percibida.
4. **Rotación Z-up y escala en centímetros de FBX de Blender (`Quaternius Ultimate Nature`, `Ultimate Stylized` y `DonutBoy`):** Sobrescribir `transform.rotation` anulaba el `-90° X` embebido en el prefab y el tope de normalización `12x` dejaba en miniatura los FBX en cm (`0.01x`). **Resolución:** Preservar `prefab.transform.localRotation` y normalizar altura contra `Bounds` reales (`0.02x–300x`).
5. **Code stripping de `SphereCollider` / `PhysicsModule` en WebGL:** `GameObject.CreatePrimitive(PrimitiveType.Sphere)` fallaba en runtime WebGL al intentar añadir `SphereCollider` eliminado por IL2CPP. **Resolución:** Malla esférica procedural pura (`CreateProceduralSphereMesh`) sin collider + `Assets/_ArtExploration/link.xml` preservando `UnityEngine.PhysicsModule` para `BoxCollider` y `Physics.Raycast` de los mandos WebXR.
6. **Detalle menor cosmético detectado en la prueba de navegador (pendiente menor):** En las tarjetas `A2` y `B3` del menú principal (`ArtEval_Menu`), el título de 3 líneas roza ligeramente la primera línea del subtítulo; no afecta la legibilidad del código, la miniatura ni el clic.

---

## 7. Listado de recursos utilizados por escenario y licencias

Todos los recursos importados en `Assets/_ArtExploration/ImportedAssets/` pertenecen exclusivamente a fuentes verificadas como **Verde — CC0 1.0 Universal** (compatibles con uso, modificación, build compilado y redistribución pública en GitHub; no se requiere atribución legal, aunque se registran autores para buenas prácticas científicas).

### Recursos compartidos por los 12 escenarios
| Recurso | Autor / Fuente | Licencia | Uso |
| :--- | :--- | :--- | :--- |
| `570492__nox_sound__ambiance_natural_forest_birds_wind_loop_stereo.wav` | Nox_Sound (`https://freesound.org/s/570492/`) | **CC0 1.0 (Verde)** | Audio ambiental base (viento y bosque) |
| `723913__magnesus__forest-birds-ambient-seamless-loop.wav` | Magnesus (`https://freesound.org/s/723913/`) | **CC0 1.0 (Verde)** | Capa espacializada de aves (`Force to Mono`) |
| `ArtEval_BreathingOrb.shader` y `ArtEval_ForestGround.shader` | Propios del proyecto (creados en esta rama) | Código del proyecto | Esfera respiratoria 0.1 Hz y terreno procedural |

### Recursos específicos por escenario
| Código | Packs 3D utilizados | Skybox utilizado | Licencias |
| :-: | :--- | :--- | :--- |
| **A1** | `KayKit Forest Nature Pack 1.0 FREE` (Kay Lousberg, `0.89 MB` curado) | `Soft Skies — day_clear` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **A2** | `Quaternius Ultimate Nature` (`0.85 MB`), `MistyTreeSampler` (`0.35 MB`), `Toolbench Low-poly Forest Kit 1.0` (`0.51 MB`) | `Soft Skies — day_cumulus` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **A3** | `Toolbench Low-poly Forest Kit 1.0` (`0.51 MB`), `Kenney Nature Kit` (`0.92 MB`) | `Soft Skies — dawn_pastel` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **B1** | `Riclmbr LowPolyTreesPack` (`3.64 MB`), `MistyBushSampler` LOD1/2 (`1.68 MB`), `KayKit` rocas/pasto (`0.89 MB`) | `Soft Skies — day_clear` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **B2** | `DonutBoy LowPolyTreesPack-2` consolidado (`1.65 MB`), `Riclmbr` sotobosque (`3.64 MB`), `KayKit` rocas/pasto | `Soft Skies — overcast_grey` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **B3** | `Riclmbr` otoño/cálido, `DonutBoy` Ginkgo, `MistyTreeSampler` paleta otoño, `KayKit` rocas/pasto | `Soft Skies — sunset_warm` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **C1** | `Quaternius Stylized Nature MegaKit [Standard]` (`15.35 MB` optimizado) | `Soft Skies — day_cumulus` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **C2** | `Quaternius Stylized Nature MegaKit` (`15.35 MB`), `Quaternius Ultimate Stylized Nature` (`16.99 MB` optimizado) | `Soft Skies — sunset_warm` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **C3** | `Quaternius Ultimate Stylized Nature` (`16.99 MB` optimizado) | `Soft Skies — dawn_pastel` (Sheetwise Studio) | 100 % **CC0 1.0 (Verde)** |
| **D1** | `Quaternius Stylized MegaKit`, `Quaternius Ultimate Stylized`, `MistyBushSampler` LOD1/2 | `Poly Haven — mossy_forest_4k.exr` (`29.56 MB` fuente → 2K WebGL) | 100 % **CC0 1.0 (Verde)** |
| **D2** | `Quaternius Stylized MegaKit`, `Quaternius Ultimate Stylized` | `Poly Haven — nature_reserve_forest_4k.exr` (`87.66 MB` fuente → 2K WebGL) | 100 % **CC0 1.0 (Verde)** |
| **D3** | `Quaternius Stylized MegaKit`, `Quaternius Ultimate Stylized`, `MistyBushSampler` LOD1/2 | `Poly Haven — forest_slope_4k.exr` (`29.45 MB` fuente → 2K WebGL) | 100 % **CC0 1.0 (Verde)** |

---

## 8. Instrucciones de ejecución y evaluación (Desktop y Meta Quest 3)

El build WebGL/WebXR independiente ya está generado en **`Builds/WebXR-ArtEval/`** (sin tocar `docs/`). También puede regenerarse en cualquier momento desde Unity con el menú **`Project > Build Art Exploration WebXR (Builds/WebXR-ArtEval)`**.

### A. Evaluación en escritorio (macOS / Windows — HTTP local)
1. Abrir una terminal en la raíz del proyecto Unity (`/Users/user01/Documents/Codex/vr-stress-reduction/vr-stress-reduction`):
   - **macOS:**
     ```bash
     python3 -m http.server 8000 --bind 127.0.0.1 --directory Builds/WebXR-ArtEval
     ```
   - **Windows (PowerShell):**
     ```powershell
     py -m http.server 8000 --bind 127.0.0.1 --directory Builds/WebXR-ArtEval
     ```
2. Abrir `http://127.0.0.1:8000/` en Chrome, Edge, Firefox o Safari.
3. **Controles en Desktop:**
   - **Clic en cualquiera de las 12 tarjetas** (`A1`–`D3`) para entrar en modo observación limpia.
   - **Arrastrar con el mouse** (o teclas `Q`/`E`/`↑`/`↓`) para mirar libremente 360° desde la posición sentada.
   - **`M` o `Esc`** (o clic en la píldora discreta inferior izquierda `Menú [M]`): abre/oculta el panel del evaluador con cambio rápido entre los 12 escenarios, toggles y lectura en vivo de `FPS / ms`.
   - **`←` / `→`**: escenario anterior / siguiente.
   - **`B`**: mostrar / ocultar la esfera respiratoria.
   - **`A`**: activar / silenciar el audio ambiental.
   - **`H`**: regresar al menú principal de 12 miniaturas.

### B. Evaluación inmersiva en Meta Quest 3 Browser (WebXR con HTTPS)

**WebXR (`navigator.xr`) exige un contexto seguro (`HTTPS` o `http://localhost`).** A continuación se ofrecen tres opciones sin tocar `docs/` ni GitHub Pages:

#### Opción 1 (Recomendada — Sin cables ni certificados): Túnel HTTPS rápido con Cloudflare
1. En una primera terminal, iniciar el servidor local (ver paso A arriba en puerto `8000`).
2. En una segunda terminal, abrir un túnel HTTPS efímero apuntando al servidor local:
   ```bash
   # Instalar una única vez en macOS: brew install cloudflared
   cloudflared tunnel --url http://127.0.0.1:8000
   ```
   *(Alternativa equivalente con ngrok: `ngrok http 8000`).*
3. Copiar la URL `https://xxxx.trycloudflare.com` que imprime la consola y abrirla directamente en **Meta Quest Browser** dentro del visor Meta Quest 3.
4. Al finalizar la sesión de prueba, detener ambos comandos con `Ctrl+C`.

#### Opción 2 (Sin internet — Cable USB-C + ADB): `http://localhost:8000` en Quest 3
Meta Quest Browser considera `http://localhost` como contexto seguro para WebXR:
1. Iniciar el servidor local en `127.0.0.1:8000` (paso A).
2. Conectar Meta Quest 3 por USB-C con Modo Desarrollador activo y ejecutar:
   ```bash
   adb reverse tcp:8000 tcp:8000
   ```
3. Abrir `http://localhost:8000/` en **Meta Quest Browser**.

#### Opción 3 (Red Wi-Fi local sin salida a internet): Servidor HTTPS local autofirmado
1. Generar un certificado local temporal (fuera del repositorio, p. ej. en `/tmp/`):
   ```bash
   openssl req -x509 -newkey rsa:2048 -keyout /tmp/key.pem -out /tmp/cert.pem -days 7 -nodes -subj "/CN=art-eval.local"
   ```
2. Servir `Builds/WebXR-ArtEval` por HTTPS en el puerto `8443`:
   ```bash
   python3 -c '
   import http.server, ssl, os
   os.chdir("Builds/WebXR-ArtEval")
   httpd = http.server.HTTPServer(("0.0.0.0", 8443), http.server.SimpleHTTPRequestHandler)
   ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
   ctx.load_cert_chain("/tmp/cert.pem", "/tmp/key.pem")
   httpd.socket = ctx.wrap_socket(httpd.socket, server_side=True)
   print("HTTPS listo en https://<IP-DE-TU-PC>:8443/")
   httpd.serve_forever()
   '
   ```
3. Abrir `https://<IP-LOCAL-DEL-PC>:8443/` en **Meta Quest Browser** y aceptar la advertencia de certificado local (*Avanzado → Continuar*).

### Controles dentro de Meta Quest 3 (WebXR)
1. Al cargar la página en Meta Quest Browser aparecerá el botón discreto **«Entrar en VR»** abajo a la derecha. Pulsarlo para ingresar en modo inmersivo sentado.
2. En el menú principal VR, apuntar con el láser de cualquiera de los dos mandos Touch Plus y presionar el **gatillo (`Trigger`)** o botón **`A`** sobre cualquier tarjeta (`A1`–`D3`).
3. Durante la observación la interfaz permanece oculta. Para abrir el menú discreto del evaluador sin salir de VR:
   - Presionar **`B`**, **`Grip`** o **`Thumbstick`** en cualquiera de los mandos, **o**
   - Mirar levemente hacia abajo (`-28°`) y pulsar la pequeña píldora discreta **`Menú`** con el gatillo.
4. Desde el menú discreto en VR se puede cambiar entre los 12 escenarios en vivo, activar/ocultar la esfera respiratoria, silenciar/activar el audio, ver los **FPS reales en Quest 3**, volver al menú principal o pulsar **«Salir de VR»** sin recargar la página.
