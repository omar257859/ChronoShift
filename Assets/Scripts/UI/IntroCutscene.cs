using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Opening Cutscene (GDD 5.2) - the FIRST scene of the game, before the Main Menu.
//  * If a video is set (the team's Higgsfield cut-scene), it plays full screen.
//    Put the video in Assets/Video/Intro.mp4 and run ChronoShift > Build Level 1 again,
//    or drag it into the "Video" slot of this component.
//  * If there is no video yet, the opening story is shown as text pages instead.
//  * Any key / click skips it. At the end the Main Menu opens.
public class IntroCutscene : MonoBehaviour
{
    public VideoClip video;
    public VideoPlayer player;
    public string nextScene = "MainMenu";

    [Header("Text version (used when there is no video)")]
    public GameObject textPanel;
    public Text storyText;
    public Text skipText;

    private int page = -1;
    private float pageTimer;
    private bool leaving;
    private float startTime;

    private readonly string[] pages =
    {
        "A boy starts playing a mysterious video game in his room...",
        "Suddenly the title screen glitches. The monitor turns into a glowing portal and pulls him inside the game!",
        "He wakes up in ANCIENT EGYPT, next to a damaged CHRONO DEVICE with six empty sockets.",
        "\"Each era holds one missing piece. Collect all six fragments to restore the device and return home.\""
    };

    void Start()
    {
        Time.timeScale = 1f;
        startTime = Time.time;

        // automatic test: go straight to Level 1
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest5") >= 0)
        {
            SceneManager.LoadScene("Level5");
            return;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") >= 0)
        {
            SceneManager.LoadScene("Level1");
            return;
        }

        if (video != null && player != null)
        {
            textPanel.SetActive(false);
            player.clip = video;
            player.loopPointReached += vp => Leave();
            player.Play();
        }
        else
        {
            textPanel.SetActive(true);
            NextPage();
        }
    }

    void Update()
    {
        // skip with any key or mouse click (ignore the first half second)
        if (Time.time - startTime > 0.5f && (Input.anyKeyDown))
        {
            if (video != null) Leave();
            else NextPage();
        }

        if (video == null && page >= 0)
        {
            pageTimer -= Time.deltaTime;
            if (pageTimer <= 0f) NextPage();
            // fade in each page
            Color c = storyText.color;
            c.a = Mathf.Clamp01(c.a + Time.deltaTime * 1.5f);
            storyText.color = c;
        }
    }

    void NextPage()
    {
        page++;
        if (page >= pages.Length) { Leave(); return; }
        storyText.text = pages[page];
        Color c = storyText.color; c.a = 0f; storyText.color = c;
        pageTimer = 4.5f;
    }

    void Leave()
    {
        if (leaving) return;
        leaving = true;
        SceneManager.LoadScene(nextScene);
    }
}
