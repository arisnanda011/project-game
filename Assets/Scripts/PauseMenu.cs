using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Menu pause (Esc / P / tombol Android Back): lanjut, respawn, siang-malam, cuaca, pengaturan, restart, menu utama.</summary>
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel, settingsPanel;
    public Button pauseButton, resumeButton, respawnButton, timeButton, weatherButton,
                  settingsButton, settingsBackButton, restartButton, menuButton;
    public RaceManager race;

    static void Wire(Button b, UnityEngine.Events.UnityAction a)
    {
        if (b == null) return;
        b.onClick.AddListener(() => { AudioManager.Instance.PlayClick(); a(); });
    }

    void Awake()
    {
        Wire(pauseButton, () => SetPaused(true));
        Wire(resumeButton, () => SetPaused(false));
        Wire(respawnButton, () => { SetPaused(false); if (race != null) race.Respawn(); });
        Wire(timeButton, () => { if (DayNightCycle.Instance != null) DayNightCycle.Instance.ToggleDayNight(); UpdateLabels(); });
        Wire(weatherButton, () => { if (WeatherSystem.Instance != null) WeatherSystem.Instance.ToggleRain(); UpdateLabels(); });
        Wire(settingsButton, () => { if (settingsPanel != null) settingsPanel.SetActive(true); });
        Wire(settingsBackButton, () => { if (settingsPanel != null) settingsPanel.SetActive(false); });
        Wire(restartButton, () => GameManager.Instance.RestartRace());
        Wire(menuButton, () => GameManager.Instance.LoadMainMenu());
    }

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    void Update()
    {
        if (race != null && race.CurrentState == RaceManager.State.Finished) return;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (settingsPanel != null && settingsPanel.activeSelf) settingsPanel.SetActive(false);
            else SetPaused(!GameManager.Instance.IsPaused);
        }
    }

    public void SetPaused(bool pause)
    {
        GameManager.Instance.SetPause(pause);
        if (pausePanel != null) pausePanel.SetActive(pause);
        if (!pause && settingsPanel != null) settingsPanel.SetActive(false);
        if (pause) { CarInput.Reset(); UpdateLabels(); }
    }

    void UpdateLabels()
    {
        SetLabel(timeButton, "WAKTU: " + (DayNightCycle.IsNight ? "MALAM" : "SIANG"));
        bool rain = WeatherSystem.Instance != null && WeatherSystem.Instance.raining;
        SetLabel(weatherButton, "CUACA: " + (rain ? "HUJAN" : "CERAH"));
    }

    static void SetLabel(Button b, string text)
    {
        if (b == null) return;
        TMP_Text t = b.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = text;
    }
}
