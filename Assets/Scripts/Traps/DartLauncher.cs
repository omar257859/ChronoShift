using UnityEngine;

// Dart launcher (GDD 4.1.5, Ancient Egypt): "pass launchers between shots".
// Cycle: safe -> warning (red flash, 1 s) -> fire a dart. Only works when the player is near.
public class DartLauncher : MonoBehaviour
{
    public GameObject dartPrefab;
    public Transform muzzle;              //where the dart appears
    public Vector2 shootDirection = Vector2.left;
    public float safeTime = 1.6f;
    public float warningTime = 1.0f;      //"at least one second of warning"
    public float activationRange = 14f;
    public SpriteRenderer sr;

    private float timer;
    private bool warning;
    private Transform player;

    void Start()
    {
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        PlayerStats ps = FindObjectOfType<PlayerStats>();
        if (ps != null) player = ps.transform;
        timer = safeTime;
    }

    void Update()
    {
        if (player == null) return;
        if (Mathf.Abs(player.position.x - transform.position.x) > activationRange)
        {
            sr.color = Color.white;
            warning = false;
            timer = safeTime;
            return;
        }

        timer -= Time.deltaTime;
        if (!warning)
        {
            sr.color = Color.white;
            if (timer <= 0f) { warning = true; timer = warningTime; }
        }
        else
        {
            // warning state: flashing red
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), Mathf.PingPong(Time.time * 8f, 1f));
            if (timer <= 0f)
            {
                Fire();
                warning = false;
                timer = safeTime;
            }
        }
    }

    void Fire()
    {
        if (dartPrefab == null) return;
        GameObject dart = Instantiate(dartPrefab, muzzle != null ? muzzle.position : transform.position, Quaternion.identity);
        Projectile p = dart.GetComponent<Projectile>();
        if (p != null) p.direction = shootDirection;
        AudioManager.Play("dart");
    }
}
