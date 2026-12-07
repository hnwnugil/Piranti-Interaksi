using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Dipakai di 2 tempat, tombolnya sama (Button.onClick):
// - Menu utama (isPause = false): Mulai = main, Keluar = tutup game.
// - Menu pause di game (isPause = true): Esc buka/tutup, Mulai = lanjut, Keluar = kembali ke menu utama.
// Pengaturan = kalibrasi ulang sensor.
public class Menu : MonoBehaviour
{
    public bool isPause;
    public GameObject buttons;       // menu pause: panel gelap + tombol. Menu utama: kolom tombol.
    public Calibration calibration;
    public string gameScene = "SampleScene", menuScene = "Welcome";

    void Update()
    {
        if (calibration.Active) return;
        if (!isPause)
        {
            if (!buttons.activeSelf) buttons.SetActive(true); // kalibrasi selesai, tampilkan menu lagi
            return;
        }
        // buka hanya saat game jalan (bukan saat game over); tutup kapan saja
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && (buttons.activeSelf || Time.timeScale > 0))
            SetPaused(!buttons.activeSelf);
    }

    void SetPaused(bool paused)
    {
        buttons.SetActive(paused);
        Time.timeScale = paused ? 0 : 1;
    }

    public void Mulai()
    {
        if (isPause) SetPaused(false);
        else SceneManager.LoadScene(gameScene);
    }

    public void Pengaturan()
    {
        buttons.SetActive(false);
        calibration.Begin(); // selesai kalibrasi: game lanjut / menu utama muncul lagi
    }

    public void Keluar()
    {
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
