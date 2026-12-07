namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    public partial class RomanTimeline
    {
        public enum CombatState { Approach, WindUp, Attack, Recover, Falling }
        public enum Technique { Cut, Thrust, Rush, Slam }

        void AddEnemy(RomanEnemy e)
        {
            e.home = e.transform.position.x;
            e.floor = e.transform.position.y;
            e.health=e.maxHealth;
            e.direction=e.patrolDirection=-1;
            e.art=e.GetComponent<SpriteRenderer>();
            e.left=e.patrolLimits.x;
            e.right=e.patrolLimits.y;
            if (e.boss)
            {
                e.marker = new GameObject("Champion landing mark").AddComponent<SpriteRenderer>();
                e.marker.sprite = Resources.Load<Sprite>("Rome/LandingMark");
                e.marker.sortingOrder = 4;
                e.marker.enabled = false;
            }
            e.art.flipX = true;
            enemies.Add(e);
        }

        void SetState(RomanEnemy e, CombatState state, float duration)
        {
            e.state = state;
            e.elapsed = 0;
            e.duration = duration;
        }

        void Place(RomanEnemy e, float x, float rise = 0)
        {
            e.transform.position = new Vector3(Mathf.Clamp(x, e.left, e.right), e.floor + rise, 0);
        }

        public void EnemyStep(RomanEnemy e)
        {
            if (!e.transform.gameObject.activeSelf) return;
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
                    Place(e, e.origin - e.direction * .36f * Mathf.SmoothStep(0,1,t));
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

        void Approach(RomanEnemy e)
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
                if(distance>.08f) e.direction=Mathf.Sign(dx);
                bool spear=e.sheet=="Spearman";
                float startRange=e.boss ? 5.0f : spear ? 3.3f : 2.15f;
                if (distance<=startRange && Mathf.Abs(boy.position.y-e.floor)<2.85f)
                {
                    BeginWindUp(e);
                    return;
                }
                velocity=e.direction*(e.boss ? 3.9f : spear ? 2.45f : 3.1f);
            }
            float before=e.transform.position.x;
            Place(e,before + velocity*Time.deltaTime);
            e.walkSpeed = Mathf.Abs(e.transform.position.x-before) / Mathf.Max(.0001f, Time.deltaTime);
        }

        void BeginWindUp(RomanEnemy e)
        {
            e.technique = e.boss ? (e.turn%2==0 ? Technique.Rush : Technique.Slam) :
                          e.sheet=="Spearman" ? Technique.Thrust : Technique.Cut;
            e.turn++;
            e.origin=e.transform.position.x;
            e.hit=false;
            bool furious=e.boss && e.health<=3;
            float windup=e.boss ? (e.technique==Technique.Slam ? .72f : .60f) :
                         e.technique==Technique.Thrust ? .48f : .36f;
            SetState(e,CombatState.WindUp,windup*(furious?.83f:1));
            if(e.technique==Technique.Slam)
            {
                e.target=Mathf.Clamp(boy.position.x,e.left,e.right);
                e.marker.transform.position=new Vector3(e.target,e.floor+.055f,0);
                e.marker.enabled=true;
            }
        }

        void Launch(RomanEnemy e)
        {
            e.origin=e.transform.position.x;
            if(e.technique!=Technique.Slam)
            {
                float travel=e.technique==Technique.Rush ? 4.35f : e.technique==Technique.Thrust ? 1.25f : 1.05f;
                e.target=Mathf.Clamp(e.origin+e.direction*travel,e.left,e.right);
            }
            float duration=e.technique==Technique.Slam ? .83f : e.technique==Technique.Rush ? .48f : .25f;
            SetState(e,CombatState.Attack,duration);
            e.art.color=Color.white;
            if(sound.slash && Mathf.Abs(e.origin-boy.position.x)<9) sound.effects.PlayOneShot(sound.slash,e.boss?.32f:.19f);
        }

        void ExecuteAttack(RomanEnemy e,float t)
        {
            bool slam=e.technique==Technique.Slam;
            float rise=slam ? 3.25f*4*t*(1-t) : 0;
            float x=Mathf.Lerp(e.origin,e.target,Mathf.SmoothStep(0,1,t));
            Place(e,x,rise);
            float dx=boy.position.x-x;
            bool inRange=slam ? t>=.90f && Mathf.Abs(dx)<1.8f && boy.position.y-e.floor<1.25f :
                         dx*e.direction>=-.32f && dx*e.direction<=e.reach && Mathf.Abs(boy.position.y-e.floor)<1.45f;
            if(!e.hit && inRange)
            {
                e.hit=true;
                stats.TakeDamage(e.boss?2:1);
                if(e.state!=CombatState.Attack) return; // A fatal strike can reset this fighter.
            }
            if(t < 1) return;
            if(e.marker) e.marker.enabled=false;
            e.origin=e.transform.position.x;
            float rest=e.boss ? (e.technique==Technique.Slam ? 1.12f : .84f) : .54f;
            SetState(e,CombatState.Recover,rest*(e.boss && e.health<=3 ? .83f:1));
        }
    }

}
