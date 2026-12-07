using UnityEngine;
using UnityEngine.InputSystem;

public class Heli : MonoBehaviour
{
    public Transform rotor;
    public Calibration calibration;
    public float speed = 8f;
    public float xRange = 7f;

    [Header("Air jatuh")]
    public SpriteRenderer water;
    public int waterDrops = 3;       // jumlah gumpalan air yang bergantian
    public float waterRate = 1.5f;   // siklus per detik
    public float waterFall = 1.2f;   // seberapa jauh air tertinggal ke bawah saat jatuh
    public float waterStart = 0.25f; // ukuran awal (di ember), relatif ke ukuran penuh

    [Header("ADXL345")]
    public float tiltFull = 0.5f;    // kemiringan (g) untuk gerak penuh, ~30 derajat
    public float deadzone = 0.08f;   // abaikan getaran kecil saat sensor datar
    public bool invert;
    // Kehalusan EMA (detik) diatur dari menu Pengaturan, disimpan di PlayerPrefs. 0 = tanpa smoothing.
    public const string SmoothKey = "smoothTime";
    public const float SmoothDefault = 0.1f;
    public float logInterval = 0.2f; // jeda print bacaan sensor ke Console

    SpriteRenderer[] drops;
    Vector3 waterPos, waterScale;
    float logTimer, smoothX = float.NaN;

    float ReadKeyboard()
    {
        var k = Keyboard.current;
        if (k == null) return 0;
        float x = 0;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
        return x;
    }

    float ReadTilt()
    {
        // EMA (low-pass): makin besar smoothTime, makin halus tapi makin telat. 1-exp(-dt/tau) supaya sama di FPS berapa pun.
        float smoothTime = PlayerPrefs.GetFloat(SmoothKey, SmoothDefault);
        float raw = Arduino.Accel.x;
        smoothX = float.IsNaN(smoothX) ? raw : Mathf.Lerp(smoothX, raw, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(smoothTime, 1e-4f)));
        float g = Calibration.Offset - smoothX; // dibalik: miring kanan = X negatif pada pemasangan sensor ini
        if (Mathf.Abs(g) < deadzone) return 0;
        return Mathf.Clamp(invert ? -g / tiltFull : g / tiltFull, -1f, 1f);
    }

    void Update()
    {
        bool connected = Arduino.Connected;
        if (connected && (logTimer -= Time.unscaledDeltaTime) <= 0)
        {
            var a = Arduino.Accel;
            logTimer = logInterval;
            Debug.Log($"ADXL345  X:{a.x:+0.00;-0.00}  Y:{a.y:+0.00;-0.00}  Z:{a.z:+0.00;-0.00} g");
        }

        if (calibration.Active) return;

        float x = connected ? ReadTilt() : ReadKeyboard();
        var p = transform.position;
        p.x = Mathf.Clamp(p.x + x * speed * Time.deltaTime, -xRange, xRange);
        transform.position = p;
        transform.rotation = Quaternion.Euler(0, 0, -x * 15f);
        rotor.Rotate(0, 0, 1500f * Time.deltaTime);
        AnimateWater();
    }

    // Air keluar kecil dari helikopter, membesar & tertinggal ke bawah (ikut scroll), lalu pudar saat sampai tanah.
    void AnimateWater()
    {
        for (int i = 0; i < drops.Length; i++)
        {
            float t = Mathf.Repeat(Time.time * waterRate + (float)i / drops.Length, 1f);
            var d = drops[i];
            d.transform.localPosition = waterPos + Vector3.down * waterFall * t;
            d.transform.localScale = waterScale * Mathf.Lerp(waterStart, 1f, t);
            var c = d.color; c.a = 1f - t * t; d.color = c;
        }
    }

    void Start()
    {
        waterPos = water.transform.localPosition;
        waterScale = water.transform.localScale;
        drops = new SpriteRenderer[waterDrops];
        drops[0] = water;
        for (int i = 1; i < drops.Length; i++) drops[i] = Instantiate(water, water.transform.parent);
        AnimateWater(); // supaya tidak ada frame air numpuk sebelum Update pertama
    }
}
