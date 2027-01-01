using System;
using UnityEngine;

// All sounds are synthesised at start-up, so the project needs no audio files.
public class Sfx
{
    const int Rate = 22050;
    readonly AudioSource once, engine, ambient;
    readonly AudioClip step, jump, horn, bump, click;
    readonly System.Random rnd = new System.Random(7);

    public Sfx(GameObject host)
    {
        once = Source(host, false, 1f);
        engine = Source(host, true, 0f);
        ambient = Source(host, true, 0.12f);
        step = Make("step", 0.09f, (t, k) => Noise() * (1 - k) * (1 - k) * 0.25f);
        jump = Make("jump", 0.18f, (t, k) => Sine(220 + 250 * k, t) * (1 - k) * 0.3f);
        horn = Make("horn", 0.55f, (t, k) => (Sine(400, t) + Sine(500, t)) * 0.22f * Mathf.Min(1, (1 - k) * 8));
        bump = Make("bump", 0.25f, (t, k) => (Noise() * 0.4f + Sine(70, t) * 0.6f) * (1 - k) * (1 - k));
        click = Make("click", 0.05f, (t, k) => Sine(900, t) * (1 - k) * 0.3f);
        // whole numbers of cycles in one second, so the loop has no click
        engine.clip = Make("engine", 1f, (t, k) => (Sine(55, t) + 0.5f * Sine(110, t) + 0.3f * Sine(165, t)) * 0.28f);
        float smooth = 0;
        ambient.clip = Make("wind", 4f, (t, k) => { smooth += (Noise() - smooth) * 0.03f; return smooth * Mathf.Min(1, Mathf.Min(k, 1 - k) * 20); });
        engine.Play();
        ambient.Play();
    }

    static AudioSource Source(GameObject host, bool loop, float volume)
    {
        var s = host.AddComponent<AudioSource>();
        s.loop = loop; s.volume = volume; s.playOnAwake = false;
        return s;
    }

    float Noise() { return (float)rnd.NextDouble() * 2f - 1f; }
    static float Sine(float hz, float t) { return Mathf.Sin(2f * Mathf.PI * hz * t); }

    static AudioClip Make(string name, float seconds, Func<float, float, float> wave)
    {
        var data = new float[(int)(seconds * Rate)];
        for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)Rate, i / (float)data.Length);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void Engine(bool on, float speed01)
    {
        float s = Mathf.Clamp01(Mathf.Abs(speed01));
        engine.volume = Mathf.MoveTowards(engine.volume, on ? 0.25f + 0.35f * s : 0f, 2f * Time.deltaTime);
        engine.pitch = 0.8f + 1.4f * s;
    }

    public void Step() { once.PlayOneShot(step); }
    public void Jump() { once.PlayOneShot(jump); }
    public void Horn() { once.PlayOneShot(horn); }
    public void Bump() { once.PlayOneShot(bump); }
    public void Click() { once.PlayOneShot(click); }
}
