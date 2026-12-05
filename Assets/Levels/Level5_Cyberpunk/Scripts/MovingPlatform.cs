using System.Collections.Generic;
using UnityEngine;

// Metal platform that moves between point A (its start) and point B, and carries whoever stands on it.
// A short pause at each end gives the player time to jump on / off.
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public Vector2 offset = new Vector2(6f, 0f);   // B = start + offset
    public float speed = 2.2f;
    public float waitAtEnds = 0.6f;

    private Rigidbody2D rb;
    private Vector2 a, b;
    private float t;            // 0..1 along the path
    private int dir = 1;
    private float wait;
    private readonly Dictionary<Rigidbody2D, float> riders = new Dictionary<Rigidbody2D, float>();

    public Vector2 PointA { get { return a; } }
    public Vector2 PointB { get { return b; } }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true;
        a = transform.position;
        b = a + offset;
    }

    void FixedUpdate()
    {
        Vector2 before = rb.position;
        if (wait > 0f) wait -= Time.fixedDeltaTime;
        else
        {
            float length = Mathf.Max(0.01f, offset.magnitude);
            t += dir * speed * Time.fixedDeltaTime / length;
            if (t >= 1f) { t = 1f; dir = -1; wait = waitAtEnds; }
            if (t <= 0f) { t = 0f; dir = 1; wait = waitAtEnds; }
        }
        Vector2 target = Vector2.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
        rb.MovePosition(target);
        Vector2 delta = target - before;

        // carry the riders (only the ones that touched the top of the platform in the last physics step)
        var gone = new List<Rigidbody2D>();
        foreach (var kv in riders)
        {
            if (kv.Key == null || Time.fixedTime - kv.Value > Time.fixedDeltaTime * 2.5f) { gone.Add(kv.Key); continue; }
            kv.Key.position += delta;
        }
        foreach (var g in gone) riders.Remove(g);
    }

    void OnCollisionStay2D(Collision2D c)
    {
        Rigidbody2D other = c.rigidbody;
        if (other == null || other.bodyType != RigidbodyType2D.Dynamic) return;
        // standing on top: the other body is above the platform's centre
        if (other.position.y > rb.position.y - 0.05f) riders[other] = Time.fixedTime;
    }
}
