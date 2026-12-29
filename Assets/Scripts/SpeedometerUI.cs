using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>HUD kecepatan (KM/H), gear, RPM dan bar nitro.</summary>
public class SpeedometerUI : MonoBehaviour
{
    public CarController car;
    public TMP_Text speedText;
    public TMP_Text gearText;
    public RectTransform rpmFill;
    public RectTransform nitroFill;
    public Image nitroFillImage;
    public Color nitroNormal = new Color(0.2f, 0.8f, 1f);
    public Color nitroActive = new Color(1f, 0.5f, 0.1f);

    NitroSystem nitro;
    float shownSpeed;

    public void SetCar(CarController c)
    {
        car = c;
        nitro = c != null ? c.GetComponent<NitroSystem>() : null;
    }

    void Update()
    {
        if (car == null) return;
        shownSpeed = Mathf.Lerp(shownSpeed, car.SpeedKmh, Time.unscaledDeltaTime * 10f);
        if (speedText != null) speedText.text = Mathf.RoundToInt(shownSpeed).ToString();
        if (gearText != null) gearText.text = car.Gear < 0 ? "R" : car.Gear.ToString();
        UIUtil.SetFill(rpmFill, car.Rpm01);
        if (nitro != null)
        {
            UIUtil.SetFill(nitroFill, nitro.Normalized);
            if (nitroFillImage != null) nitroFillImage.color = nitro.IsBoosting ? nitroActive : nitroNormal;
        }
    }
}

public static class UIUtil
{
    /// <summary>Mengisi bar dengan mengatur anchor kanan (tanpa butuh sprite).</summary>
    public static void SetFill(RectTransform r, float v)
    {
        if (r == null) return;
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(Mathf.Clamp01(v), 1f);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
