using UnityEngine;

// Lab 5: invisible trigger at the bottom of every pit.
// Flowchart: "Dead or fallen? -> Retry level"
public class DeadlyDrop : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            PlayerStats ps = other.GetComponent<PlayerStats>();
            if (ps != null) ps.FallDeath();
        }
        else if (other.GetComponentInParent<EnemyHealth>() != null)
        {
            Destroy(other.GetComponentInParent<EnemyHealth>().gameObject);
        }
    }
}
