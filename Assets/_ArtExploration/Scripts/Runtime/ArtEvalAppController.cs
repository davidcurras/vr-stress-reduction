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
    /// Main controller for Serena's Web Desktop and WebXR scenario experience.
    /// Keeps a single seated XR rig, a single translucent breathing sphere (0.1 Hz),
    /// shared ambient audio, and seamless additive switching across the 6 selected environments
    /// without dropping the WebXR session or duplicating cameras and listeners.
    /// </summary>
    public class ArtEvalAppController : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void WebXRBridge_NotifyVRState(int isInVR);
#endif

        public static readonly Vector3 SeatedEyePosition = new Vector3(0f, 1.35f, 0f);
        public static readonly Vector3 BreathingOrbPosition = new Vector3(0f, 1.35f, 2.6f);

        private static readonly Color PaletteBackdrop = new Color(0.08f, 0.13f, 0.11f, 0.92f);
        private static readonly Color PaletteCard = new Color(0.12f, 0.19f, 0.16f, 0.94f);
        private static readonly Color PaletteButton = new Color(0.16f, 0.25f, 0.21f, 0.94f);
        private static readonly Color PaletteAccent = new Color(0.27f, 0.48f, 0.39f, 0.96f);
        private static readonly Color PaletteBadge = new Color(0.24f, 0.42f, 0.34f, 0.95f);
        private static readonly Color PaletteExitVR = new Color(0.45f, 0.23f, 0.22f, 0.94f);
        private static readonly Color PaletteTitle = new Color(0.95f, 0.97f, 0.94f, 1f);
        private static readonly Color PaletteSubtitle = new Color(0.73f, 0.83f, 0.77f, 1f);
        private static readonly Color PaletteCategory = new Color(0.64f, 0.82f, 0.72f, 1f);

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
        private GameObject _scenarioMenuRoot;
        private GameObject _desktopMenuPill;
        private GameObject _vrMenuAnchorObj;

        private TextMeshProUGUI _scenarioHeaderLabel;
        private TextMeshProUGUI _orbToggleLabel;
        private TextMeshProUGUI _audioToggleLabel;
        private GameObject _exitVRButtonObj;
        private readonly Dictionary<string, Image> _quickSwitchBackgrounds = new Dictionary<string, Image>();
        private readonly List<BoxCollider> _vrUiColliders = new List<BoxCollider>();

        private string _activeSceneName;
        private string _activeCode;
        private bool _isLoadingScene;
        private bool _isInVR;
        private bool _isMainMenuOpen = true;
        private bool _isScenarioMenuOpen;
        private bool _audioEnabled = true;

        private float _normalFov = 60f;
        private float _lastVrToggleTime;
        private bool _prevLeftToggle;
        private bool _prevRightToggle;

        public void SetCatalogForEditor(ArtEvalScenarioCatalog targetCatalog)
        {
            catalog = targetCatalog;
        }

        private void Awake()
        {
            gameObject.name = "_SerenaApp";
            DontDestroyOnLoad(gameObject);
            EnsureEventSystem();
            BuildSharedRig();
            BuildSharedAudio();
            BuildSharedBreathingOrb();
            BuildUserInterface();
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
            HandleDesktopShortcuts();
            HandleVRControllerShortcuts();
        }

        private void HandleDesktopShortcuts()
        {
            if (_isInVR) return;
            Keyboard kb = Keyboard.current;
            if (kb == null || string.IsNullOrEmpty(_activeCode)) return;

            if (kb.mKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
            {
                ToggleScenarioMenu();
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
                ToggleScenarioMenu();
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
                _desktopLook.SetLookEnabled(!_isInVR && !_isMainMenuOpen && !_isScenarioMenuOpen);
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
                PositionWorldCanvasInFrontOfUser(2.15f, -0.04f);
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
            if (_mainMenuRoot != null) _mainMenuRoot.SetActive(_isMainMenuOpen);
            if (_scenarioMenuRoot != null) _scenarioMenuRoot.SetActive(inScenario && !_isMainMenuOpen && _isScenarioMenuOpen);
            if (_desktopMenuPill != null) _desktopMenuPill.SetActive(inScenario && !_isInVR && !_isMainMenuOpen && !_isScenarioMenuOpen);
            if (_vrMenuAnchorObj != null) _vrMenuAnchorObj.SetActive(inScenario && _isInVR && !_isMainMenuOpen && !_isScenarioMenuOpen);

            if (_desktopLook != null)
            {
                _desktopLook.SetLookEnabled(inScenario && !_isInVR && !_isMainMenuOpen && !_isScenarioMenuOpen);
            }
        }

        public void SelectScenario(string code)
        {
            if (_isLoadingScene || catalog == null) return;
            ArtEvalScenarioInfo info = catalog.FindByCode(code);
            if (info == null)
            {
                Debug.LogWarning($"[Serena] Scenario not found: {code}");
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
                Scene previousScene = SceneManager.GetSceneByName(_activeSceneName);
                if (previousScene.IsValid() && previousScene.isLoaded)
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(previousScene);
                    while (unloadOp != null && !unloadOp.isDone) yield return null;
                }
            }

            Scene targetScene = SceneManager.GetSceneByName(info.sceneName);
            if (!targetScene.IsValid() || !targetScene.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(info.sceneName, LoadSceneMode.Additive);
                while (loadOp != null && !loadOp.isDone) yield return null;
                targetScene = SceneManager.GetSceneByName(info.sceneName);
            }

            if (targetScene.IsValid() && targetScene.isLoaded)
            {
                SceneManager.SetActiveScene(targetScene);
                DynamicGI.UpdateEnvironment();
            }

            _activeSceneName = info.sceneName;
            _activeCode = info.code;
            _isMainMenuOpen = false;
            _isScenarioMenuOpen = false;

            if (_desktopLook != null)
            {
                _desktopLook.ResetOrientation();
            }

            if (_breathingOrb != null)
            {
                _breathingOrb.SetScenarioActive(true);
            }

            EnsureAudioPlayback();
            RefreshScenarioMenuHighlight();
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
                Scene previousScene = SceneManager.GetSceneByName(_activeSceneName);
                if (previousScene.IsValid() && previousScene.isLoaded)
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(previousScene);
                    while (unloadOp != null && !unloadOp.isDone) yield return null;
                }
            }

            Scene menuScene = SceneManager.GetSceneByName("ArtEval_Menu");
            if (menuScene.IsValid() && menuScene.isLoaded)
            {
                SceneManager.SetActiveScene(menuScene);
            }

            _activeSceneName = null;
            _activeCode = null;
            _isMainMenuOpen = true;
            _isScenarioMenuOpen = false;

            if (_breathingOrb != null)
            {
                _breathingOrb.SetScenarioActive(false);
            }

            if (_ambientSource != null && _ambientSource.isPlaying) _ambientSource.Pause();
            if (_birdsSource != null && _birdsSource.isPlaying) _birdsSource.Pause();

            if (_isInVR)
            {
                PositionWorldCanvasInFrontOfUser(2.15f, -0.04f);
            }

            UpdateOverlayVisibility();
            _isLoadingScene = false;
        }

        public void ToggleScenarioMenu()
        {
            if (string.IsNullOrEmpty(_activeCode)) return;
            _isScenarioMenuOpen = !_isScenarioMenuOpen;
            if (_isScenarioMenuOpen && _isInVR)
            {
                PositionWorldCanvasInFrontOfUser(1.95f, -0.06f);
            }
            UpdateOverlayVisibility();
        }

        public void HideScenarioMenu()
        {
            _isScenarioMenuOpen = false;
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

        private void RefreshScenarioMenuHighlight()
        {
            if (_scenarioHeaderLabel != null && catalog != null)
            {
                ArtEvalScenarioInfo info = catalog.FindByCode(_activeCode);
                if (info != null)
                {
                    _scenarioHeaderLabel.text = $"{info.code}  ·  {info.displayName}";
                }
            }

            foreach (var pair in _quickSwitchBackgrounds)
            {
                bool isActive = pair.Key == _activeCode;
                pair.Value.color = isActive ? PaletteAccent : PaletteButton;
            }
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindAnyObjectByType<EventSystem>();
            if (existing != null) return;

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(eventSystemObject);
        }

        private void BuildSharedRig()
        {
            var rigObject = new GameObject("Serena_XRRig");
            rigObject.transform.SetParent(transform, false);
            rigObject.transform.position = SeatedEyePosition;
            _xrRig = rigObject.transform;

            var offsetObject = new GameObject("Camera Offset");
            offsetObject.transform.SetParent(_xrRig, false);
            _cameraOffset = offsetObject.transform;

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(_cameraOffset, false);

            _mainCamera = cameraObject.GetComponent<Camera>();
            _mainCamera.nearClipPlane = 0.08f;
            _mainCamera.farClipPlane = 260f;
            _mainCamera.fieldOfView = 60f;
            _mainCamera.clearFlags = CameraClearFlags.Skybox;
            _normalFov = _mainCamera.fieldOfView;

            _desktopLook = cameraObject.AddComponent<ArtEvalDesktopLook>();

            _leftController = CreateController(_cameraOffset, "WebXR_LeftController", WebXRControllerHand.LEFT);
            _rightController = CreateController(_cameraOffset, "WebXR_RightController", WebXRControllerHand.RIGHT);
        }

        private static WebXRController CreateController(Transform parent, string objectName, WebXRControllerHand hand)
        {
            var controllerObject = new GameObject(objectName);
            controllerObject.transform.SetParent(parent, false);
            var controller = controllerObject.AddComponent<WebXRController>();
            controller.hand = hand;
            controllerObject.AddComponent<WebXRControllerPointer>();
            return controller;
        }

        private void BuildSharedAudio()
        {
            var ambientObject = new GameObject("SharedAmbientAudio");
            ambientObject.transform.SetParent(transform, false);
            _ambientSource = ambientObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.playOnAwake = false;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.volume = 0.58f;
            if (catalog != null) _ambientSource.clip = catalog.ambientForestClip;

            var birdsObject = new GameObject("SharedSpatialBirdsAudio");
            birdsObject.transform.SetParent(transform, false);
            birdsObject.transform.position = new Vector3(4.5f, 3.8f, 6.0f);
            _birdsSource = birdsObject.AddComponent<AudioSource>();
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
            var orbObject = new GameObject("SharedBreathingOrb", typeof(MeshFilter), typeof(MeshRenderer));
            orbObject.transform.SetParent(transform, false);
            orbObject.transform.position = BreathingOrbPosition;

            orbObject.GetComponent<MeshFilter>().sharedMesh = CreateProceduralSphereMesh(28, 18, 0.5f);

            Renderer orbRenderer = orbObject.GetComponent<Renderer>();
            if (orbRenderer != null)
            {
                orbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                orbRenderer.receiveShadows = false;
                if (catalog != null && catalog.breathingOrbMaterial != null)
                {
                    orbRenderer.sharedMaterial = catalog.breathingOrbMaterial;
                }
            }

            _breathingOrb = orbObject.AddComponent<ArtEvalBreathingOrb>();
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
                    var normal = new Vector3(Mathf.Cos(theta) * sinPhi, cosPhi, Mathf.Sin(theta) * sinPhi);
                    normals[idx] = normal;
                    vertices[idx] = normal * radius;
                    uvs[idx] = new Vector2(u, 1f - v);
                    idx++;
                }
            }

            var triangles = new int[lonSegments * latSegments * 6];
            int t = 0;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int a = lat * (lonSegments + 1) + lon;
                    int b = a + lonSegments + 1;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }
            }

            var mesh = new Mesh { name = "ProceduralBreathingOrbMesh" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildUserInterface()
        {
            var canvasObject = new GameObject("Serena_UICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            _uiCanvas = canvasObject.GetComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiCanvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 760f);
            scaler.matchWidthOrHeight = 0f;

            _uiCanvasRect = canvasObject.GetComponent<RectTransform>();

            BuildMainMenuPanel(canvasObject.transform);
            BuildScenarioMenuPanel(canvasObject.transform);
            BuildDesktopMenuPill(canvasObject.transform);
            BuildVRDiscreetMenuAnchor();
            RefreshControlLabels();
        }

        private void BuildMainMenuPanel(Transform parent)
        {
            _mainMenuRoot = CreateUIObject("MainMenuPanel", parent);
            StretchFull(_mainMenuRoot.GetComponent<RectTransform>());
            Image backdrop = _mainMenuRoot.AddComponent<Image>();
            backdrop.color = PaletteBackdrop;

            // Serena header
            TextMeshProUGUI brandTitle = CreateText("BrandTitle", _mainMenuRoot.transform, "Serena", 36, FontStyles.Bold, PaletteTitle);
            SetAnchors(brandTitle.rectTransform, new Vector2(0.05f, 0.89f), new Vector2(0.50f, 0.97f));
            brandTitle.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI brandSubtitle = CreateText("BrandSubtitle", _mainMenuRoot.transform, "Experiencia de relajación inmersiva", 17, FontStyles.Normal, PaletteSubtitle);
            SetAnchors(brandSubtitle.rectTransform, new Vector2(0.05f, 0.845f), new Vector2(0.65f, 0.895f));
            brandSubtitle.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI promptText = CreateText("PromptHint", _mainMenuRoot.transform, "Elige un entorno natural para comenzar", 14.5f, FontStyles.Normal, PaletteCategory);
            SetAnchors(promptText.rectTransform, new Vector2(0.58f, 0.86f), new Vector2(0.95f, 0.94f));
            promptText.alignment = TextAlignmentOptions.MidlineRight;

            // Category 1: Bosques naturales estilizados (C1, C2, C3)
            BuildCategorySection(
                _mainMenuRoot.transform,
                "SectionStylized",
                "Bosques naturales estilizados",
                "C",
                new Vector2(0.05f, 0.455f),
                new Vector2(0.95f, 0.825f));

            // Category 2: Paisajes low-poly (A1, A2, A3)
            BuildCategorySection(
                _mainMenuRoot.transform,
                "SectionLowPoly",
                "Paisajes low-poly",
                "A",
                new Vector2(0.05f, 0.055f),
                new Vector2(0.95f, 0.425f));
        }

        private void BuildCategorySection(Transform parent, string sectionName, string sectionTitle, string familyKey, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject section = CreateUIObject(sectionName, parent);
            SetAnchors(section.GetComponent<RectTransform>(), anchorMin, anchorMax);

            TextMeshProUGUI header = CreateText("CategoryHeader", section.transform, sectionTitle, 17, FontStyles.Bold, PaletteCategory);
            SetAnchors(header.rectTransform, new Vector2(0f, 0.84f), new Vector2(1f, 1f));
            header.alignment = TextAlignmentOptions.MidlineLeft;

            GameObject row = CreateUIObject("CardsRow", section.transform);
            SetAnchors(row.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0.82f));

            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            if (catalog == null) return;
            for (int i = 0; i < catalog.scenarios.Count; i++)
            {
                ArtEvalScenarioInfo info = catalog.scenarios[i];
                if (info.family == familyKey)
                {
                    CreateScenarioCard(row.transform, info);
                }
            }
        }

        private void CreateScenarioCard(Transform parent, ArtEvalScenarioInfo info)
        {
            const float cardWidth = 368f;
            const float cardHeight = 226f;

            GameObject card = CreateUIObject($"Card_{info.code}", parent);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.sizeDelta = new Vector2(cardWidth, cardHeight);

            Image cardBg = card.AddComponent<Image>();
            cardBg.color = PaletteCard;

            Button button = card.AddComponent<Button>();
            button.targetGraphic = cardBg;
            string codeCopy = info.code;
            button.onClick.AddListener(() => SelectScenario(codeCopy));

            BoxCollider collider = card.AddComponent<BoxCollider>();
            collider.size = new Vector3(cardWidth, cardHeight, 10f);
            collider.enabled = false;
            _vrUiColliders.Add(collider);

            // Top thumbnail preview
            GameObject thumbObject = CreateUIObject("Thumbnail", card.transform);
            SetAnchors(thumbObject.GetComponent<RectTransform>(), new Vector2(0.03f, 0.27f), new Vector2(0.97f, 0.955f));
            Image thumbImage = thumbObject.AddComponent<Image>();
            thumbImage.preserveAspect = false;
            if (info.thumbnail != null)
            {
                thumbImage.sprite = info.thumbnail;
                thumbImage.color = Color.white;
            }
            else
            {
                thumbImage.color = new Color(0.20f, 0.32f, 0.27f, 1f);
            }

            // Bottom bar with scenario badge + Spanish name
            GameObject badgeObject = CreateUIObject("CodeBadge", card.transform);
            SetAnchors(badgeObject.GetComponent<RectTransform>(), new Vector2(0.035f, 0.065f), new Vector2(0.185f, 0.215f));
            Image badgeBg = badgeObject.AddComponent<Image>();
            badgeBg.color = PaletteBadge;

            TextMeshProUGUI badgeText = CreateText("CodeLabel", badgeObject.transform, info.code, 15, FontStyles.Bold, PaletteTitle);
            StretchFull(badgeText.rectTransform);
            badgeText.alignment = TextAlignmentOptions.Center;

            TextMeshProUGUI nameText = CreateText("ScenarioName", card.transform, info.displayName, 16.5f, FontStyles.Bold, PaletteTitle);
            SetAnchors(nameText.rectTransform, new Vector2(0.215f, 0.04f), new Vector2(0.965f, 0.24f));
            nameText.alignment = TextAlignmentOptions.MidlineLeft;
            nameText.textWrappingMode = TextWrappingModes.Normal;
        }

        private void BuildScenarioMenuPanel(Transform parent)
        {
            _scenarioMenuRoot = CreateUIObject("ScenarioMenuPanel", parent);
            SetAnchors(_scenarioMenuRoot.GetComponent<RectTransform>(), new Vector2(0.11f, 0.20f), new Vector2(0.89f, 0.80f));

            Image bg = _scenarioMenuRoot.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.13f, 0.11f, 0.93f);

            TextMeshProUGUI brandMini = CreateText("BrandMini", _scenarioMenuRoot.transform, "Serena", 15, FontStyles.Bold, PaletteCategory);
            SetAnchors(brandMini.rectTransform, new Vector2(0.045f, 0.87f), new Vector2(0.40f, 0.95f));
            brandMini.alignment = TextAlignmentOptions.MidlineLeft;

            _scenarioHeaderLabel = CreateText("ActiveScenarioHeader", _scenarioMenuRoot.transform, "Entorno actual", 23, FontStyles.Bold, PaletteTitle);
            SetAnchors(_scenarioHeaderLabel.rectTransform, new Vector2(0.045f, 0.75f), new Vector2(0.955f, 0.87f));
            _scenarioHeaderLabel.alignment = TextAlignmentOptions.MidlineLeft;

            // Quick switch buttons for all 6 scenarios (2 rows of 3)
            GameObject switchGrid = CreateUIObject("ScenarioSwitchGrid", _scenarioMenuRoot.transform);
            SetAnchors(switchGrid.GetComponent<RectTransform>(), new Vector2(0.045f, 0.29f), new Vector2(0.955f, 0.72f));

            GridLayoutGroup grid = switchGrid.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(286f, 82f);
            grid.spacing = new Vector2(14f, 12f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            if (catalog != null)
            {
                for (int i = 0; i < catalog.scenarios.Count; i++)
                {
                    ArtEvalScenarioInfo info = catalog.scenarios[i];
                    string codeCopy = info.code;
                    string label = $"<b>{info.code}</b>  ·  {info.displayName}";
                    CreateButton($"Switch_{info.code}", switchGrid.transform, label, 15, new Vector2(286f, 82f), () => SelectScenario(codeCopy), out Image btnImage, out _);
                    _quickSwitchBackgrounds[info.code] = btnImage;
                }
            }

            // Bottom controls row
            GameObject actions = CreateUIObject("ControlsRow", _scenarioMenuRoot.transform);
            SetAnchors(actions.GetComponent<RectTransform>(), new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.24f));

            HorizontalLayoutGroup rowLayout = actions.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = false;

            CreateButton("BtnPrevious", actions.transform, "Anterior", 14.5f, new Vector2(102f, 50f), () => StepScenario(-1), out _, out _);
            CreateButton("BtnNext", actions.transform, "Siguiente", 14.5f, new Vector2(106f, 50f), () => StepScenario(1), out _, out _);
            CreateButton("BtnOrb", actions.transform, "Esfera: Visible", 14.5f, new Vector2(146f, 50f), ToggleBreathingOrb, out _, out _orbToggleLabel);
            CreateButton("BtnAudio", actions.transform, "Audio: Activo", 14.5f, new Vector2(140f, 50f), ToggleAudio, out _, out _audioToggleLabel);
            CreateButton("BtnMainMenu", actions.transform, "Volver al menú", 14.5f, new Vector2(144f, 50f), ShowMainMenu, out _, out _);

            Button exitVRButton = CreateButton("BtnExitVR", actions.transform, "Salir de VR", 14.5f, new Vector2(114f, 50f), RequestExitVR, out Image exitImg, out _);
            exitImg.color = PaletteExitVR;
            _exitVRButtonObj = exitVRButton.gameObject;

            CreateButton("BtnContinue", actions.transform, "Continuar", 14.5f, new Vector2(114f, 50f), HideScenarioMenu, out Image continueImg, out _);
            continueImg.color = PaletteAccent;

            _scenarioMenuRoot.SetActive(false);
        }

        private void BuildDesktopMenuPill(Transform parent)
        {
            Button pillButton = CreateButton("DesktopMenuPill", parent, "Menú", 14.5f, new Vector2(96f, 38f), ToggleScenarioMenu, out Image pillBg, out _);
            pillBg.color = new Color(0.11f, 0.18f, 0.15f, 0.56f);
            RectTransform rt = pillButton.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(20f, 20f);
            _desktopMenuPill = pillButton.gameObject;
            _desktopMenuPill.SetActive(false);
        }

        private void BuildVRDiscreetMenuAnchor()
        {
            // Discreet low-gaze anchor (~28 deg below horizon) so VR users can open the menu
            // with Trigger if they prefer not to press controller Button B / Grip / Thumbstick.
            _vrMenuAnchorObj = new GameObject("VR_DiscreetMenuAnchor", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _vrMenuAnchorObj.transform.SetParent(_xrRig, false);

            Canvas anchorCanvas = _vrMenuAnchorObj.GetComponent<Canvas>();
            anchorCanvas.renderMode = RenderMode.WorldSpace;
            anchorCanvas.worldCamera = _mainCamera;

            RectTransform rt = _vrMenuAnchorObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(170f, 54f);
            rt.localScale = Vector3.one * 0.0014f;
            rt.localPosition = new Vector3(0f, -0.78f, 1.55f);
            rt.localRotation = Quaternion.Euler(26f, 0f, 0f);

            Button anchorBtn = CreateButton("VRMenuAnchorBtn", _vrMenuAnchorObj.transform, "Menú", 22, new Vector2(170f, 54f), ToggleScenarioMenu, out Image anchorImg, out _);
            anchorImg.color = new Color(0.11f, 0.18f, 0.15f, 0.58f);
            StretchFull(anchorBtn.GetComponent<RectTransform>());
            _vrMenuAnchorObj.SetActive(false);
        }

        private Button CreateButton(string name, Transform parent, string label, float fontSize, Vector2 size, UnityEngine.Events.UnityAction onClick, out Image bgImage, out TextMeshProUGUI textComponent)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            bgImage = go.AddComponent<Image>();
            bgImage.color = PaletteButton;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = bgImage;
            button.onClick.AddListener(onClick);

            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.size = new Vector3(size.x, size.y, 10f);
            collider.enabled = false;
            _vrUiColliders.Add(collider);

            textComponent = CreateText("Label", go.transform, label, fontSize, FontStyles.Normal, PaletteTitle);
            SetAnchors(textComponent.rectTransform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            textComponent.alignment = TextAlignmentOptions.Center;
            textComponent.textWrappingMode = TextWrappingModes.Normal;
            return button;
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
            SetAnchors(rt, Vector2.zero, Vector2.one);
        }

        private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void NotifyBrowserVRState(bool isInVR)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebXRBridge_NotifyVRState(isInVR ? 1 : 0);
#endif
        }
    }
}
