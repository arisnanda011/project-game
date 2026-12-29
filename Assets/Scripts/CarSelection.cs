using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Showroom pemilihan mobil: putar tampilan 3D, lihat statistik, lalu mulai balapan.</summary>
public class CarSelection : MonoBehaviour
{
    public CarController[] carPrefabs;
    public Transform previewPoint;
    public float rotateSpeed = 25f;

    public TMP_Text nameText;
    public RectTransform speedFill, accelFill, handlingFill;
    public Button prevButton, nextButton, confirmButton;

    int index;
    GameObject current;

    void Start()
    {
        if (carPrefabs == null || carPrefabs.Length == 0) return;
        index = Mathf.Clamp(GameManager.Instance.SelectedCarIndex, 0, carPrefabs.Length - 1);
        if (prevButton != null) prevButton.onClick.AddListener(() => Step(-1));
        if (nextButton != null) nextButton.onClick.AddListener(() => Step(1));
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        Show(index);
    }

    void Update()
    {
        if (previewPoint != null) previewPoint.Rotate(0f, rotateSpeed * Time.unscaledDeltaTime, 0f);
        if (Input.GetKeyDown(KeyCode.LeftArrow) && prevButton != null && prevButton.gameObject.activeInHierarchy) Step(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) && nextButton != null && nextButton.gameObject.activeInHierarchy) Step(1);
    }

    void Step(int dir)
    {
        AudioManager.Instance.PlayClick();
        index = (index + dir + carPrefabs.Length) % carPrefabs.Length;
        Show(index);
    }

    void Confirm()
    {
        AudioManager.Instance.PlayClick();
        GameManager.Instance.SelectCar(index);
        GameManager.Instance.StartRace();
    }

    void Show(int i)
    {
        if (current != null) Destroy(current);
        CarController prefab = carPrefabs[i];
        CarController car = Instantiate(prefab, previewPoint.position, previewPoint.rotation, previewPoint);
        car.SetPreviewMode();
        current = car.gameObject;

        if (nameText != null) nameText.text = prefab.carName.ToUpper();
        UIUtil.SetFill(speedFill, prefab.topSpeedKmh / 260f);
        UIUtil.SetFill(accelFill, prefab.motorTorque / 1900f);
        UIUtil.SetFill(handlingFill, prefab.HandlingRating);
    }
}
