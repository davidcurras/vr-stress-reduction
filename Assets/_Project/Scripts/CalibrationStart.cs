using UnityEngine;
using UnityEngine.SceneManagement;

public class CalibrationStart : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "Scene_1_BosqueVR";

    public void StartExperience()
    {
        SceneManager.LoadScene(targetSceneName);
    }
}