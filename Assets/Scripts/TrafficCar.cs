using UnityEngine;

/// <summary>Kendaraan lalu lintas AI yang mengikuti jalur trek (kinematic, bisa ditabrak pemain).</summary>
[RequireComponent(typeof(Rigidbody))]
public class TrafficCar : MonoBehaviour
{
    public TrackGenerator track;
    public float distance;
    public float lateral;
    public float speedKmh = 45f;

    Rigidbody rb;

    void Awake() { rb = GetComponent<Rigidbody>(); }

    void FixedUpdate()
    {
        if (track == null) return;
        distance += speedKmh / 3.6f * Time.fixedDeltaTime;
        Vector3 p; Quaternion r;
        track.Evaluate(distance, lateral, out p, out r);
        rb.MovePosition(p);
        rb.MoveRotation(r);
    }
}
