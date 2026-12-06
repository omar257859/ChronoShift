using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 5 Checkpoint: updates the LevelManager's currentCheckpoint when the player passes it.
    // Activating a checkpoint also restores health (design document).
    public class VikingCheckpoint : MonoBehaviour
    {
        public SpriteRenderer flag;
        public Sprite flagOff;
        public Sprite flagOn;
        public AudioClip checkpointSound;
        public bool isBossCheckpoint;

        VikingLevelManager levelManager;

        void Start()
        {
            levelManager = FindObjectOfType<VikingLevelManager>();
            SetFlag(levelManager != null && levelManager.currentCheckpoint == gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            if (levelManager.currentCheckpoint != gameObject)
            {
                levelManager.SetCheckpoint(gameObject);
                SetFlag(true);
                if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(checkpointSound);
                if (isBossCheckpoint && levelManager.dialogueManager != null)
                    levelManager.dialogueManager.ShowMessage("Boss checkpoint. The Viking Warlord waits inside the fortress.", 3f);
            }

            VikingPlayerStats stats = other.GetComponent<VikingPlayerStats>();
            if (stats != null) stats.RestoreHealth();
        }

        public void SetFlag(bool on)
        {
            if (flag != null) flag.sprite = on ? flagOn : flagOff;
        }
    }
}
