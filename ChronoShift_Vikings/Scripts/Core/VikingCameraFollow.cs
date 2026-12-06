using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 4 Camera Follow: Lerp toward the player, Clamp inside the level.
    public class VikingCameraFollow : MonoBehaviour
    {
        public Transform target;
        public float cameraSpeed = 5f;
        public float minX, maxX, minY, maxY;

        void FixedUpdate()
        {
            if (target != null)
            {
                Vector2 newCamPosition = Vector2.Lerp(transform.position, target.position, Time.deltaTime * cameraSpeed);
                float clampX = Mathf.Clamp(newCamPosition.x, minX, maxX);
                float clampY = Mathf.Clamp(newCamPosition.y, minY, maxY);
                transform.position = new Vector3(clampX, clampY, -10f);
            }
        }

        // Used after a respawn so the camera does not slide across the whole level.
        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = new Vector3(Mathf.Clamp(target.position.x, minX, maxX), Mathf.Clamp(target.position.y, minY, maxY), -10f);
        }
    }
}
