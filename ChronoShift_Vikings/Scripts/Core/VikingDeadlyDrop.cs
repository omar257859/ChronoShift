using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 5 DeadlyDrop: a trigger under the pits. Falling in sends the player back to the checkpoint.
    public class VikingDeadlyDrop : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                VikingPlayerStats stats = other.GetComponent<VikingPlayerStats>();
                if (stats != null && !stats.IsDead) FindObjectOfType<VikingLevelManager>().RespawnPlayer();
                return;
            }

            // An enemy that falls into a pit is removed.
            VikingEnemyController enemy = other.GetComponentInParent<VikingEnemyController>();
            if (enemy != null) Destroy(enemy.gameObject);
        }
    }
}
