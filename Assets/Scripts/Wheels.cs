using UnityEngine;

// Rolls the wheels according to how far the car moved.
public class Wheels : MonoBehaviour
{
    public Transform[] wheels;
    Vector3 last;

    void Start() { last = transform.position; }

    void LateUpdate()
    {
        var d = transform.position - last;
        last = transform.position;
        if (wheels == null || d.sqrMagnitude > 9f) return;   // teleport, not driving
        float degrees = Vector3.Dot(d, transform.forward) / 0.31f * Mathf.Rad2Deg;
        foreach (var w in wheels) w.Rotate(degrees, 0, 0, Space.Self);
    }
}
