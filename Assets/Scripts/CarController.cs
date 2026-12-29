using UnityEngine;

/// <summary>Kontrol mobil: Rigidbody + 4 WheelCollider (penggerak roda belakang), nitro, handbrake, drift.</summary>
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    public static float GlobalGrip = 1f; // diubah WeatherSystem (hujan = licin)

    [Header("Info")]
    public string carName = "Street Runner";
    public bool isPlayer = true;
    public bool canDrive = true;

    [Header("Wheel Colliders")]
    public WheelCollider frontLeftCollider;
    public WheelCollider frontRightCollider;
    public WheelCollider rearLeftCollider;
    public WheelCollider rearRightCollider;

    [Header("Wheel Meshes")]
    public Transform frontLeftMesh;
    public Transform frontRightMesh;
    public Transform rearLeftMesh;
    public Transform rearRightMesh;

    [Header("Engine")]
    public float motorTorque = 1300f;
    public float brakeTorque = 3500f;
    public float handbrakeTorque = 9000f;
    public float coastBrake = 120f;
    public float topSpeedKmh = 190f;
    public float reverseTopSpeedKmh = 40f;
    public float nitroTorqueMultiplier = 1.6f;
    public float nitroExtraForce = 5000f;
    public float aeroDrag = 0.4f;

    [Header("Steering")]
    public float maxSteerAngle = 30f;
    public float highSpeedSteerAngle = 7f;
    public float steerSpeedKmh = 160f;
    public float steerResponse = 6f;

    [Header("Grip")]
    public float forwardStiffness = 1.3f;
    public float sidewaysStiffness = 1.6f;
    public float handbrakeSidewaysStiffness = 0.7f;
    public float driftLateralSpeed = 3f;

    [Header("Stability")]
    public Vector3 centerOfMassOffset = new Vector3(0f, -0.5f, 0.1f);
    public float downforce = 40f;
    public float antiRoll = 6000f;

    [Header("Lights")]
    public Light[] headlights;

    public event System.Action<float> Crashed;

    public float SpeedKmh { get; private set; }
    public float ForwardSpeedKmh { get; private set; }
    public bool IsDrifting { get; private set; }
    public bool IsGrounded { get; private set; }
    public float ThrottleInput { get; private set; }
    public float Rpm01 { get; private set; }
    public int Gear { get; private set; }
    public Rigidbody Body { get { return rb; } }
    public float HandlingRating { get { return Mathf.Clamp01(sidewaysStiffness / 2f); } }

    Rigidbody rb;
    NitroSystem nitro;
    WheelCollider[] wheels;
    AudioSource engineSource;
    float steerInput, currentSteer, rearSideStiff, rpmSmooth;
    bool handbrake;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        nitro = GetComponent<NitroSystem>();
        wheels = new WheelCollider[] { frontLeftCollider, frontRightCollider, rearLeftCollider, rearRightCollider };
        rearSideStiff = sidewaysStiffness;
        foreach (WheelCollider w in wheels) if (w != null) SetupCurves(w);
    }

    void Start()
    {
        if (isPlayer && engineSource == null)
        {
            GameObject go = new GameObject("EngineAudio");
            go.transform.SetParent(transform, false);
            engineSource = go.AddComponent<AudioSource>();
            engineSource.clip = AudioManager.Instance.EngineClip;
            engineSource.loop = true;
            engineSource.spatialBlend = 0f;
            engineSource.volume = 0.25f;
            engineSource.Play();
        }
    }

    void SetupCurves(WheelCollider w)
    {
        WheelFrictionCurve f = w.forwardFriction;
        f.extremumSlip = 0.4f; f.extremumValue = 1f; f.asymptoteSlip = 0.8f; f.asymptoteValue = 0.55f;
        f.stiffness = forwardStiffness;
        w.forwardFriction = f;
        WheelFrictionCurve s = w.sidewaysFriction;
        s.extremumSlip = 0.3f; s.extremumValue = 1f; s.asymptoteSlip = 0.6f; s.asymptoteValue = 0.7f;
        s.stiffness = sidewaysStiffness;
        w.sidewaysFriction = s;
    }

    void SetFriction(WheelCollider w, float fwd, float side)
    {
        if (w == null) return;
        WheelFrictionCurve f = w.forwardFriction; f.stiffness = fwd; w.forwardFriction = f;
        WheelFrictionCurve s = w.sidewaysFriction; s.stiffness = side; w.sidewaysFriction = s;
    }

    void Update()
    {
        if (isPlayer && canDrive)
        {
            ThrottleInput = CarInput.Vertical;
            steerInput = CarInput.Horizontal;
            handbrake = CarInput.Handbrake;
        }
        else
        {
            ThrottleInput = 0f; steerInput = 0f; handbrake = false;
        }
        UpdateWheelPoses();
        UpdateAudio();
        if (isPlayer && headlights != null)
            foreach (Light l in headlights) if (l != null) l.enabled = DayNightCycle.IsNight;
    }

    void FixedUpdate()
    {
        Vector3 vel = rb.GetPointVelocity(rb.worldCenterOfMass);
        Vector3 local = transform.InverseTransformDirection(vel);
        ForwardSpeedKmh = local.z * 3.6f;
        SpeedKmh = vel.magnitude * 3.6f;

        int grounded = 0;
        foreach (WheelCollider w in wheels) if (w != null && w.isGrounded) grounded++;
        IsGrounded = grounded > 0;
        IsDrifting = IsGrounded && SpeedKmh > 25f && Mathf.Abs(local.x) > driftLateralSpeed;

        // Steering (makin pelan saat kecepatan tinggi)
        float speedFactor = Mathf.Clamp01(SpeedKmh / steerSpeedKmh);
        float targetSteer = steerInput * Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, speedFactor);
        currentSteer = Mathf.Lerp(currentSteer, targetSteer, Time.fixedDeltaTime * steerResponse);
        if (frontLeftCollider != null) frontLeftCollider.steerAngle = currentSteer;
        if (frontRightCollider != null) frontRightCollider.steerAngle = currentSteer;

        // Torsi & rem
        float throttle = ThrottleInput;
        bool boosting = nitro != null && nitro.IsBoosting && throttle > 0.05f;
        float limit = topSpeedKmh * (boosting ? nitro.topSpeedBonus : 1f);
        float motor = 0f, brake = 0f;

        if (!canDrive)
        {
            brake = brakeTorque;
        }
        else if (throttle > 0.01f)
        {
            if (ForwardSpeedKmh < -1f) brake = brakeTorque * throttle;
            else if (SpeedKmh < limit) motor = motorTorque * throttle * (boosting ? nitroTorqueMultiplier : 1f);
        }
        else if (throttle < -0.01f)
        {
            if (ForwardSpeedKmh > 1f) brake = brakeTorque * -throttle;
            else if (-ForwardSpeedKmh < reverseTopSpeedKmh) motor = motorTorque * 0.5f * throttle;
        }
        else
        {
            brake = coastBrake;
        }

        if (rearLeftCollider != null) rearLeftCollider.motorTorque = handbrake ? 0f : motor;
        if (rearRightCollider != null) rearRightCollider.motorTorque = handbrake ? 0f : motor;
        if (frontLeftCollider != null) frontLeftCollider.brakeTorque = brake * 0.6f;
        if (frontRightCollider != null) frontRightCollider.brakeTorque = brake * 0.6f;
        float rearBrake = handbrake ? handbrakeTorque : brake * 0.4f;
        if (rearLeftCollider != null) rearLeftCollider.brakeTorque = rearBrake;
        if (rearRightCollider != null) rearRightCollider.brakeTorque = rearBrake;

        // Grip (hujan + handbrake = drift)
        float grip = GlobalGrip;
        float targetRear = (handbrake ? handbrakeSidewaysStiffness : sidewaysStiffness) * grip;
        rearSideStiff = Mathf.MoveTowards(rearSideStiff, targetRear, Time.fixedDeltaTime * 8f);
        SetFriction(frontLeftCollider, forwardStiffness * grip, sidewaysStiffness * grip);
        SetFriction(frontRightCollider, forwardStiffness * grip, sidewaysStiffness * grip);
        SetFriction(rearLeftCollider, forwardStiffness * grip, rearSideStiff);
        SetFriction(rearRightCollider, forwardStiffness * grip, rearSideStiff);

        // Gaya tambahan
        if (boosting) rb.AddForce(transform.forward * nitroExtraForce);
        rb.AddForce(-vel * vel.magnitude * aeroDrag);
        if (IsGrounded) rb.AddForce(-transform.up * downforce * vel.magnitude);
        ApplyAntiRoll(frontLeftCollider, frontRightCollider);
        ApplyAntiRoll(rearLeftCollider, rearRightCollider);

        // Gear & RPM (simulasi)
        float band = topSpeedKmh / 6f;
        if (ForwardSpeedKmh < -1f) { Gear = -1; }
        else { Gear = Mathf.Clamp(Mathf.FloorToInt(SpeedKmh / band) + 1, 1, 6); }
        float inGear = Gear > 0 ? Mathf.Clamp01((SpeedKmh - (Gear - 1) * band) / band) : Mathf.Clamp01(SpeedKmh / reverseTopSpeedKmh);
        float targetRpm = 0.2f + 0.7f * inGear + 0.1f * Mathf.Max(0f, throttle);
        rpmSmooth = Mathf.Lerp(rpmSmooth, targetRpm, Time.fixedDeltaTime * 8f);
        Rpm01 = Mathf.Clamp01(rpmSmooth);
    }

    void ApplyAntiRoll(WheelCollider l, WheelCollider r)
    {
        if (l == null || r == null) return;
        WheelHit hit;
        float travelL = 1f, travelR = 1f;
        bool gl = l.GetGroundHit(out hit);
        if (gl) travelL = (-l.transform.InverseTransformPoint(hit.point).y - l.radius) / l.suspensionDistance;
        bool gr = r.GetGroundHit(out hit);
        if (gr) travelR = (-r.transform.InverseTransformPoint(hit.point).y - r.radius) / r.suspensionDistance;
        float force = (travelL - travelR) * antiRoll;
        if (gl) rb.AddForceAtPosition(l.transform.up * -force, l.transform.position);
        if (gr) rb.AddForceAtPosition(r.transform.up * force, r.transform.position);
    }

    void UpdateWheelPoses()
    {
        Pose(frontLeftCollider, frontLeftMesh);
        Pose(frontRightCollider, frontRightMesh);
        Pose(rearLeftCollider, rearLeftMesh);
        Pose(rearRightCollider, rearRightMesh);
    }

    static void Pose(WheelCollider c, Transform m)
    {
        if (c == null || m == null) return;
        Vector3 p; Quaternion q;
        c.GetWorldPose(out p, out q);
        m.SetPositionAndRotation(p, q);
    }

    void UpdateAudio()
    {
        if (engineSource == null) return;
        bool boosting = nitro != null && nitro.IsBoosting;
        engineSource.pitch = Mathf.Lerp(0.7f, 2.2f, Rpm01) + (boosting ? 0.12f : 0f);
        float target = (0.25f + 0.35f * Mathf.Abs(ThrottleInput)) * AudioManager.SfxVolume;
        engineSource.volume = Mathf.Lerp(engineSource.volume, target, Time.deltaTime * 6f);
    }

    void OnCollisionEnter(Collision c)
    {
        if (!isPlayer) return;
        float impact = c.relativeVelocity.magnitude;
        if (impact < 3f) return;
        AudioManager.Instance.PlayCrash(Mathf.Clamp01(impact / 15f));
        if (Crashed != null) Crashed(impact);
    }

    static void ZeroVelocity(Rigidbody r)
    {
#if UNITY_6000_0_OR_NEWER
        r.linearVelocity = Vector3.zero;
#else
        r.velocity = Vector3.zero;
#endif
        r.angularVelocity = Vector3.zero;
    }

    /// <summary>Pindahkan mobil (respawn) dan hentikan semua gerakan.</summary>
    public void ResetTo(Vector3 position, Quaternion rotation)
    {
        ZeroVelocity(rb);
        rb.position = position;
        rb.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        currentSteer = 0f;
    }

    /// <summary>Dipakai menu pilih mobil: mobil hanya tampil (tanpa fisika/script aktif).</summary>
    public void SetPreviewMode()
    {
        isPlayer = false; canDrive = false;
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        foreach (WheelCollider w in GetComponentsInChildren<WheelCollider>()) w.enabled = false;
        foreach (MonoBehaviour m in GetComponentsInChildren<MonoBehaviour>()) m.enabled = false;
    }
}
