using UnityEngine;

// Background layers move slower than the camera, which gives a feeling of depth.
// parallax = 1 -> stays glued to the camera (sky), 0 -> normal world object.
public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)] public float parallax = 0.5f;
    private Transform cam;
    private Vector3 startPos;
    private float startCamX;

    void Start()
    {
        cam = Camera.main.transform;
        startPos = transform.position;
        startCamX = cam.position.x;
    }

    void LateUpdate()
    {
        float dx = (cam.position.x - startCamX) * parallax;
        transform.position = new Vector3(startPos.x + dx, startPos.y, startPos.z);
    }
}
