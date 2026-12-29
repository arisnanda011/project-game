using UnityEngine;

/// <summary>Menampilkan tombol kontrol layar hanya di Android/iOS (F3 untuk menampilkan di PC saat testing).</summary>
public class MobileInput : MonoBehaviour
{
    public GameObject controlsRoot;
    public bool showOnDesktop = false;

    void Start()
    {
        if (controlsRoot != null) controlsRoot.SetActive(Application.isMobilePlatform || showOnDesktop);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3) && controlsRoot != null)
            controlsRoot.SetActive(!controlsRoot.activeSelf);
    }

    void OnDisable() { CarInput.Reset(); }
}
