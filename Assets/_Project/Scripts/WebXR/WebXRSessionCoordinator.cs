using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WebXR;

/// <summary>
/// Coordina la transición limpia entre Web Desktop y WebXR inmersivo (posición sentada)
/// sin duplicar cámaras, sesiones experimentales ni registros al entrar/salir repetidamente de VR.
/// En plataformas nativas (Android / Meta Quest OpenXR) permanece inactivo para preservar compatibilidad.
/// </summary>
public class WebXRSessionCoordinator : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void WebXRBridge_NotifyVRState(int isInVR);
#endif

    private static WebXRSessionCoordinator _instance;

    private Camera _activeMainCamera;
    private float _normalFieldOfView = 60f;
    private CameraClearFlags _normalClearFlags = CameraClearFlags.Skybox;
    private Color _normalBackgroundColor;
    private int _normalCullingMask = -1;

    private Canvas _calibrationCanvas;
    private RectTransform _calibrationCanvasRect;
    private Button _calibrationStartButton;
    private BoxCollider _calibrationStartCollider;
    private bool _capturedCalibrationOverlayState;
    private Vector3 _calibrationOrigScale;

    private GameObject _exitVRCanvasObject;
    private WebXRState _currentState = WebXRState.NORMAL;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapOnWebGL()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        EnsureInstance();
#endif
    }

    public static WebXRSessionCoordinator EnsureInstance()
    {
        if (_instance != null)
        {
            return _instance;
        }

        var go = new GameObject("_WebXRSessionCoordinator");
        _instance = go.AddComponent<WebXRSessionCoordinator>();
        if (Application.isPlaying)
        {
            DontDestroyOnLoad(go);
        }
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        if (Application.isPlaying)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        WebXRManager.OnXRChange += HandleXRChange;

        SetupCurrentScene(SceneManager.GetActiveScene());
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        WebXRManager.OnXRChange -= HandleXRChange;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupCurrentScene(scene);
    }

    public void SetupCurrentScene(Scene scene)
    {
        ClearSceneReferences();

        GameObject xrRig = GameObject.Find("XRRig");
        if (xrRig == null)
        {
            return;
        }

        xrRig.SetActive(true);

        // Desactiva el componente LegacyInputHelpers.CameraOffset en WebGL para evitar doble offset vertical
        // en espacio de referencia sentado ('local'), conservando la altura sentada esperada por cada escena.
        DisableLegacyCameraOffset(xrRig);

        Transform cameraOffset = xrRig.transform.Find("Camera Offset");
        if (cameraOffset != null)
        {
            cameraOffset.localPosition = Vector3.zero;
            cameraOffset.localRotation = Quaternion.identity;
        }

        if (scene.name == "Scene_0_Calibracion")
        {
            // Mantiene el mismo nivel visual sentado que la cámara Web Desktop original (y = 0.8).
            xrRig.transform.position = new Vector3(0f, 0.8f, 0f);
        }

        _activeMainCamera = xrRig.GetComponentInChildren<Camera>(true);
        if (_activeMainCamera != null)
        {
            _activeMainCamera.gameObject.SetActive(true);
            _activeMainCamera.enabled = true;
            _activeMainCamera.tag = "MainCamera";
            _normalFieldOfView = _activeMainCamera.fieldOfView;
            _normalClearFlags = _activeMainCamera.clearFlags;
            _normalBackgroundColor = _activeMainCamera.backgroundColor;
            _normalCullingMask = _activeMainCamera.cullingMask;

            AudioListener listener = _activeMainCamera.GetComponent<AudioListener>();
            if (listener != null)
            {
                listener.enabled = true;
            }
        }

        Transform controllerParent = cameraOffset != null ? cameraOffset : xrRig.transform;
        EnsureWebXRControllers(controllerParent);
        LocateCalibrationUI(scene);
        EnsureExitVRButton(scene, xrRig.transform);

        WebXRState initialState = WebXRManager.Instance != null ? WebXRManager.Instance.XRState : WebXRState.NORMAL;
        ApplyXRState(initialState);
    }

    private void HandleXRChange(WebXRState state, int viewsCount, Rect leftRect, Rect rightRect)
    {
        ApplyXRState(state);
    }

    public void ApplyXRState(WebXRState state)
    {
        _currentState = state;
        bool isInVR = state == WebXRState.VR;

        if (_activeMainCamera != null && !isInVR)
        {
            // Restaura cámara plana Web Desktop sin recargar la página ni duplicar cámaras.
            _activeMainCamera.clearFlags = _normalClearFlags;
            _activeMainCamera.backgroundColor = _normalBackgroundColor;
            _activeMainCamera.cullingMask = _normalCullingMask;
            _activeMainCamera.fieldOfView = _normalFieldOfView;
            _activeMainCamera.ResetProjectionMatrix();
            _activeMainCamera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        UpdateCalibrationCanvasMode(isInVR);

        if (_exitVRCanvasObject != null)
        {
            _exitVRCanvasObject.SetActive(isInVR);
        }

        NotifyBrowserVRState(isInVR);
    }

    public void RequestExitVR()
    {
        if (WebXRManager.Instance != null && WebXRManager.Instance.XRState == WebXRState.VR)
        {
            WebXRManager.Instance.ToggleVR();
        }
    }

    private void ClearSceneReferences()
    {
        _activeMainCamera = null;
        _calibrationCanvas = null;
        _calibrationCanvasRect = null;
        _calibrationStartButton = null;
        _calibrationStartCollider = null;
        _capturedCalibrationOverlayState = false;
        _exitVRCanvasObject = null;
    }

    private static void DisableLegacyCameraOffset(GameObject xrRig)
    {
        MonoBehaviour[] behaviours = xrRig.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour != null && behaviour.GetType().Name == "CameraOffset")
            {
                behaviour.enabled = false;
            }
        }
    }

    private static void EnsureWebXRControllers(Transform parent)
    {
        EnsureSingleController(parent, "WebXR_LeftController", WebXRControllerHand.LEFT);
        EnsureSingleController(parent, "WebXR_RightController", WebXRControllerHand.RIGHT);
    }

    private static void EnsureSingleController(Transform parent, string objectName, WebXRControllerHand hand)
    {
        Transform existing = parent.Find(objectName);
        if (existing != null)
        {
            return;
        }

        var controllerObj = new GameObject(objectName);
        controllerObj.transform.SetParent(parent, false);
        var controller = controllerObj.AddComponent<WebXRController>();
        controller.hand = hand;
        controllerObj.AddComponent<WebXRControllerPointer>();
    }

    private void LocateCalibrationUI(Scene scene)
    {
        if (scene.name != "Scene_0_Calibracion")
        {
            return;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (Canvas candidate in canvases)
        {
            if (candidate == null || candidate.gameObject.name == "WebXR_ExitVRCanvas")
            {
                continue;
            }

            Button startBtn = candidate.GetComponentInChildren<Button>(true);
            if (startBtn != null)
            {
                _calibrationCanvas = candidate;
                _calibrationStartButton = startBtn;
                break;
            }
        }

        if (_calibrationCanvas == null)
        {
            return;
        }

        _calibrationCanvasRect = _calibrationCanvas.GetComponent<RectTransform>();

        if (!_capturedCalibrationOverlayState && _calibrationCanvasRect != null)
        {
            _calibrationOrigScale = _calibrationCanvasRect.localScale;
            _capturedCalibrationOverlayState = true;
        }

        if (_calibrationStartButton != null)
        {
            _calibrationStartCollider = _calibrationStartButton.GetComponent<BoxCollider>();
            if (_calibrationStartCollider == null)
            {
                _calibrationStartCollider = _calibrationStartButton.gameObject.AddComponent<BoxCollider>();
            }

            RectTransform btnRect = _calibrationStartButton.GetComponent<RectTransform>();
            if (btnRect != null)
            {
                _calibrationStartCollider.size = new Vector3(btnRect.sizeDelta.x, btnRect.sizeDelta.y, 10f);
                _calibrationStartCollider.center = Vector3.zero;
            }
            _calibrationStartCollider.enabled = false;
        }
    }

    private void UpdateCalibrationCanvasMode(bool isInVR)
    {
        if (_calibrationCanvas == null || _calibrationCanvasRect == null)
        {
            return;
        }

        if (isInVR)
        {
            _calibrationCanvas.renderMode = RenderMode.WorldSpace;
            _calibrationCanvas.worldCamera = _activeMainCamera;
            _calibrationCanvasRect.sizeDelta = new Vector2(640f, 360f);
            _calibrationCanvasRect.position = new Vector3(0f, 0.9f, 2.3f);
            _calibrationCanvasRect.rotation = Quaternion.identity;
            _calibrationCanvasRect.localScale = Vector3.one * 0.0022f;

            if (_calibrationStartCollider != null)
            {
                _calibrationStartCollider.enabled = true;
            }
        }
        else
        {
            _calibrationCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _calibrationCanvas.worldCamera = null;
            _calibrationCanvasRect.localScale = _calibrationOrigScale;

            if (_calibrationStartCollider != null)
            {
                _calibrationStartCollider.enabled = false;
            }
        }
    }

    private void EnsureExitVRButton(Scene scene, Transform xrRigTransform)
    {
        Transform existing = xrRigTransform.Find("WebXR_ExitVRCanvas");
        if (existing != null)
        {
            _exitVRCanvasObject = existing.gameObject;
            return;
        }

        var canvasGo = new GameObject("WebXR_ExitVRCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(xrRigTransform, false);

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = _activeMainCamera;

        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(260f, 76f);
        canvasRect.localScale = Vector3.one * 0.0018f;

        // Posición discreta y cómoda en modo sentado: debajo de «Comenzar» en Scene_0
        // y abajo a la derecha en Scene_1 para no interferir con la esfera respiratoria.
        if (scene.name == "Scene_0_Calibracion")
        {
            canvasRect.localPosition = new Vector3(0f, -0.32f, 2.3f);
            canvasRect.localRotation = Quaternion.Euler(8f, 0f, 0f);
        }
        else
        {
            canvasRect.localPosition = new Vector3(0.95f, -0.52f, 2.25f);
            canvasRect.localRotation = Quaternion.Euler(10f, 22f, 0f);
        }

        var buttonGo = new GameObject("ExitVRButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(BoxCollider));
        buttonGo.transform.SetParent(canvasGo.transform, false);

        RectTransform buttonRect = buttonGo.GetComponent<RectTransform>();
        buttonRect.anchorMin = Vector2.zero;
        buttonRect.anchorMax = Vector2.one;
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        Image buttonImage = buttonGo.GetComponent<Image>();
        buttonImage.color = new Color(0.11f, 0.16f, 0.21f, 0.88f);

        Button button = buttonGo.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(RequestExitVR);

        BoxCollider boxCollider = buttonGo.GetComponent<BoxCollider>();
        boxCollider.size = new Vector3(260f, 76f, 12f);
        boxCollider.center = Vector3.zero;

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(buttonGo.transform, false);

        RectTransform labelRect = labelGo.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 8f);
        labelRect.offsetMax = new Vector2(-12f, -8f);

        TextMeshProUGUI tmp = labelGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "Salir de VR";
        tmp.fontSize = 30f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.95f, 0.97f, 0.99f, 1f);
        if (TMP_Settings.defaultFontAsset != null)
        {
            tmp.font = TMP_Settings.defaultFontAsset;
        }

        canvasGo.SetActive(false);
        _exitVRCanvasObject = canvasGo;
    }

    private static void NotifyBrowserVRState(bool isInVR)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebXRBridge_NotifyVRState(isInVR ? 1 : 0);
#endif
    }
}
