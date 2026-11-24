using System;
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
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"SessionLog_{participantId}_{conditionGroup}_{timestamp}.csv";
        _filePath = Path.Combine(Application.persistentDataPath, fileName);

        _csvBuilder.AppendLine("ElapsedSeconds,UtcIsoTime,EventName,Details");
        _sessionStartRealtime = Time.realtimeSinceStartup;
        LogEvent("SessionInitialized", $"Participant={participantId};Group={conditionGroup}");
    }

    public void LogEvent(string eventName, string details = "")
    {
        float elapsed = Time.realtimeSinceStartup - _sessionStartRealtime;
        string utcNow = DateTime.UtcNow.ToString("o");
        string safeDetails = details.Replace(",", ";").Replace("\n", " ");
        _csvBuilder.AppendLine($"{elapsed:F3},{utcNow},{eventName},{safeDetails}");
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