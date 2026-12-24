using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource ambientLoopSource;
    [SerializeField] private AudioSource spatialBirdsSource;

    [Header("Fade Settings")]
    [SerializeField] private float fadeOutDuration = 2.0f;

    private float _initialAmbientVolume;
    private float _initialSpatialVolume;
    private Coroutine _fadeRoutine;

    private void Awake()
    {
        if (ambientLoopSource != null)
        {
            _initialAmbientVolume = ambientLoopSource.volume;
            ambientLoopSource.loop = true;
        }

        if (spatialBirdsSource != null)
        {
            _initialSpatialVolume = spatialBirdsSource.volume;
            spatialBirdsSource.spatialBlend = 1.0f;
            spatialBirdsSource.loop = true;
        }
    }

    public void StartSessionAudio()
    {
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
        }

        if (ambientLoopSource != null)
        {
            ambientLoopSource.volume = _initialAmbientVolume;
            if (ambientLoopSource.clip == null)
            {
                Debug.LogWarning("[AudioManager] ambientLoopSource no tiene AudioClip asignado.");
            }
            else if (!ambientLoopSource.isPlaying)
            {
                ambientLoopSource.Play();
            }
        }
        else
        {
            Debug.LogWarning("[AudioManager] ambientLoopSource no está asignado en la escena.");
        }

        if (spatialBirdsSource != null)
        {
            spatialBirdsSource.volume = _initialSpatialVolume;
            if (spatialBirdsSource.clip == null)
            {
                Debug.LogWarning("[AudioManager] spatialBirdsSource no tiene AudioClip asignado.");
            }
            else if (!spatialBirdsSource.isPlaying)
            {
                spatialBirdsSource.Play();
            }
        }
        else
        {
            Debug.LogWarning("[AudioManager] spatialBirdsSource no está asignado en la escena.");
        }
    }

    public void FadeOutAndStop()
    {
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
        }
        _fadeRoutine = StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator FadeOutRoutine()
    {
        if (fadeOutDuration > 0f)
        {
            float startRealtime = Time.realtimeSinceStartup;
            float elapsed = 0f;
            float startAmbient = ambientLoopSource != null ? ambientLoopSource.volume : 0f;
            float startSpatial = spatialBirdsSource != null ? spatialBirdsSource.volume : 0f;

            while (elapsed < fadeOutDuration)
            {
                elapsed = Time.realtimeSinceStartup - startRealtime;
                float t = Mathf.Clamp01(elapsed / fadeOutDuration);

                if (ambientLoopSource != null)
                    ambientLoopSource.volume = Mathf.Lerp(startAmbient, 0f, t);

                if (spatialBirdsSource != null)
                    spatialBirdsSource.volume = Mathf.Lerp(startSpatial, 0f, t);

                yield return null;
            }
        }

        if (ambientLoopSource != null)
        {
            ambientLoopSource.volume = 0f;
            ambientLoopSource.Stop();
        }

        if (spatialBirdsSource != null)
        {
            spatialBirdsSource.volume = 0f;
            spatialBirdsSource.Stop();
        }
    }
}