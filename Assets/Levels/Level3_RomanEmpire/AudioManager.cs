namespace ChronoShiftLevels.Rome
{
    using UnityEngine;
    public class AudioManager : MonoBehaviour
    {
        public AudioSource music, effects, mechanism;
        public AudioClip desert, slash, machine, device, samurai;
        public void PlayMusic(AudioClip clip,float volume)
        {
            music.clip=clip;
            music.volume=volume;
            music.loop=true;
            if(clip) music.Play();
        }
    }

}
