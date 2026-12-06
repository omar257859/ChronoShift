using UnityEngine;

public class Traveler : MonoBehaviour
{
    public float speed = 6.6f, leap = 13;
    public int health = 5, facing = 1;
    public float shield;
    public float dashDistance = 4.2f, dashCooldown = 1.5f;
    public float dashRemaining
    {
        get; private set;
    }
    public bool grounded;
    public Rigidbody2D body;
    public Animator animator;
    public SpriteRenderer art;
    float coyote, buffer, attack, hurt, dodge, dodgeReady;
    string pose;
    public Vector2 P => body.position;
    Journey game => Journey.instance;

    void Update()
    {
        if (!game.Playing)
            return;
        Move(Input.GetAxisRaw("Horizontal"), Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W),
            Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.UpArrow) || Input.GetKeyUp(KeyCode.W),
            Input.GetKey(KeyCode.J) || Input.GetMouseButton(0), Input.GetKeyDown(KeyCode.K), Input.GetKeyDown(KeyCode.LeftShift));
    }
    public void Move(float dir, bool jump, bool cut, bool slash, bool dash, bool evade)
    {
        float dt = Time.deltaTime;
        shield -= dt;
        attack -= dt;
        hurt -= dt;
        dashRemaining = Mathf.Max(0, dashRemaining - dt);
        dodge -= dt;
        dodgeReady -= dt;
        grounded = body.velocity.y <= .15f && Physics2D.OverlapBox(P + Vector2.down * .025f, new Vector2(.48f, .11f), 0, 1 << 8);
        coyote = grounded ? .1f : coyote - dt;
        buffer = jump ? .14f : buffer - dt;
        if (dir != 0 && (dodge <= 0 || dash))
            facing = dir > 0 ? 1 : -1;
        if (evade && dodgeReady <= 0)
        {
            dodge = .19f;
            dodgeReady = 1;
            shield = Mathf.Max(shield, .31f);
            game.Burst(P, Journey.jade);
            game.Note(360, -250);
        }
        if (dash && dashRemaining <= 0)
            Blink();
        float vx = dodge > 0 ? facing * 11 : dir * speed;
        float vy = body.velocity.y;
        if (coyote > 0 && buffer > 0)
        {
            vy = leap;
            coyote = buffer = -1;
            grounded = false;
            game.Note(280, 220);
        }
        if (cut && vy > 5)
            vy = 5;
        body.velocity = new Vector2(vx, vy);
        if (slash && attack <= 0 && dodge <= 0)
        {
            attack = .38f;
            pose = null;
            game.Swipe(P, facing, 1.75f, Journey.gold);
            game.Note(490, -420);
            foreach (var e in game.guards)
            {
                Vector2 d = e.P - P;
                if (d.x * facing > -.4f && Mathf.Abs(d.x) < 1.85f && Mathf.Abs(d.y) < 1.25f)
                    e.Hit();
            }
        }
        art.color = shield > 0 && Mathf.Repeat(shield, .14f) < .07f ? new Color(.5f, 1, 1, .53f) : Color.white;
        Animate(hurt > 0 ? "Hurt" : attack > .08f ? "Attack" : !grounded ? vy > 0 ? "JumpRise" : "JumpFall" : vx != 0 ? "Run" : "Idle");
        if (P.y < -3.4f)
            Damage(5, true);
    }
    void Blink()
    {
        Vector2 start = P;
        Vector2 direction = Vector2.right * facing;
        var shape = GetComponent<CapsuleCollider2D>();
        // Leave clearance under the feet so level floor seams do not block travel.
        var hit = Physics2D.CapsuleCast(start + shape.offset, shape.size - Vector2.up * .05f,
            shape.direction, 0, direction, dashDistance, 1 << 8);
        float range = hit.collider ? Mathf.Max(0, hit.distance - .04f) : dashDistance;
        Vector2 end = start + direction * range;
        end.x = Mathf.Clamp(end.x, game.arena && game.boss.hp > 0 ? 170 : -4, 191);
        if ((end.x - start.x) * facing < .06f)
            return;

        dashRemaining = dashCooldown;
        shield = Mathf.Max(shield, .22f);
        dodge = 0;
        body.position = end;
        game.Burst(start + Vector2.up * .65f, Journey.jade);
        game.Burst(end + Vector2.up * .65f, Journey.gold);
        game.Note(320, 690);
        StartCoroutine(Afterimages(start, end));
    }
    System.Collections.IEnumerator Afterimages(Vector2 start, Vector2 end)
    {
        int count = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(start, end)), 1, 5);
        var echoes = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var r = echoes[i] = new GameObject("Dash echo").AddComponent<SpriteRenderer>();
            r.transform.position = Vector2.Lerp(start, end, i / (float)count);
            r.transform.localScale = art.transform.lossyScale;
            r.sprite = art.sprite;
            r.flipX = art.flipX;
            r.sortingOrder = art.sortingOrder - 1;
        }
        for (float t = 0; t < .32f; t += Time.deltaTime)
        {
            for (int i = 0; i < count; i++)
                echoes[i].color = new Color(.35f, 1, 1, .65f * Mathf.Clamp01(1 - t / (.16f + i * .04f)));
            yield return null;
        }
        foreach (var r in echoes)
            Destroy(r.gameObject);
    }
    void Animate(string motion)
    {
        string next = motion + (facing < 0 ? "_Left" : "_Right");
        if (next == pose)
            return;
        pose = next;
        animator.Play(next, 0, 0);
    }
    public void Damage(int amount, bool fall = false)
    {
        if (!game.Playing || (shield > 0 && !fall))
            return;
        shield = 1.3f;
        hurt = .22f;
        health = Mathf.Max(0, health - amount);
        game.Burst(P + Vector2.up, Journey.rose);
        game.Note(200, -145);
        game.shake = .17f;
        if (health == 0)
        {
            art.color = Color.white;
            Animate("Death");
            animator.Update(.45f);
            game.ScreenMode(fall ? "fall" : "dead");
        }
    }
}
