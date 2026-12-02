using UnityEngine;

// Lab 5 (Exercise #15, Step 7), extended:
// touching the checkpoint saves the retry position AND restores full health (GDD 4.1.6).
public class Checkpoint : MonoBehaviour
{
    public string message = "BOSS CHECKPOINT activated - health restored (HP 100)";
    public SpriteRenderer glow;        //lights up when activated
    public SpriteRenderer pillar;
    private bool activated;

    void Start()
    {
        if (glow != null) glow.enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            //go to the Level Manager script, and update the value of CurrentCheckpoint
            FindObjectOfType<LevelManager>().ActivateCheckpoint(this);

            if (!activated)
            {
                activated = true;
                if (glow != null) glow.enabled = true;
                if (pillar != null) pillar.color = new Color(1f, 0.95f, 0.7f);
                AudioManager.Play("checkpoint");
                if (UIManager.Instance != null) UIManager.Instance.ShowMessage(message, 3f);
            }
        }
    }

    void Update()
    {
        if (activated && glow != null)
        {
            float s = 1f + Mathf.Sin(Time.time * 3f) * 0.08f;
            glow.transform.localScale = new Vector3(s, s, 1f) * 2.2f;
        }
    }
}
