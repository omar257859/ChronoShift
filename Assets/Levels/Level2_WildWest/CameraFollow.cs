namespace ChronoShiftLevels.West
{
    using UnityEngine;

    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform player, background;
        public float rightBoundary=144;
        public float followSpeed = 8, lookAhead = 2.2f;
        Camera view;
        void Awake() { view = GetComponent<Camera>(); }
        void LateUpdate()
        {
            if (WestInventory.BlocksGameplay) return;
            view.orthographicSize = Mathf.Clamp(view.orthographicSize - Input.mouseScrollDelta.y * .35f, 4, 6);
            float margin = Mathf.Min(view.orthographicSize * view.aspect, 15);
            float x = Mathf.Clamp(player.position.x + lookAhead, margin, rightBoundary - margin);
            transform.position = new Vector3(Mathf.Lerp(transform.position.x, x, 1 - Mathf.Exp(-followSpeed * Time.deltaTime)), 3, -10);
            background.position = new Vector3(transform.position.x + Mathf.Lerp(8f, -9f, transform.position.x / rightBoundary), 3f, 0);
        }
    }

}
