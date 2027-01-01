using UnityEngine;

public partial class Game
{
    Vector2 stick, stickOrigin;
    bool jumpPressed, carPressed, menuOpen = true, started, soundOn = true, highQuality = true;
    int moveFinger = -1, lookFinger = -1;
    GUIStyle label, button, title;

    float Unit { get { return Screen.height / 100f; } }
    // screen coordinates, origin bottom-left (same as touches)
    Rect CarButton { get { return new Rect(Screen.width - 24 * Unit, 30 * Unit, 18 * Unit, 14 * Unit); } }
    Rect JumpButton { get { return new Rect(Screen.width - 24 * Unit, 10 * Unit, 18 * Unit, 14 * Unit); } }

    Rect MenuButton { get { return new Rect(Screen.width * 0.5f - 8 * Unit, Screen.height - 12 * Unit, 16 * Unit, 10 * Unit); } }

    void StopInput()
    {
        stick = Vector2.zero; jumpPressed = false; moveFinger = lookFinger = -1;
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
        cam.farClipPlane = highQuality ? 260f : 160f;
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
        GUI.Label(new Rect(0, 10 * Unit, Screen.width, 18 * Unit), Persian.Fix("جانباز ایرانی"), title);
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
                else if (JumpButton.Contains(t.position)) { if (driving != null) sfx.Horn(); else jumpPressed = true; }
                else if (t.position.x < Screen.width * 0.4f && moveFinger < 0) { moveFinger = t.fingerId; stickOrigin = t.position; }
                else if (lookFinger < 0) lookFinger = t.fingerId;
            }
            bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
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

    void Dot(Vector3 world, Color color, Rect map)
    {
        float x = map.x + (world.x + Half) / (Half * 2) * map.width;
        float y = map.y + (Half - world.z) / (Half * 2) * map.height;
        GUI.color = color;
        GUI.DrawTexture(new Rect(x - Unit, y - Unit, 2 * Unit, 2 * Unit), Texture2D.whiteTexture);
        GUI.color = Color.white;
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
        }
        if (menuOpen) { DrawMenu(); return; }
        GUI.Box(ToGui(MenuButton), Persian.Fix("توقف"), button);
        if (driving != null)
        {
            var speed = new Rect(Screen.width * 0.35f, 9 * Unit, Screen.width * 0.63f, 7 * Unit);
            GUI.Label(speed, Persian.Fix("سرعت: " + Mathf.RoundToInt(Mathf.Abs(driving.speed) * 3.6f)), label);
        }
        var line = new Rect(Screen.width * 0.35f, 2 * Unit, Screen.width * 0.63f, 7 * Unit);
        GUI.Label(line, Persian.Fix("بازیکنان دیگر: " + lan.Count), label);

        // minimap: green = you, yellow = other players
        var map = new Rect(2 * Unit, 2 * Unit, 30 * Unit, 30 * Unit);
        GUI.Box(map, GUIContent.none);
        foreach (var p in lan.Positions) Dot(p, Color.yellow, map);
        Dot(player.position, Color.green, map);

        if (driving != null)
        {
            GUI.Box(ToGui(CarButton), Persian.Fix("پیاده شو"), button);
            GUI.Box(ToGui(JumpButton), Persian.Fix("بوق"), button);
        }
        else
        {
            if (NearCar() != null) GUI.Box(ToGui(CarButton), Persian.Fix("سوار شو"), button);
            GUI.Box(ToGui(JumpButton), Persian.Fix("پرش"), button);
        }
        if (moveFinger >= 0)
        {
            var o = new Rect(stickOrigin.x - 12 * Unit, stickOrigin.y - 12 * Unit, 24 * Unit, 24 * Unit);
            GUI.Box(ToGui(o), GUIContent.none);
            var k = stickOrigin + stick * 12 * Unit;
            GUI.Box(ToGui(new Rect(k.x - 4 * Unit, k.y - 4 * Unit, 8 * Unit, 8 * Unit)), GUIContent.none);
        }
    }
}
