using UnityEngine;
using UnityEngine.UI;

// GDD 4.1.4: "Pressing Escape pauses gameplay and allows the player to resume, adjust audio or exit."
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public Slider volumeSlider;
    public InventoryUI inventory;
    public KeyCode pauseKey = KeyCode.Escape;
    public KeyCode altPauseKey = KeyCode.P;

    public bool IsPaused { get; private set; }

    void Start()
    {
        pausePanel.SetActive(false);
        if (volumeSlider != null)
        {
            volumeSlider.value = AudioListener.volume;
            volumeSlider.onValueChanged.AddListener(AudioManager.SetMasterVolume);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(pauseKey) || Input.GetKeyDown(altPauseKey))
        {
            // in the inventory ESC means "close the inventory" (like the inventory screen design)
            if (inventory != null && inventory.IsOpen)
            {
                inventory.Close();
                return;
            }
            if (UIManager.Instance != null && (UIManager.Instance.IsStoryOpen || UIManager.Instance.IsEndScreenOpen))
                return;

            if (IsPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        IsPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        IsPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        AudioManager.Play("click");
    }

    public void RestartLevel()
    {
        IsPaused = false;
        FindObjectOfType<LevelManager>().RestartLevel();
    }

    public void ExitToMainMenu()
    {
        IsPaused = false;
        FindObjectOfType<LevelManager>().GoToMainMenu();
    }
}
