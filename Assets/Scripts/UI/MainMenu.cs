using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main Menu (opens after the Intro cut-scene): PLAY, WATCH INTRO, RESET PROGRESS, QUIT
public class MainMenu : MonoBehaviour
{
    public Text progressText;
    public string firstLevel = "Level1";
    public string introScene = "Intro";

    void Start()
    {
        Time.timeScale = 1f;
        RefreshProgress();
    }

    void RefreshProgress()
    {
        if (progressText != null)
            progressText.text = "Chrono Device fragments: " + GameProgress.FragmentCount() + " / " + GameProgress.TotalFragments;
    }

    public void Play()
    {
        AudioManager.Play("click");
        SceneManager.LoadScene(firstLevel);
    }

    // watch the opening cut-scene again
    public void WatchIntro()
    {
        AudioManager.Play("click");
        SceneManager.LoadScene(introScene);
    }

    public void ResetProgress()
    {
        GameProgress.ResetProgress();
        RefreshProgress();
        AudioManager.Play("click");
    }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
