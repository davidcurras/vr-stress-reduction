using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class DataLogger : MonoBehaviour
{
    [SerializeField] private string participantId = "P001";
    [SerializeField] private string conditionGroup = "AulaA_VR";

    private readonly StringBuilder _csvBuilder = new StringBuilder();
    private string _filePath;
    private float _sessionStartRealtime;

    private void Awake()
    {
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        string fileName = $"SessionLog_{participantId}_{conditionGroup}_{timestamp}.csv";
        _filePath = Path.Combine(Application.persistentDataPath, fileName);

        _csvBuilder.AppendLine("ElapsedSeconds,UtcIsoTime,EventName,Details");
        _sessionStartRealtime = Time.realtimeSinceStartup;
        LogEvent("SessionInitialized", $"Participant={participantId};Group={conditionGroup}");
    }

    public void LogEvent(string eventName, string details = "")
    {
        // Usa CultureInfo.InvariantCulture para garantizar punto decimal en CSV sin depender del locale del sistema (ej. es-AR).
        float elapsed = Time.realtimeSinceStartup - _sessionStartRealtime;
        string elapsedFormatted = elapsed.ToString("F3", CultureInfo.InvariantCulture);
        string utcNow = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        string safeEventName = EscapeCsvField(eventName);
        string safeDetails = EscapeCsvField(details);
        _csvBuilder.AppendLine($"{elapsedFormatted},{utcNow},{safeEventName},{safeDetails}");
    }

    // Normaliza saltos de línea a espacios y aplica escapado RFC 4180 cuando el campo contiene comas o comillas.
    private static string EscapeCsvField(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        string sanitized = value.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");
        if (sanitized.Contains(",") || sanitized.Contains("\""))
        {
            return $"\"{sanitized.Replace("\"", "\"\"")}\"";
        }

        return sanitized;
    }

    public void FlushToDisk()
    {
        try
        {
            File.WriteAllText(_filePath, _csvBuilder.ToString(), Encoding.UTF8);
            Debug.Log($"[DataLogger] Guardado en: {_filePath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DataLogger] Error al guardar CSV: {ex.Message}");
        }
    }

    private void OnApplicationQuit()
    {
        FlushToDisk();
    }

    private void OnDestroy()
    {
        FlushToDisk();
    }
}