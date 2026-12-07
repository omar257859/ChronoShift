namespace ChronoShiftLevels.West
{
    using UnityEngine;

    public class MovingLog : MonoBehaviour
    {
        public float distance = 1.1f, cyclesPerSecond = .42f;
        Vector3 origin;
        void Awake() { origin = transform.position; }
        void FixedUpdate()
        {
            float offset = Mathf.Sin(Time.fixedTime * cyclesPerSecond * Mathf.PI * 2);
            transform.position = origin + Vector3.right * distance * offset;
            transform.rotation = Quaternion.Euler(0, 0, -9f * offset);
        }
    }

}
