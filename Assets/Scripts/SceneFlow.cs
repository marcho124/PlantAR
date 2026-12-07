using UnityEngine;
using UnityEngine.SceneManagement;

// Mengatur perpindahan scene aplikasi (Menu -> AR -> Credits) dan keluar aplikasi.
public class SceneFlow : MonoBehaviour
{
    [Header("Nama Scene (Sesuai Build Settings)")]
    [SerializeField] private string menuSceneName = "Menu";
    [SerializeField] private string arSceneName = "AR";
    [SerializeField] private string creditsSceneName = "Credits";

    public void GoToMenu()
    {
        LoadSceneSafe(menuSceneName);
    }

    public void GoToAR()
    {
        LoadSceneSafe(arSceneName);
    }

    public void GoToCredits()
    {
        LoadSceneSafe(creditsSceneName);
    }

    public void LoadSceneSafe(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        SceneManager.LoadScene(sceneName);
    }

    public void QuitApp()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
