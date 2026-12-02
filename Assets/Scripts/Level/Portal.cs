using UnityEngine;

// Portal to the next timeline. Sealed (grey) until the fragment is collected.
public class Portal : MonoBehaviour
{
    public SpriteRenderer sr;
    public SpriteRenderer glow;
    public bool isActive;
    private float messageCooldown;

    public void SetActive(bool active)
    {
        isActive = active;
        if (sr != null) sr.color = active ? Color.white : new Color(0.35f, 0.35f, 0.4f, 0.8f);
        if (glow != null) glow.enabled = active;
    }

    void Update()
    {
        messageCooldown -= Time.deltaTime;
        if (isActive && sr != null)
        {
            float s = 1f + Mathf.Sin(Time.time * 4f) * 0.05f;
            sr.transform.localScale = new Vector3(s, s, 1f);
            if (glow != null) glow.transform.Rotate(0f, 0f, 90f * Time.deltaTime);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (isActive)
        {
            FindObjectOfType<LevelManager>().LevelComplete();
        }
        else if (messageCooldown <= 0f && UIManager.Instance != null)
        {
            messageCooldown = 3f;
            UIManager.Instance.ShowMessage("The portal is sealed.\nDefeat the Cursed Pharaoh and recover the fragment first.", 3f);
        }
    }
}
