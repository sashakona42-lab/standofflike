using UnityEngine;

// Immediate-mode HUD + on-screen touch controls. No Canvas/uGUI setup required.
public class HUD : MonoBehaviour
{
    GameManager gm;
    PlayerHealth health;
    Weapon weapon;
    TouchControls touch;

    Texture2D white;
    Texture2D circle;
    GUIStyle leftStyle, centerStyle, rightStyle, smallStyle, titleStyle, bigStyle;
    int cachedFontSize = -1;

    public void Init(GameManager manager, Weapon playerWeapon, PlayerHealth playerHealth, TouchControls touchControls)
    {
        gm = manager;
        weapon = playerWeapon;
        health = playerHealth;
        touch = touchControls;
    }

    void Awake()
    {
        white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        white.SetPixel(0, 0, Color.white);
        white.Apply();

        circle = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f));
                circle.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((31.5f - d) / 1.5f)));
            }
        }
        circle.Apply();
    }

    void EnsureStyles(int fs)
    {
        if (leftStyle != null && cachedFontSize == fs) return;
        cachedFontSize = fs;

        leftStyle = new GUIStyle { fontSize = fs, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
        centerStyle = new GUIStyle(leftStyle) { alignment = TextAnchor.MiddleCenter };
        rightStyle = new GUIStyle(leftStyle) { alignment = TextAnchor.MiddleRight };
        smallStyle = new GUIStyle(centerStyle) { fontSize = Mathf.RoundToInt(fs * 0.85f) };
        bigStyle = new GUIStyle(centerStyle) { fontSize = Mathf.RoundToInt(fs * 1.5f) };
        titleStyle = new GUIStyle(centerStyle) { fontSize = Mathf.RoundToInt(fs * 2.6f) };
    }

    static void DrawRect(Rect r, Color c)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
    }

    void DrawCircle(Rect r, Color c)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, circle, ScaleMode.StretchToFill, true);
        GUI.color = prev;
    }

    static void DrawLabel(Rect r, string text, GUIStyle style, Color c)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.Label(r, text, style);
        GUI.color = prev;
    }

    static Rect ToGui(Rect bottomLeft)
    {
        return new Rect(bottomLeft.x, Screen.height - bottomLeft.y - bottomLeft.height, bottomLeft.width, bottomLeft.height);
    }

    void OnGUI()
    {
        if (gm == null || weapon == null || health == null) return;

        float ui = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 720f);
        int fs = Mathf.RoundToInt(22f * ui);
        EnsureStyles(fs);
        float W = Screen.width;
        float H = Screen.height;

        // Health bar (top-left).
        float hp = Mathf.Clamp01(health.Health / health.maxHealth);
        Rect hpBack = new Rect(24f * ui, 24f * ui, 250f * ui, 20f * ui);
        DrawRect(hpBack, new Color(0f, 0f, 0f, 0.5f));
        DrawRect(new Rect(hpBack.x + 2f * ui, hpBack.y + 2f * ui, (hpBack.width - 4f * ui) * hp, hpBack.height - 4f * ui),
                 Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(0.25f, 0.85f, 0.35f), hp));
        DrawLabel(new Rect(hpBack.x, hpBack.y + hpBack.height, 250f * ui, fs * 1.4f),
                  "HP " + Mathf.CeilToInt(health.Health), leftStyle, Color.white);

        // Score (top-center).
        DrawLabel(new Rect(W * 0.5f - 250f * ui, 18f * ui, 500f * ui, fs * 1.6f),
                  "УБИТО " + gm.Score + " / " + gm.killsToWin, centerStyle, Color.white);

        // Ammo (top-right).
        string ammoText = weapon.IsReloading
            ? "ПЕРЕЗАРЯДКА"
            : weapon.AmmoInMag + " / " + weapon.Reserve + "   Смертей: " + gm.Deaths;
        DrawLabel(new Rect(W - 470f * ui, 18f * ui, 446f * ui, fs * 1.6f), ammoText, rightStyle,
                  weapon.AmmoInMag <= 6 && !weapon.IsReloading ? new Color(1f, 0.55f, 0.35f) : Color.white);

        if (weapon.IsReloading)
        {
            Rect rb = new Rect(W - 24f * ui - 180f * ui, 24f * ui + fs * 1.7f, 180f * ui, 8f * ui);
            DrawRect(rb, new Color(0f, 0f, 0f, 0.5f));
            DrawRect(new Rect(rb.x, rb.y, rb.width * weapon.ReloadProgress, rb.height), new Color(1f, 0.8f, 0.3f, 0.95f));
        }

        // Crosshair (fixed center).
        float cx = W * 0.5f;
        float cy = H * 0.5f;
        float th = 2f * ui;
        float gap = 7f * ui;
        float len = 10f * ui;
        Color ch = new Color(1f, 1f, 1f, 0.85f);
        DrawRect(new Rect(cx - th * 0.5f, cy - gap - len, th, len), ch);
        DrawRect(new Rect(cx - th * 0.5f, cy + gap, th, len), ch);
        DrawRect(new Rect(cx - gap - len, cy - th * 0.5f, len, th), ch);
        DrawRect(new Rect(cx + gap, cy - th * 0.5f, len, th), ch);
        DrawRect(new Rect(cx - th * 0.5f, cy - th * 0.5f, th, th), ch);

        if (weapon.HitMarker)
        {
            Color hm = new Color(1f, 0.25f, 0.2f, 0.95f);
            float o = 8f * ui;
            float s = 5f * ui;
            DrawRect(new Rect(cx - o - s, cy - o - s, s, s), hm);
            DrawRect(new Rect(cx + o, cy - o - s, s, s), hm);
            DrawRect(new Rect(cx - o - s, cy + o, s, s), hm);
            DrawRect(new Rect(cx + o, cy + o, s, s), hm);
        }

        // Touch controls.
        if (touch != null && touch.ShowControls)
        {
            float S = touch.S;
            Vector2 jc = touch.JoyCenter;
            DrawCircle(ToGui(new Rect(jc.x - touch.JoyRadius, jc.y - touch.JoyRadius, touch.JoyRadius * 2f, touch.JoyRadius * 2f)),
                       new Color(1f, 1f, 1f, touch.JoyActive ? 0.22f : 0.12f));

            Vector2 knob = jc + touch.JoyKnob * touch.JoyRadius;
            float kr = touch.JoyRadius * 0.42f;
            DrawCircle(ToGui(new Rect(knob.x - kr, knob.y - kr, kr * 2f, kr * 2f)), new Color(1f, 1f, 1f, 0.5f));

            Rect fire = ToGui(touch.FireRect);
            DrawCircle(fire, touch.FireHeld ? new Color(1f, 0.35f, 0.2f, 0.65f) : new Color(1f, 0.5f, 0.3f, 0.4f));
            DrawLabel(fire, "ОГОНЬ", smallStyle, Color.white);

            Rect reload = ToGui(touch.ReloadRect);
            DrawCircle(reload, new Color(1f, 1f, 1f, 0.22f));
            DrawLabel(reload, "ПЕРЕЗ.", smallStyle, Color.white);

            Rect jump = ToGui(touch.JumpRect);
            DrawCircle(jump, new Color(1f, 1f, 1f, 0.22f));
            DrawLabel(jump, "ПРЫЖОК", smallStyle, Color.white);
        }

        // Death and match-end overlays.
        if (gm.GameOver)
        {
            DrawRect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.62f));
            string title = gm.PlayerWon ? "ПОБЕДА" : "ПОРАЖЕНИЕ";
            Color tc = gm.PlayerWon ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.4f, 0.35f);
            DrawLabel(new Rect(0f, H * 0.28f, W, 100f * ui), title, titleStyle, tc);
            DrawLabel(new Rect(0f, H * 0.28f + 100f * ui, W, fs * 1.6f),
                      "Убийств: " + gm.Score + "   Смертей: " + gm.Deaths, bigStyle, Color.white);
            string hint = Application.isMobilePlatform
                ? "Коснись экрана, чтобы начать заново"
                : "Нажми R или кликни, чтобы начать заново";
            DrawLabel(new Rect(0f, H * 0.28f + 100f * ui + fs * 2.2f, W, fs * 1.6f), hint, centerStyle, new Color(1f, 1f, 1f, 0.85f));
        }
        else if (!gm.PlayerAlive)
        {
            DrawRect(new Rect(0f, 0f, W, H), new Color(0.35f, 0f, 0f, 0.35f));
            DrawLabel(new Rect(0f, H * 0.40f, W, 60f * ui), "ВЫ УБИТЫ", bigStyle, Color.white);
            string timer = "Возрождение через " + Mathf.Max(0f, gm.PlayerRespawnTimer).ToString("0.0") + " с";
            DrawLabel(new Rect(0f, H * 0.40f + 60f * ui, W, fs * 1.6f), timer, centerStyle, new Color(1f, 1f, 1f, 0.9f));
        }
    }
}
