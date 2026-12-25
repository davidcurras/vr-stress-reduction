using System;
using System.Collections;
using UnityEngine;

public class BreathingController : MonoBehaviour
{
    [Header("Target Visual")]
    [SerializeField] private Transform breathingGuideTransform;

    [Header("Timing & Scale (0.1 Hz = 10s cycle)")]
    [SerializeField] private float cycleDurationSeconds = 10.0f;
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 1.5f;
    [SerializeField] private float visibilityFadeDuration = 3.0f;

    // Exposes configured cycle duration (read-only) so logs reflect the actual parameter.
    public float CycleDurationSeconds => cycleDurationSeconds;

    public event Action<string> OnBreathPhaseChanged;

    private Coroutine _breathingRoutine;
    private Coroutine _visibilityRoutine;
    private float _visibilityMultiplier = 0f;
    private float _currentBaseScale;
    private bool _isRunning;

    private void Awake()
    {
        if (breathingGuideTransform == null)
        {
            breathingGuideTransform = transform;
        }

        _currentBaseScale = minScale;
        breathingGuideTransform.localScale = Vector3.zero;
        breathingGuideTransform.gameObject.SetActive(false);
    }

    public void BeginGuidedBreathing()
    {
        StopAllCoroutinesSafe();
        _isRunning = true;
        _currentBaseScale = minScale;
        breathingGuideTransform.gameObject.SetActive(true);
        _visibilityRoutine = StartCoroutine(FadeVisibilityRoutine(1f, visibilityFadeDuration));
        _breathingRoutine = StartCoroutine(BreathingCycleRoutine());
    }

    public void EndGuidedBreathing()
    {
        _isRunning = false;
        if (_breathingRoutine != null)
        {
            StopCoroutine(_breathingRoutine);
            _breathingRoutine = null;
        }

        if (_visibilityRoutine != null)
        {
            StopCoroutine(_visibilityRoutine);
            _visibilityRoutine = null;
        }

        if (!isActiveAndEnabled)
        {
            _visibilityMultiplier = 0f;
            if (breathingGuideTransform != null)
            {
                breathingGuideTransform.localScale = Vector3.zero;
                breathingGuideTransform.gameObject.SetActive(false);
            }
            return;
        }

        _visibilityRoutine = StartCoroutine(FadeVisibilityRoutine(0f, visibilityFadeDuration, deactivateOnComplete: true));
    }

    private IEnumerator BreathingCycleRoutine()
    {
        float safeCycleDuration = Mathf.Max(0.1f, cycleDurationSeconds);
        float halfCycle = safeCycleDuration * 0.5f;
        float startRealtime = Time.realtimeSinceStartup;
        string lastPhase = string.Empty;

        while (_isRunning)
        {
            // Derive phase from monotonic realtime to avoid cumulative drift relative to DataLogger.
            float elapsed = Time.realtimeSinceStartup - startRealtime;
            float cycleTimer = elapsed % safeCycleDuration;

            string currentPhase = cycleTimer < halfCycle ? "Inhale" : "Exhale";
            if (currentPhase != lastPhase)
            {
                lastPhase = currentPhase;
                OnBreathPhaseChanged?.Invoke(currentPhase);
            }

            // Smooth cosine curve 0 -> 1 -> 0 over safeCycleDuration (0.1 Hz by default)
            float normalizedPhase = cycleTimer / safeCycleDuration;
            float wave = 0.5f - 0.5f * Mathf.Cos(normalizedPhase * Mathf.PI * 2f);
            _currentBaseScale = Mathf.Lerp(minScale, maxScale, wave);
            float currentTargetScale = _currentBaseScale * _visibilityMultiplier;

            breathingGuideTransform.localScale = Vector3.one * currentTargetScale;
            yield return null;
        }
    }

    private IEnumerator FadeVisibilityRoutine(float targetMultiplier, float duration, bool deactivateOnComplete = false)
    {
        float startMultiplier = _visibilityMultiplier;
        float fadeStartBaseScale = _currentBaseScale;

        if (duration > 0f)
        {
            float startRealtime = Time.realtimeSinceStartup;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed = Time.realtimeSinceStartup - startRealtime;
                float t = Mathf.Clamp01(elapsed / duration);
                _visibilityMultiplier = Mathf.Lerp(startMultiplier, targetMultiplier, t);

                if (!_isRunning)
                {
                    // Preserve last reached scale when stopping the guide to prevent abrupt visual jumps.
                    breathingGuideTransform.localScale = Vector3.one * (fadeStartBaseScale * _visibilityMultiplier);
                }

                yield return null;
            }
        }

        _visibilityMultiplier = targetMultiplier;

        if (!_isRunning)
        {
            breathingGuideTransform.localScale = Vector3.one * (fadeStartBaseScale * _visibilityMultiplier);
        }

        if (deactivateOnComplete && targetMultiplier <= 0.001f)
        {
            breathingGuideTransform.localScale = Vector3.zero;
            breathingGuideTransform.gameObject.SetActive(false);
        }
    }

    private void StopAllCoroutinesSafe()
    {
        if (_breathingRoutine != null) StopCoroutine(_breathingRoutine);
        if (_visibilityRoutine != null) StopCoroutine(_visibilityRoutine);
    }
}