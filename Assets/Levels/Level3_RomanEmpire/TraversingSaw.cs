namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    public class TraversingSaw : MonoBehaviour
    {
        public float distance=1.1f, cyclesPerSecond=.42f;
        Vector3 origin;
        void Awake(){origin=transform.position;}
        void Update(){
            transform.position=origin + Vector3.right*(distance*Mathf.Sin(Time.time*cyclesPerSecond*Mathf.PI*2));
            transform.Rotate(0,0,-215f*Time.deltaTime);
        }
    }

}
