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

    // Expone la duración de ciclo configurada (solo lectura) para que los registros reflejen el parámetro real.
    public float CycleDurationSeconds => cycleDurationSeconds;

    public event Action<string> OnBreathPhaseChanged;

    private Coroutine _breathingRoutine;
    private Coroutine _visibilityRoutine;
    private float _visibilityMultiplier = 0f;
    private bool _isRunning;

    private void Awake()
    {
        if (breathingGuideTransform == null)
        {
            breathingGuideTransform = transform;
        }

        breathingGuideTransform.localScale = Vector3.zero;
        breathingGuideTransform.gameObject.SetActive(false);
    }

    public void BeginGuidedBreathing()
    {
        StopAllCoroutinesSafe();
        _isRunning = true;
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
        }
        _visibilityRoutine = StartCoroutine(FadeVisibilityRoutine(0f, visibilityFadeDuration, deactivateOnComplete: true));
    }

    private IEnumerator BreathingCycleRoutine()
    {
        float halfCycle = cycleDurationSeconds * 0.5f;
        float cycleTimer = 0f;
        string lastPhase = string.Empty;

        while (_isRunning)
        {
            cycleTimer += Time.deltaTime;
            if (cycleTimer >= cycleDurationSeconds)
            {
                cycleTimer -= cycleDurationSeconds;
            }

            string currentPhase = cycleTimer < halfCycle ? "Inhale" : "Exhale";
            if (currentPhase != lastPhase)
            {
                lastPhase = currentPhase;
                OnBreathPhaseChanged?.Invoke(currentPhase);
            }

            // Curva suave de 0 -> 1 -> 0 a lo largo de cycleDurationSeconds (0.1 Hz)
            float normalizedPhase = cycleTimer / cycleDurationSeconds;
            float wave = 0.5f - 0.5f * Mathf.Cos(normalizedPhase * Mathf.PI * 2f);
            float currentTargetScale = Mathf.Lerp(minScale, maxScale, wave) * _visibilityMultiplier;

            breathingGuideTransform.localScale = Vector3.one * currentTargetScale;
            yield return null;
        }
    }

    private IEnumerator FadeVisibilityRoutine(float targetMultiplier, float duration, bool deactivateOnComplete = false)
    {
        float startMultiplier = _visibilityMultiplier;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);
            _visibilityMultiplier = Mathf.Lerp(startMultiplier, targetMultiplier, t);

            if (!_isRunning)
            {
                float baseScale = Mathf.Lerp(minScale, maxScale, 0.5f);
                breathingGuideTransform.localScale = Vector3.one * (baseScale * _visibilityMultiplier);
            }

            yield return null;
        }

        _visibilityMultiplier = targetMultiplier;

        if (!_isRunning)
        {
            breathingGuideTransform.localScale = Vector3.one * (Mathf.Lerp(minScale, maxScale, 0.5f) * _visibilityMultiplier);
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