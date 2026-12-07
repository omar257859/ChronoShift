namespace ChronoShiftLevels.Rome
{
    using System.Collections.Generic;
    using UnityEngine;

    // The scene objects establish the editable layout. Actors use a feet-centred origin.
    public partial class RomanTimeline : MonoBehaviour
    {
        readonly List<RomanEnemy> enemies = new List<RomanEnemy>();
        public PlayerMovement movement;
        public PlayerStats stats;
        public AudioManager sound;
        public Transform saw, crusher, gear, portal, standard;
        public ParticleSystem checkpointSpark;
        public RomanEnemy[] opponents;
        Transform boy;
        float nextAttack, startTime;
        float toastUntil;
        string toast;
        public bool Finished => finished;
        public bool Collected => collected;
        public bool BossEncounterActive => checkpoint && !defeated;
        public string DisplayMessage => finished ? "Roman timeline complete   /   Enter: Samurai Era     ·     R: Replay" :
            Time.time < toastUntil ? toast : Time.time - startTime < 8 ? "A / D or arrows   Move      Space   Jump      J or click   Strike" : "";
        bool checkpoint, defeated, collected, finished;
        string respawnNotice = "Back at the Colosseum gate";
        Vector2 spawn = new Vector2(2, .04f);

        void Awake()
        {
            boy = movement.transform;
            stats.KnockedOut += Respawn;
            foreach (var opponent in opponents) AddEnemy(opponent);
            gear.gameObject.SetActive(false);
            portal.GetComponent<SpriteRenderer>().color = new Color(.38f,.4f,.45f);
            sound.PlayMusic(sound.desert,.13f);
            startTime = Time.time;
        }

        void OnDestroy() { if(stats) stats.KnockedOut -= Respawn; }

        public void ShowMessage(string message)
        {
            toast=message; toastUntil=Time.time+2.7f;
        }

        void Update()
        {
            if (RomanInventory.BlocksGameplay) return;
            if (finished)
            {
                if (Input.GetKeyDown(KeyCode.Return) && Application.CanStreamedLevelBeLoaded("Level4"))
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Level4");
                else if (Input.GetKeyDown(KeyCode.R))
                    UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
                return;
            }
            if ((Input.GetKeyDown(KeyCode.J)||(Input.GetMouseButtonDown(0) && !(UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))) && Time.time>=nextAttack)
                Strike();
            boy.GetComponent<SpriteRenderer>().color = Time.time < stats.ProtectedUntil && (int)(Time.time*12)%2==0 ? new Color(1,.64f,.57f) : Color.white;
            Traps();
            if (boy.position.y < -4.5f) { Respawn(); return; }
            if (defeated && !collected)
                gear.position = new Vector3(gear.position.x,1.05f+.15f*Mathf.Sin(Time.time*3),0);
        }

        public void ActivateRelay(Transform post, string name, string instructions)
        {
            if(post.position.x <= spawn.x || checkpoint) return;
            spawn=new Vector2(post.position.x,.06f);
            stats.Restore();
            post.GetComponent<SpriteRenderer>().color=new Color(.65f,1,.8f);
            respawnNotice = "Back at the " + name.ToLowerInvariant() + " checkpoint";
            ShowMessage(name + " checkpoint  /  " + (string.IsNullOrEmpty(instructions) ? "Health restored" : instructions));
        }

        public void ActivateCheckpoint()
        {
            if(checkpoint) return;
            checkpoint=true;
            respawnNotice = "Back at the arena checkpoint";
            spawn=new Vector2(standard.position.x,.06f);
            stats.Restore();
            standard.GetComponent<SpriteRenderer>().color=new Color(.65f,1,.8f);
            checkpointSpark.Play();
            ShowMessage("Arena checkpoint  /  Health restored");
        }

        public void CollectGear()
        {
            if(!defeated || collected) return;
            collected=true;
            global::GameProgress.CollectFragment(2);
            gear.gameObject.SetActive(false);
            portal.GetComponent<SpriteRenderer>().color=Color.white;
            sound.PlayMusic(sound.device,.16f);
            ShowMessage("Arena Gear recovered  /  Portal open");
        }

        public void EnterPortal()
        {
            if(!collected || finished) return;
            finished=true;
            movement.Locked=true;
            sound.PlayMusic(sound.samurai,.22f);
        }

        void Strike()
        {
            nextAttack=Time.time+.40f; movement.Swing();
            if(sound.slash) sound.effects.PlayOneShot(sound.slash,.45f);
            foreach (RomanEnemy e in enemies)
            {
                float distance=e.transform.position.x-boy.position.x;
                if(e.health<=0 || distance*movement.Facing<-.35f || Mathf.Abs(distance)>2.5f || Mathf.Abs(e.transform.position.y-boy.position.y)>1.65f) continue;
                if(e.boss && e.state!=CombatState.Recover) { ShowMessage("Dodge the swing, then strike"); continue; }
                if (--e.health==0)
                {
                    e.origin=e.transform.position.x;
                    if(e.marker) e.marker.enabled=false;
                    SetState(e,CombatState.Falling,1.05f);
                    if(e.boss)
                    {
                        defeated=true; gear.position=new Vector3(e.transform.position.x,1,0);
                        gear.gameObject.SetActive(true); ShowMessage("Champion defeated  /  Collect the Arena Gear");
                    }
                }
            }
        }

        void Traps()
        {
            float t=Time.time-startTime;
            saw.position=new Vector3(28.1f+Mathf.Sin(t*2)*.95f,.6f,0);
            saw.rotation=Quaternion.Euler(0,0,-t*190);
            float cycle=Mathf.Repeat(t,3.3f);
            float y=cycle<1.35f?3.8f:cycle<1.65f?Mathf.Lerp(3.8f,.62f,(cycle-1.35f)/.3f):cycle<2.0f?.62f:Mathf.Lerp(.62f,3.8f,(cycle-2)/1.3f);
            if(crusher.position.y>1 && y<=1 && Mathf.Abs(boy.position.x-34)<8 && sound.machine)
            {
                sound.mechanism.clip=sound.machine; sound.mechanism.volume=.27f; sound.mechanism.Play(); sound.mechanism.SetScheduledEndTime(AudioSettings.dspTime+.6);
            }
            crusher.position=new Vector3(34,y,0);
        }

        void Respawn()
        {
            movement.RespawnAt(spawn);
            stats.Restore(1.3f);
            foreach(RomanEnemy e in enemies)
            {
                if(e.home < spawn.x) continue;
                if(e.boss && defeated) continue;
                e.enabled=true;
                e.health=e.maxHealth; e.turn=0; e.walkSpeed=0; e.patrolDirection=-1;
                SetState(e,CombatState.Approach,0);
                e.transform.rotation=Quaternion.identity;
                e.art.color=Color.white;
                if(e.marker) e.marker.enabled=false;
                e.transform.gameObject.SetActive(true);
                e.transform.position=new Vector3(e.home,e.floor,0);
            }
            ShowMessage(respawnNotice);
        }

    }

}
