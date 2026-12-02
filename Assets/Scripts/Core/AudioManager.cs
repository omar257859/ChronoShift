using System.Collections.Generic;
using UnityEngine;

// Plays the sound effects and the background music.
// GDD 5.4: Pixabay sounds (Assets/Audio): Egypt_Music, Sword_Slice, Mummy.
// The builder puts them in the slots below. Any empty slot uses a simple sound generated
// by code (jump, hit, laser, ...), so every action still has a sound.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Optional audio files (GDD 5.4)")]
    public AudioClip music;              //"Pharaoh Era Music"
    public AudioClip swordSound;         //"Sword Sound"
    public AudioClip mummySound;         //"Mummy Sound"
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    private AudioSource sfxSource;
    private AudioSource musicSource;
    private Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private const int SampleRate = 22050;

    void Awake()
    {
        Instance = this;
        sfxSource = gameObject.AddComponent<AudioSource>();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;

        AudioListener.volume = PlayerPrefs.GetFloat("ChronoShift_Volume", 1f);

        // generated placeholder sounds
        clips["sword"] = swordSound != null ? swordSound : Noise("sword", 0.12f, 0.5f, true);
        clips["mummy"] = mummySound != null ? mummySound : Tone("mummy", 0.6f, 110f, 80f, 0.35f, 2);
        clips["hit"] = Tone("hit", 0.1f, 220f, 90f, 0.6f, 1);
        clips["hurt"] = Tone("hurt", 0.25f, 440f, 150f, 0.5f, 1);
        clips["death"] = Tone("death", 0.7f, 300f, 60f, 0.5f, 1);
        clips["jump"] = Tone("jump", 0.12f, 300f, 600f, 0.35f, 1);
        clips["dodge"] = Noise("dodge", 0.15f, 0.3f, false);
        clips["pickup"] = Tone("pickup", 0.5f, 600f, 1400f, 0.4f, 0);
        clips["checkpoint"] = Tone("checkpoint", 0.4f, 500f, 900f, 0.4f, 0);
        clips["laser"] = Tone("laser", 0.35f, 1200f, 300f, 0.35f, 1);
        clips["charge"] = Tone("charge", 0.3f, 200f, 500f, 0.25f, 0);
        clips["staff"] = Noise("staff", 0.2f, 0.6f, true);
        clips["dart"] = Noise("dart", 0.08f, 0.4f, true);
        clips["crush"] = Tone("crush", 0.3f, 90f, 40f, 0.7f, 2);
        clips["crack"] = Noise("crack", 0.25f, 0.4f, false);
        clips["boss"] = Tone("boss", 1.0f, 80f, 120f, 0.5f, 2);
        clips["portal"] = Tone("portal", 1.2f, 200f, 1200f, 0.4f, 0);
        clips["click"] = Tone("click", 0.05f, 900f, 900f, 0.3f, 1);
    }

    void Start()
    {
        if (music != null)
        {
            musicSource.clip = music;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }
    }

    // AudioManager.Play("sword") from any script
    public static void Play(string name)
    {
        if (Instance == null) return;
        AudioClip clip;
        if (Instance.clips.TryGetValue(name, out clip) && clip != null)
            Instance.sfxSource.PlayOneShot(clip, Instance.sfxVolume);
    }

    public bool IsMusicPlaying { get { return musicSource != null && musicSource.isPlaying; } }

    // plays only the first 'seconds' of a long sound (used for the long mummy/sarcophagus sound)
    public static void PlayFor(string name, float seconds)
    {
        if (Instance == null) return;
        AudioClip clip;
        if (!Instance.clips.TryGetValue(name, out clip) || clip == null) return;
        if (Instance.limitedSource == null) Instance.limitedSource = Instance.gameObject.AddComponent<AudioSource>();
        AudioSource s = Instance.limitedSource;
        if (s.isPlaying) return;              // do not stack the same long sound
        s.clip = clip;
        s.volume = Instance.sfxVolume * 0.8f;
        s.Play();
        s.SetScheduledEndTime(AudioSettings.dspTime + Mathf.Min(seconds, clip.length));
    }
    private AudioSource limitedSource;

    public static void SetMasterVolume(float v)
    {
        AudioListener.volume = v;
        PlayerPrefs.SetFloat("ChronoShift_Volume", v);
    }

    // ---------- tiny sound generator (sine / square / "rough" tone with a frequency slide) ----------
    AudioClip Tone(string name, float length, float startFreq, float endFreq, float volume, int wave)
    {
        int n = Mathf.CeilToInt(SampleRate * length);
        float[] data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float f = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * f / SampleRate;
            float s;
            if (wave == 0) s = Mathf.Sin(phase);
            else if (wave == 1) s = Mathf.Sign(Mathf.Sin(phase)) * 0.6f;
            else s = Mathf.Sin(phase) * 0.7f + (Random.value * 2f - 1f) * 0.3f;
            float env = Mathf.Min(1f, i / (SampleRate * 0.005f)) * (1f - t);
            data[i] = s * env * volume;
        }
        AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip Noise(string name, float length, float volume, bool swoosh)
    {
        int n = Mathf.CeilToInt(SampleRate * length);
        float[] data = new float[n];
        float last = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float raw = Random.value * 2f - 1f;
            // simple filter: smoother noise at the end of a swoosh
            float k = swoosh ? Mathf.Lerp(0.9f, 0.2f, t) : 0.5f;
            last = Mathf.Lerp(last, raw, k);
            float env = swoosh ? Mathf.Sin(t * Mathf.PI) : (1f - t);
            data[i] = last * env * volume;
        }
        AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
