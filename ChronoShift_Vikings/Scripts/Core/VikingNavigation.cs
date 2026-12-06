using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 8 NavigationController: functions for the buttons' OnClick() lists.
    // Escape pauses the game (design document).
    public class VikingNavigation : MonoBehaviour
    {
        public GameObject pausePanel;
        public GameObject gameOverPanel;

        bool paused;

        void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        void Update()
        {
            bool gameOver = gameOverPanel != null && gameOverPanel.activeSelf;
            if (Input.GetKeyDown(KeyCode.Escape) && !gameOver)
            {
                if (paused) onClickResume();
                else Pause();
            }
        }

        void Pause()
        {
            paused = true;
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
        }

        public void onClickResume()
        {
            paused = false;
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
        }

        public void onClickRetry()
        {
            FindObjectOfType<VikingLevelManager>().RespawnPlayer();
        }

        public void onClickMainMenu()
        {
            paused = false;
            FindObjectOfType<VikingLevelManager>().LoadMainMenu();
        }

        public void onClickQuit()
        {
            Application.Quit();
        }

        public void onVolumeChanged(float value)
        {
            AudioListener.volume = value;
        }
    }
}
