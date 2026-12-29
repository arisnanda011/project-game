using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tombol tahan (hold) untuk kontrol Android. Pasang pada objek UI yang punya Image.</summary>
public class UIHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum ButtonAction { Gas, Brake, Left, Right, Nitro }
    public ButtonAction action = ButtonAction.Gas;

    void Set(bool v)
    {
        switch (action)
        {
            case ButtonAction.Gas: CarInput.MobileGas = v; break;
            case ButtonAction.Brake: CarInput.MobileBrake = v; break;
            case ButtonAction.Left: CarInput.MobileLeft = v; break;
            case ButtonAction.Right: CarInput.MobileRight = v; break;
            case ButtonAction.Nitro: CarInput.MobileNitro = v; break;
        }
    }

    public void OnPointerDown(PointerEventData e) { Set(true); }
    public void OnPointerUp(PointerEventData e) { Set(false); }
    void OnDisable() { Set(false); }
}
