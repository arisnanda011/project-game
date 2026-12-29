using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Pengaturan suara (master/musik/efek) dan grafis (kualitas, VSync, bayangan).</summary>
public class SettingsPanel : MonoBehaviour
{
    public Slider masterSlider, musicSlider, sfxSlider;
    public Button qualityButton, vsyncButton, shadowsButton;

    void Awake()
    {
        if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetMaster(v));
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetMusic(v));
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetSfx(v));
        if (qualityButton != null) qualityButton.onClick.AddListener(() => { GameManager.Instance.CycleQuality(); Refresh(); });
        if (vsyncButton != null) vsyncButton.onClick.AddListener(() => { GameManager.Instance.ToggleVSync(); Refresh(); });
        if (shadowsButton != null) shadowsButton.onClick.AddListener(() => { GameManager.Instance.ToggleShadows(); Refresh(); });
    }

    void OnEnable()
    {
        AudioManager.Instance.PlayClick();
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(AudioManager.MasterVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioManager.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.SfxVolume);
        Refresh();
    }

    void Refresh()
    {
        GameManager gm = GameManager.Instance;
        SetLabel(qualityButton, "GRAFIS: " + QualitySettings.names[gm.QualityIndex].ToUpper());
        SetLabel(vsyncButton, "VSYNC: " + (gm.VSync ? "AKTIF" : "MATI"));
        SetLabel(shadowsButton, "BAYANGAN: " + (gm.Shadows ? "AKTIF" : "MATI"));
    }

    static void SetLabel(Button b, string text)
    {
        if (b == null) return;
        TMP_Text t = b.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = text;
    }
}
