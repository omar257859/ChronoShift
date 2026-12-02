using UnityEngine;

// Sun-disc saw (GDD 4.1.5): spins and slides between two points. Jump over it.
public class SawTrap : MonoBehaviour
{
    public float leftX = -3f;
    public float rightX = 3f;
    public float speed = 2.5f;
    public float spinSpeed = 360f;
    public Transform visual;              //the rotating sprite

    private bool movingRight = true;

    void Update()
    {
        Vector3 p = transform.position;
        p.x += (movingRight ? 1f : -1f) * speed * Time.deltaTime;
        if (p.x >= rightX) { p.x = rightX; movingRight = false; }
        if (p.x <= leftX) { p.x = leftX; movingRight = true; }
        transform.position = p;

        if (visual != null)
            visual.Rotate(0f, 0f, (movingRight ? -1f : 1f) * spinSpeed * Time.deltaTime);
    }
}
