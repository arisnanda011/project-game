using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Siklus siang-malam otomatis: matahari, langit, kabut, lampu jalan, jendela gedung, lampu mobil.</summary>
[DefaultExecutionOrder(-200)]
public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance { get; private set; }
    public static bool IsNight { get; private set; }

    public Light sun;
    public Material skyboxMaterial;
    public ReflectionProbe reflectionProbe;

    [Range(0f, 24f)] public float timeOfDay = 11f;
    public bool autoCycle = true;
    public float dayLengthSeconds = 480f;

    public Color dayAmbient = new Color(0.55f, 0.62f, 0.72f);
    public Color nightAmbient = new Color(0.05f, 0.06f, 0.11f);
    public Color dayFog = new Color(0.72f, 0.80f, 0.90f);
    public Color nightFog = new Color(0.03f, 0.04f, 0.08f);
    public Color rainFog = new Color(0.45f, 0.48f, 0.52f);
    public Color sunsetColor = new Color(1f, 0.55f, 0.3f);
    public Color glowColor = new Color(1f, 0.82f, 0.5f);

    readonly List<Light> lamps = new List<Light>();
    readonly List<Material> glows = new List<Material>();
    Material skyInstance;
    int lampState = -1;
    float probeTimer;

    void Awake()
    {
        Instance = this;
        IsNight = false;
        if (skyboxMaterial != null)
        {
            skyInstance = new Material(skyboxMaterial);
            RenderSettings.skybox = skyInstance;
        }
        if (sun != null) RenderSettings.sun = sun;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = AmbientMode.Flat;
        Apply();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public void RegisterLamp(Light l) { lamps.Add(l); if (lampState >= 0) l.enabled = lampState == 1; }
    public void RegisterGlow(Material m) { glows.Add(m); if (lampState >= 0) SetGlow(m, lampState == 1); }

    public void ToggleDayNight()
    {
        timeOfDay = IsNight ? 11f : 22f;
        Apply();
    }

    void Update()
    {
        if (autoCycle) timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime * 24f / dayLengthSeconds, 24f);
        if (Input.GetKeyDown(KeyCode.F2)) timeOfDay = IsNight ? 11f : 22f;
        Apply();

        probeTimer -= Time.deltaTime;
        if (probeTimer <= 0f && reflectionProbe != null)
        {
            probeTimer = 4f;
            reflectionProbe.RenderProbe();
        }
    }

    void Apply()
    {
        float rain = WeatherSystem.Instance != null ? WeatherSystem.Instance.RainAmount : 0f;
        float h = Mathf.Sin(timeOfDay / 24f * Mathf.PI * 2f - Mathf.PI * 0.5f); // -1 (tengah malam) .. 1 (siang)
        float day = Mathf.Clamp01((h + 0.1f) / 0.35f);
        IsNight = day < 0.4f;

        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(timeOfDay / 24f * 360f - 90f, 170f, 0f);
            sun.intensity = Mathf.Lerp(0f, 1.25f, day) * (1f - 0.55f * rain);
            sun.color = Color.Lerp(sunsetColor, Color.white, Mathf.Clamp01(h * 2.5f));
            sun.enabled = day > 0.01f;
        }

        RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, day) * (1f - 0.3f * rain);
        Color fog = Color.Lerp(nightFog, dayFog, day);
        RenderSettings.fogColor = Color.Lerp(fog, rainFog * Mathf.Lerp(0.15f, 1f, day), rain * 0.8f);

        if (skyInstance != null && skyInstance.HasProperty("_Exposure"))
            skyInstance.SetFloat("_Exposure", Mathf.Lerp(0.04f, 1.2f, day) * (1f - 0.45f * rain));

        int state = day < 0.65f ? 1 : 0;
        if (state != lampState)
        {
            lampState = state;
            foreach (Light l in lamps) if (l != null) l.enabled = state == 1;
            foreach (Material m in glows) if (m != null) SetGlow(m, state == 1);
        }
    }

    void SetGlow(Material m, bool on)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", on ? glowColor : Color.black);
    }
}
