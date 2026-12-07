using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Game : MonoBehaviour
{
    public Transform heli;
    public Sprite fireSprite, smokeSprite, treeSprite;
    public float xRange = 7f;
    public float speed = 3f;         // kecepatan scroll (unit/detik)
    public float speedGain = 0.08f;  // makin lama makin cepat
    public float fireInterval = 1.2f;
    public float hitRadius = 0.9f;   // jangkauan air helikopter
    public int lives = 3;

    public SpriteRenderer ground;    // rumput latar, butuh Mesh Type = Full Rect
    public float fireOnTree = 0.3f;  // geser api ke atas supaya pas di daun pohon

    int score;
    bool over;
    float fireTimer, treeTimer, groundY, groundTile;
    readonly List<SpriteRenderer> fires = new(), scenery = new();

    void Start()
    {
        Time.timeScale = 1;
        var s = ground.sprite.bounds.size;
        groundTile = s.y;
        ground.drawMode = SpriteDrawMode.Tiled;
        ground.size = new Vector2(s.x, s.y * 2);
    }

    void Update()
    {
        if (over)
        {
            if (Keyboard.current.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        float dt = Time.deltaTime;
        speed += speedGain * dt;
        float top = Camera.main.orthographicSize + 1f;

        if ((treeTimer -= dt) <= 0) { treeTimer = 0.5f / speed; scenery.Add(Spawn(treeSprite, Random.Range(-10f, 10f), top, 0)); }
        if ((fireTimer -= dt) <= 0)
        {
            // api selalu di atas pohon, bukan melayang
            fireTimer = fireInterval * 3f / speed;
            float x = Random.Range(-xRange, xRange);
            scenery.Add(Spawn(treeSprite, x, top, 0));
            fires.Add(Spawn(fireSprite, x, top + fireOnTree, 1));
        }

        Scroll(scenery, dt, -top);

        // rumput bergulir: 2 ubin ditumpuk (Tiled), digeser mundur tiap 1 ubin supaya tak putus
        groundY = Mathf.Repeat(groundY + speed * dt, groundTile);
        ground.transform.position = new Vector3(0, groundTile / 2 - groundY, 0);

        for (int i = fires.Count - 1; i >= 0; i--)
        {
            var f = fires[i];
            f.transform.position += Vector3.down * speed * dt;
            f.transform.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(Time.time * 20f + i));

            if (Vector2.Distance(f.transform.position, heli.position) < hitRadius)
            {
                score++;
                f.sprite = smokeSprite;
                f.transform.localScale = Vector3.one;
                fires.RemoveAt(i);
                scenery.Add(f);
            }
            else if (f.transform.position.y < -top)
            {
                fires.RemoveAt(i);
                Destroy(f.gameObject);
                if (--lives <= 0) { over = true; Time.timeScale = 0; }
            }
        }
    }

    void Scroll(List<SpriteRenderer> list, float dt, float bottom)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            list[i].transform.position += Vector3.down * speed * dt;
            if (list[i].transform.position.y < bottom) { Destroy(list[i].gameObject); list.RemoveAt(i); }
        }
    }

    SpriteRenderer Spawn(Sprite s, float x, float y, int order)
    {
        var sr = new GameObject(s.name).AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        sr.transform.position = new Vector3(x, y, 0);
        return sr;
    }

    // ponytail: IMGUI untuk HUD, ganti ke UI Toolkit/Canvas kalau butuh tampilan lebih bagus
    void OnGUI()
    {
        GUI.skin.label.fontSize = 32;
        GUI.Label(new Rect(20, 20, 700, 50), $"Api padam: {score}    Nyawa: {lives}");
        if (over)
        {
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), $"GAME OVER\nApi padam: {score}\nTekan R untuk main lagi");
            GUI.skin.label.alignment = TextAnchor.UpperLeft;
        }
    }
}
