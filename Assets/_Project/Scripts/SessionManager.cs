using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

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

        if (autoStartOnPlay)
        {
            StartSession();
        }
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

        // Etapa 1: Adaptación (00:00 - 01:00 / 60s)
        SetState(SessionState.Adaptation);
        dataLogger?.LogEvent("StageStart", "Adaptation_60s");
        yield return new WaitForSeconds(adaptationDuration);

        // Etapa 2: Respiración Guiada (01:00 - 04:00 / 180s)
        SetState(SessionState.GuidedBreathing);
        dataLogger?.LogEvent("StageStart", "GuidedBreathing_180s_0.1Hz");
        breathingController?.BeginGuidedBreathing();
        yield return new WaitForSeconds(breathingDuration);

        // Etapa 3: Relajación Libre (04:00 - 05:00 / 60s)
        SetState(SessionState.FreeRelaxation);
        dataLogger?.LogEvent("StageStart", "FreeRelaxation_60s");
        breathingController?.EndGuidedBreathing();
        yield return new WaitForSeconds(relaxationDuration);

        // Cierre automático a los 05:00
        SetState(SessionState.Completed);
        dataLogger?.LogEvent("SessionCompleted", "TotalDigitalDuration_300s");

        if (audioManager != null) audioManager.FadeOutAndStop();
        yield return StartCoroutine(FadeToBlackRoutine());

        dataLogger?.FlushToDisk();
    }

    private void SetState(SessionState nextState)
    {
        CurrentState = nextState;
        OnStateChanged?.Invoke(nextState);
        Debug.Log($"[SessionManager] Estado actual: {CurrentState}");
    }

    private IEnumerator FadeToBlackRoutine()
    {
        if (fadeToBlackGroup == null) yield break;

        fadeToBlackGroup.blocksRaycasts = true;
        float timer = 0f;

        while (timer < fadeToBlackDuration)
        {
            timer += Time.deltaTime;
            fadeToBlackGroup.alpha = Mathf.Clamp01(timer / fadeToBlackDuration);
            yield return null;
        }

        fadeToBlackGroup.alpha = 1f;
    }
}