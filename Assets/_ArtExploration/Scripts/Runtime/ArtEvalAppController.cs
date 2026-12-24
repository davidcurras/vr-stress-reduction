using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WebXR;

namespace ArtExploration
{
    /// <summary>
    /// Controlador principal de la aplicación independiente de evaluación artística (12 escenarios).
    /// Mantiene un único XRRig sentado, una única esfera respiratoria, el mismo audio ambiental
    /// y conmutación aditiva de escenarios sin abandonar WebXR ni duplicar objetos.
    /// </summary>
    public class ArtEvalAppController : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void WebXRBridge_NotifyVRState(int isInVR);
#endif

        public static readonly Vector3 SeatedEyePosition = new Vector3(0f, 1.35f, 0f);
        public static readonly Vector3 BreathingOrbPosition = new Vector3(0f, 1.35f, 2.6f);

        [SerializeField] private ArtEvalScenarioCatalog catalog;

        private Camera _mainCamera;
        private Transform _xrRig;
        private Transform _cameraOffset;
        private ArtEvalDesktopLook _desktopLook;
        private ArtEvalBreathingOrb _breathingOrb;
        private AudioSource _ambientSource;
        private AudioSource _birdsSource;
        private WebXRController _leftController;
        private WebXRController _rightController;

        private Canvas _uiCanvas;
        private RectTransform _uiCanvasRect;
        private GameObject _mainMenuRoot;
        private GameObject _evalDrawerRoot;
        private GameObject _desktopHintPill;
        private GameObject _vrAnchorCanvasObj;

        private TextMeshProUGUI _evalHeaderLabel;
        private TextMeshProUGUI _evalMetricsLabel;
        private TextMeshProUGUI _orbToggleLabel;
        private TextMeshProUGUI _audioToggleLabel;
        private GameObject _exitVRButtonObj;
        private readonly Dictionary<string, Image> _drawerCardBackgrounds = new Dictionary<string, Image>();
        private readonly List<BoxCollider> _vrUiColliders = new List<BoxCollider>();

        private string _activeSceneName;
        private string _activeCode;
        private bool _isLoadingScene;
        private bool _isInVR;
        private bool _isMenuOpen = true;
        private bool _isEvalDrawerOpen;
        private bool _audioEnabled = true;

        private float _normalFov = 60f;
        private float _fpsSmooth = 60f;
        private float _lastMetricsUiUpdate;
        private float _lastVrToggleTime;
        private bool _prevLeftToggle;
        private bool _prevRightToggle;

        public void SetCatalogForEditor(ArtEvalScenarioCatalog cat)
        {
            catalog = cat;
        }

        private void Awake()
        {
            gameObject.name = "_ArtEvalApp";
            DontDestroyOnLoad(gameObject);
            EnsureEventSystem();
            BuildSharedRig();
            BuildSharedAudio();
            BuildSharedBreathingOrb();
            BuildEvaluatorUI();
        }

        private void OnEnable()
        {
            WebXRManager.OnXRChange += HandleXRChange;
            ApplyXRState(WebXRManager.Instance != null ? WebXRManager.Instance.XRState : WebXRState.NORMAL);
        }

        private void OnDisable()
        {
            WebXRManager.OnXRChange -= HandleXRChange;
        }

        private void Start()
        {
            ShowMainMenu();
        }

        private void Update()
        {
            float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            float instFps = 1f / dt;
            _fpsSmooth = Mathf.Lerp(_fpsSmooth, instFps, 0.08f);

            if (_isEvalDrawerOpen && _evalMetricsLabel != null && Time.unscaledTime - _lastMetricsUiUpdate > 0.25f)
            {
                _lastMetricsUiUpdate = Time.unscaledTime;
                float ms = 1000f / Mathf.Max(1f, _fpsSmooth);
                string mode = _isInVR ? "WebXR VR" : "Web Desktop";
                _evalMetricsLabel.text = $"{mode}  |  {_fpsSmooth:F0} FPS ({ms:F1} ms)  |  Audio: {(_audioEnabled ? "ON" : "OFF")}  |  Esfera: {(_breathingOrb.IsVisible ? "ON" : "OFF")}";
            }

            HandleDesktopShortcuts();
            HandleVRControllerShortcuts();
        }

        private void HandleDesktopShortcuts()
        {
            if (_isInVR) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (!string.IsNullOrEmpty(_activeCode))
            {
                if (kb.mKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                {
                    ToggleEvaluatorDrawer();
                }
                else if (kb.bKey.wasPressedThisFrame)
                {
                    ToggleBreathingOrb();
                }
                else if (kb.aKey.wasPressedThisFrame)
                {
                    ToggleAudio();
                }
                else if (kb.hKey.wasPressedThisFrame)
                {
                    ShowMainMenu();
                }
                else if (kb.rightArrowKey.wasPressedThisFrame)
                {
                    StepScenario(1);
                }
                else if (kb.leftArrowKey.wasPressedThisFrame)
                {
                    StepScenario(-1);
                }
            }
        }

        private void HandleVRControllerShortcuts()
        {
            if (!_isInVR || string.IsNullOrEmpty(_activeCode)) return;

            bool leftPressed = IsMenuButtonDown(_leftController);
            bool rightPressed = IsMenuButtonDown(_rightController);

            bool triggered = (leftPressed && !_prevLeftToggle) || (rightPressed && !_prevRightToggle);
            _prevLeftToggle = leftPressed;
            _prevRightToggle = rightPressed;

            if (triggered && Time.unscaledTime - _lastVrToggleTime > 0.35f)
            {
                _lastVrToggleTime = Time.unscaledTime;
                ToggleEvaluatorDrawer();
            }
        }

        private static bool IsMenuButtonDown(WebXRController controller)
        {
            if (controller == null) return false;
            return controller.GetButton(WebXRController.ButtonTypes.ButtonB) ||
                   controller.GetButton(WebXRController.ButtonTypes.Thumbstick) ||
                   controller.GetAxis(WebXRController.AxisTypes.Grip) > 0.75f;
        }

        private void HandleXRChange(WebXRState state, int viewsCount, Rect leftRect, Rect rightRect)
        {
            ApplyXRState(state);
        }

        private void ApplyXRState(WebXRState state)
        {
            _isInVR = state == WebXRState.VR;

            if (_desktopLook != null)
            {
                _desktopLook.SetLookEnabled(!_isInVR && !_isMenuOpen && !_isEvalDrawerOpen);
            }

            if (_mainCamera != null && !_isInVR)
            {
                _mainCamera.fieldOfView = _normalFov;
                _mainCamera.ResetProjectionMatrix();
                _mainCamera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            UpdateCanvasMode();
            UpdateOverlayVisibility();
            NotifyBrowserVRState(_isInVR);
        }

        private void UpdateCanvasMode()
        {
            if (_uiCanvas == null || _uiCanvasRect == null) return;

            if (_isInVR)
            {
                _uiCanvas.renderMode = RenderMode.WorldSpace;
                _uiCanvas.worldCamera = _mainCamera;
                _uiCanvasRect.sizeDelta = new Vector2(1280f, 760f);
                _uiCanvasRect.localScale = Vector3.one * 0.00175f;
                PositionWorldCanvasInFrontOfUser(2.15f, -0.05f);
            }
            else
            {
                _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _uiCanvas.worldCamera = null;
                _uiCanvasRect.localScale = Vector3.one;
                _uiCanvasRect.localRotation = Quaternion.identity;
            }

            for (int i = 0; i < _vrUiColliders.Count; i++)
            {
                if (_vrUiColliders[i] != null)
                {
                    _vrUiColliders[i].enabled = _isInVR;
                }
            }

            if (_exitVRButtonObj != null)
            {
                _exitVRButtonObj.SetActive(_isInVR);
            }
        }

        private void PositionWorldCanvasInFrontOfUser(float distance, float verticalOffset)
        {
            if (_uiCanvasRect == null || _mainCamera == null) return;
            Vector3 forward = _mainCamera.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 origin = _mainCamera.transform.position;
            _uiCanvasRect.position = origin + forward * distance + Vector3.up * verticalOffset;
            _uiCanvasRect.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        private void UpdateOverlayVisibility()
        {
            bool inScenario = !string.IsNullOrEmpty(_activeCode);
            if (_mainMenuRoot != null) _mainMenuRoot.SetActive(_isMenuOpen);
            if (_evalDrawerRoot != null) _evalDrawerRoot.SetActive(inScenario && !_isMenuOpen && _isEvalDrawerOpen);
            if (_desktopHintPill != null) _desktopHintPill.SetActive(inScenario && !_isInVR && !_isMenuOpen && !_isEvalDrawerOpen);
            if (_vrAnchorCanvasObj != null) _vrAnchorCanvasObj.SetActive(inScenario && _isInVR && !_isMenuOpen && !_isEvalDrawerOpen);

            if (_desktopLook != null)
            {
                _desktopLook.SetLookEnabled(inScenario && !_isInVR && !_isMenuOpen && !_isEvalDrawerOpen);
            }
        }

        public void SelectScenario(string code)
        {
            if (_isLoadingScene || catalog == null) return;
            ArtEvalScenarioInfo info = catalog.FindByCode(code);
            if (info == null)
            {
                Debug.LogWarning($"[ArtEvalApp] Escenario no encontrado: {code}");
                return;
            }
            StartCoroutine(LoadScenarioRoutine(info));
        }

        public void StepScenario(int delta)
        {
            if (_isLoadingScene || catalog == null || catalog.scenarios.Count == 0) return;
            int idx = catalog.IndexOfCode(_activeCode);
            if (idx < 0) idx = 0;
            int nextIdx = (idx + delta + catalog.scenarios.Count) % catalog.scenarios.Count;
            SelectScenario(catalog.scenarios[nextIdx].code);
        }

        private IEnumerator LoadScenarioRoutine(ArtEvalScenarioInfo info)
        {
            _isLoadingScene = true;

            if (!string.IsNullOrEmpty(_activeSceneName) && _activeSceneName != info.sceneName)
            {
                Scene prev = SceneManager.GetSceneByName(_activeSceneName);
                if (prev.IsValid() && prev.isLoaded)
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(prev);
                    while (unloadOp != null && !unloadOp.isDone) yield return null;
                }
            }

            Scene target = SceneManager.GetSceneByName(info.sceneName);
            if (!target.IsValid() || !target.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(info.sceneName, LoadSceneMode.Additive);
                while (loadOp != null && !loadOp.isDone) yield return null;
                target = SceneManager.GetSceneByName(info.sceneName);
            }

            if (target.IsValid() && target.isLoaded)
            {
                SceneManager.SetActiveScene(target);
                DynamicGI.UpdateEnvironment();
            }

            _activeSceneName = info.sceneName;
            _activeCode = info.code;
            _isMenuOpen = false;
            _isEvalDrawerOpen = false;

            if (_desktopLook != null)
            {
                _desktopLook.ResetOrientation();
            }

            if (_breathingOrb != null)
            {
                _breathingOrb.SetScenarioActive(true);
            }

            EnsureAudioPlayback();
            RefreshDrawerHighlight();
            UpdateOverlayVisibility();

            _isLoadingScene = false;
        }

        public void ShowMainMenu()
        {
            StartCoroutine(ReturnToMainMenuRoutine());
        }

        private IEnumerator ReturnToMainMenuRoutine()
        {
            if (_isLoadingScene) yield break;
            _isLoadingScene = true;

            if (!string.IsNullOrEmpty(_activeSceneName))
            {
                Scene prev = SceneManager.GetSceneByName(_activeSceneName);
                if (prev.IsValid() && prev.isLoaded)
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(prev);
                    while (unloadOp != null && !unloadOp.isDone) yield return null;
                }
            }

            Scene hub = SceneManager.GetSceneByName("ArtEval_Menu");
            if (hub.IsValid() && hub.isLoaded)
            {
                SceneManager.SetActiveScene(hub);
            }

            _activeSceneName = null;
            _activeCode = null;
            _isMenuOpen = true;
            _isEvalDrawerOpen = false;

            if (_breathingOrb != null)
            {
                _breathingOrb.SetScenarioActive(false);
            }

            if (_ambientSource != null && _ambientSource.isPlaying) _ambientSource.Pause();
            if (_birdsSource != null && _birdsSource.isPlaying) _birdsSource.Pause();

            if (_isInVR)
            {
                PositionWorldCanvasInFrontOfUser(2.15f, -0.05f);
            }

            UpdateOverlayVisibility();
            _isLoadingScene = false;
        }

        public void ToggleEvaluatorDrawer()
        {
            if (string.IsNullOrEmpty(_activeCode)) return;
            _isEvalDrawerOpen = !_isEvalDrawerOpen;
            if (_isEvalDrawerOpen && _isInVR)
            {
                PositionWorldCanvasInFrontOfUser(1.95f, -0.08f);
            }
            UpdateOverlayVisibility();
        }

        public void HideEvaluatorDrawer()
        {
            _isEvalDrawerOpen = false;
            UpdateOverlayVisibility();
        }

        public void ToggleBreathingOrb()
        {
            if (_breathingOrb == null) return;
            _breathingOrb.SetVisible(!_breathingOrb.IsVisible);
            RefreshControlLabels();
        }

        public void ToggleAudio()
        {
            _audioEnabled = !_audioEnabled;
            EnsureAudioPlayback();
            RefreshControlLabels();
        }

        public void RequestExitVR()
        {
            if (WebXRManager.Instance != null && WebXRManager.Instance.XRState == WebXRState.VR)
            {
                WebXRManager.Instance.ToggleVR();
            }
        }

        // JS SendMessage hooks para pruebas automatizadas
        public void SelectScenarioFromJS(string code) => SelectScenario(code);
        public void ToggleEvaluatorMenuFromJS(string _) => ToggleEvaluatorDrawer();
        public void ToggleBreathingOrbFromJS(string _) => ToggleBreathingOrb();
        public void ToggleAudioFromJS(string _) => ToggleAudio();
        public void ReturnToMainMenuFromJS(string _) => ShowMainMenu();

        private void EnsureAudioPlayback()
        {
            bool shouldPlay = _audioEnabled && !string.IsNullOrEmpty(_activeCode);
            if (_ambientSource != null && _ambientSource.clip != null)
            {
                if (shouldPlay && !_ambientSource.isPlaying) _ambientSource.Play();
                else if (!shouldPlay && _ambientSource.isPlaying) _ambientSource.Pause();
            }

            if (_birdsSource != null && _birdsSource.clip != null)
            {
                if (shouldPlay && !_birdsSource.isPlaying) _birdsSource.Play();
                else if (!shouldPlay && _birdsSource.isPlaying) _birdsSource.Pause();
            }
        }

        private void RefreshControlLabels()
        {
            if (_orbToggleLabel != null && _breathingOrb != null)
            {
                _orbToggleLabel.text = _breathingOrb.IsVisible ? "Esfera: Visible" : "Esfera: Oculta";
            }

            if (_audioToggleLabel != null)
            {
                _audioToggleLabel.text = _audioEnabled ? "Audio: Activo" : "Audio: Silencio";
            }
        }

        private void RefreshDrawerHighlight()
        {
            if (_evalHeaderLabel != null && catalog != null)
            {
                ArtEvalScenarioInfo info = catalog.FindByCode(_activeCode);
                if (info != null)
                {
                    _evalHeaderLabel.text = $"{info.code} — {info.displayName}  ({info.familyName})";
                }
            }

            foreach (var kv in _drawerCardBackgrounds)
            {
                bool active = kv.Key == _activeCode;
                kv.Value.color = active ? new Color(0.24f, 0.56f, 0.45f, 0.96f) : new Color(0.14f, 0.20f, 0.26f, 0.90f);
            }
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindAnyObjectByType<EventSystem>();
            if (existing != null) return;

            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(esGo);
        }

        private void BuildSharedRig()
        {
            var rigGo = new GameObject("ArtEval_XRRig");
            rigGo.transform.SetParent(transform, false);
            rigGo.transform.position = SeatedEyePosition;
            _xrRig = rigGo.transform;

            var offsetGo = new GameObject("Camera Offset");
            offsetGo.transform.SetParent(_xrRig, false);
            _cameraOffset = offsetGo.transform;

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_cameraOffset, false);

            _mainCamera = camGo.GetComponent<Camera>();
            _mainCamera.nearClipPlane = 0.08f;
            _mainCamera.farClipPlane = 260f;
            _mainCamera.fieldOfView = 60f;
            _mainCamera.clearFlags = CameraClearFlags.Skybox;
            _normalFov = _mainCamera.fieldOfView;

            _desktopLook = camGo.AddComponent<ArtEvalDesktopLook>();

            _leftController = CreateController(_cameraOffset, "WebXR_LeftController", WebXRControllerHand.LEFT);
            _rightController = CreateController(_cameraOffset, "WebXR_RightController", WebXRControllerHand.RIGHT);
        }

        private static WebXRController CreateController(Transform parent, string name, WebXRControllerHand hand)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ctrl = go.AddComponent<WebXRController>();
            ctrl.hand = hand;
            go.AddComponent<WebXRControllerPointer>();
            return ctrl;
        }

        private void BuildSharedAudio()
        {
            var ambGo = new GameObject("SharedAmbientAudio");
            ambGo.transform.SetParent(transform, false);
            _ambientSource = ambGo.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.playOnAwake = false;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.volume = 0.58f;
            if (catalog != null) _ambientSource.clip = catalog.ambientForestClip;

            var birdsGo = new GameObject("SharedSpatialBirdsAudio");
            birdsGo.transform.SetParent(transform, false);
            birdsGo.transform.position = new Vector3(4.5f, 3.8f, 6.0f);
            _birdsSource = birdsGo.AddComponent<AudioSource>();
            _birdsSource.loop = true;
            _birdsSource.playOnAwake = false;
            _birdsSource.spatialBlend = 0.85f;
            _birdsSource.minDistance = 2.0f;
            _birdsSource.maxDistance = 28.0f;
            _birdsSource.volume = 0.34f;
            if (catalog != null) _birdsSource.clip = catalog.spatialBirdsClip;
        }

        private void BuildSharedBreathingOrb()
        {
            var orb = new GameObject("SharedBreathingOrb", typeof(MeshFilter), typeof(MeshRenderer));
            orb.transform.SetParent(transform, false);
            orb.transform.position = BreathingOrbPosition;

            orb.GetComponent<MeshFilter>().sharedMesh = CreateProceduralSphereMesh(28, 18, 0.5f);

            Renderer rend = orb.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                if (catalog != null && catalog.breathingOrbMaterial != null)
                {
                    rend.sharedMaterial = catalog.breathingOrbMaterial;
                }
            }

            _breathingOrb = orb.AddComponent<ArtEvalBreathingOrb>();
            _breathingOrb.SetScenarioActive(false);
        }

        private static Mesh CreateProceduralSphereMesh(int lonSegments, int latSegments, float radius)
        {
            int vertCount = (lonSegments + 1) * (latSegments + 1);
            var vertices = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            int idx = 0;
            for (int lat = 0; lat <= latSegments; lat++)
            {
                float v = lat / (float)latSegments;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float u = lon / (float)lonSegments;
                    float theta = u * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Cos(theta) * sinPhi, cosPhi, Mathf.Sin(theta) * sinPhi);
                    normals[idx] = n;
                    vertices[idx] = n * radius;
                    uvs[idx] = new Vector2(u, 1f - v);
                    idx++;
                }
            }

            var tris = new int[lonSegments * latSegments * 6];
            int t = 0;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int a = lat * (lonSegments + 1) + lon;
                    int b = a + lonSegments + 1;
                    tris[t++] = a; tris[t++] = a + 1; tris[t++] = b;
                    tris[t++] = b; tris[t++] = a + 1; tris[t++] = b + 1;
                }
            }

            var mesh = new Mesh { name = "ProceduralBreathingOrbMesh" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildEvaluatorUI()
        {
            var canvasGo = new GameObject("ArtEval_UICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            _uiCanvas = canvasGo.GetComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiCanvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 760f);
            scaler.matchWidthOrHeight = 0f;

            _uiCanvasRect = canvasGo.GetComponent<RectTransform>();

            BuildMainMenuPanel(canvasGo.transform);
            BuildEvaluatorDrawer(canvasGo.transform);
            BuildDesktopHintPill(canvasGo.transform);
            BuildVRDiscreetAnchor();
            RefreshControlLabels();
        }

        private void BuildMainMenuPanel(Transform parent)
        {
            _mainMenuRoot = CreateUIObject("MainMenuPanel", parent);
            StretchFull(_mainMenuRoot.GetComponent<RectTransform>());
            Image bg = _mainMenuRoot.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.11f, 0.94f);

            var title = CreateText("Title", _mainMenuRoot.transform, "Evaluación Artística VR — Selección de Escenario (12 Alternativas)", 26, FontStyles.Bold, new Color(0.93f, 0.97f, 0.98f));
            RectTransform titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0.04f, 0.91f);
            titleRt.anchorMax = new Vector2(0.76f, 0.98f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            title.alignment = TextAlignmentOptions.MidlineLeft;

            var subtitle = CreateText("Subtitle", _mainMenuRoot.transform, "Misma cámara sentada, esfera respiratoria 0.1 Hz y audio ambiental CC0. En observación: [M] Menú · [B] Esfera · [A] Audio · Arrastrar para mirar", 14, FontStyles.Normal, new Color(0.68f, 0.78f, 0.83f));
            RectTransform subRt = subtitle.rectTransform;
            subRt.anchorMin = new Vector2(0.04f, 0.865f);
            subRt.anchorMax = new Vector2(0.96f, 0.91f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            subtitle.alignment = TextAlignmentOptions.MidlineLeft;

            // Grid 4 rows (families A..D) x 3 columns (variants 1..3)
            var gridObj = CreateUIObject("ScenarioGrid", _mainMenuRoot.transform);
            RectTransform gridRt = gridObj.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.04f, 0.04f);
            gridRt.anchorMax = new Vector2(0.96f, 0.855f);
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;

            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(360f, 140f);
            grid.spacing = new Vector2(16f, 12f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            if (catalog != null)
            {
                for (int i = 0; i < catalog.scenarios.Count; i++)
                {
                    ArtEvalScenarioInfo info = catalog.scenarios[i];
                    CreateScenarioCard(gridObj.transform, info);
                }
            }
        }

        private void CreateScenarioCard(Transform parent, ArtEvalScenarioInfo info)
        {
            GameObject card = CreateUIObject($"Card_{info.code}", parent);
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = new Color(0.11f, 0.16f, 0.21f, 0.95f);

            Button btn = card.AddComponent<Button>();
            btn.targetGraphic = cardBg;
            string codeCopy = info.code;
            btn.onClick.AddListener(() => SelectScenario(codeCopy));

            BoxCollider col = card.AddComponent<BoxCollider>();
            col.size = new Vector3(370f, 146f, 10f);
            col.enabled = false;
            _vrUiColliders.Add(col);

            // Thumbnail on left
            GameObject thumbObj = CreateUIObject("Thumb", card.transform);
            RectTransform thumbRt = thumbObj.GetComponent<RectTransform>();
            thumbRt.anchorMin = new Vector2(0.02f, 0.08f);
            thumbRt.anchorMax = new Vector2(0.49f, 0.92f);
            thumbRt.offsetMin = Vector2.zero;
            thumbRt.offsetMax = Vector2.zero;
            Image thumbImg = thumbObj.AddComponent<Image>();
            thumbImg.preserveAspect = true;
            if (info.thumbnail != null)
            {
                thumbImg.sprite = info.thumbnail;
                thumbImg.color = Color.white;
            }
            else
            {
                thumbImg.color = new Color(0.18f, 0.29f, 0.24f, 1f);
            }

            // Text info on right
            var codeTxt = CreateText("Code", card.transform, $"{info.code}  ·  {info.familyName}", 13, FontStyles.Bold, new Color(0.56f, 0.87f, 0.74f));
            RectTransform codeRt = codeTxt.rectTransform;
            codeRt.anchorMin = new Vector2(0.515f, 0.68f);
            codeRt.anchorMax = new Vector2(0.97f, 0.92f);
            codeRt.offsetMin = Vector2.zero;
            codeRt.offsetMax = Vector2.zero;
            codeTxt.alignment = TextAlignmentOptions.MidlineLeft;

            var nameTxt = CreateText("Name", card.transform, info.displayName, 16, FontStyles.Bold, Color.white);
            RectTransform nameRt = nameTxt.rectTransform;
            nameRt.anchorMin = new Vector2(0.515f, 0.34f);
            nameRt.anchorMax = new Vector2(0.97f, 0.70f);
            nameRt.offsetMin = Vector2.zero;
            nameRt.offsetMax = Vector2.zero;
            nameTxt.alignment = TextAlignmentOptions.TopLeft;
            nameTxt.textWrappingMode = TextWrappingModes.Normal;

            var descTxt = CreateText("Summary", card.transform, info.summary, 11.5f, FontStyles.Normal, new Color(0.74f, 0.82f, 0.86f));
            RectTransform descRt = descTxt.rectTransform;
            descRt.anchorMin = new Vector2(0.515f, 0.07f);
            descRt.anchorMax = new Vector2(0.97f, 0.36f);
            descRt.offsetMin = Vector2.zero;
            descRt.offsetMax = Vector2.zero;
            descTxt.alignment = TextAlignmentOptions.TopLeft;
            descTxt.textWrappingMode = TextWrappingModes.Normal;
        }

        private void BuildEvaluatorDrawer(Transform parent)
        {
            _evalDrawerRoot = CreateUIObject("EvaluatorDrawer", parent);
            RectTransform drawerRt = _evalDrawerRoot.GetComponent<RectTransform>();
            drawerRt.anchorMin = new Vector2(0.08f, 0.14f);
            drawerRt.anchorMax = new Vector2(0.92f, 0.86f);
            drawerRt.offsetMin = Vector2.zero;
            drawerRt.offsetMax = Vector2.zero;

            Image bg = _evalDrawerRoot.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.10f, 0.13f, 0.92f);

            _evalHeaderLabel = CreateText("Header", _evalDrawerRoot.transform, "Escenario activo", 22, FontStyles.Bold, Color.white);
            RectTransform hRt = _evalHeaderLabel.rectTransform;
            hRt.anchorMin = new Vector2(0.04f, 0.84f);
            hRt.anchorMax = new Vector2(0.96f, 0.95f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            _evalHeaderLabel.alignment = TextAlignmentOptions.MidlineLeft;

            _evalMetricsLabel = CreateText("Metrics", _evalDrawerRoot.transform, "", 14, FontStyles.Normal, new Color(0.66f, 0.84f, 0.78f));
            RectTransform mRt = _evalMetricsLabel.rectTransform;
            mRt.anchorMin = new Vector2(0.04f, 0.76f);
            mRt.anchorMax = new Vector2(0.96f, 0.84f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;
            _evalMetricsLabel.alignment = TextAlignmentOptions.MidlineLeft;

            // Quick switch 12 buttons (4x3 compact grid)
            GameObject switchGrid = CreateUIObject("QuickSwitchGrid", _evalDrawerRoot.transform);
            RectTransform sgRt = switchGrid.GetComponent<RectTransform>();
            sgRt.anchorMin = new Vector2(0.04f, 0.30f);
            sgRt.anchorMax = new Vector2(0.96f, 0.73f);
            sgRt.offsetMin = Vector2.zero;
            sgRt.offsetMax = Vector2.zero;

            GridLayoutGroup gl = switchGrid.AddComponent<GridLayoutGroup>();
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 6;
            gl.cellSize = new Vector2(132f, 86f);
            gl.spacing = new Vector2(10f, 10f);
            gl.childAlignment = TextAnchor.MiddleCenter;

            if (catalog != null)
            {
                for (int i = 0; i < catalog.scenarios.Count; i++)
                {
                    ArtEvalScenarioInfo info = catalog.scenarios[i];
                    string codeCopy = info.code;
                    Button b = CreateButton($"Btn_{info.code}", switchGrid.transform, $"{info.code}\n<size=11>{ShortLabel(info.displayName)}</size>", 16, new Vector2(132f, 86f), () => SelectScenario(codeCopy), out Image bImg, out _);
                    _drawerCardBackgrounds[info.code] = bImg;
                }
            }

            // Bottom action controls row
            GameObject actions = CreateUIObject("ActionRow", _evalDrawerRoot.transform);
            RectTransform aRt = actions.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0.04f, 0.06f);
            aRt.anchorMax = new Vector2(0.96f, 0.25f);
            aRt.offsetMin = Vector2.zero;
            aRt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hl = actions.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10f;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = false;
            hl.childControlHeight = false;

            CreateButton("BtnPrev", actions.transform, "< Anterior", 15, new Vector2(118f, 52f), () => StepScenario(-1), out _, out _);
            CreateButton("BtnNext", actions.transform, "Siguiente >", 15, new Vector2(118f, 52f), () => StepScenario(1), out _, out _);
            CreateButton("BtnOrb", actions.transform, "Esfera: Visible", 15, new Vector2(142f, 52f), ToggleBreathingOrb, out _, out _orbToggleLabel);
            CreateButton("BtnAudio", actions.transform, "Audio: Activo", 15, new Vector2(136f, 52f), ToggleAudio, out _, out _audioToggleLabel);
            CreateButton("BtnHome", actions.transform, "Menú Principal", 15, new Vector2(140f, 52f), ShowMainMenu, out _, out _);
            Button exitBtn = CreateButton("BtnExitVR", actions.transform, "Salir de VR", 15, new Vector2(118f, 52f), RequestExitVR, out Image exitImg, out _);
            exitImg.color = new Color(0.45f, 0.16f, 0.18f, 0.94f);
            _exitVRButtonObj = exitBtn.gameObject;
            CreateButton("BtnClose", actions.transform, "Ocultar", 15, new Vector2(104f, 52f), HideEvaluatorDrawer, out Image closeImg, out _);
            closeImg.color = new Color(0.18f, 0.34f, 0.28f, 0.94f);

            _evalDrawerRoot.SetActive(false);
        }

        private void BuildDesktopHintPill(Transform parent)
        {
            Button btn = CreateButton("DesktopHintPill", parent, "Menú [M]", 14, new Vector2(112f, 36f), ToggleEvaluatorDrawer, out Image img, out _);
            img.color = new Color(0.08f, 0.13f, 0.17f, 0.48f);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(18f, 18f);
            _desktopHintPill = btn.gameObject;
            _desktopHintPill.SetActive(false);
        }

        private void BuildVRDiscreetAnchor()
        {
            // Pequeño botón discreto en la zona inferior del campo visual (-28° bajo el horizonte)
            // para abrir el menú dentro de VR con el gatillo si el evaluador no usa el botón B/Grip.
            _vrAnchorCanvasObj = new GameObject("VR_DiscreetMenuAnchor", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _vrAnchorCanvasObj.transform.SetParent(_xrRig, false);

            Canvas c = _vrAnchorCanvasObj.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.worldCamera = _mainCamera;

            RectTransform rt = _vrAnchorCanvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 54f);
            rt.localScale = Vector3.one * 0.0014f;
            rt.localPosition = new Vector3(0f, -0.78f, 1.55f);
            rt.localRotation = Quaternion.Euler(26f, 0f, 0f);

            Button btn = CreateButton("VRAnchorBtn", _vrAnchorCanvasObj.transform, "Menú", 22, new Vector2(180f, 54f), ToggleEvaluatorDrawer, out Image img, out _);
            img.color = new Color(0.08f, 0.13f, 0.17f, 0.55f);
            StretchFull(btn.GetComponent<RectTransform>());
            _vrAnchorCanvasObj.SetActive(false);
        }

        private Button CreateButton(string name, Transform parent, string label, float fontSize, Vector2 size, UnityEngine.Events.UnityAction onClick, out Image bgImage, out TextMeshProUGUI textComponent)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            bgImage = go.AddComponent<Image>();
            bgImage.color = new Color(0.15f, 0.22f, 0.28f, 0.92f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImage;
            btn.onClick.AddListener(onClick);

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 10f);
            col.enabled = false;
            _vrUiColliders.Add(col);

            textComponent = CreateText("Label", go.transform, label, fontSize, FontStyles.Normal, Color.white);
            StretchFull(textComponent.rectTransform);
            textComponent.alignment = TextAlignmentOptions.Center;
            textComponent.textWrappingMode = TextWrappingModes.Normal;
            return btn;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            return tmp;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static string ShortLabel(string full)
        {
            if (string.IsNullOrEmpty(full) || full.Length <= 18) return full;
            return full.Substring(0, 17) + "…";
        }

        private static void NotifyBrowserVRState(bool isInVR)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebXRBridge_NotifyVRState(isInVR ? 1 : 0);
#endif
        }
    }
}
