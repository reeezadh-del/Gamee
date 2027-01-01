using UnityEngine;

// Swings arms and legs according to how fast the person is moving.
public class Gait : MonoBehaviour
{
    public Transform[] limbs;   // left leg, right leg, left arm, right arm
    Vector3 last;
    float phase, amount;

    void Start() { last = transform.position; }

    void LateUpdate()
    {
        var d = transform.position - last;
        last = transform.position;
        d.y = 0;
        float speed = Time.deltaTime > 0 ? d.magnitude / Time.deltaTime : 0;
        amount = Mathf.MoveTowards(amount, Mathf.Clamp(speed / 5f, 0f, 1f), 4f * Time.deltaTime);
        phase += Mathf.Min(speed, 8f) * 1.8f * Time.deltaTime;
        float a = Mathf.Sin(phase) * 40f * amount;
        if (limbs == null) return;
        for (int i = 0; i < limbs.Length; i++)
            limbs[i].localRotation = Quaternion.Euler(i == 0 || i == 3 ? a : -a, 0, 0);
    }
}
