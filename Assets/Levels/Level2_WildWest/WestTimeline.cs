namespace ChronoShiftLevels.West
{
    using System.Collections.Generic;
    using UnityEngine;

    // The scene objects establish the editable layout. Actors use a feet-centred origin.
    public partial class WestTimeline : MonoBehaviour
    {
        readonly List<WestEnemy> enemies = new List<WestEnemy>();
        public PlayerMovement movement;
        public PlayerStats stats;
        public AudioManager sound;
        public Transform gear, portal, standard;
        public WestEnemy[] opponents;
        Transform boy;
        ArenaGate gate;
        float nextAttack, startTime;
        float toastUntil;
        string toast;
        public bool Finished => finished;
        public bool Collected => collected;
        public bool BossEncounterActive => checkpoint && !defeated;
        public string DisplayMessage => finished ? "Wild West complete   /   Enter: Roman Empire     ·     R: Replay" :
            gate && gate.IsLockedNear(boy.position.x) ? gate.Hint :
            Time.time < toastUntil ? toast : Time.time - startTime < 8 ? "A / D or arrows   Move      Space   Jump      J or click   Shoot" : "";
        bool checkpoint, defeated, collected, finished;
        string respawnNotice = "Back at the saloon";
        Vector2 spawn = new Vector2(2, .04f);

        void Awake()
        {
            boy = movement.transform;
            gate = FindObjectOfType<ArenaGate>();
            stats.KnockedOut += Respawn;
            foreach (var opponent in opponents) AddEnemy(opponent);
            gear.gameObject.SetActive(false);
            portal.GetComponent<SpriteRenderer>().color = new Color(.38f,.4f,.45f);
            sound.PlayMusic(sound.trailTheme,.13f);
            startTime = Time.time;
        }

        void OnDestroy() { if(stats) stats.KnockedOut -= Respawn; }

        public void ShowMessage(string message)
        {
            toast=message; toastUntil=Time.time+2.7f;
        }

        void Update()
        {
            if (WestInventory.BlocksGameplay) return;
            if (finished)
            {
                if (Input.GetKeyDown(KeyCode.Return) && Application.CanStreamedLevelBeLoaded("Level3"))
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Level3");
                else if (Input.GetKeyDown(KeyCode.R))
                    UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
                return;
            }
            if ((Input.GetKeyDown(KeyCode.J)||(Input.GetMouseButtonDown(0) && !(UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))) && Time.time>=nextAttack)
                Fire();
            boy.GetComponent<SpriteRenderer>().color = Time.time < stats.ProtectedUntil && (int)(Time.time*12)%2==0 ? new Color(1,.64f,.57f) : Color.white;
            if (boy.position.y < -4.5f) { Respawn(); return; }
            if (defeated && !collected)
                gear.position = new Vector3(gear.position.x,1.05f+.15f*Mathf.Sin(Time.time*3),0);
        }

        public void ActivateRelay(Transform post, string name, string instructions)
        {
            if(post.position.x <= spawn.x || checkpoint) return;
            spawn=new Vector2(post.position.x,.06f);
            stats.Restore();
            if (string.IsNullOrEmpty(name))
            {
                respawnNotice = "Back at the checkpoint";
                return;
            }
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
        }

        public void CollectGear()
        {
            if(!defeated || collected) return;
            collected=true;
            global::GameProgress.CollectFragment(1);
            gear.gameObject.SetActive(false);
            portal.GetComponent<SpriteRenderer>().color=Color.white;
            sound.PlayMusic(sound.romeTheme,.22f);
            ShowMessage("Frontier Fragment recovered  /  Portal open");
        }

        public void EnterPortal()
        {
            if(!collected || finished) return;
            finished=true;
            movement.Locked=true;
        }

        void Fire()
        {
            nextAttack = Time.time + .46f;
            movement.DrawRevolver();
            sound.effects.PlayOneShot(Resources.Load<AudioClip>("Frontier/Report"), .32f);
            float facing = movement.Facing;
            Vector2 muzzle = (Vector2)boy.position + new Vector2(.47f * facing, 1.02f);
            Vector2 heading = Vector2.right * facing;
            float nearest = 12f;
            // Angle the shot toward nearby targets, including low snakes.
            foreach (var enemy in enemies)
            {
                if (enemy.health <= 0 || (enemy.boss && !BossEncounterActive)) continue;
                float ahead = (enemy.transform.position.x - boy.position.x) * facing;
                Vector2 aim = (Vector2)enemy.transform.position + Vector2.up * enemy.AimHeight;
                if (ahead < -.18f || ahead >= nearest || Mathf.Abs(aim.y - muzzle.y) > 3.1f) continue;
                nearest = ahead;
                heading = (aim - muzzle).normalized;
                if (heading.sqrMagnitude < .1f) heading = Vector2.right * facing;
            }
            var bullet = Instantiate(shotPrefab, muzzle, Quaternion.identity);
            bullet.FireFromPlayer(heading);
        }

        public void HitEnemy(WestEnemy e)
        {
            if (e.health <= 0 || (e.boss && !BossEncounterActive)) return;
            if (e.boss && e.state == CombatState.WindUp)
            {
                ShowMessage("Wait for the sheriff to fire, then shoot!");
                return;
            }
            if (--e.health > 0) return;
            e.origin = e.transform.position.x;
            SetState(e, CombatState.Falling, 1.05f);
            if (e.boss)
            {
                defeated = true;
                gear.position = new Vector3(e.origin, 1, 0);
                gear.gameObject.SetActive(true);
                ShowMessage("Sheriff defeated  /  Collect the Frontier Fragment");
            }
        }

        void Respawn()
        {
            foreach (var round in FindObjectsOfType<Bullet>()) Destroy(round.gameObject);
            movement.RespawnAt(spawn);
            stats.Restore(1.3f);
            foreach(WestEnemy e in enemies)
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
