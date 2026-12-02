using UnityEngine;

// Desert Scorpion (GDD 3.1): "low-bodied creature with raised tail. Approaches nearby players
// and stings on contact; teaches attention to low threats."
// It patrols, and when the player is close it lunges forward with a tail sting.
public class ScorpionEnemy : EnemyController
{
    public float lungeSpeed = 5f;

    protected override void StartAttack()
    {
        base.StartAttack();
    }

    protected override void DoAttackHit()
    {
        // short lunge towards the player, then the normal hit check
        rb.velocity = new Vector2((facingRight ? 1f : -1f) * lungeSpeed, rb.velocity.y);
        base.DoAttackHit();
    }
}
