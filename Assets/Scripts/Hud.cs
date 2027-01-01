using UnityEngine;

public partial class Game
{
    Vector2 stick, stickOrigin;
    bool running, jumpPressed, carPressed, menuOpen = true, started, soundOn = true, highQuality = true;
    int moveFinger = -1, lookFinger = -1, runFinger = -1;
    Texture2D disc;
    GUIStyle label, button, title, round;

    float Unit { get { return Screen.height / 100f; } }
    // screen coordinates, origin bottom-left (same as touches)
    Rect CarButton { get { return new Rect(Screen.width - 19 * Unit, 40 * Unit, 16 * Unit, 16 * Unit); } }
    Rect RunButton { get { return new Rect(Screen.width - 38 * Unit, 24 * Unit, 16 * Unit, 16 * Unit); } }
    Rect JumpButton { get { return new Rect(Screen.width - 24 * Unit, 5 * Unit, 20 * Unit, 20 * Unit); } }
    Rect MenuButton { get { return new Rect(3 * Unit, Screen.height - 13 * Unit, 11 * Unit, 11 * Unit); } }
    Vector2 StickHome { get { return new Vector2(20 * Unit, 22 * Unit); } }

    void StopInput()
    {
        stick = Vector2.zero; jumpPressed = running = false; moveFinger = lookFinger = runFinger = -1;
    }

    void SetMenu(bool open)
    {
        menuOpen = open;
        if (!open) started = true;
        StopInput();
    }

    void LoadSettings()
    {
        soundOn = PlayerPrefs.GetInt("sound", 1) == 1;
        highQuality = PlayerPrefs.GetInt("quality", 1) == 1;
        ApplySettings();
    }

    void ApplySettings()
    {
        AudioListener.volume = soundOn ? 1f : 0f;
        Application.targetFrameRate = highQuality ? 60 : 30;
        cam.farClipPlane = highQuality ? 600f : 380f;
        PlayerPrefs.SetInt("sound", soundOn ? 1 : 0);
        PlayerPrefs.SetInt("quality", highQuality ? 1 : 0);
    }

    bool MenuItem(int row, string text)
    {
        var r = new Rect(Screen.width * 0.5f - 25 * Unit, (34 + row * 17) * Unit, 50 * Unit, 14 * Unit);
        if (!GUI.Button(r, Persian.Fix(text), button)) return false;
        sfx.Click();
        return true;
    }

    void DrawMenu()
    {
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
        GUI.Label(new Rect(0, 10 * Unit, Screen.width, 18 * Unit), "dh", title);
        if (MenuItem(0, started ? "ادامه" : "شروع بازی")) SetMenu(false);
        if (MenuItem(1, soundOn ? "صدا: روشن" : "صدا: خاموش")) { soundOn = !soundOn; ApplySettings(); }
        if (MenuItem(2, highQuality ? "کیفیت: زیاد" : "کیفیت: کم")) { highQuality = !highQuality; ApplySettings(); }
        if (MenuItem(3, "خروج")) Application.Quit();
    }

    void ReadInput()
    {
        jumpPressed = false;
        foreach (var t in Input.touches)
        {
            if (t.phase == TouchPhase.Began)
            {
                if (MenuButton.Contains(t.position)) { SetMenu(true); return; }
                if (CarButton.Contains(t.position)) carPressed = true;
                else if (driving == null && RunButton.Contains(t.position)) { runFinger = t.fingerId; running = true; }
                else if (JumpButton.Contains(t.position)) { if (driving != null) sfx.Horn(); else jumpPressed = true; }
                else if (t.position.x < Screen.width * 0.4f && moveFinger < 0) { moveFinger = t.fingerId; stickOrigin = t.position; }
                else if (lookFinger < 0) lookFinger = t.fingerId;
            }
            bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (ended && t.fingerId == runFinger) { runFinger = -1; running = false; }
            if (t.fingerId == moveFinger)
            {
                stick = Vector2.ClampMagnitude((t.position - stickOrigin) / (12 * Unit), 1f);
                if (ended) { moveFinger = -1; stick = Vector2.zero; }
            }
            if (t.fingerId == lookFinger)
            {
                yaw += t.deltaPosition.x * 18f / Unit / 10f;
                pitch = Mathf.Clamp(pitch - t.deltaPosition.y * 10f / Unit / 10f, 5f, 60f);
                if (ended) lookFinger = -1;
            }
        }
        if (carPressed) { carPressed = false; ToggleCar(); }
    }

    static Rect ToGui(Rect r) { return new Rect(r.x, Screen.height - r.yMax, r.width, r.height); }

    static Texture2D MakeDisc()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x - (n - 1) / 2f, y - (n - 1) / 2f).magnitude / (n / 2f);
                float a = Mathf.Clamp01((1f - r) * n / 3f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return tex;
    }

    // r is in GUI coordinates
    void Disc(Rect r, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(r, disc);
        GUI.color = Color.white;
    }

    void RoundButton(Rect touch, string text)
    {
        var r = ToGui(touch);
        Disc(r, new Color(1, 1, 1, 0.55f));
        Disc(new Rect(r.x + 0.5f * Unit, r.y + 0.5f * Unit, r.width - Unit, r.height - Unit), new Color(0.08f, 0.08f, 0.09f, 0.7f));
        GUI.Label(r, Persian.Fix(text), round);
    }

    static void Fill(Rect r, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // round map centred on the player, north up
    void MiniMap(Rect map)
    {
        const float range = 45f;
        var c = map.center;
        float k = map.width / 2f / range;
        var me = player.position;
        Disc(new Rect(map.x - 0.6f * Unit, map.y - 0.6f * Unit, map.width + 1.2f * Unit, map.height + 1.2f * Unit), new Color(0, 0, 0, 0.8f));
        Disc(map, new Color(0.22f, 0.23f, 0.25f, 0.9f));
        for (int i = 1; i < Blocks; i++)
        {
            float dx = Line(i) - me.x, dz = Line(i) - me.z;
            if (Mathf.Abs(dx) < range - 3)
            {
                float half = Mathf.Sqrt(range * range - (Mathf.Abs(dx) + 3) * (Mathf.Abs(dx) + 3)) * k;
                Fill(new Rect(c.x + (dx - 3) * k, c.y - half, 6 * k, half * 2), new Color(0.6f, 0.6f, 0.62f, 0.8f));
            }
            if (Mathf.Abs(dz) < range - 3)
            {
                float half = Mathf.Sqrt(range * range - (Mathf.Abs(dz) + 3) * (Mathf.Abs(dz) + 3)) * k;
                Fill(new Rect(c.x - half, c.y - (dz + 3) * k, half * 2, 6 * k), new Color(0.6f, 0.6f, 0.62f, 0.8f));
            }
        }
        foreach (var car in cars) Marker(car.t.position - me, new Color(0.3f, 0.65f, 1f), c, k, range);
        foreach (var p in lan.Positions) Marker(p - me, Color.yellow, c, k, range);
        var old = GUI.matrix;
        GUIUtility.RotateAroundPivot((driving != null ? driving.t : player).eulerAngles.y, c);
        Fill(new Rect(c.x - 0.6f * Unit, c.y - 2 * Unit, 1.2f * Unit, 4 * Unit), Color.white);
        Disc(new Rect(c.x - Unit, c.y - 3 * Unit, 2 * Unit, 2 * Unit), Color.green);
        GUI.matrix = old;
    }

    void Marker(Vector3 offset, Color color, Vector2 centre, float k, float range)
    {
        offset.y = 0;
        if (offset.magnitude > range - 3) return;
        Disc(new Rect(centre.x + offset.x * k - Unit, centre.y - offset.z * k - Unit, 2 * Unit, 2 * Unit), color);
    }

    void OnGUI()
    {
        // the built-in font has no Persian letters on Android, so we ship our own
        if (label == null)
        {
            var font = Resources.Load<Font>("Font");
            if (font != null) GUI.skin.font = font;
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = (int)(4.5f * Unit), alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.box) { font = font, fontSize = (int)(5 * Unit), alignment = TextAnchor.MiddleCenter };
            title = new GUIStyle(GUI.skin.label) { font = font, fontSize = (int)(10 * Unit), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            round = new GUIStyle(GUI.skin.label) { font = font, fontSize = (int)(4 * Unit), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            round.normal.textColor = Color.white;
            disc = MakeDisc();
        }
        if (menuOpen) { DrawMenu(); return; }
        RoundButton(MenuButton, "II");
        if (driving != null)
        {
            var speed = new Rect(Screen.width * 0.35f, 9 * Unit, Screen.width * 0.63f, 7 * Unit);
            GUI.Label(speed, Persian.Fix("سرعت: " + Mathf.RoundToInt(Mathf.Abs(driving.speed) * 3.6f)), label);
        }
        var line = new Rect(Screen.width * 0.35f, 2 * Unit, Screen.width * 0.63f, 7 * Unit);
        GUI.Label(line, Persian.Fix("بازیکنان دیگر: " + lan.Count), label);

        MiniMap(new Rect(3 * Unit, 16 * Unit, 30 * Unit, 30 * Unit));

        if (driving != null)
        {
            RoundButton(CarButton, "پیاده شو");
            RoundButton(JumpButton, "بوق");
        }
        else
        {
            if (NearCar() != null) RoundButton(CarButton, "سوار شو");
            RoundButton(RunButton, "دویدن");
            RoundButton(JumpButton, "پرش");
        }
        var home = moveFinger >= 0 ? stickOrigin : StickHome;
        Disc(ToGui(new Rect(home.x - 14 * Unit, home.y - 14 * Unit, 28 * Unit, 28 * Unit)), new Color(0.1f, 0.1f, 0.1f, 0.4f));
        var knob = home + stick * 12 * Unit;
        Disc(ToGui(new Rect(knob.x - 6 * Unit, knob.y - 6 * Unit, 12 * Unit, 12 * Unit)), new Color(1, 1, 1, 0.65f));
    }
}
