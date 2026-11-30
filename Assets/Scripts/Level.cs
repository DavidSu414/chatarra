using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;




/// Generador del escenario 2.5D. Lo usa el editor para crear las escenas y el juego como respaldo.
public static class Level
{
    // Fábricas: en el editor se sustituyen por instancias de prefabs.
    public static Func<EnemyKind, Vector2, Transform, Enemy> EnemyFactory = Enemy.Create;
    public static Func<Vector2, Transform, Cage> CageFactory = Cage.Create;
    public static Func<Pickup.Kind, Vector3, Transform, Pickup> PickupFactory = Pickup.Create;
    public static Func<Vector2, Transform, Checkpoint> CheckpointFactory = Checkpoint.Create;
    public static Func<Vector2, Transform, Vehicle> VehicleFactory = Vehicle.Create;
    public static Func<Vector2, Transform, Player> PlayerFactory = Player.Create;
    public static Func<LevelDef, float, float, float, Transform, Boss> BossFactory = Boss.Create;

    const float GroundDepthFront = -1f, GroundDepthBack = 4f;
    public const float Fov = 40f;

    class Ctx
    {
        public LevelDef def; public LevelScene ls; public Transform root;
        public Transform fondos, escenario, enemigos, objetos, rescates, control, jefe;
    }

    /// Construye el nivel completo bajo root y devuelve sus datos.
    public static LevelScene Generate(LevelDef def, Transform root)
    {
        Random.State old = Random.state;
        Random.InitState(1000 + def.num * 77);
        Ctx c = new Ctx { def = def, root = root };
        c.ls = Res.GetOrAdd<LevelScene>(root.gameObject);
        c.ls.num = def.num;
        c.fondos = Res.Child(root, "Fondos");
        c.escenario = Res.Child(root, "Escenario");
        c.enemigos = Res.Child(root, "Enemigos");
        c.objetos = Res.Child(root, "Objetos");
        c.rescates = Res.Child(root, "Rescates");
        c.control = Res.Child(root, "PuntosDeControl");
        c.jefe = Res.Child(root, "Jefe");
        LevelScene ls = c.ls;
        ls.length = 150f + def.num * 15f;
        float length = ls.length;

        Backgrounds(c);

        // --- recorrido
        float x = -6f;
        Block(c, x, 18f, 0f); // zona segura de inicio
        x = 18f;
        List<Vector2> groundSpots = new List<Vector2>();
        List<Vector2> highSpots = new List<Vector2>();
        while (x < length)
        {
            float r = Random.value;
            if (r < 0.22f && x > 25f)
            {
                float gap = Random.Range(2.4f, 3.4f);
                x += gap;
                float len = Random.Range(9f, 14f);
                Block(c, x, x + len, 0f);
                groundSpots.Add(new Vector2(x + len * 0.6f, 0f));
                x += len;
            }
            else if (r < 0.42f)
            {
                float len = Random.Range(7f, 11f);
                Block(c, x, x + 3f, 0f);
                Block(c, x + 3f, x + 3f + len, 1.0f);
                Block(c, x + 3f + len, x + 6f + len, 0f);
                groundSpots.Add(new Vector2(x + 3f + len * 0.5f, 1.0f));
                x += 6f + len;
            }
            else
            {
                float len = Random.Range(12f, 18f);
                Block(c, x, x + len, 0f);
                groundSpots.Add(new Vector2(x + len * 0.35f, 0f));
                groundSpots.Add(new Vector2(x + len * 0.8f, 0f));
                if (Random.value < 0.75f)
                {
                    float px = x + len * 0.5f;
                    float py = Random.Range(2.6f, 3.4f);
                    Platform(c, px, py);
                    highSpots.Add(new Vector2(px, py));
                    if (Random.value < 0.5f) { Platform(c, px + 5f, py + 1.6f); highSpots.Add(new Vector2(px + 5f, py + 1.6f)); }
                }
                x += len;
            }
        }

        // --- arena del jefe
        ls.arenaX0 = x + 3f;
        ls.arenaX1 = ls.arenaX0 + 17f;
        ls.endX = ls.arenaX1 + 1f;
        Block(c, x, ls.endX + 10f, 0f);
        Wall(c.escenario, -0.6f, false);
        Wall(c.escenario, ls.endX, false);
        Transform aw = Res.Child(c.escenario, "MurosArena");
        Wall(aw, ls.arenaX0 - 0.3f, true);
        aw.gameObject.SetActive(false);
        ls.arenaWalls = aw.gameObject;

        // --- enemigos
        int count = 12 + def.num * 3;
        for (int i = 0; i < count; i++)
        {
            Vector2 s = groundSpots[(i * 7 + 3) % groundSpots.Count];
            s.x += Random.Range(-2f, 2f);
            if (s.x < 16f) s.x += 16f;
            EnemyKind k = def.enemigos[Random.Range(0, def.enemigos.Length)];
            EnemyDef d = EnemyDef.Get(k);
            float y = d.vuela ? s.y + Random.Range(3.5f, 5f) : s.y + 0.4f;
            if (!d.vuela && highSpots.Count > 0 && Random.value < 0.25f && k != EnemyKind.Torreta)
            {
                Vector2 h = highSpots[Random.Range(0, highSpots.Count)];
                EnemyFactory(k, new Vector2(h.x, h.y + 0.4f), c.enemigos);
                continue;
            }
            EnemyFactory(k, new Vector2(s.x, y), c.enemigos);
        }

        // --- prisioneros, objetos y puntos de control
        ls.prisioneros = 0;
        foreach (float f in new[] { 0.22f, 0.52f, 0.8f })
        {
            Vector2 s = Nearest(groundSpots, length * f);
            CageFactory(new Vector2(s.x + 1.2f, s.y), c.rescates);
            ls.prisioneros++;
        }
        for (float f = 0.12f; f < 1f; f += 0.22f)
        {
            Vector2 s = Nearest(groundSpots, length * f);
            PickupFactory(Pickup.Kind.Bateria, new Vector3(s.x - 1.5f, s.y + 0.6f, 0), c.objetos);
        }
        Vector2 caja = Nearest(groundSpots, 30f);
        PickupFactory(Pickup.Kind.Caja, new Vector3(caja.x, caja.y + 0.6f, 0), c.objetos);
        if (highSpots.Count > 0)
        {
            Vector2 h = highSpots[highSpots.Count / 2];
            PickupFactory(Pickup.Kind.Nucleo, new Vector3(h.x, h.y + 0.8f, 0), c.objetos);
            Vector2 h2 = highSpots[0];
            PickupFactory(Pickup.Kind.Granadas, new Vector3(h2.x, h2.y + 0.8f, 0), c.objetos);
        }
        // Los 3 puntos de control se colocan siempre; cada uno se activa según la dificultad.
        foreach (float f in new[] { 0.25f, 0.5f, 0.75f })
        {
            Vector2 s = Nearest(groundSpots, length * f);
            Checkpoint cp = CheckpointFactory(new Vector2(s.x - 3f, s.y), c.control);
            cp.fraccion = f;
        }
        if (def.vehiculo) VehicleFactory(new Vector2(9f, 0.2f), c.objetos);

        // cartel de inicio
        Transform sign = Res.Child(c.escenario, "CartelInicio");
        sign.position = new Vector3(1f, 0, 0.5f);
        SpriteRenderer ssr = Res.GetOrAdd<SpriteRenderer>(sign.gameObject);
        ssr.sprite = Res.Spr("Sprites/Items/punto_control", 120, 0.25f, 0.03f);
        ssr.sortingOrder = 4;

        // jugador y jefe
        ls.player = PlayerFactory(ls.start, Res.Child(root, "Jugador"));
        ls.boss = BossFactory(def, ls.arenaX0, ls.arenaX1, 0f, c.jefe);
        ls.boss.gameObject.SetActive(false);

        Random.state = old;
        return ls;
    }

    static Vector2 Nearest(List<Vector2> pts, float x)
    {
        Vector2 best = pts[0];
        foreach (Vector2 p in pts) if (Mathf.Abs(p.x - x) < Mathf.Abs(best.x - x)) best = p;
        return best;
    }

    // ------------------------------------------------------------------ geometría
    static void Block(Ctx c, float x0, float x1, float top)
    {
        GameObject go = new GameObject("Suelo_" + Mathf.RoundToInt(x0));
        go.transform.SetParent(c.escenario, false);
        go.AddComponent<Solid>();
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.offset = new Vector2((x0 + x1) / 2, top - 5f);
        bc.size = new Vector2(x1 - x0, 10f);
        string tex = "Backgrounds/" + c.def.tema + "_suelo";
        Quad(go.transform, "Frente", tex, new Color(0.82f, 0.82f, 0.9f), -5,
            new Vector3(x0, top - 10, GroundDepthFront), new Vector3(x1, top - 10, GroundDepthFront), new Vector3(x1, top, GroundDepthFront), new Vector3(x0, top, GroundDepthFront),
            new Vector2(x0 / 2f, -9f), new Vector2(x1 / 2f, -9f), new Vector2(x1 / 2f, 1f), new Vector2(x0 / 2f, 1f));
        Quad(go.transform, "Superficie", tex, Color.white, -6,
            new Vector3(x0, top, GroundDepthFront), new Vector3(x1, top, GroundDepthFront), new Vector3(x1, top, GroundDepthBack), new Vector3(x0, top, GroundDepthBack),
            new Vector2(x0 / 2f, 0.86f), new Vector2(x1 / 2f, 0.86f), new Vector2(x1 / 2f, 0.99f), new Vector2(x0 / 2f, 0.99f));
        Quad(go.transform, "LadoIzq", tex, new Color(0.55f, 0.55f, 0.65f), -7,
            new Vector3(x0, top - 10, GroundDepthBack), new Vector3(x0, top - 10, GroundDepthFront), new Vector3(x0, top, GroundDepthFront), new Vector3(x0, top, GroundDepthBack),
            new Vector2(0, -9), new Vector2(2.5f, -9), new Vector2(2.5f, 1), new Vector2(0, 1));
        Quad(go.transform, "LadoDer", tex, new Color(0.55f, 0.55f, 0.65f), -7,
            new Vector3(x1, top - 10, GroundDepthFront), new Vector3(x1, top - 10, GroundDepthBack), new Vector3(x1, top, GroundDepthBack), new Vector3(x1, top, GroundDepthFront),
            new Vector2(0, -9), new Vector2(2.5f, -9), new Vector2(2.5f, 1), new Vector2(0, 1));
    }

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    static void Quad(Transform parent, string name, string tex, Color tint, int order, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Mesh m = new Mesh();
        m.name = parent.name + "_" + name;
        m.vertices = new[] { a, b, c, d };
        m.uv = new[] { ua, ub, uc, ud };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // doble cara
        m.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        string key = tex + tint;
        Material mat;
        if (!mats.TryGetValue(key, out mat) || mat == null) { mat = Res.TexMat(tex, tint); mat.name = name + "_" + tex; mats[key] = mat; }
        mr.sharedMaterial = mat;
        mr.sortingOrder = order;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    public static void ClearMaterialCache() { mats.Clear(); }

    static void Platform(Ctx c, float cx, float y)
    {
        GameObject go = new GameObject("Plataforma");
        go.transform.SetParent(c.escenario, false);
        go.transform.position = new Vector3(cx, y, -0.4f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Res.Spr("Backgrounds/" + c.def.tema + "_plataforma", 64, 0.5f, 0.95f);
        sr.sortingOrder = 2;
        Solid s = go.AddComponent<Solid>();
        s.oneWay = true;
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(3.9f, 0.3f);
        bc.offset = new Vector2(0, -0.15f);
        bc.usedByEffector = true;
        PlatformEffector2D pe = go.AddComponent<PlatformEffector2D>();
        pe.useOneWay = true;
        pe.surfaceArc = 160f;
        Quad(go.transform, "Superficie", "Backgrounds/" + c.def.tema + "_suelo", Color.white, 1,
            new Vector3(-2f, 0, -0.2f), new Vector3(2f, 0, -0.2f), new Vector3(2f, 0, 1.4f), new Vector3(-2f, 0, 1.4f),
            new Vector2(0, 0.86f), new Vector2(2, 0.86f), new Vector2(2, 0.99f), new Vector2(0, 0.99f));
    }

    static void Wall(Transform parent, float x, bool visible)
    {
        GameObject go = new GameObject(visible ? "BarreraArena" : "Limite");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, 0, 0);
        go.AddComponent<Solid>();
        BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(0.6f, 40f);
        bc.offset = new Vector2(0, 15f);
        if (visible)
        {
            GameObject v = new GameObject("Laser");
            v.transform.SetParent(go.transform, false);
            v.transform.position = new Vector3(x, 4f, -0.3f);
            v.transform.localScale = new Vector3(1.25f, 55f, 1f);
            SpriteRenderer sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = Res.Spr("UI/blanco", 100);
            sr.sortingOrder = 12;
            sr.color = new Color(1f, 0.2f, 0.3f, 0.55f);
        }
    }

    // ------------------------------------------------------------------ fondos en profundidad (parallax real por perspectiva)
    static void Backgrounds(Ctx c)
    {
        string t = "Backgrounds/" + c.def.tema;
        // cielo: en el juego se pega a la cámara; en la escena queda como vista previa.
        GameObject sky = new GameObject("Cielo");
        sky.transform.SetParent(c.fondos, false);
        sky.transform.position = new Vector3(10f, 3f, 137f);
        SpriteRenderer ssr = sky.AddComponent<SpriteRenderer>();
        ssr.sprite = Res.Spr(t + "_cielo", 1f);
        ssr.sortingOrder = -100;
        float visH = 2f * 150f * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
        float sc = visH * 1.15f / 512f;
        sky.transform.localScale = new Vector3(sc * 1.25f, sc, 1);
        c.ls.skyObj = sky;

        Layer(c, t + "_lejos", 75f, 90f, -16f, -90);
        Layer(c, t + "_medio", 32f, 46f, -7.5f, -80);
        Layer(c, t + "_cerca", 12f, 26f, -3.5f, -70);
    }

    static void Layer(Ctx c, string tex, float z, float width, float bottom, int order)
    {
        Transform parent = Res.Child(c.fondos, "Capa_Z" + z);
        Sprite s = Res.Spr(tex, 1024f / width, 0.5f, 0f);
        float total = c.ls.length + 60f;
        int i = 0;
        for (float x = -60f; x < total + width; x += width - 0.05f)
        {
            GameObject go = new GameObject("Tramo_" + (i++));
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, bottom, z);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
        }
    }
}
