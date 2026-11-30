using System.Collections;
using UnityEngine;

/// Jefe final de cada nivel con patrones de ataque propios.
public class Boss : MonoBehaviour, IDamageable
{
    public static Boss Current;

    [Tooltip("Qué jefe es: define sprite, vida y ataques.")]
    public BossKind kind;
    [Tooltip("Límites de la arena (se cierran al empezar la pelea).")]
    public float arenaX0, arenaX1, groundY;
    [System.NonSerialized] public string nombre;
    [System.NonSerialized] public int hp, hpMax;
    public Team Team { get { return Team.Enemy; } }
    public bool Alive { get { return hp > 0; } }
    public int Fase { get { return kind != BossKind.Nexus ? 1 : hp > hpMax * 0.66f ? 1 : hp > hpMax * 0.33f ? 2 : 3; } }
    [System.NonSerialized] public bool invulnerable;

    SpriteRenderer sr; Transform vis; BoxCollider2D col; Sprite[] frames;
    float t, flash, contactCd; int facing = -1; bool dying; int lastFase = 1;

    static LevelDef DefOf(BossKind k)
    {
        foreach (LevelDef l in LevelDef.Todos) if (l.jefe == k) return l;
        return LevelDef.Todos[0];
    }

    public static Boss Create(LevelDef lv, float x0, float x1, float gy, Transform parent)
    {
        GameObject go = new GameObject("Jefe_" + lv.jefe);
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        Boss b = go.AddComponent<Boss>();
        b.kind = lv.jefe;
        b.Place(x0, x1, gy);
        if (!Application.isPlaying) b.Build();
        return b; // queda desactivado hasta que empieza la pelea
    }

    /// Coloca al jefe en su posición inicial dentro de la arena.
    public void Place(float x0, float x1, float gy)
    {
        arenaX0 = x0; arenaX1 = x1; groundY = gy;
        bool flying = kind == BossKind.Halcon;
        transform.position = new Vector3(arenaX1 - 3.5f, flying ? groundY + 5.5f : groundY, 0.6f);
    }

    void Awake()
    {
        Build();
        Current = this;
    }

    /// Crea o completa visual y colisión (también se usa en el editor).
    public void Build()
    {
        LevelDef lv = DefOf(kind);
        nombre = lv.jefeNombre; hp = hpMax = lv.jefeHp;
        gameObject.name = "Jefe_" + kind;
        string s = kind.ToString().ToLower();
        vis = Res.Child(transform, "Visual");
        sr = Res.GetOrAdd<SpriteRenderer>(vis.gameObject);
        sr.sortingOrder = 7;
        bool flying = kind == BossKind.Halcon;
        float scale = kind == BossKind.Nexus ? 1.45f : 1.15f;
        frames = new[] { Res.Spr("Sprites/Jefes/" + s + "_0", 100, 0.5f, flying ? 0.5f : 0.04f), Res.Spr("Sprites/Jefes/" + s + "_1", 100, 0.5f, flying ? 0.5f : 0.04f) };
        sr.sprite = frames[0];
        vis.localScale = Vector3.one * scale;
        Rigidbody2D rb = Res.GetOrAdd<Rigidbody2D>(gameObject);
        rb.bodyType = RigidbodyType2D.Kinematic;
        col = Res.GetOrAdd<BoxCollider2D>(gameObject);
        col.isTrigger = true;
        Vector2 size = new Vector2(3.2f, 2.6f) * scale;
        if (kind == BossKind.Serpiente) size = new Vector2(2.2f, 3.2f) * scale;
        if (kind == BossKind.Halcon) size = new Vector2(3.8f, 1.2f) * scale;
        if (kind == BossKind.Nexus) size = new Vector2(3.4f, 3.6f) * scale;
        col.size = size;
        col.offset = flying ? Vector2.zero : new Vector2(0, size.y / 2);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.4f, 0.8f);
        Gizmos.DrawWireCube(new Vector3((arenaX0 + arenaX1) / 2f, groundY + 5f, 0), new Vector3(arenaX1 - arenaX0, 10f, 0.1f));
    }

    public void Begin() { StartCoroutine(Brain()); }

    void OnDestroy() { if (Current == this) Current = null; }

    void Update()
    {
        if (Game.I == null || Game.I.Paused) return;
        t += Time.deltaTime; flash -= Time.deltaTime; contactCd -= Time.deltaTime;
        sr.sprite = frames[(int)(t * 5) % 2];
        Color c = flash > 0 ? new Color(1, 0.55f, 0.55f) : Color.white;
        if (invulnerable) c.a = 0.35f;
        if (kind == BossKind.Nexus && Fase == 3) c = Color.Lerp(c, new Color(1, 0.8f, 1), Mathf.PingPong(t * 3, 0.6f));
        sr.color = c;
        Player p = Player.I;
        if (p != null && Alive && !invulnerable)
        {
            facing = p.transform.position.x < transform.position.x ? -1 : 1;
            vis.localScale = new Vector3(-facing * Mathf.Abs(vis.localScale.x), vis.localScale.y, 1);
            if (contactCd <= 0)
            {
                Bounds b = col.bounds; b.Expand(new Vector3(0, 0, 10));
                Vector3 pc = p.transform.position + Vector3.up * 0.7f;
                if (b.Contains(new Vector3(pc.x, pc.y, b.center.z))) { p.Damage(20, transform.position); contactCd = 1f; }
            }
        }
        if (Fase != lastFase)
        {
            lastFase = Fase;
            Game.I.Toast("¡NEXUS FASE " + Fase + "!");
            Sfx.Play("fase", 1f, 0f);
            Sfx.Play("rugido", 0.8f, 0f);
            Fx.Explosion(transform.position + Vector3.up * 3, 1.5f);
        }
    }

    public void Damage(int amount, Vector2 from)
    {
        if (!Alive || invulnerable || dying) return;
        hp -= amount;
        flash = 0.08f;
        if (hp <= 0) { hp = 0; StopAllCoroutines(); StartCoroutine(Die()); }
    }

    IEnumerator Die()
    {
        dying = true;
        for (int i = 0; i < 10; i++)
        {
            Fx.Explosion(transform.position + new Vector3(Random.Range(-2f, 2f), Random.Range(0.5f, 3.5f), -0.5f), Random.Range(0.8f, 1.6f));
            yield return new WaitForSeconds(0.18f);
        }
        Fx.Explosion(transform.position + Vector3.up * 2, 3f);
        Game.I.BossKilled(transform.position + Vector3.up * 3);
        Destroy(gameObject);
    }

    // ---------------------------------------------------------------- utilidades
    Vector2 P { get { return Player.I != null ? (Vector2)Player.I.transform.position : (Vector2)transform.position; } }
    float Mid { get { return (arenaX0 + arenaX1) / 2; } }

    IEnumerator MoveTo(Vector2 target, float speed)
    {
        while (Vector2.Distance(transform.position, target) > 0.05f)
        {
            Vector3 n = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
            transform.position = new Vector3(n.x, n.y, transform.position.z);
            yield return null;
        }
    }

    IEnumerator Warn(float time)
    {
        Sfx.Play("alerta", 0.3f, 0f, 1.5f);
        float e = 0;
        Vector3 basePos = vis.localPosition;
        while (e < time)
        {
            e += Time.deltaTime;
            vis.localPosition = basePos + (Vector3)Random.insideUnitCircle * 0.08f;
            yield return null;
        }
        vis.localPosition = basePos;
    }

    Projectile Shot(string spr, Vector2 pos, Vector2 vel, int dmg)
    {
        Projectile p = Projectile.Spawn(spr, pos, vel, Team.Enemy, dmg);
        p.life = 4f;
        if (spr.Contains("bala")) Sfx.Play("enemigo_disparo", 0.4f, 0.12f, 0.06f);
        return p;
    }

    void Wave(float y, int dir)
    {
        Projectile w = Shot("Sprites/Proyectiles/onda", new Vector2(transform.position.x + dir * 1.5f, y + 0.2f), new Vector2(dir * 7f, 0), 15);
        w.rotateToVel = false; w.pierce = true; w.hitsGround = false; w.life = 3f;
        w.transform.localScale = new Vector3(1.4f, 1.4f, 1);
    }

    void Debris(float x)
    {
        Projectile d = Shot("Sprites/Proyectiles/chatarra", new Vector2(x, groundY + 10f), Vector2.down * 2f, 15);
        d.gravity = 10f; d.rotateToVel = false; d.transform.localScale = Vector3.one * 1.6f; d.life = 4f;
    }

    void Aimed(string spr, Vector2 from, float speed, int dmg, float spreadDeg = 0)
    {
        Vector2 dir = (P + Vector2.up * 0.7f - from).normalized;
        dir = Quaternion.Euler(0, 0, spreadDeg) * dir;
        Shot(spr, from, dir * speed, dmg);
    }

    // ---------------------------------------------------------------- cerebros
    IEnumerator Brain()
    {
        yield return new WaitForSeconds(1.2f);
        while (Alive)
        {
            switch (kind)
            {
                case BossKind.Compactador: yield return Compactador(); break;
                case BossKind.Arana: yield return Arana(); break;
                case BossKind.Serpiente: yield return Serpiente(); break;
                case BossKind.Halcon: yield return Halcon(); break;
                case BossKind.Nexus: yield return Nexus(); break;
            }
            yield return null;
        }
    }

    IEnumerator Compactador()
    {
        // 1. Embestida
        yield return Warn(0.7f);
        float edge = transform.position.x > Mid ? arenaX0 + 3f : arenaX1 - 3f;
        Sfx.Play("motor_arranque", 1f, 0.05f);
        yield return MoveTo(new Vector2(edge, groundY), 11f);
        Game.I.Shake(0.3f);
        yield return new WaitForSeconds(0.6f);
        // 2. Lanza chatarra en arco
        for (int i = 0; i < 3; i++)
        {
            float dx = P.x - transform.position.x;
            Projectile c = Shot("Sprites/Proyectiles/chatarra", (Vector2)transform.position + new Vector2(0, 3.2f), new Vector2(dx / 1.2f + Random.Range(-1f, 1f), 9f), 12);
            c.gravity = 14f; c.rotateToVel = false; c.transform.localScale = Vector3.one * 1.5f;
            yield return new WaitForSeconds(0.45f);
        }
        // 3. Prensa: salta y crea ondas
        yield return MoveTo((Vector2)transform.position + Vector2.up * 3f, 9f);
        yield return new WaitForSeconds(0.25f);
        yield return MoveTo(new Vector2(transform.position.x, groundY), 18f);
        Game.I.Shake(0.4f); Sfx.Play("pisoton", 1f); Sfx.Play("onda", 0.7f);
        Wave(groundY, -1); Wave(groundY, 1);
        yield return new WaitForSeconds(1.2f);
    }

    IEnumerator Arana()
    {
        float x = Random.Range(arenaX0 + 3, arenaX1 - 3);
        yield return MoveTo(new Vector2(x, groundY), 4f);
        // gancho que barre la zona alta
        yield return Warn(0.5f);
        int dir = P.x < transform.position.x ? -1 : 1;
        Projectile h = Shot("Sprites/Proyectiles/chatarra", (Vector2)transform.position + new Vector2(dir * 2.5f, 3.4f), new Vector2(dir * 9f, 0), 15);
        h.transform.localScale = Vector3.one * 2f; h.rotateToVel = false; h.hitsGround = false;
        Projectile h2 = Shot("Sprites/Proyectiles/chatarra", (Vector2)transform.position + new Vector2(dir * 2.5f, 1.0f), new Vector2(dir * 7f, 0), 15);
        h2.transform.localScale = Vector3.one * 1.6f; h2.rotateToVel = false; h2.hitsGround = false;
        yield return new WaitForSeconds(1.2f);
        // pisotones: escombros
        for (int i = 0; i < 3; i++)
        {
            Game.I.Shake(0.25f); Sfx.Play("pisoton", 0.9f);
            Debris(P.x + Random.Range(-1.5f, 1.5f));
            Debris(Random.Range(arenaX0 + 1, arenaX1 - 1));
            yield return new WaitForSeconds(0.6f);
        }
        // invoca soldados
        int alive = 0;
        foreach (Enemy e in Enemy.All) if (e != null && e.Alive) alive++;
        if (alive < 2)
        {
            Enemy.Create(EnemyKind.Soldado, new Vector2(arenaX0 + 1.5f, groundY + 1f), transform.parent);
            Enemy.Create(EnemyKind.Soldado, new Vector2(arenaX1 - 1.5f, groundY + 1f), transform.parent);
        }
        for (int i = 0; i < 4; i++) { Aimed("Sprites/Proyectiles/bala_enemiga", (Vector2)transform.position + Vector2.up * 2.2f, 8f, 10, (i - 1.5f) * 10); yield return new WaitForSeconds(0.2f); }
        yield return new WaitForSeconds(1f);
    }

    IEnumerator Serpiente()
    {
        // se entierra
        invulnerable = true;
        Sfx.Play("excavar", 0.9f);
        yield return MoveTo(new Vector2(transform.position.x, groundY - 4.5f), 8f);
        float x = Mathf.Clamp(P.x, arenaX0 + 1.5f, arenaX1 - 1.5f);
        transform.position = new Vector3(x, groundY - 4.5f, transform.position.z);
        // aviso con polvo
        for (int i = 0; i < 6; i++)
        {
            GameObject d = Fx.Sprite("Sprites/FX/humo", new Vector3(x + Random.Range(-1f, 1f), groundY + 0.2f, -0.3f), 80, 25);
            Destroy(d, 0.4f);
            yield return new WaitForSeconds(0.13f);
        }
        invulnerable = false;
        Sfx.Play("explosion", 0.7f); Sfx.Play("rugido", 0.5f, 0.1f); Game.I.Shake(0.3f);
        yield return MoveTo(new Vector2(x, groundY), 16f);
        yield return new WaitForSeconds(0.4f);
        // escupe ácido en abanico
        for (int r = 0; r < 2; r++)
        {
            for (int i = -2; i <= 2; i++)
            {
                Vector2 from = (Vector2)transform.position + new Vector2(facing * 1.2f, 3.3f);
                Projectile a = Shot("Sprites/Proyectiles/acido", from, new Vector2(facing * (4f + i * 1.3f), 6f + i * 0.5f), 12);
                a.gravity = 12f; a.rotateToVel = false; a.transform.localScale = Vector3.one * 1.4f;
            }
            yield return new WaitForSeconds(0.8f);
        }
        // embestida con el taladro
        yield return Warn(0.4f);
        float target = facing > 0 ? arenaX1 - 1.5f : arenaX0 + 1.5f;
        yield return MoveTo(new Vector2(target, groundY), 10f);
        yield return new WaitForSeconds(0.8f);
    }

    IEnumerator Halcon()
    {
        float high = groundY + 5.5f;
        // pasada de ametralladora
        int dir = transform.position.x > Mid ? -1 : 1;
        float endX = dir < 0 ? arenaX0 - 3f : arenaX1 + 3f;
        Sfx.Play("avion", 1f, 0.05f);
        float shotT = 0;
        while ((dir < 0 && transform.position.x > endX) || (dir > 0 && transform.position.x < endX))
        {
            transform.position += new Vector3(dir * 8f * Time.deltaTime, 0, 0);
            transform.position = new Vector3(transform.position.x, high - 2f + Mathf.Sin(t * 3) * 0.4f, transform.position.z);
            shotT -= Time.deltaTime;
            if (shotT <= 0) { shotT = 0.18f; Shot("Sprites/Proyectiles/bala_enemiga", (Vector2)transform.position + Vector2.down * 0.6f, new Vector2(dir * 3f, -8f), 10); }
            yield return null;
        }
        yield return new WaitForSeconds(0.5f);
        transform.position = new Vector3(dir < 0 ? arenaX0 + 2 : arenaX1 - 2, high, transform.position.z);
        // lluvia de misiles
        yield return Warn(0.6f);
        for (int i = 0; i < 4; i++)
        {
            Projectile m = Shot("Sprites/Proyectiles/cohete", (Vector2)transform.position, new Vector2(Random.Range(-3f, 3f), 5f), 15);
            m.homing = true; m.explode = true; m.blastRadius = 1.3f; m.life = 3.5f;
            Sfx.Play("cohete", 0.6f);
            yield return new WaitForSeconds(0.35f);
        }
        yield return MoveTo(new Vector2(Mid, high), 5f);
        // bombardeo en picada
        for (int i = 0; i < 5; i++)
        {
            Projectile b = Shot("Sprites/Proyectiles/bomba", (Vector2)transform.position + Vector2.down * 0.5f, new Vector2(Random.Range(-3f, 3f), -2f), 15);
            b.gravity = 10f; b.explode = true; b.blastRadius = 1.4f; b.rotateToVel = false;
            Sfx.Play("bomba", 0.4f, 0.1f, 0.25f);
            yield return new WaitForSeconds(0.3f);
        }
        yield return new WaitForSeconds(1f);
    }

    IEnumerator Nexus()
    {
        int f = Fase;
        float speed = f == 3 ? 1.5f : 1f;
        // F1+: puños y ondas
        yield return Warn(0.5f / speed);
        Game.I.Shake(0.35f); Sfx.Play("pisoton", 1f); Sfx.Play("onda", 0.7f);
        Wave(groundY, -1);
        if (f >= 2) Wave(groundY, 1);
        for (int i = -2; i <= 2; i++) Aimed("Sprites/Proyectiles/bala_enemiga", (Vector2)transform.position + Vector2.up * 3.6f, 7f * speed, 10, i * 12);
        yield return new WaitForSeconds(1.2f / speed);
        if (f >= 2)
        {
            // rayo del núcleo a la altura del jugador (hay que saltarlo)
            Game.I.Toast("¡RAYO DEL NÚCLEO! SALTA");
            Sfx.Play("rayo", 1f, 0f);
            yield return Warn(0.9f);
            Vector2 core = (Vector2)transform.position + new Vector2(0, 2.6f);
            float y = groundY + 0.7f;
            GameObject beam = Fx.Sprite("Sprites/Proyectiles/rayo", new Vector3((arenaX0 + core.x) / 2f, y, -0.2f), 100, 30, transform.parent);
            float len = Mathf.Abs(core.x - arenaX0) + 2;
            beam.transform.localScale = new Vector3(len / 1.28f, 1.6f, 1);
            float e = 0;
            while (e < 0.8f)
            {
                e += Time.deltaTime;
                Player p = Player.I;
                if (p != null && p.transform.position.y < y + 0.4f && p.transform.position.x < core.x) p.Damage(25, core);
                yield return null;
            }
            Destroy(beam);
            int copias = 0;
            foreach (Enemy en in Enemy.All) if (en != null && en.Alive) copias++;
            if (copias < 2) Enemy.Create(EnemyKind.Copia, new Vector2(arenaX0 + 2f, groundY + 1f), transform.parent);
            yield return new WaitForSeconds(0.8f / speed);
        }
        if (f == 3)
        {
            for (int i = 0; i < 6; i++) { Debris(Random.Range(arenaX0 + 1, arenaX1 - 1)); yield return new WaitForSeconds(0.25f); }
        }
        yield return new WaitForSeconds(0.6f / speed);
    }
}
