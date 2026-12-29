using UnityEngine;

/// <summary>Gerbang checkpoint (trigger). Index 0 = garis start/finish.</summary>
public class Checkpoint : MonoBehaviour
{
    public int index;
    public CheckpointSystem system;
    public Renderer[] renderers;

    static readonly Color Idle = new Color(1f, 0.85f, 0.1f, 1f);
    static readonly Color Next = new Color(0.1f, 1f, 0.35f, 1f);
    static readonly Color Finish = new Color(1f, 1f, 1f, 1f);

    void OnTriggerEnter(Collider other)
    {
        CarController car = other.GetComponentInParent<CarController>();
        if (car != null && car.isPlayer && system != null) system.OnCheckpointEntered(this);
    }

    public void SetState(bool isNext)
    {
        Color c = isNext ? Next : (index == 0 ? Finish : Idle);
        if (renderers == null) return;
        foreach (Renderer r in renderers) if (r != null) r.material.color = c;
    }
}
