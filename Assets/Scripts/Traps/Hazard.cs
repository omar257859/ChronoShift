using UnityEngine;

// Damages the player on contact while it is active.
// GDD 4.1.5: "Static spikes damage on contact; timed hazards only damage during their active interval."
// Flowchart: "Trap hit: -15 HP"
public class Hazard : MonoBehaviour
{
    public int damage = 15;
    public bool isActive = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        TryDamage(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryDamage(other);
    }

    void TryDamage(Collider2D other)
    {
        if (!isActive || !other.CompareTag("Player")) return;
        PlayerStats ps = other.GetComponent<PlayerStats>();
        if (ps != null) ps.TakeDamage(damage, transform.position.x);
    }
}
