using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ScoreMusic : MonoBehaviour
{
    [Range(0f, 1f)] public float volume = 0.45f;
    [Range(60f, 120f)] public float bpm = 84f;
    public int seed = 1187;

    const int SR = 22050;
    const float TAU = Mathf.PI * 2f;
    static readonly int[] Scale = { 0, 1, 5, 7, 8 }; // In (miyako-bushi) on D: D Eb G A Bb

    // Koto: eighth-note grid, 8 bars. Digit = scale degree (0-9 spans two octaves), '.' = rest.
    const string Koto = "7.5.6.5.4.3.2...3.4.5.7.6.5.4...7.8.9.8.7.5.6.7.5.4.3.2.3...0...";
    // Flute: beat grid. Digit = new note, '-' = hold, '.' = rest.
    const string Flute = "........7---8-7-9---8-7-5---....";
    static readonly int[] BassRoot = { 38, 38, 34, 33, 31, 34, 33, 38 };
    const string TaikoBar = "x..x..x.", TaikoFill = "x.x.xxx.";
    const string WoodBar = "..o...o.", WoodFill = "..o.o.oo";

    AudioClip clip;
    float[] buf;
    int len;
    float spb;
    System.Random rng;

    void Start()
    {
        rng = new System.Random(seed);
        spb = SR * 60f / bpm;
        len = Mathf.RoundToInt(spb * 32f);
        buf = new float[len];

        // Koto melody
        for (int i = 0; i < Koto.Length; i++)
        {
            char c = Koto[i];
            if (c < '0' || c > '9')
                continue;
            float accent = i % 8 == 0 ? 1f : (i % 4 == 0 ? 0.85f : 0.72f);
            float amp = 0.5f * accent * (0.92f + 0.08f * Rand());
            Pluck(i * 0.5f, Degree(50, c - '0'), amp, i == 60 ? 3f : 1.8f);
        }

        // Shakuhachi-style flute
        for (int b = 0; b < Flute.Length; b++)
        {
            char c = Flute[b];
            if (c < '0' || c > '9')
                continue;
            int hold = 1;
            while (b + hold < Flute.Length && Flute[b + hold] == '-')
                hold++;
            FluteNote(b, Degree(62, c - '0'), hold, 0.22f);
        }

        // Bass, koto ostinato, drums
        for (int bar = 0; bar < 8; bar++)
        {
            float b0 = bar * 4f;
            int root = BassRoot[bar];
            Bass(b0, root, 0.45f);
            Bass(b0 + 2f, root, 0.32f);
            Pluck(b0, root + 12, 0.28f, 2.4f);
            Pluck(b0 + 0.08f, root + 19, 0.2f, 2.2f);

            string tk = bar == 7 ? TaikoFill : TaikoBar;
            string wd = bar == 7 ? WoodFill : WoodBar;
            for (int e = 0; e < 8; e++)
            {
                float beat = b0 + e * 0.5f;
                if (tk[e] == 'x')
                    Taiko(beat, e == 0 ? 0.55f : 0.38f);
                if (wd[e] == 'o')
                    Wood(beat, 0.12f);
            }
        }

        Echo();

        float peak = 0.0001f;
        for (int i = 0; i < len; i++)
            peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
        float g = 0.9f / peak;
        for (int i = 0; i < len; i++)
            buf[i] *= g;

        clip = AudioClip.Create("ScoreMusic", len, 1, SR, false);
        clip.SetData(buf, 0);
        buf = null;

        AudioSource src = GetComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = volume;
        src.Play();
    }

    void OnDestroy()
    {
        if (clip != null)
            Destroy(clip);
    }

    // ---------- Instruments ----------

    // Karplus-Strong plucked string with fractional delay (koto)
    void Pluck(float beat, int midi, float amp, float seconds)
    {
        float p = SR / Mtof(midi) - 0.5f;
        int n = (int)p + 2;
        float[] line = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            lp += (Rand() - lp) * 0.6f;
            line[i] = lp;
        }

        int start = Wrap((int)(beat * spb + Rand() * 0.006f * SR));
        int count = (int)(seconds * SR), fade = count - SR / 8;
        float prev = 0f, rel = 1f;
        int w = 0;
        for (int i = 0; i < count; i++)
        {
            float rp = w - p;
            if (rp < 0f)
                rp += n;
            int i0 = (int)rp;
            float fr = rp - i0;
            int i1 = i0 + 1;
            if (i1 >= n)
                i1 = 0;
            float y = line[i0] + (line[i1] - line[i0]) * fr;
            line[w] = (y + prev) * 0.498f;
            prev = y;
            if (++w >= n)
                w = 0;
            if (i > fade)
                rel *= 0.9975f;
            Add(start, i, y * amp * rel);
        }
    }

    void FluteNote(float beat, int midi, int beats, float amp)
    {
        float hold = beats * spb / SR, rel = 0.35f;
        int start = Wrap((int)(beat * spb)), count = (int)((hold + rel) * SR);
        float ph = 0f, vph = 0f, nz = 0f;
        float inc = TAU * Mtof(midi) / SR, vinc = TAU * 5.2f / SR;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / SR;
            float env = Mathf.Min(1f, t / 0.18f);
            if (t > hold)
                env *= 1f - (t - hold) / rel;
            float vib = 1f + 0.007f * Mathf.Sin(vph) * Mathf.Min(1f, t / 0.8f);
            vph += vinc;
            if (vph > TAU)
                vph -= TAU;
            ph += inc * vib;
            if (ph > TAU)
                ph -= TAU;
            float s = Mathf.Sin(ph);
            float tone = s + 0.3f * s * Mathf.Cos(ph); // + soft 2nd harmonic
            nz += (Rand() - nz) * 0.08f;
            float breath = nz * (0.25f + 0.6f * Mathf.Max(0f, 1f - t / 0.12f));
            Add(start, i, (tone + breath) * env * amp);
        }
    }

    void Bass(float beat, int midi, float amp)
    {
        float inc = TAU * Mtof(midi) / SR, ph = 0f, env = 1f, k = Mathf.Exp(-1f / (0.9f * SR));
        int start = Wrap((int)(beat * spb)), count = (int)(spb * 1.9f);
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.Min(1f, i / 220f) * env;
            env *= k;
            if (i > count - 600)
                a *= (count - i) / 600f;
            ph += inc;
            if (ph > TAU)
                ph -= TAU;
            Add(start, i, (Mathf.Sin(ph) + 0.25f * Mathf.Sin(2f * ph)) * a * amp);
        }
    }

    void Taiko(float beat, float amp)
    {
        int start = Wrap((int)(beat * spb)), count = (int)(0.45f * SR);
        float ph = 0f, env = 1f, sweep = 1f, nz = 0f;
        float k = Mathf.Exp(-1f / (0.12f * SR)), ks = Mathf.Exp(-1f / (0.03f * SR));
        for (int i = 0; i < count; i++)
        {
            float f = 55f + 70f * sweep;
            sweep *= ks;
            ph += TAU * f / SR;
            if (ph > TAU)
                ph -= TAU;
            nz += (Rand() - nz) * 0.05f;
            Add(start, i, (Mathf.Sin(ph) + nz * 2f * sweep) * env * amp);
            env *= k;
        }
    }

    void Wood(float beat, float amp)
    {
        int start = Wrap((int)(beat * spb)), count = (int)(0.05f * SR);
        float ph = 0f, env = 1f, inc = TAU * 1250f / SR, k = Mathf.Exp(-1f / (0.012f * SR));
        for (int i = 0; i < count; i++)
        {
            ph += inc;
            Add(start, i, (Mathf.Sin(ph) * 0.7f + Rand() * 0.3f) * env * amp);
            env *= k;
        }
    }

    // Circular dotted-eighth echo with gentle damping; wraps so the loop stays seamless
    void Echo()
    {
        int d = (int)(spb * 0.75f);
        float[] wet = new float[len];
        for (int pass = 0; pass < 3; pass++)
            for (int i = 0; i < len; i++)
            {
                int j = i - d;
                if (j < 0)
                    j += len;
                int jm = j > 0 ? j - 1 : len - 1;
                wet[i] = buf[j] * 0.28f + (wet[j] + wet[jm]) * 0.17f;
            }
        for (int i = 0; i < len; i++)
            buf[i] += wet[i];
    }

    // ---------- Helpers ----------

    static int Degree(int baseMidi, int d) => baseMidi + 12 * (d / 5) + Scale[d % 5];
    static float Mtof(int m) => 440f * Mathf.Pow(2f, (m - 69) / 12f);
    float Rand() => (float)rng.NextDouble() * 2f - 1f;

    int Wrap(int p)
    {
        p %= len;
        return p < 0 ? p + len : p;
    }

    void Add(int start, int i, float v)
    {
        int k = start + i;
        if (k >= len)
            k -= len;
        buf[k] += v;
    }
}
