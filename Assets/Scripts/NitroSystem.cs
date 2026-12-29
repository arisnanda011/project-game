using UnityEngine;

/// <summary>Sistem nitro: isi, pemakaian, regenerasi, api knalpot, dan suara.</summary>
public class NitroSystem : MonoBehaviour
{
    public float maxNitro = 100f;
    public float consumptionPerSecond = 28f;
    public float regenPerSecond = 6f;
    public float regenDelay = 2f;
    public float minToRestart = 15f;
    public float topSpeedBonus = 1.25f;
    public Transform[] exhausts;

    public float Current { get; private set; }
    public float Normalized { get { return maxNitro > 0f ? Current / maxNitro : 0f; } }
    public bool IsBoosting { get; private set; }

    CarController car;
    ParticleSystem[] flames;
    AudioSource src;
    bool exhausted;
    float lastUse;

    void Awake()
    {
        car = GetComponent<CarController>();
        Current = maxNitro;
    }

    void Start()
    {
        if (exhausts == null || exhausts.Length == 0)
        {
            exhausts = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject e = new GameObject("Exhaust" + i);
                e.transform.SetParent(transform, false);
                e.transform.localPosition = new Vector3(i == 0 ? -0.55f : 0.55f, 0.4f, -2.25f);
                exhausts[i] = e.transform;
            }
        }
        flames = new ParticleSystem[exhausts.Length];
        for (int i = 0; i < exhausts.Length; i++)
        {
            flames[i] = ProceduralAssets.CreateEffect(exhausts[i], "NitroFlame", new Color(0.4f, 0.75f, 1f, 0.95f),
                0.45f, 0.25f, 7f, 90f, 6f, true, false);
            flames[i].transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            ProceduralAssets.SetEmitting(flames[i], false);
        }
        src = gameObject.AddComponent<AudioSource>();
        src.clip = AudioManager.Instance.NitroClip;
        src.loop = true; src.volume = 0f; src.spatialBlend = 0f; src.playOnAwake = false;
        src.Play();
    }

    void Update()
    {
        bool want = car != null && car.isPlayer && car.canDrive && CarInput.Nitro && car.ThrottleInput > 0.1f;
        if (exhausted && Current >= minToRestart) exhausted = false;
        IsBoosting = want && !exhausted && Current > 0f;

        if (IsBoosting)
        {
            Current -= consumptionPerSecond * Time.deltaTime;
            lastUse = Time.time;
            if (Current <= 0f) { Current = 0f; exhausted = true; IsBoosting = false; }
        }
        else if (Time.time - lastUse > regenDelay)
        {
            Current = Mathf.Min(maxNitro, Current + regenPerSecond * Time.deltaTime);
        }

        if (flames != null) foreach (ParticleSystem f in flames) ProceduralAssets.SetEmitting(f, IsBoosting);
        if (src != null)
        {
            float t = IsBoosting ? 0.5f * AudioManager.SfxVolume : 0f;
            src.volume = Mathf.Lerp(src.volume, t, Time.deltaTime * 10f);
            src.pitch = IsBoosting ? 1.4f : 1f;
        }
    }
}
