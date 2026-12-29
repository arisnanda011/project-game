using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Mengatur balapan: spawn mobil pilihan, countdown, lap, timer, skor, dan layar finish.</summary>
public class RaceManager : MonoBehaviour
{
    public enum State { Countdown, Racing, Finished }

    [Header("Referensi Scene")]
    public CarController[] carPrefabs;
    public TrackGenerator track;
    public CheckpointSystem checkpointSystem;
    public CarCamera carCamera;
    public SpeedometerUI speedometer;
    public Transform fallbackSpawn;

    [Header("Aturan")]
    public int totalLaps = 3;
    public int countdownFrom = 3;

    [Header("UI")]
    public TMP_Text lapText;
    public TMP_Text timeText;
    public TMP_Text bestLapText;
    public TMP_Text scoreText;
    public TMP_Text messageText;
    public TMP_Text countdownText;
    public TMP_Text finishText;
    public GameObject finishPanel;
    public Button finishRestartButton;
    public Button finishMenuButton;

    public State CurrentState { get; private set; }
    public CarController PlayerCar { get; private set; }

    NitroSystem nitro;
    float raceTime, lapTime, bestLap = float.MaxValue, score, messageTimer;
    int currentLap = 1;

    void Start()
    {
        GameManager.Instance.SetPause(false);
        CarInput.Reset();
        if (track == null) track = FindFirstObjectByType<TrackGenerator>();
        if (checkpointSystem == null) checkpointSystem = FindFirstObjectByType<CheckpointSystem>();
        if (carCamera == null) carCamera = FindFirstObjectByType<CarCamera>();

        SpawnPlayer();

        if (finishPanel != null) finishPanel.SetActive(false);
        if (finishRestartButton != null) finishRestartButton.onClick.AddListener(() => GameManager.Instance.RestartRace());
        if (finishMenuButton != null) finishMenuButton.onClick.AddListener(() => GameManager.Instance.LoadMainMenu());

        if (checkpointSystem != null)
        {
            checkpointSystem.ResetProgress();
            checkpointSystem.CheckpointPassed += OnCheckpoint;
            checkpointSystem.LapCompleted += OnLap;
        }
        UpdateUI();
        StartCoroutine(CountdownRoutine());
    }

    void OnDestroy()
    {
        if (checkpointSystem != null)
        {
            checkpointSystem.CheckpointPassed -= OnCheckpoint;
            checkpointSystem.LapCompleted -= OnLap;
        }
        if (PlayerCar != null) PlayerCar.Crashed -= OnCrash;
    }

    void SpawnPlayer()
    {
        if (carPrefabs == null || carPrefabs.Length == 0) { Debug.LogError("RaceManager: carPrefabs kosong!"); return; }
        Vector3 pos = Vector3.up; Quaternion rot = Quaternion.identity;
        if (track != null) track.GetSpawn(out pos, out rot);
        else if (fallbackSpawn != null) { pos = fallbackSpawn.position; rot = fallbackSpawn.rotation; }

        int idx = Mathf.Clamp(GameManager.Instance.SelectedCarIndex, 0, carPrefabs.Length - 1);
        PlayerCar = Instantiate(carPrefabs[idx], pos, rot);
        PlayerCar.isPlayer = true;
        PlayerCar.canDrive = false;
        nitro = PlayerCar.GetComponent<NitroSystem>();
        PlayerCar.Crashed += OnCrash;
        if (carCamera != null) carCamera.SetTarget(PlayerCar.transform);
        if (speedometer != null) speedometer.SetCar(PlayerCar);
    }

    IEnumerator CountdownRoutine()
    {
        CurrentState = State.Countdown;
        yield return new WaitForSeconds(0.8f);
        for (int i = countdownFrom; i > 0; i--)
        {
            SetCountdown(i.ToString());
            AudioManager.Instance.PlayCountdown(false);
            yield return new WaitForSeconds(1f);
        }
        SetCountdown("GO!");
        AudioManager.Instance.PlayCountdown(true);
        CurrentState = State.Racing;
        if (PlayerCar != null) PlayerCar.canDrive = true;
        yield return new WaitForSeconds(0.8f);
        SetCountdown("");
    }

    void SetCountdown(string s) { if (countdownText != null) countdownText.text = s; }

    void Update()
    {
        if (CurrentState == State.Racing && PlayerCar != null)
        {
            float dt = Time.deltaTime;
            raceTime += dt;
            lapTime += dt;
            score += PlayerCar.SpeedKmh * 0.05f * dt;
            if (PlayerCar.IsDrifting) score += 40f * dt;
            if (nitro != null && nitro.IsBoosting) score += 15f * dt;
            if (Input.GetKeyDown(KeyCode.R)) Respawn();
        }
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && messageText != null) messageText.text = "";
        }
        UpdateUI();
    }

    public void Respawn()
    {
        if (PlayerCar == null || checkpointSystem == null || CurrentState != State.Racing) return;
        Vector3 p; Quaternion r;
        checkpointSystem.GetRespawn(out p, out r);
        PlayerCar.ResetTo(p, r);
        score = Mathf.Max(0f, score - 25f);
    }

    void OnCrash(float impact) { score = Mathf.Max(0f, score - impact * 3f); }

    void OnCheckpoint(int index, int total)
    {
        score += 100f;
        ShowMessage("CHECKPOINT " + index + "/" + (total - 1));
        AudioManager.Instance.PlayCheckpoint();
    }

    void OnLap()
    {
        if (CurrentState != State.Racing) return;
        if (lapTime < bestLap) bestLap = lapTime;
        string lt = FormatTime(lapTime);
        lapTime = 0f;
        score += 500f;
        AudioManager.Instance.PlayCheckpoint();
        if (currentLap >= totalLaps) { Finish(); return; }
        currentLap++;
        ShowMessage("LAP " + currentLap + "  (lap sebelumnya " + lt + ")");
    }

    void Finish()
    {
        CurrentState = State.Finished;
        if (PlayerCar != null) PlayerCar.canDrive = false;
        score += Mathf.Max(0f, 3000f - raceTime * 10f);
        int finalScore = Mathf.RoundToInt(score);
        GameManager.Instance.SaveResult(finalScore, raceTime);
        if (finishText != null)
            finishText.text = "FINISH!\nWaktu total: " + FormatTime(raceTime) +
                              "\nLap terbaik: " + FormatTime(bestLap) +
                              "\nSkor: " + finalScore +
                              "\nRekor skor: " + GameManager.Instance.BestScore;
        if (finishPanel != null) finishPanel.SetActive(true);
        ShowMessage("");
    }

    void ShowMessage(string s)
    {
        if (messageText == null) return;
        messageText.text = s;
        messageTimer = 2.5f;
    }

    void UpdateUI()
    {
        if (lapText != null) lapText.text = "LAP " + Mathf.Min(currentLap, totalLaps) + "/" + totalLaps;
        if (timeText != null) timeText.text = "WAKTU " + FormatTime(raceTime);
        if (bestLapText != null) bestLapText.text = "TERBAIK " + (bestLap < float.MaxValue ? FormatTime(bestLap) : "--:--.--");
        if (scoreText != null) scoreText.text = "SKOR " + Mathf.RoundToInt(score);
    }

    public static string FormatTime(float t)
    {
        if (t >= float.MaxValue) return "--:--.--";
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return m.ToString("00") + ":" + s.ToString("00.00");
    }
}
