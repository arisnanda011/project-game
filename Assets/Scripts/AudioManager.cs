using UnityEngine;

/// <summary>
/// Audio global. Semua suara (mesin, ban, hujan, nitro, crash, checkpoint, musik) dibuat otomatis lewat kode,
/// jadi game langsung berbunyi tanpa aset. Ingin suara asli? Isi field "Override" di bawah.
/// </summary>
public class AudioManager : MonoBehaviour
{
    static AudioManager instance;
    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<AudioManager>();
                if (instance == null) instance = new GameObject("AudioManager").AddComponent<AudioManager>();
            }
            return instance;
        }
    }

    public const int Rate = 22050;
    public static float MasterVolume = 1f, MusicVolume = 0.5f, SfxVolume = 1f;

    [Header("Opsional: ganti dengan audio sendiri")]
    public AudioClip engineOverride, tireOverride, rainOverride, nitroOverride, crashOverride, musicOverride;

    AudioSource sfx, music;
    AudioClip engine, tire, rain, nitro, crash, beep, go, checkpoint, click, musicClip;

    public AudioClip EngineClip { get { return engineOverride != null ? engineOverride : engine; } }
    public AudioClip TireClip { get { return tireOverride != null ? tireOverride : tire; } }
    public AudioClip RainClip { get { return rainOverride != null ? rainOverride : rain; } }
    public AudioClip NitroClip { get { return nitroOverride != null ? nitroOverride : nitro; } }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        MasterVolume = PlayerPrefs.GetFloat("vol_master", 1f);
        MusicVolume = PlayerPrefs.GetFloat("vol_music", 0.5f);
        SfxVolume = PlayerPrefs.GetFloat("vol_sfx", 1f);

        BuildClips();
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true; music.playOnAwake = false;
        music.clip = musicOverride != null ? musicOverride : musicClip;
        music.Play();
        ApplyVolumes();
    }

    public void SetMaster(float v) { MasterVolume = v; PlayerPrefs.SetFloat("vol_master", v); ApplyVolumes(); }
    public void SetMusic(float v) { MusicVolume = v; PlayerPrefs.SetFloat("vol_music", v); ApplyVolumes(); }
    public void SetSfx(float v) { SfxVolume = v; PlayerPrefs.SetFloat("vol_sfx", v); }

    void ApplyVolumes()
    {
        AudioListener.volume = MasterVolume;
        if (music != null) music.volume = MusicVolume * 0.35f;
    }

    void PlayOne(AudioClip c, float vol)
    {
        if (c != null && sfx != null) sfx.PlayOneShot(c, vol * SfxVolume);
    }

    public void PlayCrash(float intensity) { PlayOne(crashOverride != null ? crashOverride : crash, Mathf.Lerp(0.3f, 1f, intensity)); }
    public void PlayCheckpoint() { PlayOne(checkpoint, 0.7f); }
    public void PlayCountdown(bool goSignal) { PlayOne(goSignal ? go : beep, 0.8f); }
    public void PlayClick() { PlayOne(click, 0.6f); }

    // ---------------- Pembuatan suara prosedural ----------------
    static AudioClip Make(string name, float[] d)
    {
        AudioClip c = AudioClip.Create(name, d.Length, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }

    static float[] Tone(float freq, float dur, float vol)
    {
        int n = Mathf.RoundToInt(dur * Rate);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            float env = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((dur - t) / (dur * 0.35f));
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * vol;
        }
        return d;
    }

    void BuildClips()
    {
        // Mesin: 90 Hz (siklus bulat per 1 detik => loop mulus)
        float[] e = new float[Rate];
        for (int i = 0; i < Rate; i++)
        {
            float t = (float)i / Rate, v = 0f;
            for (int k = 1; k <= 7; k++) v += Mathf.Sin(2f * Mathf.PI * 90f * k * t) / k;
            v += 0.6f * Mathf.Sin(2f * Mathf.PI * 45f * t);
            e[i] = Mathf.Clamp(v * 0.28f, -1f, 1f);
        }
        engine = Make("Engine", e);

        System.Random r = new System.Random(7);
        float[] tr = new float[Rate];
        float lp = 0f;
        for (int i = 0; i < Rate; i++)
        {
            float t = (float)i / Rate;
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.35f;
            tr[i] = (lp * 0.5f + 0.25f * Mathf.Sin(2f * Mathf.PI * 1100f * t) + 0.15f * Mathf.Sin(2f * Mathf.PI * 1650f * t)) * 0.6f;
        }
        tire = Make("Tire", tr);

        float[] rn = new float[Rate * 2];
        lp = 0f;
        for (int i = 0; i < rn.Length; i++)
        {
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.6f;
            rn[i] = lp * 0.5f;
        }
        rain = Make("Rain", rn);

        float[] ni = new float[Rate];
        lp = 0f;
        for (int i = 0; i < Rate; i++)
        {
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.12f;
            ni[i] = lp * 0.9f;
        }
        nitro = Make("Nitro", ni);

        int cn = Mathf.RoundToInt(0.5f * Rate);
        float[] cr = new float[cn];
        lp = 0f;
        for (int i = 0; i < cn; i++)
        {
            float t = (float)i / Rate;
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.15f;
            cr[i] = (lp * Mathf.Exp(-t * 8f) + 0.6f * Mathf.Sin(2f * Mathf.PI * 60f * t) * Mathf.Exp(-t * 10f)) * 1.2f;
        }
        crash = Make("Crash", cr);

        beep = Make("Beep", Tone(880f, 0.2f, 0.6f));
        go = Make("Go", Tone(1320f, 0.5f, 0.6f));
        click = Make("Click", Tone(1000f, 0.04f, 0.5f));
        float[] a = Tone(880f, 0.1f, 0.6f), b = Tone(1320f, 0.14f, 0.6f);
        float[] cp = new float[a.Length + b.Length];
        a.CopyTo(cp, 0); b.CopyTo(cp, a.Length);
        checkpoint = Make("Checkpoint", cp);

        // Musik sederhana 8 detik (120 BPM, A minor)
        float[] roots = { 110f, 87.31f, 130.81f, 98f };
        float eighth = 0.25f;
        int total = Mathf.RoundToInt(32 * eighth * Rate);
        float[] m = new float[total];
        for (int step = 0; step < 32; step++)
        {
            float root = roots[step / 8];
            float arp = root * (step % 2 == 0 ? 2f : 3f);
            int start = Mathf.RoundToInt(step * eighth * Rate);
            int len = Mathf.RoundToInt(eighth * Rate);
            for (int i = 0; i < len && start + i < total; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 6f);
                float sq = Mathf.Sin(2f * Mathf.PI * root * t) > 0f ? 1f : -1f;
                m[start + i] += sq * 0.25f * env + Mathf.Sin(2f * Mathf.PI * arp * 2f * t) * 0.15f * env;
            }
        }
        musicClip = Make("Music", m);
    }
}
