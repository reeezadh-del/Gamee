using UnityEngine;

public partial class Game
{
    Vector2 stick, stickOrigin;
    bool jumpPressed, carPressed;
    int moveFinger = -1, lookFinger = -1;
    GUIStyle label, button;

    float Unit { get { return Screen.height / 100f; } }
    // screen coordinates, origin bottom-left (same as touches)
    Rect CarButton { get { return new Rect(Screen.width - 24 * Unit, 30 * Unit, 18 * Unit, 14 * Unit); } }
    Rect JumpButton { get { return new Rect(Screen.width - 24 * Unit, 10 * Unit, 18 * Unit, 14 * Unit); } }

    void ReadInput()
    {
        jumpPressed = false;
        foreach (var t in Input.touches)
        {
            if (t.phase == TouchPhase.Began)
            {
                if (CarButton.Contains(t.position)) carPressed = true;
                else if (JumpButton.Contains(t.position)) jumpPressed = true;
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
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = (int)(4.5f * Unit), alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.box) { fontSize = (int)(5 * Unit), alignment = TextAnchor.MiddleCenter };
        }
        var line = new Rect(Screen.width * 0.35f, 2 * Unit, Screen.width * 0.63f, 7 * Unit);
        GUI.Label(line, Persian.Fix("بازیکنان دیگر: " + lan.Count), label);

        // minimap: green = you, yellow = other players
        var map = new Rect(2 * Unit, 2 * Unit, 30 * Unit, 30 * Unit);
        GUI.Box(map, GUIContent.none);
        foreach (var p in lan.Positions) Dot(p, Color.yellow, map);
        Dot(player.position, Color.green, map);

        if (driving != null) GUI.Box(ToGui(CarButton), Persian.Fix("پیاده شو"), button);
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
