using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Menu utama: Play, Pilih Mobil, Pengaturan, Keluar.</summary>
public class MainMenu : MonoBehaviour
{
    public GameObject mainPanel, carPanel, settingsPanel;
    public Button playButton, carButton, settingsButton, quitButton, carBackButton, settingsBackButton;
    public TMP_Text bestText;

    static void Wire(Button b, UnityEngine.Events.UnityAction a)
    {
        if (b == null) return;
        b.onClick.AddListener(() => { AudioManager.Instance.PlayClick(); a(); });
    }

    void Awake()
    {
        Wire(playButton, () => GameManager.Instance.StartRace());
        Wire(carButton, () => Show(carPanel));
        Wire(settingsButton, () => Show(settingsPanel));
        Wire(carBackButton, () => Show(mainPanel));
        Wire(settingsBackButton, () => Show(mainPanel));
        Wire(quitButton, () => GameManager.Instance.QuitGame());
    }

    void Start()
    {
        GameManager.Instance.SetPause(false);
        Show(mainPanel);
        if (quitButton != null && (Application.platform == RuntimePlatform.WebGLPlayer || Application.platform == RuntimePlatform.IPhonePlayer))
            quitButton.gameObject.SetActive(false);
        if (bestText != null)
        {
            GameManager gm = GameManager.Instance;
            bestText.text = "REKOR SKOR: " + gm.BestScore + "   |   WAKTU TERBAIK: " + (gm.BestRaceTime > 0f ? RaceManager.FormatTime(gm.BestRaceTime) : "--:--.--");
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && mainPanel != null && !mainPanel.activeSelf) Show(mainPanel);
    }

    void Show(GameObject panel)
    {
        if (mainPanel != null) mainPanel.SetActive(panel == mainPanel);
        if (carPanel != null) carPanel.SetActive(panel == carPanel);
        if (settingsPanel != null) settingsPanel.SetActive(panel == settingsPanel);
    }
}
