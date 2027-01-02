using System.Collections.Generic;
using UnityEngine;

public class Game : MonoBehaviour
{
    enum S { Menu, Levels, Settings, Play, Cab, Cutscene, End, Intro, Hit, Bad, Over }
    int day, ending; Transform armL, armR; Quaternion hitFrom; Vector3 hitPos;
    readonly Rect[] drops = new Rect[14];
    S state = S.Menu;
    int level; bool music = true, crouch, hidden, open, placed, asleep;
    AudioSource menuMusic; Camera cam; CharacterController body;
    Transform shinL, shinR, world, enemy, legL, legR, door, train, gate, wheel, key, held, look, note;
    Vector3 hidePos; float yaw, pitch, timer, sleepT;
    int move = -1, turn = -1; Vector2 moveStart;
    readonly List<Vector3> path = new List<Vector3>();

    Transform found; Vector3 lastDir, lastPos; float seenAt, hearAt; int seenRoom; bool searching;
    Texture2D menuBg, title;

    Transform Prop(string n, string res, Vector3 pos, Vector3 scale, float rotY, Color c)
    {
        var t = Group(n, pos);
        var m = Instantiate(Resources.Load<GameObject>(res), t, false).transform;
        m.localScale = scale; m.localRotation = Quaternion.Euler(0, rotY, 0);
        var mat = new Material(Resources.Load<Material>("M")); mat.color = c;
        var rs = m.GetComponentsInChildren<Renderer>();
        foreach (var x in rs) { var a = x.sharedMaterials; for (int i = 0; i < a.Length; i++) a[i] = mat; x.sharedMaterials = a; }
        var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
        m.position += t.position - b.center;
        t.gameObject.AddComponent<BoxCollider>().size = b.size;
        return t;
    }

    Transform hammer, lockKey, card, knife; float floorT;

    void Dresser(Transform p, float x, float y, float z, float w, float h, Color c)
    {
        Box("", p, x, y + h / 2, z, w, h, .6f, c);
        Box("", p, x, y + h + .03f, z, w + .1f, .06f, .7f, c * .6f);
        for (int i = 0; i < 3; i++) foreach (float d in new[] { -1f, 1f })
        {
            Box("", p, x, y + h * (i + .5f) / 3, z + d * .31f, w * .85f, h / 4, .02f, c * 1.4f);
            Box("", p, x, y + h * (i + .5f) / 3, z + d * .34f, .15f, .04f, .04f, Color.yellow);
        }
    }
    Transform Item(string n, float x, float z, Color c, float sx, float sy, float sz)
    {
        var t = Group(n, new Vector3(x, -4.9f, z));
        Box(n, t, 0, 0, 0, sx, sy, sz, c);
        return t;
    }

    void Downstairs(Color wall, Color wood)
    {
        var g = Group("Floor1", new Vector3(0, -5, 0)); var white = new Color(.85f, .85f, .85f);
        Box("", g, 0, -.1f, 0, 16.4f, .2f, 16.4f, wood * .7f);
        foreach (float x in new[] { -8f, 8f }) Box("", g, x, 1.5f, 0, .2f, 3, 16, wall);
        foreach (float z in new[] { -8f, 8f }) Box("", g, 0, 1.5f, z, 16, 3, .2f, wall);
        foreach (float x in new[] { -5f, 5f }) Box("", g, x, 1.5f, 0, 6, 3, .2f, wall);
        foreach (float x in new[] { -2f, 2f }) foreach (float z in new[] { -6.4f, 0, 6.4f }) Box("", g, x, 1.5f, z, .2f, 3, z == 0 ? 6.4f : 3.2f, wall);
        Box("", g, 2, 1.5f, 4, .2f, 3, 1.6f, wall);
        // гостевая
        Box("Sofa", g, -5, .65f, -7, 3, .4f, 1.2f, new Color(.25f, .05f, .05f));
        Box("", g, -5, 1.1f, -7.6f, 3, .6f, .3f, new Color(.2f, .04f, .04f));
        Dresser(g, -5, 0, -1, 1.6f, .6f, wood);
        Box("", g, -5, 1.15f, -1, 1.4f, .8f, .1f, Color.black);
        // кухня
        Box("", g, -7.4f, 1, 7.2f, 1, 2, 1, Color.white);
        for (int i = 0; i < 5; i++) Dresser(g, -6.2f + i * .8f, 0, 7.5f, .75f, .9f, wood);
        for (int i = 0; i < 3; i++) Dresser(g, -5.4f + i * .9f, 1.8f, 7.6f, .8f, .7f, wood);
        Box("", g, -3.8f, 1.15f, 7.4f, .6f, .35f, .4f, Color.gray);
        Box("", g, -5.4f, 1.15f, 7.6f, .06f, .35f, .06f, white); Box("", g, -5.4f, 1.3f, 7.45f, .06f, .06f, .3f, white);
        // ванная
        Box("", g, 6.8f, .3f, -6.5f, 1.4f, .6f, 2.6f, white); Box("", g, 6.8f, .61f, -6.5f, 1.1f, .02f, 2.3f, new Color(.4f, .6f, .8f));
        Box("", g, 4, .25f, -7.5f, .5f, .5f, .6f, white); Box("", g, 4, .75f, -7.8f, .6f, .6f, .2f, white);
        Box("", g, 5, .8f, -.4f, .8f, .2f, .5f, white); Box("", g, 5, .4f, -.4f, .15f, .8f, .15f, white);
        Box("", g, 5, 1.7f, -.15f, .8f, 1, .05f, new Color(.6f, .8f, .9f)); Box("", g, 5, 1.8f, -.2f, .9f, .9f, .04f, new Color(.5f, .15f, .2f));
        // главная дверь
        Box("Front door", g, 0, 1.25f, 7.85f, 1.8f, 2.5f, .1f, wood * .6f);
        for (int i = 0; i < 3; i++) Box("Board", g, 0, .6f + i * .7f, 7.75f, 2.4f, .22f, .08f, new Color(.5f, .35f, .18f));
        Box("Padlock", g, .6f, 1.65f, 7.65f, .2f, .25f, .1f, Color.yellow);
        Box("Electro lock", g, 1.35f, 1.3f, 7.8f, .25f, .4f, .1f, Color.red);
        hammer = Item("Hammer", -3, -5, Color.gray, .4f, .1f, .15f);
        lockKey = Item("Padlock key", -3, 5, Color.yellow, .25f, .05f, .08f);
        card = Item("Key card", 3, -2, Color.cyan, .3f, .03f, .2f);
        // лестница на обоих этажах
        foreach (float y in new[] { 0f, -5f }) for (int i = 0; i < 5; i++) Box("Stairs", world, 0, y + .1f + i * .1f, -6.4f - i * .3f, 1.6f, .2f + i * .2f, .3f, wood);
    }

    void Route(Vector3 to)
    {
        path.Clear();
        int a = Room(enemy.position), b = Room(to);
        if (a != b)
        {
            if (a > 0) { float z = a % 2 == 1 ? -4 : 4, x = a < 3 ? -1 : 1; path.Add(new Vector3(x * 3, 0, z)); path.Add(new Vector3(0, 0, z)); }
            if (b > 0) { float z = b % 2 == 1 ? -4 : 4, x = b < 3 ? -1 : 1; path.Add(new Vector3(0, 0, z)); path.Add(new Vector3(x * 3, 0, z)); }
        }
        path.Add(new Vector3(to.x, 0, to.z));
        for (int i = 0; i < path.Count; i++) { var v = path[i]; v.y = enemy.position.y; path[i] = v; }
    }

    [RuntimeInitializeOnLoadMethod]
    static void Boot() { new GameObject("Game").AddComponent<Game>(); }

    void Start()
    {
        cam = new GameObject("Cam").AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        menuMusic = gameObject.AddComponent<AudioSource>();
        menuMusic.clip = Resources.Load<AudioClip>("menu");
        menuMusic.loop = true;
        menuBg = Resources.Load<Texture2D>("menubg");
        title = Resources.Load<Texture2D>("title");
        cam.nearClipPlane = 0.05f;
        cam.backgroundColor = Color.black; cam.clearFlags = CameraClearFlags.SolidColor;
        var l = new GameObject("Sun").AddComponent<Light>();
        l.type = LightType.Directional; l.intensity = 0.7f;
        l.transform.rotation = Quaternion.Euler(55, 30, 0);
    }

    Transform Box(string n, Transform p, float x, float y, float z, float sx, float sy, float sz, Color c, PrimitiveType t = PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(x, y, z);
        g.transform.localScale = new Vector3(sx, sy, sz);
        var m = new Material(Resources.Load<Material>("M")); m.color = c;
        g.GetComponent<Renderer>().material = m;
        return g.transform;
    }
    Transform Group(string n, Vector3 pos)
    {
        var t = new GameObject(n).transform; t.SetParent(world); t.position = pos; return t;
    }

    void Build(int lv)
    {
        if (world) Destroy(world.gameObject);
        if (body) Destroy(body.gameObject);
        world = new GameObject("World").transform;
        foreach (Transform c in cam.transform) Destroy(c.gameObject); // ключ не остаётся в руках
        found = null; searching = false; seenRoom = 0; seenAt = -9;
        level = lv; day = 1; state = S.Intro; timer = 0; move = turn = -1; hidden = crouch = open = placed = asleep = false;
        held = null; enemy = null; note = null; yaw = pitch = sleepT = 0; path.Clear();
        var wall = new Color(.35f, .3f, .26f); var wood = new Color(.3f, .17f, .08f);
        Box("", world, 0, -.1f, 0, 16.4f, .2f, 16.4f, new Color(.18f, .13f, .1f));
        foreach (float x in new[] { -8f, 8f }) Box("", world, x, 1.5f, 0, .2f, 3, 16, wall);
        Box("", world, 0, 1.5f, -8, 16, 3, .2f, wall);
        Box("", world, -3, 1.5f, 8, 10, 3, .2f, wall);
        Box("", world, 7.25f, 1.5f, 8, 1.5f, 3, .2f, wall);
        gate = Box("Gate", world, 4.25f, 1.5f, 8, 4.5f, 3, .15f, wood);
        foreach (float x in new[] { -5f, 5f }) Box("", world, x, 1.5f, 0, 6, 3, .2f, wall);
        foreach (float x in new[] { -2f, 2f })
        {
            Box("", world, x, 1.5f, -6.4f, .2f, 3, 3.2f, wall);
            Box("", world, x, 1.5f, 0, .2f, 3, 6.4f, wall);
            Box("", world, x, 1.5f, 6.4f, .2f, 3, 3.2f, wall);
        }
        door = Box("Black door", world, 2, 1.5f, 4, .15f, 3, 1.6f, Color.black);
        Box("Sofa", world, -5, .65f, 6.8f, 3, .4f, 1.2f, new Color(.25f, .05f, .05f)); // диван
        Dresser(world, -6.5f, 0, -4, 2, 1, wood);
        Box("Fridge", world, -3, 1, -7.3f, 1, 2, 1, Color.white);
        Box("", world, 6.5f, .35f, -6.5f, 2, .7f, 2.6f, new Color(.4f, .4f, .5f)); // кровать
        Box("Wardrobe", world, 7.4f, 1.1f, -2, 1, 2.2f, 1.6f, wood);
        Box("Wardrobe", world, -7.4f, 1.1f, 2, 1, 2.2f, 1.6f, wood);

        train = Group("Train", new Vector3(4.5f, 0, 4));
        var green = new Color(.1f, .25f, .15f);
        Box("Cab", train, 0, .45f, -1.2f, 1.6f, .3f, 1.4f, green);
        foreach (float x in new[] { -.75f, .75f }) { Box("Cab", train, x, 1.05f, -1.2f, .1f, .9f, 1.4f, green); Box("Cab", train, x, 2, -.55f, .1f, 1, .1f, green); }
        Box("Cab", train, 0, 1.15f, -.55f, 1.6f, 1.1f, .1f, green);
        Box("Cab", train, 0, 2.5f, -1.2f, 1.8f, .12f, 1.6f, Color.black);
        Box("", train, 0, 1.85f, 1.5f, .35f, .35f, .35f, Color.black, PrimitiveType.Cylinder);
        foreach (float z in new[] { -.2f, .8f, 1.8f }) { var ring = Box("", train, 0, 1, z, 1.25f, .04f, 1.25f, Color.yellow, PrimitiveType.Cylinder); ring.localRotation = Quaternion.Euler(90, 0, 0); }
        Box("", train, 0, 1, .7f, 1.2f, 1.2f, 1.2f, new Color(.1f, .1f, .1f), PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90, 0, 0);
        foreach (float x in new[] { -.8f, .8f })
            foreach (float z in new[] { -1.4f, 1.4f })
                if (z < 0) Wheel(train, new Vector3(x, .4f, z));
        Box("Wheel place", train, -.8f, .4f, 1.4f, .3f, .3f, .3f, Color.red);

        var spots = new[] { new Vector3(-6.9f, 1.15f, -3), new Vector3(-4, .1f, -1), new Vector3(-6, .95f, 6.8f), new Vector3(6.5f, .85f, -6.5f), new Vector3(3, .1f, -7) };
        int k = Random.Range(0, spots.Length);
        key = Prop("Train key", "train_key_dark_oval", spots[k], Vector3.one * .24f, 0, new Color(.25f, .22f, .18f));
        wheel = Prop("wheel with an axle", "train_wheel_axle", spots[(k + 2) % spots.Length] + Vector3.up * .3f, new Vector3(.32f, .32f, .58f), 90, new Color(.45f, .45f, .48f));

        var p = new GameObject("Player"); p.layer = 2;
        p.transform.position = new Vector3(5, .1f, -4);
        body = p.AddComponent<CharacterController>(); body.radius = .3f; body.height = 1.7f; body.center = Vector3.up * .85f;
        Dresser(world, 5, 0, -2.6f, 1.2f, .5f, wood);
        Downstairs(wall, wood);
        if (lv == 0) note = Box("I am at the store", world, 2.12f, 1.5f, -2.6f, .05f, .4f, .5f, Color.white);
        if (lv == 0)
        {
            var tm = new GameObject("Text").AddComponent<TextMesh>();
            var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = f; tm.GetComponent<Renderer>().material = f.material;
            tm.transform.SetParent(world); tm.transform.position = new Vector3(2.16f, 1.5f, -2.6f); tm.transform.rotation = Quaternion.Euler(0, -90, 0);
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.black;
            tm.fontSize = 48; tm.characterSize = .018f; tm.text = "Я в\nмагазине";
        }
        else Enemy();
        if (lv == 3) Attach(wheel, enemy, new Vector3(0, 1, -.3f));
        if (lv == 4) Attach(key, enemy, new Vector3(-1.72f, 1.32f, 0));
    }

    void Wheel(Transform p, Vector3 at)
    {
        var w = Box("wheel with an axle", p, at.x, at.y, at.z, .7f, .08f, .7f, Color.gray, PrimitiveType.Cylinder);
        w.localRotation = Quaternion.Euler(0, 0, 90);
        Box("wheel with an axle", w, 0, 0, 0, .15f, 3, .15f, Color.black, PrimitiveType.Cylinder);
    }

    void Enemy()
    {
        enemy = Group("Shotgun", new Vector3(-5, 0, 4));
        Model("Shotgun", Vector3.zero);
        armL = Model("ArmL", new Vector3(.359f, 1.203f, 0));
        armR = Model("ArmR", new Vector3(-.7875f, 1.228f, 0));
        legL = Model("LegL", new Vector3(-.0375f, 1.219f, 0));
        legR = Model("LegR", new Vector3(-.425f, 1.219f, 0));
        shinL = Shin("ShinL", legL, new Vector3(.1f, -.5703f, 0));
        shinR = Shin("ShinR", legR, new Vector3(-.1078f, -.5703f, 0));
    }
    Transform Shin(string n, Transform leg, Vector3 pos)
    {
        var t = new GameObject(n + "Pivot").transform; t.SetParent(leg, false); t.localPosition = pos;
        var model = Instantiate(Resources.Load<GameObject>(n), t, false);
        model.transform.localRotation = Quaternion.Euler(0, -90, 0);
        return t;
    }
    Transform Model(string n, Vector3 pos)
    {
        var t = new GameObject(n + "Pivot").transform; t.SetParent(enemy, false); t.localPosition = pos + Vector3.right * .231f; // центр между ног
        var model = Instantiate(Resources.Load<GameObject>(n), t, false);
        model.transform.localRotation = Quaternion.Euler(0, -90, 0); // лицом вперёд
        return t;
    }

    void Attach(Transform item, Transform parent, Vector3 pos)
    {
        item.SetParent(parent); item.localPosition = pos; item.localRotation = Quaternion.identity;
        foreach (var c in item.GetComponentsInChildren<Collider>()) c.enabled = parent != cam.transform;
    }
    Transform Small()
    {
        if (look) foreach (var t in new[] { hammer, lockKey, card }) if (t && look.IsChildOf(t)) return t;
        return null;
    }
    void Drop()
    {
        if (!held) return;
        var pos = body.transform.position + body.transform.forward * .5f;
        held.localScale = Vector3.one;
        Attach(held, world, new Vector3(pos.x, (body.transform.position.y < -2 ? -5 : 0) + (held == wheel ? .4f : .1f), pos.z));
        held = null;
    }

    void Update()
    {
        // музыка играет только в меню и выключается в настройках
        bool want = music && (state == S.Menu || state == S.Levels || state == S.Settings);
        if (want && !menuMusic.isPlaying) menuMusic.Play();
        if (!want && menuMusic.isPlaying) menuMusic.Stop();
        if (state == S.Cutscene) { Cutscene(); return; }
        if (state == S.Intro) { Intro(); return; }
        if (state == S.Hit) { Hit(); return; }
        if (state == S.Bad) { Bad(); return; }
        if (state == S.End || state == S.Over) { timer += Time.deltaTime; if (timer > 3) state = S.Menu; return; }
        if (state != S.Play) return;
        foreach (var t in Input.touches)
        {
            if (t.phase == TouchPhase.Began)
            {
                if (move < 0 && Vector2.Distance(t.position, Vector2.one * Screen.height * .22f) < Screen.height * .22f) { move = t.fingerId; moveStart = Vector2.one * Screen.height * .22f; }
                else turn = t.fingerId;
            }
            if (t.fingerId == turn) { yaw += t.deltaPosition.x * 150 / Screen.width; pitch = Mathf.Clamp(pitch - t.deltaPosition.y * 100 / Screen.height, -70, 70); }
            if (t.phase >= TouchPhase.Ended) { if (t.fingerId == move) move = -1; if (t.fingerId == turn) turn = -1; }
        }
        var dir = Vector2.zero;
        foreach (var t in Input.touches) if (t.fingerId == move) dir = Vector2.ClampMagnitude((t.position - moveStart) / (Screen.height * .15f), 1);
        body.transform.rotation = Quaternion.Euler(0, yaw, 0);
        if (!hidden) body.SimpleMove(body.transform.TransformDirection(new Vector3(dir.x, 0, dir.y)) * (crouch ? 1.4f : 3.2f));
        cam.transform.position = hidden ? hidePos : body.transform.position + Vector3.up * (crouch ? .9f : 1.6f);
        cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        RaycastHit h;
        look = Physics.Raycast(cam.transform.position, cam.transform.forward, out h, 2.2f) ? h.transform : null;
        if (enemy) Think(dir.magnitude > .5f && !crouch);
    }

    int Room(Vector3 p) { return Mathf.Abs(p.x) < 2 ? 0 : (p.x < 0 ? 1 : 3) + (p.z > 0 ? 1 : 0); }

    void Think(bool running)
    {
        var to = body.transform.position - enemy.position; to.y = 0;
        bool clear = !Physics.Linecast(enemy.position + Vector3.up * 1.5f, body.transform.position + Vector3.up * (crouch ? .7f : 1.5f), ~4);
        bool same = body.transform.position.y < -2 == enemy.position.y < -2;
        float floorY = enemy.position.y < -2 ? -5 : 0;
        if (same) floorT = 0; else if ((floorT += Time.deltaTime) > 6) { floorT = 0; asleep = false; path.Clear(); enemy.position = new Vector3(0, body.transform.position.y < -2 ? -5 : 0, -5.5f); }
        bool sees = same && !hidden && !asleep && clear && to.magnitude < 9 && Vector3.Angle(enemy.forward, to) < 60;
        float speed = new[] { 0, 1.1f, 2.2f, 3f, 4.5f }[level];
        bool sleepTime = false;
        if (level == 3) { sleepT += Time.deltaTime; sleepTime = sleepT % 60 > 40; }
        if (!sleepTime) asleep = false;
        if (!hidden) found = null;
        if (sees)
        {
            var p = body.transform.position;
            if (Time.time - seenAt < .5f && (p - lastPos).sqrMagnitude > .0001f) lastDir = (p - lastPos).normalized;
            lastPos = p; seenAt = Time.time; seenRoom = Room(p); searching = true;
            path.Clear(); path.Add(new Vector3(p.x, floorY, p.z));
        }
        else if (found)
        {
            var front = new Vector3(found.position.x, floorY, found.position.z);
            if (found.name == "Sofa") front.z += front.z < 0 ? 1.2f : -1.2f; else front.x -= Mathf.Sign(front.x) * 1.1f;
            if (path.Count == 0 || path[path.Count - 1] != front) Route(front);
            if ((enemy.position - front).sqrMagnitude < .05f) { found = null; hidden = false; Catch(); return; }
        }
        else if (sleepTime && floorY == 0)
        {
            var bed = new Vector3(-5, 0, 5.8f);
            if ((enemy.position - bed).sqrMagnitude < .05f) { asleep = true; path.Clear(); return; }
            if (path.Count == 0 || path[path.Count - 1] != bed) Route(bed);
        }
        else if (same && running && to.magnitude < 4 && Time.time > hearAt) // слышит, но не видит: идёт проверить
        {
            hearAt = Time.time + 1.5f; Route(body.transform.position);
        }
        if (path.Count == 0)
        {
            if (searching) // проверяет, куда ты побежал
            {
                searching = false;
                var guess = lastPos + lastDir * 2.5f;
                guess.x = Mathf.Clamp(guess.x, -6, 6); guess.z = Mathf.Clamp(guess.z, -6, 6);
                if (Room(guess) == 4 && !open) guess = lastPos;
                Route(guess);
            }
            else
            {
                int r = seenRoom > 0 && Random.value < .45f ? seenRoom : Random.Range(1, open && floorY == 0 ? 5 : 4);
                Route(new Vector3((r < 3 ? -1 : 1) * Random.Range(3.5f, 5.5f), 0, (r % 2 == 1 ? -4 : 4) + Random.Range(-1f, 1f)));
            }
        }
        var goal = path[0];
        var look2 = goal - enemy.position; look2.y = 0;
        if (look2.sqrMagnitude > .001f) enemy.rotation = Quaternion.RotateTowards(enemy.rotation, Quaternion.LookRotation(look2), 220 * Time.deltaTime);
        if (Vector3.Angle(enemy.forward, look2) < 45) enemy.position = Vector3.MoveTowards(enemy.position, goal, speed * Time.deltaTime);
        if ((enemy.position - goal).sqrMagnitude < .04f) path.RemoveAt(0);
        float step = Time.time * speed * 4;
        float swing = Mathf.Sin(step) * 25;
        // нога сгибается посередине, пока идёт вперёд
        shinL.localRotation = Quaternion.Euler(Mathf.Max(0, -Mathf.Cos(step)) * 45, 0, 0);
        shinR.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Cos(step)) * 45, 0, 0);
        legL.localRotation = Quaternion.Euler(swing, 0, 0); legR.localRotation = Quaternion.Euler(-swing, 0, 0);
        if (!hidden && !asleep && clear && to.magnitude < .9f && Vector3.Angle(enemy.forward, to) < 90) Catch();
    }

    void Use()
    {
        if (hidden) { hidden = false; return; }
        if (!look) return;
        if (look.name == "Wardrobe" || look.name == "Sofa")
        {
            hidden = true; hidePos = look.position + Vector3.up * (look.name == "Sofa" ? -.4f : .3f);
            found = enemy && !asleep && Time.time - seenAt < .5f ? look : null; // видел, куда ты залез
            return;
        }
        if (look.name == "Stairs")
        {
            body.enabled = false; bool up = body.transform.position.y < -2;
            body.transform.position = new Vector3(0, up ? .1f : -4.9f, -5.5f); body.enabled = true; floorT = 0; return;
        }
        if (look.name == "Board" && held == hammer || look.name == "Padlock" && held == lockKey || look.name == "Electro lock" && held == card) { look.gameObject.SetActive(false); return; }
        if (look.name == "Front door")
        {
            foreach (Transform c in look.parent) if (c.gameObject.activeSelf && (c.name == "Board" || c.name == "Padlock" || c.name == "Electro lock")) return;
            state = S.End; timer = 0; return;
        }
        if (look == door && held == key) { open = true; door.gameObject.SetActive(false); return; }
        if (look.name == "Wheel place" && held == wheel)
        {
            var w = held; held = null; w.localScale = Vector3.one; Attach(w, train, new Vector3(0, .4f, 1.4f));
            look.gameObject.SetActive(false); placed = true; return;
        }
        if (look.name == "Cab" && placed && held == key) { state = S.Cab; return; }
        var item = look.IsChildOf(key) ? key : look.IsChildOf(wheel) && !placed ? wheel : Small();
        if (!item || level == 3 && item == wheel && item.parent == enemy && !asleep) return;
        Drop(); held = item;
        Attach(item, cam.transform, new Vector3(.4f, -.25f, .7f)); item.localScale = Vector3.one * .4f;
    }

    void Cutscene()
    {
        timer += Time.deltaTime;
        float z = timer < 1 ? 4 : 4 + (timer - 1) * (timer - 1);
        train.position = new Vector3(4.5f, 0, Mathf.Min(z, 30));
        if (z > 5) gate.gameObject.SetActive(false);
        cam.transform.position = train.position + new Vector3(Mathf.Sin(timer * 25) * .01f, 1.95f, -1.6f);
        cam.transform.rotation = Quaternion.Euler(6, 0, 0);
        if (enemy) { enemy.position = new Vector3(6.5f, 0, 11); enemy.rotation = Quaternion.Euler(0, 200, 0); }
        if (timer > 6) { state = S.End; timer = 0; }
    }

    void Round(float x, float y, float w, float h, Color c, float rad)
    {
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, rad);
    }
    bool Hand()
    {
        float u = Screen.height * .02f, x = Screen.width * .9f, y = Screen.height * .04f;
        bool hit = GUI.Button(new Rect(x - u, y - u, u * 8, u * 8), GUIContent.none);
        for (int i = 0; i < 4; i++) Round(x + u * (1.4f + i * 1.1f), y + (i == 0 || i == 3 ? u : 0), u * .9f, u * 3.5f, Color.white, u * .45f);
        Round(x + u * 1.4f, y + u * 2.8f, u * 4.2f, u * 3.2f, Color.white, u);
        Round(x, y + u * 3.2f, u * 1.8f, u * 1.2f, Color.white, u * .6f);
        return hit;
    }

    void Black(float a)
    {
        GUI.color = new Color(0, 0, 0, Mathf.Clamp01(a));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Intro()
    {
        timer += Time.deltaTime;
        float k = Mathf.SmoothStep(0, 1, (timer - 2) / 2.5f); // встаём из сундука
        cam.transform.position = body.transform.position + new Vector3(0, Mathf.Lerp(.4f, 1.6f, k), 0);
        cam.transform.rotation = Quaternion.Euler(Mathf.Lerp(-80, 0, k), 0, 0);
        if (timer > 4.5f) state = S.Play;
    }

    void Catch()
    {
        Drop(); state = S.Hit; timer = 0;
        var d = enemy.position - body.transform.position; d.y = 0;
        d = d.sqrMagnitude < .01f ? body.transform.forward : d.normalized;
        enemy.position = new Vector3(body.transform.position.x, body.transform.position.y < -2 ? -5 : 0, body.transform.position.z) + d * 1.3f;
        enemy.rotation = Quaternion.LookRotation(-d);
        legL.localRotation = legR.localRotation = shinL.localRotation = shinR.localRotation = Quaternion.identity; // встал прямо
        hitFrom = cam.transform.rotation; hitPos = cam.transform.position;
        for (int i = 0; i < drops.Length; i++)
        {
            float r = Random.Range(.02f, .09f) * Screen.height;
            drops[i] = new Rect(Random.value * Screen.width, Random.value * Screen.height, r, r);
        }
    }

    void Punch(float k) { armR.localRotation = Quaternion.Euler(-110 * k, 35 * k, 0); }

    void Hit()
    {
        timer += Time.deltaTime;
        var at = Quaternion.LookRotation(enemy.position + Vector3.up * 1.3f - hitPos);
        cam.transform.rotation = Quaternion.Slerp(hitFrom, at, timer * 2.5f);
        Punch(Mathf.Clamp01((timer - .6f) * 3));
        float fall = Mathf.Clamp01((timer - 1) * 2);
        cam.transform.position = Vector3.Lerp(hitPos, new Vector3(hitPos.x, .25f, hitPos.z), fall);
        cam.transform.rotation *= Quaternion.Euler(0, 0, 70 * fall);
        if (timer < 3) return;
        Punch(0);
        if (day < 4)
        {
            found = null; searching = false; seenAt = -9; day++; state = S.Intro; timer = 0; hidden = crouch = false; yaw = pitch = 0; move = turn = -1; path.Clear();
            body.enabled = false; body.transform.position = new Vector3(5, .1f, -4); body.transform.rotation = Quaternion.identity; body.enabled = true;
            enemy.position = new Vector3(-5, 0, 4);
        }
        else { state = S.Bad; timer = 0; ending = Random.Range(0, 4);
            foreach (var t in new[] { key, wheel }) if (t.parent == enemy) t.gameObject.SetActive(false);
            if (ending == 3)
            {
                knife = new GameObject("Knife").transform; knife.SetParent(world);
                Box("", knife, 0, 0, 0, .07f, .25f, .07f, Color.black); Box("", knife, 0, .35f, 0, .09f, .45f, .02f, Color.white);
                knife.gameObject.SetActive(false);
            }
        }
    }

    void Bad()
    {
        timer += Time.deltaTime;
        if (ending == 0) // прижал к стене и выстрелил левым боком
        {
            cam.transform.position = new Vector3(0, 1.32f, -7.7f);
            cam.transform.rotation = Quaternion.identity;
            enemy.position = new Vector3(0, 0, -5.4f);
            var front = Quaternion.LookRotation(Vector3.back);
            enemy.rotation = Quaternion.Slerp(front, front * Quaternion.Euler(0, 90, 0), timer - 1.5f);
        }
        else if (ending == 1) // забивает
        {
            cam.transform.position = new Vector3(0, .35f, -5);
            enemy.position = new Vector3(0, 0, -3.7f);
            enemy.rotation = Quaternion.LookRotation(Vector3.back);
            cam.transform.LookAt(enemy.position + Vector3.up);
            cam.transform.rotation *= Quaternion.Euler(0, 0, Mathf.Sin(timer * 12) * 8);
            Punch(Mathf.Abs(Mathf.Sin(timer * 6)));
        }
        else if (ending == 3) // кидает к поезду и берёт нож
        {
            float fly = Mathf.Clamp01(timer);
            cam.transform.position = Vector3.Lerp(new Vector3(4.5f, 1.6f, -3), new Vector3(4.5f, .4f, 1.9f), fly) + Vector3.up * Mathf.Sin(fly * Mathf.PI);
            enemy.position = new Vector3(4.5f, 0, Mathf.Lerp(-3, .6f, (timer - 1.5f) / 1.5f));
            enemy.rotation = Quaternion.identity;
            cam.transform.LookAt(enemy.position + Vector3.up * 1.3f);
            knife.gameObject.SetActive(timer > 1.4f);
            float lift = Mathf.Clamp01((timer - 3) * 2);
            knife.position = enemy.position + new Vector3(-.5f, .6f + lift * 1.4f, .3f);
            Punch(lift);
        }
        else // привязан к воротам, Дробя в поезде
        {
            cam.transform.position = new Vector3(4.5f, 1.4f, 7.7f);
            cam.transform.rotation = Quaternion.Euler(-5, 180, 0);
            gate.gameObject.SetActive(true);
            train.position = new Vector3(4.5f, 0, Mathf.Min(1 + timer * timer * .5f, 5.6f));
            enemy.position = train.position + new Vector3(0, 1.2f, -.4f);
            enemy.rotation = Quaternion.identity;
        }
        if (timer > (ending == 3 ? 4f : ending == 2 ? 3.1f : 3.3f)) { state = S.Over; timer = 0; }
    }

    bool Btn(float x, float y, string s, float w = .24f) { return GUI.Button(new Rect(Screen.width * x - Screen.height * w / 2, Screen.height * y, Screen.height * w, Screen.height * .11f), s); }
    void Label(float x, float y, string s) { GUI.Label(new Rect(Screen.width * x - 300, Screen.height * y, 600, 100), s); }

    void OnGUI()
    {
        GUI.skin.button.fontSize = GUI.skin.label.fontSize = Screen.height / 22;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        if (state == S.Menu)
        {
            float W = Screen.width, H = Screen.height, bw = Mathf.Max(W, H * 16 / 9);
            if (menuBg) GUI.DrawTexture(new Rect((W - bw) / 2, (H - bw * 9 / 16) / 2, bw, bw * 9 / 16), menuBg);
            if (title) GUI.DrawTexture(new Rect(W - H * .8f, H * .04f, H * .75f, H * .1875f), title);
            if (Btn(.15f, .55f, "Play")) state = S.Levels;
            if (Btn(.15f, .69f, "Настройки")) state = S.Settings;
            if (Btn(.15f, .83f, "Выход")) Application.Quit();
        }
        else if (state == S.Levels)
        {
            var n = new[] { "Practice", "Easy", "Normal", "Hard", "Extreme" };
            for (int i = 0; i < 5; i++) if (Btn(.5f, .08f + i * .14f, n[i], .4f)) Build(i);
            if (Btn(.12f, .84f, "Назад")) state = S.Menu;
        }
        else if (state == S.Settings)
        {
            if (Btn(.5f, .4f, "Музыка: " + (music ? "вкл" : "выкл"), .5f)) music = !music;
            if (Btn(.5f, .6f, "Назад")) state = S.Menu;
        }
        else if (state == S.Play)
        {
            Label(.5f, .5f - 50f / Screen.height, "•");
            if (look && (look.IsChildOf(key) || look.IsChildOf(wheel) || Small())) Label(.5f, .54f, look.name);
            if (look == note) if (note) Label(.5f, .6f, note.name);
            if (asleep) Label(.5f, .1f, "*зевает и спит*");
            // виртуальный джойстик
            float R = Screen.height * .15f, k = Screen.height * .07f;
            var mid = new Vector2(Screen.height * .22f, Screen.height * .78f); var knob = mid;
            foreach (var t in Input.touches) if (t.fingerId == move) { var v = Vector2.ClampMagnitude((t.position - moveStart) / R, 1) * R; knob += new Vector2(v.x, -v.y); }
            Round(mid.x - R, mid.y - R, R * 2, R * 2, new Color(1, 1, 1, .2f), R);
            Round(knob.x - k, knob.y - k, k * 2, k * 2, Color.white, k);
            if (Btn(.08f, .03f, crouch ? "Сесть ▼" : "Стоять ▲")) crouch = !crouch;
            if ((look || hidden) && Hand()) Use();
            if (held && Btn(.5f, .87f, "Drop")) Drop();
        }
        else if (state == S.Cab)
        {
            cam.transform.position = train.position + new Vector3(0, 1.95f, -1.6f); cam.transform.rotation = Quaternion.Euler(6, 0, 0);
            float d = Screen.height * .2f; var red = new Rect(Screen.width * .9f - d * .3f, Screen.height * .25f, d, d);
            Round(red.x, red.y, d, d, Color.red, d / 2);
            var st = new GUIStyle(GUI.skin.label); st.normal.textColor = Color.black; st.fontStyle = FontStyle.Bold; GUI.Label(red, "Start", st);
            if (GUI.Button(red, GUIContent.none, GUIStyle.none)) { state = S.Cutscene; timer = 0; if (held) held.gameObject.SetActive(false); if (enemy) path.Clear(); }
            if (Btn(.5f, .8f, "← выйти")) state = S.Play;
        }
        else if (state == S.End)
        {
            GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
            Label(.5f, .45f, "The end");
        }
        else if (state == S.Over) { Black(1); Label(.5f, .45f, "Game Over"); }
        else if (state == S.Intro)
        {
            Black(timer < 2 ? 1 : 1 - (timer - 2) / 2);
            if (timer < 2.5f) Label(Mathf.Lerp(-.3f, .5f, timer * 2), .45f, "Day " + day);
        }
        else if (state == S.Hit && timer > .9f)
        {
            GUI.color = new Color(.7f, 0, 0, .85f);
            foreach (var r in drops) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, GUI.color, 0, r.width / 2);
            GUI.color = Color.white;
            if (timer > 2.4f) Black((timer - 2.4f) * 2);
        }
        else if (state == S.Bad)
        {
            if (ending == 2)
            {
                GUI.color = new Color(.45f, .3f, .15f);
                foreach (float y in new[] { .72f, .85f }) GUI.DrawTexture(new Rect(0, Screen.height * y, Screen.width, Screen.height * .035f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (ending == 0 && timer > 3 && timer < 3.15f) { GUI.color = new Color(1, .8f, .3f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white; }
        }
    }
}
