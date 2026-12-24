using UnityEngine;

namespace ArtExploration
{
    /// <summary>
    /// Esfera respiratoria compartida por los 12 escenarios de evaluación artística.
    /// Conserva exactamente el ciclo cosenoidal de 0.1 Hz (10 s: 5 s inhalación / 5 s exhalación)
    /// y la estructura temporal del protocolo (60 s adaptación, 180 s respiración guiada, 60 s cierre),
    /// con apariencia translúcida suave y visibilidad conmutable por el evaluador.
    /// </summary>
    public class ArtEvalBreathingOrb : MonoBehaviour
    {
        [Header("Timing & Scale (0.1 Hz = 10 s cycle)")]
        [SerializeField] private float cycleDurationSeconds = 10.0f;
        [SerializeField] private float minScale = 0.44f;
        [SerializeField] private float maxScale = 1.02f;
        [SerializeField] private float fadeDurationSeconds = 0.65f;

        [Header("Protocol Reference (seconds)")]
        [SerializeField] private float adaptationSeconds = 60f;
        [SerializeField] private float guidedBreathingSeconds = 180f;
        [SerializeField] private float freeRelaxationSeconds = 60f;

        private static readonly int PulsePropId = Shader.PropertyToID("_Pulse");
        private static readonly int AlphaScalePropId = Shader.PropertyToID("_AlphaScale");

        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private float _startRealtime;
        private float _visibilityAlpha = 1f;
        private bool _targetVisible = true;
        private bool _inScenario;

        public bool IsVisible => _targetVisible;
        public float CycleDurationSeconds => cycleDurationSeconds;
        public float TotalProtocolDuration => adaptationSeconds + guidedBreathingSeconds + freeRelaxationSeconds;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _propBlock = new MaterialPropertyBlock();
            _startRealtime = Time.realtimeSinceStartup;
        }

        public void SetScenarioActive(bool active)
        {
            _inScenario = active;
            _startRealtime = Time.realtimeSinceStartup;
            if (!active)
            {
                _visibilityAlpha = 0f;
                ApplyVisual(0.5f, 0f);
                if (_renderer != null) _renderer.enabled = false;
            }
            else
            {
                _visibilityAlpha = _targetVisible ? 1f : 0f;
                if (_renderer != null) _renderer.enabled = _targetVisible;
                ApplyVisual(0.5f, _visibilityAlpha);
            }
        }

        public void SetVisible(bool visible)
        {
            _targetVisible = visible;
            if (!_inScenario) return;
            if (visible && _renderer != null)
            {
                _renderer.enabled = true;
            }
        }

        public void ResetCycle()
        {
            _startRealtime = Time.realtimeSinceStartup;
        }

        /// <summary>
        /// Fija una fase determinista (solo para capturas comparativas consistentes en Editor).
        /// </summary>
        public void ApplyStaticEvaluationPose(float normalizedWave = 0.55f)
        {
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            if (_renderer != null) _renderer.enabled = true;
            ApplyVisual(Mathf.Clamp01(normalizedWave), 1f);
        }

        private void Update()
        {
            if (!_inScenario) return;

            float target = _targetVisible ? 1f : 0f;
            float step = fadeDurationSeconds > 0.01f ? Time.unscaledDeltaTime / fadeDurationSeconds : 1f;
            _visibilityAlpha = Mathf.MoveTowards(_visibilityAlpha, target, step);

            if (_renderer != null)
            {
                _renderer.enabled = _visibilityAlpha > 0.005f;
            }

            if (_visibilityAlpha <= 0.005f)
            {
                return;
            }

            float safeDuration = Mathf.Max(0.1f, cycleDurationSeconds);
            float elapsed = Time.realtimeSinceStartup - _startRealtime;
            float normalizedPhase = (elapsed % safeDuration) / safeDuration;
            float wave = 0.5f - 0.5f * Mathf.Cos(normalizedPhase * Mathf.PI * 2f);

            ApplyVisual(wave, _visibilityAlpha);
        }

        private void ApplyVisual(float wave, float alpha)
        {
            float scale = Mathf.Lerp(minScale, maxScale, wave);
            transform.localScale = Vector3.one * scale;

            if (_renderer != null && _propBlock != null)
            {
                _renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetFloat(PulsePropId, wave);
                _propBlock.SetFloat(AlphaScalePropId, alpha);
                _renderer.SetPropertyBlock(_propBlock);
            }
        }
    }
}
