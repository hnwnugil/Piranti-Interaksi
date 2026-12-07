using System;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

// Auto-deteksi Arduino Uno yang menjalankan Arduino/adxl345/adxl345.ino.
// Tidak perlu dipasang di scene: jalan otomatis saat Play. Baca Arduino.Connected & Arduino.Accel (satuan g).
public static class Arduino
{
    public const int Baud = 115200;
    public static volatile bool Connected;
    public static Vector3 Accel; // ponytail: ditulis thread lain tanpa lock, cukup untuk input; pakai lock kalau butuh konsisten per-frame

    // Domain reload dimatikan di proyek ini, jadi static bertahan antar Play.
    // gen naik tiap Play/Stop supaya thread dari sesi lama berhenti sendiri.
    static volatile int gen;

    [RuntimeInitializeOnLoadMethod]
    static void Boot()
    {
        int my = ++gen;
        Connected = false;
        Accel = default;
        Application.quitting -= Stop;
        Application.quitting += Stop;
        new Thread(() => Loop(my)) { IsBackground = true }.Start();
    }

    static void Stop() { gen++; Connected = false; }

    static void Loop(int my)
    {
        SerialPort sp = null;
        while (my == gen)
        {
            if (sp == null && (sp = Find()) == null) { Thread.Sleep(1000); continue; }
            if (my != gen) break;
            Connected = true;
            try
            {
                if (TryParse(sp.ReadLine(), out var a) && my == gen) Accel = a;
            }
            catch (TimeoutException) { }
            catch (Exception e)
            {
                Debug.LogWarning($"Arduino terputus: {e.Message}");
                sp.Close(); sp = null;
                if (my == gen) Connected = false;
            }
        }
        sp?.Close();
    }

    static SerialPort Find()
    {
        foreach (var name in Candidates())
        {
            try
            {
                // Uno reset saat port dibuka (~2 detik), jadi timeout awal 3 detik.
                var sp = new SerialPort(name, Baud) { ReadTimeout = 3000, NewLine = "\n" };
                sp.Open();
                for (int i = 0; i < 5; i++)
                {
                    var line = sp.ReadLine();
                    if (TryParse(line, out _))
                    {
                        Debug.Log($"Arduino + ADXL345 terdeteksi di {name}");
                        sp.ReadTimeout = 500;
                        return sp;
                    }
                    if (line.StartsWith("ERR")) { Debug.LogError($"Arduino di {name} ada, tapi ADXL345 tidak terdeteksi. Cek kabel."); break; }
                }
                sp.Close();
            }
            catch (Exception) { } // port dipakai aplikasi lain / bukan Arduino kita
        }
        return null;
    }

    static string[] Candidates()
    {
        if (Application.platform is RuntimePlatform.LinuxEditor or RuntimePlatform.LinuxPlayer)
        {
            var acm = Directory.GetFiles("/dev", "ttyACM*"); // Uno asli
            var usb = Directory.GetFiles("/dev", "ttyUSB*"); // klon CH340
            var all = new string[acm.Length + usb.Length];
            acm.CopyTo(all, 0); usb.CopyTo(all, acm.Length);
            return all;
        }
        return SerialPort.GetPortNames();
    }

    public static bool TryParse(string line, out Vector3 a)
    {
        a = default;
        var p = line.Trim().Split(',');
        var c = CultureInfo.InvariantCulture;
        return p.Length == 3
            && float.TryParse(p[0], NumberStyles.Float, c, out a.x)
            && float.TryParse(p[1], NumberStyles.Float, c, out a.y)
            && float.TryParse(p[2], NumberStyles.Float, c, out a.z);
    }
}
