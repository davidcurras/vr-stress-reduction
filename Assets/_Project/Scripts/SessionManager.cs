using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

public class SessionManager : MonoBehaviour
{
    public enum SessionState
    {
        Idle,
        Adaptation,
        GuidedBreathing,
        FreeRelaxation,
        Completed
    }

    [Header("Durations (Seconds)")]
    [SerializeField] private float adaptationDuration = 60f;
    [SerializeField] private float breathingDuration = 180f;
    [SerializeField] private float relaxationDuration = 60f;
    [SerializeField] private float fadeToBlackDuration = 2.0f;

    [Header("References")]
    [SerializeField] private BreathingController breathingController;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private DataLogger dataLogger;
    [SerializeField] private CanvasGroup fadeToBlackGroup;
    [SerializeField] private bool autoStartOnPlay = true;

    public SessionState CurrentState { get; private set; } = SessionState.Idle;
    public event Action<SessionState> OnStateChanged;

    private Coroutine _sessionRoutine;

    private void Start()
    {
        if (fadeToBlackGroup != null)
        {
            fadeToBlackGroup.alpha = 0f;
            fadeToBlackGroup.blocksRaycasts = false;
        }

        if (breathingController != null)
        {
            breathingController.OnBreathPhaseChanged += HandleBreathPhaseChanged;
        }

        if (autoStartOnPlay)
        {
            StartSession();
        }
    }

    private void OnDestroy()
    {
        if (breathingController != null)
        {
            breathingController.OnBreathPhaseChanged -= HandleBreathPhaseChanged;
        }
    }

    private void HandleBreathPhaseChanged(string phase)
    {
        dataLogger?.LogEvent("BreathPhase", phase);
    }

    public void StartSession()
    {
        if (_sessionRoutine != null)
        {
            StopCoroutine(_sessionRoutine);
        }
        _sessionRoutine = StartCoroutine(RunFiveMinuteProtocol());
    }

    private IEnumerator RunFiveMinuteProtocol()
    {
        if (audioManager != null) audioManager.StartSessionAudio();

        // Etapa 1: Adaptación (60s por defecto; WaitForSecondsRealtime mantiene coherencia con Time.realtimeSinceStartup del DataLogger)
        SetState(SessionState.Adaptation);
        dataLogger?.LogEvent("StageStart", $"Adaptation_{FormatDurationSeconds(adaptationDuration)}s");
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, adaptationDuration));

        // Etapa 2: Respiración Guiada (180s por defecto; el log refleja duración y frecuencia configuradas)
        SetState(SessionState.GuidedBreathing);
        dataLogger?.LogEvent("StageStart", BuildBreathingStageDetails());
        breathingController?.BeginGuidedBreathing();
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, breathingDuration));

        // Etapa 3: Relajación Libre (60s por defecto)
        SetState(SessionState.FreeRelaxation);
        dataLogger?.LogEvent("StageStart", $"FreeRelaxation_{FormatDurationSeconds(relaxationDuration)}s");
        breathingController?.EndGuidedBreathing();
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, relaxationDuration));

        // Cierre automático al finalizar las tres etapas configuradas
        float totalConfiguredDuration = adaptationDuration + breathingDuration + relaxationDuration;
        SetState(SessionState.Completed);
        dataLogger?.LogEvent("SessionCompleted", $"TotalDigitalDuration_{FormatDurationSeconds(totalConfiguredDuration)}s");

        if (audioManager != null) audioManager.FadeOutAndStop();
        yield return StartCoroutine(FadeToBlackRoutine());

        dataLogger?.FlushToDisk();
    }

    private string BuildBreathingStageDetails()
    {
        string durationLabel = FormatDurationSeconds(breathingDuration);
        if (breathingController != null && breathingController.CycleDurationSeconds > 0f)
        {
            float frequencyHz = 1f / breathingController.CycleDurationSeconds;
            string frequencyLabel = frequencyHz.ToString("0.###", CultureInfo.InvariantCulture);
            return $"GuidedBreathing_{durationLabel}s_{frequencyLabel}Hz";
        }

        return $"GuidedBreathing_{durationLabel}s";
    }

    private static string FormatDurationSeconds(float seconds)
    {
        return seconds.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private void SetState(SessionState nextState)
    {
        CurrentState = nextState;
        OnStateChanged?.Invoke(nextState);
        Debug.Log($"[SessionManager] Estado actual: {CurrentState}");
    }

    private IEnumerator FadeToBlackRoutine()
    {
        if (fadeToBlackGroup == null)
        {
            Debug.LogWarning("[SessionManager] fadeToBlackGroup no está asignado; se omite el cierre visual.");
            yield break;
        }

        fadeToBlackGroup.blocksRaycasts = true;
        if (fadeToBlackDuration > 0f)
        {
            float startRealtime = Time.realtimeSinceStartup;
            float elapsed = 0f;

            while (elapsed < fadeToBlackDuration)
            {
                elapsed = Time.realtimeSinceStartup - startRealtime;
                fadeToBlackGroup.alpha = Mathf.Clamp01(elapsed / fadeToBlackDuration);
                yield return null;
            }
        }

        fadeToBlackGroup.alpha = 1f;
    }
}