using UnityEngine;

/// <summary>Cuaca: cerah / hujan. Hujan menambah kabut, suara, partikel, dan mengurangi grip ban. Tombol F1.</summary>
[DefaultExecutionOrder(-190)]
public class WeatherSystem : MonoBehaviour
{
    public static WeatherSystem Instance { get; private set; }

    public bool raining = false;
    public float clearFog = 0.0016f;
    public float rainFogDensity = 0.0075f;
    public float rainGrip = 0.72f;
    public float RainAmount { get; private set; }

    ParticleSystem rain;
    AudioSource rainSource;
    Transform cam;

    void Awake()
    {
        Instance = this;
        CarController.GlobalGrip = 1f;
        RainAmount = raining ? 1f : 0f;
        CreateRain();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        CarController.GlobalGrip = 1f;
    }

    void CreateRain()
    {
        rain = ProceduralAssets.CreateEffect(transform, "Rain", new Color(0.8f, 0.86f, 1f, 0.55f),
            0.06f, 1.4f, 35f, 0f, 0f, true, false);
        rain.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // menembak ke bawah
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(70f, 1f, 70f);
        var main = rain.main;
        main.maxParticles = 5000;
        ParticleSystemRenderer r = rain.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 3f;
        r.velocityScale = 0.05f;
        r.cameraVelocityScale = 0f;

        rainSource = gameObject.AddComponent<AudioSource>();
        rainSource.clip = AudioManager.Instance.RainClip;
        rainSource.loop = true; rainSource.volume = 0f; rainSource.spatialBlend = 0f; rainSource.playOnAwake = false;
        rainSource.Play();
    }

    public void ToggleRain() { raining = !raining; }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) ToggleRain();
        RainAmount = Mathf.MoveTowards(RainAmount, raining ? 1f : 0f, Time.deltaTime * 0.25f);

        var em = rain.emission;
        em.rateOverTime = 2500f * RainAmount;
        RenderSettings.fogDensity = Mathf.Lerp(clearFog, rainFogDensity, RainAmount);
        CarController.GlobalGrip = Mathf.Lerp(1f, rainGrip, RainAmount);
        rainSource.volume = RainAmount * 0.4f * AudioManager.SfxVolume;
    }

    void LateUpdate()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam != null) rain.transform.position = cam.position + Vector3.up * 18f;
    }
}
