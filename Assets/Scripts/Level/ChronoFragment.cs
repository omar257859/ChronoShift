using UnityEngine;

// The Chrono Device fragment dropped by the boss. Floats up and down and glows.
public class ChronoFragment : MonoBehaviour
{
    public int fragmentIndex = 0;
    public Transform visual;
    public Transform glow;
    private Vector3 startPos;
    private bool collected;

    void OnEnable()
    {
        if (visual != null) startPos = visual.localPosition;
    }

    void Update()
    {
        if (visual != null)
            visual.localPosition = startPos + Vector3.up * Mathf.Sin(Time.time * 2.5f) * 0.15f;
        if (glow != null)
        {
            float s = 1.6f + Mathf.Sin(Time.time * 4f) * 0.2f;
            glow.localScale = new Vector3(s, s, 1f);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;
        collected = true;
        FindObjectOfType<LevelManager>().FragmentCollected();
        gameObject.SetActive(false);
    }
}
