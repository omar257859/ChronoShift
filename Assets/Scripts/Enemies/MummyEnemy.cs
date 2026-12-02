using UnityEngine;

// Mummy (GDD 3.1): "wrapped guardian, gives punches to the player".
// Patrols slowly, but when it sees the player it chases him faster and punches at close range.
public class MummyEnemy : EnemyController
{
    public float groanInterval = 4f;
    private float groanTimer;

    protected override void Start()
    {
        base.Start();
        groanTimer = Random.Range(1f, groanInterval);
    }

    protected override void Update()
    {
        base.Update();

        // the mummy groans when it is chasing the player
        if (state == State.Chase && !hp.isDead)
        {
            groanTimer -= Time.deltaTime;
            if (groanTimer <= 0f)
            {
                AudioManager.PlayFor("mummy", 2.5f);   // only the first seconds of the sarcophagus sound
                groanTimer = groanInterval;
            }
        }
    }
}
