using UnityEngine;

// moves, grows and fades a sprite, then deletes it
public class FadeAndMove : MonoBehaviour
{
    public float life = 0.5f, growth = 1f, spin = 0f;
    public Vector2 velocity;
    private float t;
    private SpriteRenderer sr;
    private Color start;
    private Vector3 startScale;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        start = sr.color;
        startScale = transform.localScale;
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = t / life;
        transform.position += (Vector3)velocity * Time.deltaTime;
        transform.localScale = startScale * Mathf.Max(0.05f, 1f + growth * k);
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        sr.color = new Color(start.r, start.g, start.b, start.a * (1f - k));
        if (t >= life) Destroy(gameObject);
    }
}
