using UnityEngine;

// Small trigger helpers used in Level 1.
// Base class: does something once when the player walks into the trigger.
public abstract class PlayerTriggerZone : MonoBehaviour
{
    public bool onlyOnce = true;
    private bool used;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (onlyOnce && used) return;
        used = true;
        OnPlayerEnter();
    }

    protected abstract void OnPlayerEnter();
}
