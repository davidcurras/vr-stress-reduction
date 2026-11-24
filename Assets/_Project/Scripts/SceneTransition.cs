using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "Scene_1_BosqueVR";

    public void LoadNextScene()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}