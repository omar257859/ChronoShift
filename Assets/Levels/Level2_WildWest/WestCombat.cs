namespace ChronoShiftLevels.West
{
    using UnityEngine;

    public partial class WestTimeline
    {
        public enum CombatState { Approach, WindUp, Attack, Recover, Falling }
        public enum Technique { Shot, Bite, Rush }

        void AddEnemy(WestEnemy e)
        {
            e.home = e.transform.position.x;
            e.floor = e.transform.position.y;
            e.health=e.maxHealth;
            e.direction=e.patrolDirection=-1;
            e.art=e.GetComponent<SpriteRenderer>();
            e.left=e.patrolLimits.x;
            e.right=e.patrolLimits.y;
            e.art.flipX = true;
            enemies.Add(e);
        }

        void SetState(WestEnemy e, CombatState state, float duration)
        {
            e.state = state;
            e.elapsed = 0;
            e.duration = duration;
        }

        void Place(WestEnemy e, float x, float rise = 0)
        {
            e.transform.position = new Vector3(Mathf.Clamp(x, e.left, e.right), e.floor + rise, 0);
        }

        public void EnemyStep(WestEnemy e)
        {
            if (!e.transform.gameObject.activeSelf) return;
            if (Time.timeScale == 0) return;
            if (e.health > 0 && (e.boss || e.sheet == "Snake") &&
                Mathf.Abs(boy.position.x - e.transform.position.x) < (e.boss ? .92f : .60f) &&
                Mathf.Abs(boy.position.y - e.floor) < (e.boss ? 1.3f : .63f))
                stats.TakeDamage(e.boss ? 2 : 1);
            e.elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(e.elapsed / Mathf.Max(.01f, e.duration));
            switch (e.state)
            {
                case CombatState.Approach:
                    Approach(e);
                    break;
                case CombatState.WindUp:
                    e.art.color = Color.Lerp(Color.white, new Color(1,.65f,.38f),t);
                    // Shift the weight onto the back foot before committing.
                    Place(e, e.origin - e.direction * .26f * Mathf.Sin(t * Mathf.PI * .5f));
                    if(t >= 1) Launch(e);
                    break;
                case CombatState.Attack:
                    ExecuteAttack(e,t);
                    break;
                case CombatState.Recover:
                    e.art.color = e.boss ? new Color(.81f,.95f,1) : Color.white;
                    if (e.boss)
                    {
                        // Settle before turning back across the arena.
                        if (t > .42f) e.direction = e.origin > e.home ? -1f : 1f;
                    }
                    else Place(e, e.origin - e.direction * .36f * Mathf.SmoothStep(0,1,t));
                    if(t >= 1)
                    {
                        e.art.color = Color.white;
                        SetState(e,CombatState.Approach,0);
                    }
                    break;
                case CombatState.Falling:
                    float fall = Mathf.Clamp01(t / .72f);
                    Place(e,e.origin - e.direction * .7f * Mathf.SmoothStep(0,1,fall), .17f * Mathf.Sin(fall * Mathf.PI));
                    e.transform.rotation = Quaternion.Euler(0,0,e.direction * 23f * Mathf.Sin(fall * Mathf.PI));
                    e.art.color = Color.Lerp(Color.white,new Color(.79f,.75f,.73f),fall);
                    if(t >= 1 && e.DefeatClipFinished) e.gameObject.SetActive(false);

                    break;
            }
        }

        void Approach(WestEnemy e)
        {
            float dx = boy.position.x - e.transform.position.x;
            float distance = Mathf.Abs(dx);
            bool sameDeck = boy.position.x >= e.left - 1.5f && boy.position.x <= e.right + 1.5f;
            bool engaged = sameDeck && (e.boss ? checkpoint : distance < 8);
            float velocity;
            if (!engaged)
            {
                float radius = e.boss ? 1.8f : 1.3f;
                if (e.transform.position.x <= e.home-radius) e.patrolDirection=1;
                if (e.transform.position.x >= e.home+radius) e.patrolDirection=-1;
                e.direction=e.patrolDirection;
                velocity=e.direction*(e.boss ? 1.25f : 1.55f);
            }
            else
            {
                if (e.boss)
                {
                    float x = e.transform.position.x;
                    e.direction = x < e.left + 3f ? 1 : x > e.right - 3f ? -1 : Mathf.Sign(dx);
                    BeginWindUp(e);
                    return;
                }
                if(distance>.08f) e.direction=Mathf.Sign(dx);
                bool spear=e.sheet=="Snake";
                float startRange=spear ? 1.5f : 6.8f;
                if (distance<=startRange && Mathf.Abs(boy.position.y-e.floor)<2.85f)
                {
                    BeginWindUp(e);
                    return;
                }
                velocity=e.direction*(spear ? 2.45f : 3.1f);
            }
            float before=e.transform.position.x;
            Place(e,before + velocity*Time.deltaTime);
            e.walkSpeed = Mathf.Abs(e.transform.position.x-before) / Mathf.Max(.0001f, Time.deltaTime);
        }

        void BeginWindUp(WestEnemy e)
        {
            e.technique = e.boss ? Technique.Rush : e.sheet == "Snake" ? Technique.Bite : Technique.Shot;
            e.origin = e.transform.position.x;
            e.hit = false;
            SetState(e, CombatState.WindUp, e.boss ? .48f : e.technique == Technique.Shot ? .55f : .22f);
        }

        void Launch(WestEnemy e)
        {
            e.origin = e.transform.position.x;
            float travel = e.technique == Technique.Bite ? .85f : 0f;
            e.target = Mathf.Clamp(e.origin + e.direction * travel, e.left, e.right);
            float duration = .28f;
            if (e.boss)
            {
                e.target = e.direction > 0 ? e.right - 1.25f : e.left + 1.25f;
                duration = .18f + Mathf.Abs(e.target - e.origin) / (e.health <= 3 ? 9.3f : 8f);
            }
            SetState(e, CombatState.Attack, duration);
            e.art.color = Color.white;
            if (e.technique != Technique.Bite)
            {
                Vector2 muzzle = new Vector2(e.origin + .52f * e.direction, e.floor + (e.boss ? 1.36f : 1.03f));
                var round = Instantiate(shotPrefab, muzzle, Quaternion.identity);
                round.direction = e.direction;
                round.speed = e.boss ? 12f : 8f;
                round.travelDistance = 13f;
                sound.effects.PlayOneShot(Resources.Load<AudioClip>("Frontier/Report"), .28f);
            }
        }

        public Bullet shotPrefab;

        void ExecuteAttack(WestEnemy e, float t)
        {
            if (e.boss)
            {
                float progress = Mathf.Clamp01((e.elapsed - .18f) / (e.duration - .18f));
                float x = Mathf.SmoothStep(e.origin, e.target, progress);
                e.walkSpeed = Mathf.Abs(x - e.transform.position.x) / Mathf.Max(.001f, Time.deltaTime);
                float stride = Mathf.Sin((x - e.origin) * 2.75f);
                Place(e, x, .055f * stride * stride * Mathf.Sin(Mathf.PI * progress));
                if (progress >= 1f) e.walkSpeed = 0;
            }
            else Place(e, Mathf.SmoothStep(e.origin, e.target, t));
            if (t < 1) return;
            e.origin = e.transform.position.x;
            SetState(e, CombatState.Recover, e.boss ? (e.health <= 3 ? .48f : .68f) : 1.05f);
        }
    }

}
