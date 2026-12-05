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

    // PLAY = continue: the first level whose fragment is not collected yet
    public void Play()
    {
        AudioManager.Play("click");
        for (int i = 0; i < GameProgress.TotalFragments; i++)
        {
            if (!GameProgress.HasFragment(i))
            {
                string scene = "Level" + (i + 1);
                SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded(scene) ? scene : firstLevel);
                return;
            }
        }
        SceneManager.LoadScene(firstLevel);
    }

    // level select buttons 1..6
    public void LoadLevel(int number)
    {
        AudioManager.Play("click");
        string scene = "Level" + number;
        if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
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
