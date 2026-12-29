using UnityEngine;

/// <summary>Pusat input: keyboard (PC) + tombol layar (Android). Memakai Input Manager lama.</summary>
public static class CarInput
{
    public static bool MobileGas, MobileBrake, MobileLeft, MobileRight, MobileNitro;

    public static float Vertical
    {
        get { return Mathf.Clamp(Input.GetAxisRaw("Vertical") + (MobileGas ? 1f : 0f) - (MobileBrake ? 1f : 0f), -1f, 1f); }
    }

    public static float Horizontal
    {
        get { return Mathf.Clamp(Input.GetAxisRaw("Horizontal") + (MobileRight ? 1f : 0f) - (MobileLeft ? 1f : 0f), -1f, 1f); }
    }

    public static bool Handbrake { get { return Input.GetKey(KeyCode.Space); } }

    public static bool Nitro
    {
        get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || MobileNitro; }
    }

    public static void Reset()
    {
        MobileGas = MobileBrake = MobileLeft = MobileRight = MobileNitro = false;
    }
}
