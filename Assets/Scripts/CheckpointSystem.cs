using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Mengatur urutan checkpoint dan penghitungan lap. Checkpoint[0] = garis finish.</summary>
[DefaultExecutionOrder(-180)]
public class CheckpointSystem : MonoBehaviour
{
    public List<Checkpoint> checkpoints = new List<Checkpoint>();

    public event Action<int, int> CheckpointPassed; // index, jumlah total
    public event Action LapCompleted;

    int next = 1;
    int lastPassed = 0;
    public int NextIndex { get { return next; } }

    public void Register(Checkpoint cp)
    {
        cp.index = checkpoints.Count;
        cp.system = this;
        checkpoints.Add(cp);
    }

    public void ResetProgress()
    {
        next = checkpoints.Count > 1 ? 1 : 0;
        lastPassed = 0;
        UpdateVisuals();
    }

    public void OnCheckpointEntered(Checkpoint cp)
    {
        if (cp.index != next) return;
        lastPassed = cp.index;
        if (cp.index == 0)
        {
            next = checkpoints.Count > 1 ? 1 : 0;
            if (LapCompleted != null) LapCompleted();
        }
        else
        {
            next = (next + 1) % checkpoints.Count;
            if (CheckpointPassed != null) CheckpointPassed(cp.index, checkpoints.Count);
        }
        UpdateVisuals();
    }

    public void GetRespawn(out Vector3 pos, out Quaternion rot)
    {
        if (checkpoints.Count == 0) { pos = Vector3.up; rot = Quaternion.identity; return; }
        Transform t = checkpoints[Mathf.Clamp(lastPassed, 0, checkpoints.Count - 1)].transform;
        pos = t.position + Vector3.up * 0.8f;
        rot = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
    }

    void UpdateVisuals()
    {
        for (int i = 0; i < checkpoints.Count; i++)
            if (checkpoints[i] != null) checkpoints[i].SetState(i == next);
    }
}
