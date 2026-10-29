using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public void StartGame()
    {
        Time.timeScale = 1f;
        GameManager.ResetPersistentState();

        if (Application.CanStreamedLevelBeLoaded("GameplayScene"))
        {
            SceneManager.LoadScene("GameplayScene");
        }
        else if (Application.CanStreamedLevelBeLoaded("Game"))
        {
            SceneManager.LoadScene("Game");
        }
        else
        {
            SceneManager.LoadScene(1);
        }
    }

    public void OpenSettings()
    {
        SettingsManager settingsManager = FindAnyObjectByType<SettingsManager>();
        if (settingsManager != null)
        {
            settingsManager.ShowSettings();
        }
    }

    public void OpenAchievements()
    {
        Debug.Log("Achievements panel opened");
    }

    public void QuitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
