using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChronoShift.Vikings
{
    // Lab 5 LevelManager: remembers the current checkpoint and respawns the player there.
    // Also shows the game over panel (Lab 8), and handles the boss, fragment and portal.
    public class VikingLevelManager : MonoBehaviour
    {
        // GameProgress index of the Vikings fragment (0 Egypt ... 5 Vikings, the final level)
        public const int FragmentIndex = 5;

        public GameObject currentCheckpoint;
        public VikingPlayerController player;
        public VikingCameraFollow cameraFollow;
        public VikingDialogueManager dialogueManager;
        public GameObject gameOverPanel;

        [Header("Boss and exit")]
        public VikingWarlord boss;
        public BossArenaTrigger bossArena;
        public VikingPortal portal;

        [Header("Scenes (File > Build Settings)")]
        public string mainMenuSceneName = "MainMenu";

        [Header("Ending (Vikings is the last level)")]
        [TextArea(2, 4)]
        public string victoryMessage = "All 6 Chrono fragments recovered! The Chrono Device is whole again and time is safe. Thank you for playing ChronoShift!";
        [TextArea(2, 4)]
        public string missingFragmentsMessage = "The Viking fragment is yours, but the Chrono Device still needs the fragments from the other eras. Go back and find them!";
        public float victoryMessageTime = 6f;

        [Header("Story")]
        [TextArea(2, 4)]
        public string[] introSentences =
        {
            "A snowy Viking village... the Chrono Device signal points east, toward the Warlord's fortress.",
            "Watch out for wooden spikes, swinging axes and falling rocks. Recover the last Chrono fragment!"
        };

        void Start()
        {
            Time.timeScale = 1f;
            // Fragments collected in the other levels (team GameProgress, saved with PlayerPrefs)
            VikingPlayerStats.fragments = GameProgress.FragmentCount();
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (dialogueManager != null && introSentences.Length > 0) dialogueManager.Set(introSentences);
        }

        public void SetCheckpoint(GameObject checkpoint)
        {
            if (currentCheckpoint != null && currentCheckpoint != checkpoint)
            {
                VikingCheckpoint old = currentCheckpoint.GetComponent<VikingCheckpoint>();
                if (old != null) old.SetFlag(false);
            }
            currentCheckpoint = checkpoint;
        }

        // Lab 5: put the player back at the last checkpoint (full health)
        public void RespawnPlayer()
        {
            Time.timeScale = 1f;
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (boss != null && !boss.IsDead)
            {
                boss.ResetBoss();
                if (bossArena != null) bossArena.ResetArena();
            }
            player.Respawn(currentCheckpoint.transform.position + new Vector3(0f, 0.3f, 0f));
            player.GetComponent<VikingPlayerStats>().Revive();
            if (cameraFollow != null) cameraFollow.SnapToTarget();
        }

        public void PlayerDied()
        {
            StartCoroutine(ShowGameOver());
        }

        IEnumerator ShowGameOver()
        {
            yield return new WaitForSeconds(1.2f);
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }

        public void BossDefeated()
        {
            if (bossArena != null) bossArena.OpenGate();
            if (dialogueManager != null)
                dialogueManager.ShowMessage("The Viking Warlord has fallen! The Chrono fragment is glowing where he stood.", 4f);
        }

        public void FragmentCollected()
        {
            if (portal != null) portal.Open();
            if (dialogueManager != null)
                dialogueManager.ShowMessage("Fragment recovered! " + VikingPlayerStats.fragments + "/6. The portal home is open at the end of the fortress.", 5f);
        }

        // The end of the game: the player went through the last portal.
        public void FinishGame()
        {
            player.canMove = false;
            StartCoroutine(ShowVictory());
        }

        IEnumerator ShowVictory()
        {
            string message = GameProgress.FragmentCount() >= GameProgress.TotalFragments ? victoryMessage : missingFragmentsMessage;
            if (dialogueManager != null) dialogueManager.ShowMessage(message, victoryMessageTime);
            yield return new WaitForSeconds(victoryMessageTime);
            // Back to the main menu if the team added it to Build Settings, otherwise stay on the ending.
            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName)) LoadMainMenu();
        }

        // Lab 8: scene transitions

        public void LoadMainMenu()
        {
            LoadScene(mainMenuSceneName);
        }

        void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning("Scene '" + sceneName + "' is not in File > Build Settings yet.");
                if (dialogueManager != null)
                    dialogueManager.ShowMessage("Scene \"" + sceneName + "\" is not in File > Build Settings yet.", 3f);
            }
        }
    }
}
