using UnityEngine;

/// <summary>
/// Kamera chase di belakang mobil (C = ganti sudut pandang). Efek FOV saat ngebut/nitro dan getar saat tabrakan.
/// Jika memakai Cinemachine, centang useCinemachine: script ini hanya mengatur FOV, posisi diurus virtual camera.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CarCamera : MonoBehaviour
{
    public Transform target;
    public bool useCinemachine = false;

    public float distance = 6.5f;
    public float height = 2.4f;
    public float lookHeight = 1.2f;
    public float positionSmooth = 6f;
    public float rotationSmooth = 5f;
    public Vector3 hoodOffset = new Vector3(0f, 1.15f, 0.5f);

    public float baseFov = 60f;
    public float maxFov = 82f;
    public float nitroFovBonus = 8f;

    enum View { Chase, Far, Hood }
    View view = View.Chase;

    Camera cam;
    CarController car;
    NitroSystem nitro;
    Quaternion smoothRot = Quaternion.identity;
    float shake;

    void Awake() { cam = GetComponent<Camera>(); }

    public void SetTarget(Transform t)
    {
        if (car != null) car.Crashed -= OnCrash;
        target = t;
        car = t != null ? t.GetComponent<CarController>() : null;
        nitro = t != null ? t.GetComponent<NitroSystem>() : null;
        if (car != null) car.Crashed += OnCrash;
        if (t != null)
        {
            Vector3 f = t.forward; f.y = 0f;
            smoothRot = Quaternion.LookRotation(f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward);
            if (!useCinemachine) transform.position = t.position - smoothRot * Vector3.forward * distance + Vector3.up * height;
        }
    }

    void OnDestroy() { if (car != null) car.Crashed -= OnCrash; }
    void OnCrash(float impact) { shake = Mathf.Clamp(impact / 15f, 0.2f, 1f); }

    void LateUpdate()
    {
        if (target == null) return;
        if (Input.GetKeyDown(KeyCode.C)) view = (View)(((int)view + 1) % 3);

        float speed = car != null ? car.SpeedKmh : 0f;
        float fov = Mathf.Lerp(baseFov, maxFov, Mathf.Clamp01(speed / 250f));
        if (nitro != null && nitro.IsBoosting) fov += nitroFovBonus;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, Time.deltaTime * 3f);
        if (useCinemachine) return;

        float dt = Time.deltaTime;
        if (view == View.Hood)
        {
            transform.position = target.TransformPoint(hoodOffset);
            transform.rotation = target.rotation;
        }
        else
        {
            Vector3 f = target.forward; f.y = 0f;
            if (f.sqrMagnitude > 0.001f)
                smoothRot = Quaternion.Slerp(smoothRot, Quaternion.LookRotation(f.normalized), rotationSmooth * dt);
            float d = view == View.Far ? distance * 1.7f : distance;
            float h = view == View.Far ? height * 1.8f : height;
            Vector3 desired = target.position - smoothRot * Vector3.forward * d + Vector3.up * h;
            transform.position = Vector3.Lerp(transform.position, desired, positionSmooth * dt);
            Vector3 look = target.position + Vector3.up * lookHeight + smoothRot * Vector3.forward * 2f;
            Quaternion wanted = Quaternion.LookRotation(look - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted, 10f * dt);
        }

        float rumble = (nitro != null && nitro.IsBoosting) ? 0.03f : 0f;
        float amount = shake * 0.35f + rumble;
        if (amount > 0f) transform.position += Random.insideUnitSphere * amount;
        shake = Mathf.MoveTowards(shake, 0f, dt * 2f);
    }
}
