using UnityEngine;
using UnityEngine.InputSystem;

// Kalibrasi ADXL345: rata-rata sumbu X saat sensor diam = posisi tengah.
// Dipakai di scene game (otomatis di awal) dan di menu (lewat tombol Pengaturan).
public class Calibration : MonoBehaviour
{
    public static float Offset; // static: hasil kalibrasi di menu terbawa ke game

    public float calibTime = 3f; // detik; 1 detik terakhir dipakai untuk rata-rata
    [Tooltip("Kalibrasi di awal scene, saat Arduino dicolok ulang, dan tombol C. Matikan di menu.")]
    public bool auto = true;

    public bool Active { get; private set; }

    float timer, sum;
    int n;
    bool wasConnected;

    void Start()
    {
        wasConnected = Arduino.Connected;
        if (auto) Begin();
    }

    public void Begin()
    {
        Active = true;
        timer = calibTime;
        sum = 0; n = 0;
        Debug.Log("Kalibrasi ADXL345: taruh sensor datar di posisi tengah, jangan digerakkan...");
    }

    void Update()
    {
        bool connected = Arduino.Connected;
        // kalibrasi ulang: tekan C, atau Arduino baru dicolok lagi (tidak saat pause / game over)
        bool again = Keyboard.current?.cKey.wasPressedThisFrame == true || !wasConnected;
        if (auto && connected && again && !Active && Time.timeScale > 0) Begin();
        wasConnected = connected;

        if (!Active) return;
        Time.timeScale = 0; // tiap frame, karena Game.Start juga menyetel timeScale
        if (!connected)
        {
            timer = calibTime; sum = 0; n = 0; // tunggu Arduino, hitung mundur mulai saat tersambung
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true) End();
            return;
        }
        timer -= Time.unscaledDeltaTime;
        if (timer < 1f) { sum += Arduino.Accel.x; n++; }
        if (timer > 0) return;
        Offset = n > 0 ? sum / n : 0;
        Debug.Log($"Kalibrasi selesai, offset X = {Offset:+0.000;-0.000} g");
        End();
    }

    void End()
    {
        Active = false;
        Time.timeScale = 1;
    }

    void OnGUI()
    {
        if (!Active) return;
        var full = new Rect(0, 0, Screen.width, Screen.height);
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(full, Texture2D.whiteTexture);
        GUI.color = Color.white;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 32 };
        GUI.Label(full, Arduino.Connected
            ? $"KALIBRASI SENSOR\nTaruh sensor datar di posisi tengah\nJangan digerakkan... {Mathf.CeilToInt(timer)}"
            : "Menghubungkan Arduino...\nTekan SPASI untuk lewati (main pakai keyboard)", style);
    }
}
