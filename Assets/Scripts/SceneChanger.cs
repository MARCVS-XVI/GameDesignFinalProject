using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
    public void LoadTitleScreen()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Title");
    }

    public void LoadNarrativeScreen()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Narrative");
    }

    public void LoadInstructionsScreen()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Instructions");
    }

    public void LoadCreditsScreen()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Credits");
    }

    public void LoadGameScreen()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Game");
    }

    public void LoadPauseScreen()
    {
        SceneManager.LoadScene("Pause");
    }   

    public void LoadWinScreen()
    {
        SceneManager.LoadScene("Win");
    }

    public void LoadLossScreen()
    {
        SceneManager.LoadScene("Loss");
    }

    public void QuitGame()
    {
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
