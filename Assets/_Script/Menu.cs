using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Dipakai di 2 tempat, tombolnya sama (Button.onClick):
// - Menu utama (isPause = false): Mulai = main, Keluar = tutup game.
// - Menu pause di game (isPause = true): Esc buka/tutup, Mulai = lanjut, Keluar = kembali ke menu utama.
// Pengaturan = panel kehalusan sensor (EMA) + kalibrasi ulang.
public class Menu : MonoBehaviour
{
    public bool isPause;
    public GameObject root;          // seluruh isi menu; disembunyikan saat kalibrasi. Pause: yang dibuka/tutup Esc.
    public GameObject buttons;       // kolom Mulai / Pengaturan / Keluar
    public GameObject settings;      // panel pengaturan
    public Slider smooth;
    public Text smoothLabel;
    public Calibration calibration;
    public string gameScene = "SampleScene", menuScene = "Welcome";

    void Start()
    {
        smooth.value = PlayerPrefs.GetFloat(Heli.SmoothKey, Heli.SmoothDefault);
        smooth.onValueChanged.AddListener(SetSmooth);
        SetSmooth(smooth.value);
        ShowSettings(false);
    }

    void Update()
    {
        if (calibration.Active) return;
        if (!isPause)
        {
            if (!root.activeSelf) root.SetActive(true); // kalibrasi selesai, tampilkan menu lagi
            return;
        }
        // buka hanya saat game jalan (bukan saat game over); tutup kapan saja
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && (root.activeSelf || Time.timeScale > 0))
            SetPaused(!root.activeSelf);
    }

    void SetPaused(bool paused)
    {
        root.SetActive(paused);
        ShowSettings(false);
        Time.timeScale = paused ? 0 : 1;
    }

    void ShowSettings(bool show)
    {
        settings.SetActive(show);
        buttons.SetActive(!show);
    }

    void SetSmooth(float v)
    {
        PlayerPrefs.SetFloat(Heli.SmoothKey, v);
        smoothLabel.text = v < 0.005f ? "Kehalusan gerak: mati" : $"Kehalusan gerak: {v:0.00} detik";
    }

    public void Mulai()
    {
        if (isPause) SetPaused(false);
        else SceneManager.LoadScene(gameScene);
    }

    public void Pengaturan() => ShowSettings(true);
    public void Kembali() => ShowSettings(false);

    public void Kalibrasi()
    {
        ShowSettings(false);
        root.SetActive(false);
        calibration.Begin(); // selesai kalibrasi: game lanjut / menu utama muncul lagi
    }

    public void Keluar()
    {
        PlayerPrefs.Save();
        if (isPause)
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(menuScene);
            return;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
