using UnityEngine;

public class Guard : MonoBehaviour
{
    public enum Role
    {
        Rogue, Scout, Shadow
    }
    public Role role;
    public Sprite[] frames;
    public float left, right;
    public int hp;
    public int MaxHealth => Boss ? 10 : 5;
    public bool SecondPhase => Boss && hp <= MaxHealth / 2;
    bool followUp;
    public bool Boss => role == Role.Shadow;
    bool ranged => role == Role.Scout;
    public Vector2 P => transform.position;
    Journey g => Journey.instance;
    SpriteRenderer art;
    public enum Action
    {
        Wait, Chase, Warn, Strike, Recover, Dead
    }
    public Action state;
    float timer, blink;
    int sign = -1;
    float Reach => Boss ? 2.55f : 1.6f;
    void Awake()
    {
        art = GetComponent<SpriteRenderer>();
        hp = MaxHealth;
    }
    void Update()
    {
        if (!g.Playing || (Boss && !g.arena))
            return;
        float dt = Time.deltaTime;
        timer -= dt;
        blink -= dt;
        if (hp <= 0)
        {
            art.sprite = frames[7];
            art.color = new Color(1, 1, 1, Mathf.Clamp01(timer * 2));
            if (timer < 0)
                gameObject.SetActive(false);
            return;
        }
        Vector2 delta = g.hero.P - P;
        float distance = Mathf.Abs(delta.x);
        if (state == Action.Wait || state == Action.Chase)
        {
            sign = delta.x < 0 ? -1 : 1;
            state = Action.Wait;
            if (Boss || distance < 7)
            {
                if (distance < (ranged ? 6 : Reach - .22f))
                {
                    state = Action.Warn;
                    timer = Boss ? (SecondPhase ? .54f : .62f) : .47f;
                    g.Note(Boss ? 160 : 245, 75);
                }
                else
                {
                    state = Action.Chase;
                    transform.position = new Vector3(Mathf.Clamp(P.x + sign * dt * (Boss ? 5f : 3.5f), left, right), P.y);
                }
            }
        }
        else if (state == Action.Warn && timer <= 0)
        {
            state = Action.Strike;
            timer = .24f;
            if (ranged)
                g.Shoot(P + Vector2.up * .76f, sign, 1);
            else
            {
                g.Swipe(P, sign, Reach, Journey.rose);
                g.Note(350, -305);
                if (distance < Reach && delta.x * sign > -.36f && Mathf.Abs(delta.y) < 1.36f)
                    g.hero.Damage(Boss ? 2 : 1);
            }
        }
        else if (state == Action.Strike && timer <= 0)
        {
            if (SecondPhase && !followUp)
            {
                followUp = true;
                sign = delta.x < 0 ? -1 : 1;
                state = Action.Warn;
                timer = .62f;
                g.Note(180, 100);
            }
            else
            {
                if (ranged)
                    g.Shoot(P + Vector2.up * .76f, sign, 1);
                followUp = false;
                state = Action.Recover;
                timer = Boss ? (SecondPhase ? .96f : 1.14f) : .78f;
            }
        }
        else if (state == Action.Recover && timer <= 0)
            state = Action.Wait;
        art.flipX = sign < 0;
        art.sprite = frames[blink > 0 ? 6 : state == Action.Warn ? 4 : state == Action.Strike ? 5 : state == Action.Chase ? 1 + (int)(Time.time * 9) % 3 : 0];
        art.color = blink > 0 ? Journey.rose : Color.white;
    }
    public void Hit()
    {
        if (hp <= 0 || !gameObject.activeSelf)
            return;
        if (Boss && state != Action.Recover)
        {
            g.Burst(P + Vector2.up, Journey.gold);
            g.Note(920, -130);
            return;
        }
        blink = .17f;
        g.Burst(P + Vector2.up, Journey.jade);
        g.Note(140, -70);
        g.shake = .09f;
        if (--hp > 0)
            return;
        timer = 1;
        state = Action.Dead;
        g.Drop(this);
    }
}
