using UnityEngine;

// Starts the boss fight when the player walks into the arena.
// Not "only once": after a retry from the checkpoint the fight must start again.
public class BossArenaTrigger : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            FindObjectOfType<LevelManager>().StartBossFight();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            FindObjectOfType<LevelManager>().StartBossFight();
    }
}
