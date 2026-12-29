using UnityEngine;

/// <summary>Efek asap drift, jejak ban (skid mark), dan suara ban.</summary>
public class WheelEffects : MonoBehaviour
{
    public CarController car;
    public float slipThreshold = 0.4f;

    WheelCollider[] wheels;
    Transform[] roots;
    ParticleSystem[] smokes;
    TrailRenderer[] trails;
    AudioSource tireSource;

    void Start()
    {
        if (car == null) car = GetComponent<CarController>();
        if (car == null) { enabled = false; return; }
        wheels = new WheelCollider[] { car.frontLeftCollider, car.frontRightCollider, car.rearLeftCollider, car.rearRightCollider };
        roots = new Transform[4]; smokes = new ParticleSystem[4]; trails = new TrailRenderer[4];

        for (int i = 0; i < 4; i++)
        {
            GameObject root = new GameObject("WheelFX_" + i);
            root.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // sumbu Z menghadap atas
            roots[i] = root.transform;

            TrailRenderer tr = root.AddComponent<TrailRenderer>();
            tr.time = 6f; tr.startWidth = 0.28f; tr.endWidth = 0.28f; tr.minVertexDistance = 0.3f;
            tr.alignment = LineAlignment.TransformZ;
            tr.sharedMaterial = ProceduralAssets.SolidMaterial();
            tr.startColor = new Color(0.04f, 0.04f, 0.04f, 0.75f);
            tr.endColor = new Color(0.04f, 0.04f, 0.04f, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.emitting = false;
            trails[i] = tr;

            smokes[i] = ProceduralAssets.CreateEffect(root.transform, "Smoke", new Color(0.88f, 0.88f, 0.88f, 0.55f),
                1.3f, 1.4f, 1.2f, 30f, 28f, true, true);
            ProceduralAssets.SetEmitting(smokes[i], false);
        }

        tireSource = gameObject.AddComponent<AudioSource>();
        tireSource.clip = AudioManager.Instance.TireClip;
        tireSource.loop = true; tireSource.volume = 0f; tireSource.spatialBlend = 0f; tireSource.playOnAwake = false;
        tireSource.Play();
    }

    void Update()
    {
        if (wheels == null) return;
        float maxSlip = 0f;
        for (int i = 0; i < 4; i++)
        {
            WheelCollider w = wheels[i];
            if (w == null) continue;
            WheelHit hit;
            bool grounded = w.GetGroundHit(out hit);
            float slip = grounded ? Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip)) : 0f;
            bool slipping = grounded && slip > slipThreshold && car.SpeedKmh > 6f;
            if (grounded) roots[i].position = hit.point + Vector3.up * 0.03f;
            trails[i].emitting = slipping;
            ProceduralAssets.SetEmitting(smokes[i], slipping);
            if (slipping && slip > maxSlip) maxSlip = slip;
        }

        float target = Mathf.Clamp01((maxSlip - slipThreshold) * 2f) * 0.55f * AudioManager.SfxVolume;
        tireSource.volume = Mathf.Lerp(tireSource.volume, target, Time.deltaTime * 10f);
        tireSource.pitch = 0.9f + Mathf.Clamp01(car.SpeedKmh / 200f) * 0.3f;
    }

    void OnDestroy()
    {
        if (roots == null) return;
        foreach (Transform t in roots) if (t != null) Destroy(t.gameObject);
    }
}
