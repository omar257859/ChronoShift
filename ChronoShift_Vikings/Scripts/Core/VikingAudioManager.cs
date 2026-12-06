using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 7 Audio Manager: one static instance, one AudioSource for music and one for sound effects.
    public class VikingAudioManager : MonoBehaviour
    {
        public static VikingAudioManager instance;

        public AudioSource musicSource;
        public AudioSource sfxSource;
        public AudioClip vikingMusic;

        void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        void Start()
        {
            PlayMusic(vikingMusic);
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || musicSource == null) return;
            musicSource.clip = clip;
            musicSource.Play();
        }

        public void PlaySFX(AudioClip clip)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip);
        }

        public void PlayRandomSFX(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySFX(clips[Random.Range(0, clips.Length)]);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
