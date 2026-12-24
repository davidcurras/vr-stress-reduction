using UnityEngine;
using UnityEngine.UI;
using WebXR;

/// <summary>
/// Puntero láser liviano para interactuar con botones World Space en modo WebXR inmersivo
/// utilizando los mandos del visor (Trigger o Botón A) o gesto de pinza en hand tracking.
/// </summary>
[RequireComponent(typeof(WebXRController))]
public class WebXRControllerPointer : MonoBehaviour
{
    [SerializeField] private float maxRayDistance = 10f;
    [SerializeField] private float rayWidth = 0.005f;
    [SerializeField] private Color idleRayColor = new Color(0.75f, 0.92f, 1f, 0.7f);
    [SerializeField] private Color hoverRayColor = new Color(0.32f, 0.88f, 0.72f, 0.95f);
    [SerializeField] private Color buttonHoverTint = new Color(0.82f, 0.96f, 0.92f, 1f);
    [SerializeField] private float clickCooldownSeconds = 0.25f;

    private WebXRController _controller;
    private LineRenderer _lineRenderer;
    private Material _rayMaterial;
    private Button _hoveredButton;
    private Color _hoveredOriginalColor;
    private bool _hasHoveredOriginalColor;
    private float _lastClickRealtime = -10f;

    private void Awake()
    {
        _controller = GetComponent<WebXRController>();
        CreateRayVisual();
    }

    private void OnDisable()
    {
        ClearHover();
        if (_lineRenderer != null)
        {
            _lineRenderer.enabled = false;
        }
    }

    private void OnDestroy()
    {
        ClearHover();
        if (_rayMaterial != null)
        {
            Destroy(_rayMaterial);
        }
    }

    private void Update()
    {
        bool inVR = WebXRManager.Instance != null && WebXRManager.Instance.XRState == WebXRState.VR;
        bool activeInput = _controller != null && (_controller.isControllerActive || _controller.isHandActive);

        if (!inVR || !activeInput)
        {
            ClearHover();
            if (_lineRenderer != null && _lineRenderer.enabled)
            {
                _lineRenderer.enabled = false;
            }
            return;
        }

        if (_lineRenderer != null && !_lineRenderer.enabled)
        {
            _lineRenderer.enabled = true;
        }

        Vector3 origin = transform.position;
        Vector3 direction = transform.forward;
        Vector3 endPoint = origin + direction * maxRayDistance;
        Button hitButton = null;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, maxRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            Button candidate = hit.collider != null ? hit.collider.GetComponentInParent<Button>() : null;
            if (candidate != null && candidate.interactable && candidate.gameObject.activeInHierarchy)
            {
                hitButton = candidate;
                endPoint = hit.point;
            }
        }

        UpdateHover(hitButton);
        UpdateRayGeometry(origin, endPoint, hitButton != null);

        if (hitButton != null && IsSelectPressed() && Time.realtimeSinceStartup - _lastClickRealtime >= clickCooldownSeconds)
        {
            _lastClickRealtime = Time.realtimeSinceStartup;
            ClearHover();
            hitButton.onClick.Invoke();
        }
    }

    private bool IsSelectPressed()
    {
        return _controller.GetButtonDown(WebXRController.ButtonTypes.Trigger)
            || _controller.GetButtonDown(WebXRController.ButtonTypes.ButtonA);
    }

    private void UpdateHover(Button nextButton)
    {
        if (_hoveredButton == nextButton)
        {
            return;
        }

        ClearHover();

        if (nextButton != null)
        {
            _hoveredButton = nextButton;
            if (_hoveredButton.targetGraphic != null)
            {
                _hoveredOriginalColor = _hoveredButton.targetGraphic.color;
                _hasHoveredOriginalColor = true;
                _hoveredButton.targetGraphic.color = buttonHoverTint;
            }
        }
    }

    private void ClearHover()
    {
        if (_hoveredButton != null && _hasHoveredOriginalColor && _hoveredButton.targetGraphic != null)
        {
            _hoveredButton.targetGraphic.color = _hoveredOriginalColor;
        }

        _hoveredButton = null;
        _hasHoveredOriginalColor = false;
    }

    private void CreateRayVisual()
    {
        _lineRenderer = gameObject.AddComponent<LineRenderer>();
        _lineRenderer.positionCount = 2;
        _lineRenderer.useWorldSpace = true;
        _lineRenderer.startWidth = rayWidth;
        _lineRenderer.endWidth = rayWidth * 0.6f;
        _lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _lineRenderer.receiveShadows = false;
        _lineRenderer.enabled = false;

        // Sprites/Default siempre está incluido en GraphicsSettings (evita shader stripping en WebGL) y soporta color de vértice en LineRenderer.
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader != null)
        {
            _rayMaterial = new Material(shader);
            _rayMaterial.color = idleRayColor;
            _lineRenderer.material = _rayMaterial;
        }

        _lineRenderer.startColor = idleRayColor;
        _lineRenderer.endColor = idleRayColor;
    }

    private void UpdateRayGeometry(Vector3 origin, Vector3 endPoint, bool isHovering)
    {
        if (_lineRenderer == null)
        {
            return;
        }

        _lineRenderer.SetPosition(0, origin);
        _lineRenderer.SetPosition(1, endPoint);

        Color color = isHovering ? hoverRayColor : idleRayColor;
        _lineRenderer.startColor = color;
        _lineRenderer.endColor = color;
        if (_rayMaterial != null)
        {
            _rayMaterial.color = color;
        }
    }
}
