using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Manajer global: scene, pause, pilihan mobil, pengaturan grafis, dan rekor.</summary>
public class GameManager : MonoBehaviour
{
    static GameManager instance;
    public static GameManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<GameManager>();
                if (instance == null) instance = new GameObject("GameManager").AddComponent<GameManager>();
            }
            return instance;
        }
    }

    public const string MenuScene = "MainMenu";
    public const string RaceScene = "Race";

    public int SelectedCarIndex { get; set; }
    public bool IsPaused { get; private set; }
    public int QualityIndex { get; private set; }
    public bool VSync { get; private set; }
    public bool Shadows { get; private set; }
    public int BestScore { get { return PlayerPrefs.GetInt("best_score", 0); } }
    public float BestRaceTime { get { return PlayerPrefs.GetFloat("best_time", 0f); } }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        SelectedCarIndex = PlayerPrefs.GetInt("selected_car", 0);
        QualityIndex = PlayerPrefs.GetInt("quality", QualitySettings.GetQualityLevel());
        VSync = PlayerPrefs.GetInt("vsync", 1) == 1;
        Shadows = PlayerPrefs.GetInt("shadows", 1) == 1;
        if (Application.isMobilePlatform) { Application.targetFrameRate = 60; VSync = false; }
        ApplyGraphics();
    }

    void ApplyGraphics()
    {
        QualityIndex = Mathf.Clamp(QualityIndex, 0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(QualityIndex, true);
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        QualitySettings.shadows = Shadows ? ShadowQuality.All : ShadowQuality.Disable;
    }

    public void CycleQuality()
    {
        QualityIndex = (QualityIndex + 1) % QualitySettings.names.Length;
        PlayerPrefs.SetInt("quality", QualityIndex);
        ApplyGraphics();
    }

    public void ToggleVSync() { VSync = !VSync; PlayerPrefs.SetInt("vsync", VSync ? 1 : 0); ApplyGraphics(); }
    public void ToggleShadows() { Shadows = !Shadows; PlayerPrefs.SetInt("shadows", Shadows ? 1 : 0); ApplyGraphics(); }

    public void SelectCar(int index)
    {
        SelectedCarIndex = index;
        PlayerPrefs.SetInt("selected_car", index);
    }

    public void SetPause(bool pause)
    {
        IsPaused = pause;
        Time.timeScale = pause ? 0f : 1f;
        AudioListener.pause = pause;
    }

    public void StartRace() { SetPause(false); SceneManager.LoadScene(RaceScene); }
    public void RestartRace() { SetPause(false); SceneManager.LoadScene(RaceScene); }
    public void LoadMainMenu() { SetPause(false); SceneManager.LoadScene(MenuScene); }

    public void SaveResult(int score, float raceTime)
    {
        if (score > BestScore) PlayerPrefs.SetInt("best_score", score);
        if (BestRaceTime <= 0f || raceTime < BestRaceTime) PlayerPrefs.SetFloat("best_time", raceTime);
        PlayerPrefs.Save();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
