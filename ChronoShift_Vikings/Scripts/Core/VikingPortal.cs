using UnityEngine;

namespace ChronoShift.Vikings
{
    // Like the Lab 7 "EntryToLevel2": the portal only works after collecting the fragment.
    // Vikings is the last level, so the portal ends the game.
    public class VikingPortal : MonoBehaviour
    {
        public SpriteRenderer portalRenderer;
        public Sprite closedSprite;
        public Sprite openSprite;
        public AudioClip portalSound;

        bool used;

        void Start()
        {
            portalRenderer.sprite = VikingPlayerStats.vikingFragmentCollected ? openSprite : closedSprite;
        }

        public void Open()
        {
            portalRenderer.sprite = openSprite;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || used) return;
            VikingLevelManager levelManager = FindObjectOfType<VikingLevelManager>();

            if (VikingPlayerStats.vikingFragmentCollected)
            {
                used = true;
                if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(portalSound);
                levelManager.FinishGame();
            }
            else if (levelManager.dialogueManager != null)
            {
                levelManager.dialogueManager.ShowMessage("The portal is closed. Defeat the Viking Warlord to get the fragment first.", 2.5f);
            }
        }
    }
}
