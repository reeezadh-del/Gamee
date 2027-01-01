using System.Collections.Generic;
using UnityEngine;

// Janbaz Irani - v0.2 : open city, third person, vehicles, free roam, LAN players.
// Everything is created from code, so no editor work is needed.
public partial class Game : MonoBehaviour
{
    const int Blocks = 6;          // city is Blocks x Blocks
    const float Cell = 34f;        // block + street
    const float Half = Blocks * Cell / 2f;

    class Car { public Transform t; public float speed; public BoxCollider box; }

    readonly List<Car> cars = new List<Car>();
    readonly List<Transform> walkers = new List<Transform>();
    readonly List<Vector3> walkerGoals = new List<Vector3>();

    Transform player;
    CharacterController body;
    Camera cam;
    Car driving;
    Lan lan;
    float yaw, pitch = 10f, verticalSpeed;
    Shader shader;
    readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { new GameObject("Game").AddComponent<Game>(); }

    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        shader = Resources.Load<Shader>("Simple");

        cam = Camera.main;
        if (cam == null) cam = new GameObject("Camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.74f, 0.92f);
        cam.farClipPlane = 600f;

        if (FindFirstObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        sfx = new Sfx(gameObject);

        models = new GameObject("Models").transform;
        BuildCity();
        BuildStreets();
        BuildShiraz();
        StaticBatchingUtility.Combine(GameObject.Find("City"));
        StaticBatchingUtility.Combine(GameObject.Find("Streets"));
        player = BuildPerson("Player", new Color(0.08f, 0.08f, 0.09f), new Vector3(0, 0.1f, 0));
        body = player.gameObject.AddComponent<CharacterController>();
        body.height = 1.9f; body.radius = 0.4f; body.center = new Vector3(0, 0.95f, 0);
        SpawnCars();
        SpawnWalkers();
        SpawnTraffic();
        LoadSettings();
        UpdateSky();
        lan = new Lan();
    }

    void OnDestroy() { Font.textureRebuilt -= OnFontRebuilt; if (lan != null) lan.Dispose(); }

    Material Mat(Color c)
    {
        Material m;
        if (!materials.TryGetValue(c, out m)) { m = new Material(shader); m.color = c; materials[c] = m; }
        return m;
    }

    // a material that stays lit at night (windows, lamps, car lights)
    Material Glow(Color c)
    {
        Material m;
        if (!glows.TryGetValue(c, out m)) { m = new Material(shader); m.color = c; m.SetFloat("_Glow", 1f); glows[c] = m; }
        return m;
    }

    Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, bool solid)
    {
        var go = GameObject.CreatePrimitive(type);
        go.GetComponent<Renderer>().sharedMaterial = Mat(color);
        if (!solid) { var c = go.GetComponent<Collider>(); c.enabled = false; Destroy(c); }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        return go.transform;
    }

    void BuildCity()
    {
        var root = new GameObject("City").transform;
        Part(PrimitiveType.Cube, root, new Vector3(0, -0.5f, 0), new Vector3(Half * 2 + 20, 1, Half * 2 + 20), new Color(0.22f, 0.22f, 0.24f), true)
            .GetComponent<Renderer>().sharedMaterial = Textured("asphalt", new Color(0.27f, 0.27f, 0.29f), (Half * 2 + 20) / 6f);

        Color[] walls = { new Color(0.80f, 0.66f, 0.47f), new Color(0.72f, 0.45f, 0.32f), new Color(0.85f, 0.82f, 0.72f), new Color(0.55f, 0.58f, 0.62f) };
        var rnd = new System.Random(1404);   // same seed = same city on every phone
        for (int x = 0; x < Blocks; x++)
            for (int z = 0; z < Blocks; z++)
            {
                var p = new Vector3(-Half + Cell * (x + 0.5f), 0, -Half + Cell * (z + 0.5f));
                Part(PrimitiveType.Cube, root, p + Vector3.up * 0.05f, new Vector3(24, 0.1f, 24), new Color(0.62f, 0.60f, 0.56f), false)
                    .GetComponent<Renderer>().sharedMaterial = Textured("pavement", new Color(0.68f, 0.65f, 0.60f), 6f);
                if (x == 3 && z == 3) { Monument(root, p); continue; }
                if ((x + z * 3) % 7 == 2) { Park(root, p); continue; }
                for (int i = 0; i < 4; i++)
                {
                    float face = i % 2 == 0 ? -1 : 1;
                    var at = p + new Vector3(face * 6.4f, 0, i < 2 ? -5.8f : 5.8f);
                    Building("ABCDEFGH"[rnd.Next(8)], at, face, rnd.Next(4) == 0);
                    ShopSign(root, new Vector3(at.x + face * 3.75f, 4.1f, at.z), face, ShopNames[rnd.Next(ShopNames.Length)]);
                }
            }

        // border walls
        for (int s = -1; s <= 1; s += 2)
        {
            Part(PrimitiveType.Cube, root, new Vector3(s * (Half + 9), 2, 0), new Vector3(1, 4, Half * 2 + 20), walls[0], true);
            Part(PrimitiveType.Cube, root, new Vector3(0, 2, s * (Half + 9)), new Vector3(Half * 2 + 20, 4, 1), walls[0], true);
        }
    }

    void Park(Transform root, Vector3 p)
    {
        Part(PrimitiveType.Cube, root, p + Vector3.up * 0.11f, new Vector3(20, 0.05f, 20), new Color(0.30f, 0.52f, 0.24f), false);
        for (int i = 0; i < 9; i++)
        {
            var q = p + new Vector3((i % 3 - 1) * 7, 0, (i / 3 - 1) * 7);
            Part(PrimitiveType.Cylinder, root, q + Vector3.up * 1.2f, new Vector3(0.5f, 1.2f, 0.5f), new Color(0.40f, 0.26f, 0.14f), true);
            Part(PrimitiveType.Sphere, root, q + Vector3.up * 3.2f, new Vector3(3, 3, 3), new Color(0.18f, 0.44f, 0.20f), false);
        }
    }

    public Transform BuildPerson(string name, Color uniform, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.position = pos;
        // looks are picked from the position, without disturbing Random
        var look = new System.Random(Mathf.RoundToInt(pos.x * 31 + pos.z * 7) + name.Length);
        Color[] skins = { new Color(0.87f, 0.68f, 0.52f), new Color(0.76f, 0.56f, 0.40f), new Color(0.93f, 0.76f, 0.62f) };
        Color[] hairs = { new Color(0.08f, 0.06f, 0.05f), new Color(0.22f, 0.13f, 0.08f), new Color(0.55f, 0.55f, 0.55f) };
        var skin = skins[look.Next(skins.Length)];
        var hair = hairs[look.Next(hairs.Length)];
        bool hero = name == "Player" || name == "Remote";
        bool chador = !hero && look.Next(3) == 0;
        if (chador) uniform = new Color(0.06f, 0.06f, 0.07f);

        Blob(t, new Vector3(0.9f, 0.005f, 0.9f));
        Part(PrimitiveType.Capsule, t, new Vector3(0, 1.13f, 0), new Vector3(0.62f, 0.42f, 0.38f), uniform, false);
        Part(PrimitiveType.Cube, t, new Vector3(0, 0.78f, 0), new Vector3(0.54f, 0.14f, 0.32f), new Color(0.16f, 0.12f, 0.08f), false);
        Part(PrimitiveType.Cylinder, t, new Vector3(0, 1.58f, 0), new Vector3(0.16f, 0.07f, 0.16f), skin, false);
        Part(PrimitiveType.Sphere, t, new Vector3(0, 1.8f, 0), Vector3.one * 0.4f, skin, false);
        Part(PrimitiveType.Sphere, t, new Vector3(0, 1.89f, -0.04f), new Vector3(0.44f, 0.3f, 0.44f), hair, false);
        for (int s = -1; s <= 1; s += 2)
            Part(PrimitiveType.Sphere, t, new Vector3(s * 0.08f, 1.81f, 0.18f), Vector3.one * 0.05f, Color.black, false);
        if (hero)
        {
            Part(PrimitiveType.Sphere, t, new Vector3(0, 1.52f, -0.17f), new Vector3(0.42f, 0.3f, 0.25f), uniform, false);   // hood
            Label(t, "IRAN", new Vector3(0, 1.22f, -0.215f), Quaternion.identity, 0.16f, new Color(0.85f, 0.85f, 0.85f));
        }
        if (chador)
        {
            Part(PrimitiveType.Capsule, t, new Vector3(0, 0.85f, -0.02f), new Vector3(0.74f, 0.8f, 0.56f), uniform, false);
            Part(PrimitiveType.Sphere, t, new Vector3(0, 1.84f, -0.06f), new Vector3(0.5f, 0.52f, 0.46f), uniform, false);
        }

        var limbs = new Transform[4];
        var trousers = hero ? new Color(0.20f, 0.33f, 0.52f) : new Color(0.20f, 0.22f, 0.28f);
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1;
            limbs[i] = Joint(t, new Vector3(s * 0.15f, 0.75f, 0));
            Part(PrimitiveType.Cube, limbs[i], new Vector3(0, -0.3f, 0), new Vector3(0.21f, 0.6f, 0.23f), trousers, false);
            Part(PrimitiveType.Cube, limbs[i], new Vector3(0, -0.67f, 0.05f), new Vector3(0.23f, 0.16f, 0.34f), new Color(0.12f, 0.09f, 0.07f), false);
            limbs[i + 2] = Joint(t, new Vector3(s * 0.4f, 1.43f, 0));
            Part(PrimitiveType.Capsule, limbs[i + 2], new Vector3(0, -0.28f, 0), new Vector3(0.17f, 0.32f, 0.17f), uniform, false);
            Part(PrimitiveType.Sphere, limbs[i + 2], new Vector3(0, -0.64f, 0), Vector3.one * 0.14f, skin, false);
        }
        t.gameObject.AddComponent<Gait>().limbs = limbs;
        return t;
    }

    void Blob(Transform parent, Vector3 scale)
    {
        Part(PrimitiveType.Cylinder, parent, new Vector3(0, 0.065f, 0), scale, new Color(0.13f, 0.13f, 0.14f), false);
    }

    static Transform Joint(Transform parent, Vector3 pos)
    {
        var j = new GameObject("Joint").transform;
        j.SetParent(parent, false);
        j.localPosition = pos;
        return j;
    }

    Transform BuildCar(string kind)
    {
        const float size = 4.4f;
        var t = new GameObject("Car").transform;
        Blob(t, new Vector3(2.4f, 0.005f, 4.4f));
        var lift = Vector3.up * 0.22f;   // wheels reach slightly below the model origin
        Model("car_" + kind, t, lift, size);
        var wheels = new Transform[4];
        string[] corners = { "front_left", "front_right", "rear_left", "rear_right" };
        for (int w = 0; w < 4; w++)
        {
            var wheel = Model("car_" + kind + "_wheel_" + corners[w], t, lift, size);
            // turn each wheel around its own centre
            var centre = t.InverseTransformPoint(wheel.GetComponentInChildren<Renderer>().bounds.center);
            wheels[w] = Joint(t, centre);
            wheel.SetParent(wheels[w], true);
        }
        t.gameObject.AddComponent<Wheels>().wheels = wheels;
        for (int s = -1; s <= 1; s += 2)
        {
            Part(PrimitiveType.Cube, t, new Vector3(s * 0.55f, 0.72f, 2.08f), new Vector3(0.3f, 0.14f, 0.04f), Color.white, false)
                .GetComponent<Renderer>().sharedMaterial = Glow(new Color(1f, 0.95f, 0.75f));
            Part(PrimitiveType.Cube, t, new Vector3(s * 0.55f, 0.72f, -2.08f), new Vector3(0.3f, 0.14f, 0.04f), Color.red, false)
                .GetComponent<Renderer>().sharedMaterial = Glow(new Color(0.9f, 0.08f, 0.05f));
        }
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.95f, 0); box.size = new Vector3(1.9f, 1.4f, 4.1f);
        return t;
    }

    void SpawnCars()
    {
        string[] kinds = { "sedan", "hatchback", "stationwagon" };
        for (int i = 0; i < 8; i++)
        {
            var t = BuildCar(kinds[i % kinds.Length]);
            t.position = new Vector3(-Half + Cell * (i % 5 + 1), 0.05f, -Half + Cell * (i % 4 + 1) + 8);
            cars.Add(new Car { t = t, box = t.GetComponent<BoxCollider>() });
        }
    }

    Vector3 StreetPoint()
    {
        return new Vector3(-Half + Cell * Random.Range(1, Blocks) + 6f, 0.05f, Random.Range(-Half, Half));
    }

    void SpawnWalkers()
    {
        for (int i = 0; i < 16; i++)
        {
            var start = StreetPoint();
            walkers.Add(BuildPerson("Citizen", Color.HSVToRGB(Random.value, 0.45f, 0.7f), start));
            walkerGoals.Add(new Vector3(start.x, start.y, Random.Range(-Half, Half)));
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (Input.GetKeyDown(KeyCode.Escape)) SetMenu(!menuOpen);
        if (menuOpen) StopInput(); else ReadInput();
        if (driving != null) Drive(dt); else Walk(dt);
        MoveWalkers(dt);
        MoveTraffic(dt);
        UpdateSky();
        sfx.Engine(driving != null, driving != null ? driving.speed / 24f : 0f);
        var pose = driving != null ? driving.t : player;
        lan.Tick(this, pose.position, pose.eulerAngles.y, driving != null ? cars.IndexOf(driving) : -1);
    }

    void Walk(float dt)
    {
        var dir = Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y);
        float speed = running ? 11f : 6f;
        if (body.isGrounded)
        {
            verticalSpeed = jumpPressed ? 6.5f : -1f;
            if (jumpPressed) sfx.Jump();
            if (dir.sqrMagnitude > 0.1f && Time.time >= nextStep) { nextStep = Time.time + 0.32f; sfx.Step(); }
        }
        verticalSpeed -= 18f * dt;
        body.Move((dir * speed + Vector3.up * verticalSpeed) * dt);
        if (dir.sqrMagnitude > 0.02f)
            player.rotation = Quaternion.Slerp(player.rotation, Quaternion.LookRotation(dir), 12 * dt);
    }

    void Drive(float dt)
    {
        var t = driving.t;
        driving.speed = Mathf.MoveTowards(driving.speed, stick.y * 24f, (Mathf.Abs(stick.y) > 0.1f ? 14f : 9f) * dt);
        t.Rotate(0, stick.x * 90f * dt * Mathf.Clamp(driving.speed / 8f, -1f, 1f), 0);
        var step = t.forward * driving.speed * dt;
        var center = t.position + Vector3.up * 1.1f;
        if (Physics.CheckBox(center + step, new Vector3(1f, 0.5f, 2f), t.rotation))
        {
            if (Mathf.Abs(driving.speed) > 4f) sfx.Bump();
            driving.speed *= -0.25f;
        }
        else t.position += step;
        yaw = Mathf.LerpAngle(yaw, t.eulerAngles.y, 2.5f * dt);
        player.position = t.position;
    }

    Car NearCar()
    {
        for (int i = 0; i < cars.Count; i++)
            if (Vector3.Distance(cars[i].t.position, player.position) < 4f && !lan.Occupied(i)) return cars[i];
        return null;
    }

    void ToggleCar()
    {
        if (driving == null)
        {
            driving = NearCar();
            if (driving == null) return;
            body.enabled = false;
            driving.box.enabled = false;
            player.gameObject.SetActive(false);
        }
        else
        {
            var exit = driving.t.position - driving.t.right * 2.2f;
            if (Physics.CheckSphere(exit + Vector3.up, 0.5f)) exit = driving.t.position + driving.t.right * 2.2f;
            if (Physics.CheckSphere(exit + Vector3.up, 0.5f)) return;
            driving.box.enabled = true;
            player.position = exit;
            player.gameObject.SetActive(true);
            body.enabled = true;
            driving.speed = 0;
            driving = null;
        }
    }

    // another phone is driving this car
    public void SyncCar(int index, Vector3 pos, float carYaw)
    {
        if (index < 0 || index >= cars.Count || cars[index] == driving) return;
        var t = cars[index].t;
        t.position = Vector3.Lerp(t.position, pos, 12f * Time.deltaTime);
        t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, carYaw, 0), 12f * Time.deltaTime);
    }

    // two players took the same car at once: this one steps out
    public void LeaveCar(int index)
    {
        if (driving == null || cars.IndexOf(driving) != index) return;
        player.position = driving.t.position + Vector3.up * 2f;
        player.gameObject.SetActive(true);
        body.enabled = true;
        driving.box.enabled = true;
        driving.speed = 0;
        driving = null;
    }

    void MoveWalkers(float dt)
    {
        for (int i = 0; i < walkers.Count; i++)
        {
            var w = walkers[i];
            var d = walkerGoals[i] - w.position;
            if (d.magnitude < 0.5f) { walkerGoals[i] = new Vector3(w.position.x, w.position.y, Random.Range(-Half, Half)); continue; }
            w.position += d.normalized * 1.8f * dt;
            w.rotation = Quaternion.LookRotation(d);
        }
    }

    void LateUpdate()
    {
        var target = (driving != null ? driving.t.position : player.position) + Vector3.up * 1.7f;
        var back = Quaternion.Euler(pitch, yaw, 0) * Vector3.back;
        float dist = driving != null ? 10f : 6f;
        RaycastHit hit;
        if (Physics.Raycast(target, back, out hit, dist)) dist = Mathf.Max(1.2f, hit.distance - 0.3f);
        cam.transform.position = target + back * dist;
        cam.transform.LookAt(target);
    }
}
