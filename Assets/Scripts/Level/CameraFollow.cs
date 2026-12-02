using UnityEngine;

// Lab 4 (Exercise #12): the camera follows the player inside min/max limits.
// The LevelManager changes minX / maxX to lock the camera on the boss arena.
public class CameraFollow : MonoBehaviour
{
    public Transform Target;
    public float Cameraspeed = 6;
    public Vector2 offset = new Vector2(2f, 1.5f);   //look a bit ahead of the player

    //Determine the minimum and maximum values in both directions where the camera can move.
    public float minX, maxX;
    public float minY, maxY;

    public static CameraFollow Instance;
    private Vector3 followPos;          //position without the shake
    private float shakeTime, shakeAmount;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        followPos = transform.position;
        if (Target != null)
            followPos = Clamp(Target.position + (Vector3)offset);
        transform.position = followPos;
    }

    void LateUpdate()
    {
        if (Target != null)
        {
            Vector3 wanted = Target.position + (Vector3)offset;
            Vector2 newCamPosition = Vector2.Lerp(followPos, wanted, Time.deltaTime * Cameraspeed);
            followPos = Clamp(newCamPosition);
        }

        Vector3 shake = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            shake = (Vector3)(Random.insideUnitCircle * shakeAmount);
        }
        transform.position = followPos + shake;
    }

    // CameraFollow.Shake(0.15f, 0.2f) - used when the player is hit and when the crusher slams
    public static void Shake(float amount, float duration)
    {
        if (Instance == null) return;
        Instance.shakeAmount = amount;
        Instance.shakeTime = duration;
    }

    Vector3 Clamp(Vector2 p)
    {
        float ClampX = Mathf.Clamp(p.x, minX, maxX);
        float ClampY = Mathf.Clamp(p.y, minY, maxY);
        return new Vector3(ClampX, ClampY, -10f);
    }

    public void SnapToTarget()
    {
        if (Target != null) { followPos = Clamp(Target.position + (Vector3)offset); transform.position = followPos; }
    }
}
