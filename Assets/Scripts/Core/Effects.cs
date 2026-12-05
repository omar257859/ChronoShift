using UnityEngine;

// Small visual effects made from sprites (no particle system needed):
// dust puffs under the feet, the sword slash arc, hit sparks.
public class Effects : MonoBehaviour
{
    public static Effects Instance;

    public Sprite puffSprite;     //soft round glow
    public Sprite slashSprite;    //white arc

    void Awake()
    {
        Instance = this;
    }

    // dust when running / landing
    public static void Dust(Vector3 position, int count, float size)
    {
        if (Instance == null || Instance.puffSprite == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 vel = new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.3f, 1.0f));
            Spawn(Instance.puffSprite, position + new Vector3(Random.Range(-0.2f, 0.2f), 0.05f, 0f),
                  size * Random.Range(0.8f, 1.2f), new Color(0.93f, 0.8f, 0.55f, 0.75f), 0.45f, vel, 1.8f, 0f, 49);
        }
    }

    // white arc in front of the player when he swings the sword
    public static void Slash(Vector3 position, bool facingRight)
    {
        if (Instance == null || Instance.slashSprite == null) return;
        GameObject go = Spawn(Instance.slashSprite, position, 1.9f, new Color(1f, 1f, 0.9f, 0.95f), 0.16f, Vector2.zero, 0.25f,
                              facingRight ? -360f : 360f, 52);
        go.GetComponent<SpriteRenderer>().flipX = !facingRight;
    }

    // golden sparks when something is hit
    public static void Hit(Vector3 position)
    {
        Spark(position, new Color(1f, 0.85f, 0.3f, 1f), 5);
    }

    // sparks of any colour (cyan electricity, pink energy...)
    public static void Spark(Vector3 position, Color color, int count)
    {
        if (Instance == null || Instance.puffSprite == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(2f, 4f);
            Spawn(Instance.puffSprite, position, Random.Range(0.25f, 0.4f), color, 0.25f, vel, -0.8f, 0f, 53);
        }
    }

    // blue afterimage of a character (used while the player dodges)
    public static void Ghost(SpriteRenderer source, Vector3 position, Vector3 scale)
    {
        if (Instance == null || source == null || source.sprite == null) return;
        GameObject go = Spawn(source.sprite, position, 1f, new Color(0.45f, 0.75f, 1f, 0.55f), 0.25f, Vector2.zero, 0f, 0f, source.sortingOrder - 1);
        go.transform.localScale = scale;
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        sr.flipX = source.flipX;
    }

    static GameObject Spawn(Sprite sprite, Vector3 pos, float size, Color color, float life, Vector2 velocity, float growth, float spin, int order)
    {
        GameObject go = new GameObject("FX");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * size;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        FadeAndMove f = go.AddComponent<FadeAndMove>();
        f.life = life; f.velocity = velocity; f.growth = growth; f.spin = spin;
        return go;
    }
}
