using System.Collections.Generic;
using UnityEngine;

/// Enemigo genérico con comportamiento según su tipo.
public class Enemy : MonoBehaviour, IDamageable
{
    public static readonly List<Enemy> All = new List<Enemy>();

    [Tooltip("Tipo de enemigo: define sprite, vida y comportamiento.")]
    public EnemyKind kind;
    [System.NonSerialized] public EnemyDef def;
    [System.NonSerialized] public int hp;
    public Team Team { get { return Team.Enemy; } }
    public bool Alive { get { return hp > 0; } }
    public int Facing { get { return facing; } }

    Rigidbody2D rb; Collider2D col; SpriteRenderer sr; Transform vis;
    Sprite[] frames; int facing = -1; float t, cd, state, flash, contactCd;
    Vector2 home; bool active, hidden;
    int burst; float burstT;

    public static Enemy Create(EnemyKind k, Vector2 pos, Transform parent)
    {
        GameObject go = new GameObject("Enemigo_" + k);
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Enemy e = go.AddComponent<Enemy>();
        e.kind = k;
        if (Application.isPlaying) go.SetActive(true);
        else { e.Build(); go.SetActive(true); }
        return e;
    }

    void Awake()
    {
        Build();
        hp = def.hp;
        home = transform.position;
        cd = Random.Range(0.5f, 1.5f);
        All.Add(this);
    }

    /// Crea o completa visual, física y escudo según el tipo (también se usa en el editor).
    public void Build()
    {
        EnemyDef d = def = EnemyDef.Get(kind);
        gameObject.name = "Enemigo_" + kind;
        vis = Res.Child(transform, "Visual");
        vis.localScale = Vector3.one * d.escala;
        sr = Res.GetOrAdd<SpriteRenderer>(vis.gameObject);
        sr.sortingOrder = 8;
        float py = d.vuela ? 0.5f : 0.05f;
        frames = new Sprite[2];
        if (d.kind == EnemyKind.Copia)
        {
            frames[0] = Res.Spr("Sprites/Player/copia_run_0", 160, 0.5f, 0.03f);
            frames[1] = Res.Spr("Sprites/Player/copia_run_2", 160, 0.5f, 0.03f);
        }
        else
        {
            frames[0] = Res.Spr("Sprites/Enemigos/" + d.sprite + "_0", 160, 0.5f, py);
            frames[1] = Res.Spr("Sprites/Enemigos/" + d.sprite + "_1", 160, 0.5f, py);
        }
        sr.sprite = frames[0];

        rb = Res.GetOrAdd<Rigidbody2D>(gameObject);
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D bc = Res.GetOrAdd<BoxCollider2D>(gameObject);
        float w = 0.9f * d.escala, h = 1.2f * d.escala;
        if (d.kind == EnemyKind.Rata || d.kind == EnemyKind.Insecto) { w = 1.1f * d.escala; h = 0.7f * d.escala; }
        bc.size = new Vector2(w, h);
        bc.offset = d.vuela ? Vector2.zero : new Vector2(0, h / 2 + 0.03f);
        bc.sharedMaterial = Res.NoFriction;
        col = bc;
        if (d.vuela || d.kind == EnemyKind.Torreta)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            bc.isTrigger = true;
        }
        else { rb.bodyType = RigidbodyType2D.Dynamic; rb.gravityScale = 3f; bc.isTrigger = false; }

        if (d.kind == EnemyKind.Escudo)
        {
            Transform st = Res.Child(transform, "Escudo");
            BoxCollider2D sc = Res.GetOrAdd<BoxCollider2D>(st.gameObject);
            sc.isTrigger = true;
            sc.size = new Vector2(0.3f, 1.3f);
            sc.offset = new Vector2(-0.55f, 0.7f);
            Res.GetOrAdd<Shield>(st.gameObject).owner = this;
        }
    }

    void Start()
    {
        if (Player.I != null)
        {
            foreach (Collider2D pc in Player.I.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(pc, col, true);
        }
        foreach (Vehicle v in Vehicle.All)
            if (v != null) foreach (Collider2D vc in v.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(vc, col, true);
    }

    void OnDestroy() { All.Remove(this); }

    void Update()
    {
        if (Game.I == null || Game.I.Paused || !Alive) return;
        Player p = Player.I;
        if (p == null) return;
        float dt = Time.deltaTime;
        t += dt; cd -= dt; flash -= dt; contactCd -= dt;
        float camX = Game.I.CamX;
        if (!active)
        {
            if (Mathf.Abs(transform.position.x - camX) < 11.5f) active = true;
            else return;
        }
        if (transform.position.y < -9) { Destroy(gameObject); return; }

        Vector2 pos = transform.position;
        Vector2 pp = (Vector2)p.transform.position + Vector2.up * 0.7f;
        float dx = pp.x - pos.x;
        float dist = Mathf.Abs(dx);
        if (def.kind != EnemyKind.Bombardero) facing = dx > 0 ? 1 : -1;

        switch (def.kind)
        {
            case EnemyKind.Rata:
                rb.linearVelocity = new Vector2(facing * 3.2f, rb.linearVelocity.y);
                if (dist < 3f && cd <= 0 && Grounded()) { rb.linearVelocity = new Vector2(rb.linearVelocity.x, 7f); cd = 1.5f; Sfx.Play("rata", 0.6f, 0.2f); }
                break;
            case EnemyKind.Dron:
                {
                    Vector2 target = new Vector2(pp.x + Mathf.Sin(t * 0.8f) * 3f, Mathf.Max(home.y, pp.y + 3.2f) + Mathf.Sin(t * 2f) * 0.4f);
                    transform.position = Vector2.MoveTowards(pos, target, 2.5f * dt);
                    if (cd <= 0 && dist < 2.5f) { Drop("Sprites/Proyectiles/chatarra", 10); cd = 1.8f; Sfx.Play("dron", 0.6f, 0.1f); }
                }
                break;
            case EnemyKind.Soldado:
                if (dist < 9f && Mathf.Abs(pp.y - pos.y) < 3f)
                {
                    rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                    if (cd <= 0) { burst = 3; burstT = 0; cd = 2.4f; }
                }
                else
                {
                    float dir = Mathf.Sign(Mathf.Sin(t * 0.6f));
                    facing = (int)dir;
                    rb.linearVelocity = new Vector2(dir * 1.5f, rb.linearVelocity.y);
                }
                Burst(dt, new Vector2(facing, 0), 10);
                break;
            case EnemyKind.Torreta:
                if (dist < 11f && cd <= 0) { Shoot(AimAt(pp), 10, 1f, new Vector2(0.95f, 0.55f)); cd = 1.5f; }
                break;
            case EnemyKind.Insecto:
                hidden = dist > 6f;
                vis.localPosition = Vector3.Lerp(vis.localPosition, hidden ? new Vector3(0, -0.6f, 0) : Vector3.zero, dt * 6);
                if (!hidden && cd <= 0)
                {
                    Projectile a = Shoot(new Vector2(facing * 5f, 6f), 10, 1f, new Vector2(0.5f * facing, 0.5f), "Sprites/Proyectiles/acido");
                    a.gravity = 14f; a.rotateToVel = false;
                    cd = 1.8f;
                    Sfx.Play("acido", 0.6f, 0.15f);
                }
                break;
            case EnemyKind.Lanzallamas:
                if (dist > 2.6f) rb.linearVelocity = new Vector2(facing * 1.6f, rb.linearVelocity.y);
                else
                {
                    rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                    if (cd <= 0) { burst = 12; burstT = 0; cd = 2.6f; Sfx.Play("flama", 0.7f, 0.1f); }
                }
                if (burst > 0)
                {
                    burstT -= dt;
                    if (burstT <= 0)
                    {
                        burst--; burstT = 0.08f;
                        Projectile f = Shoot(new Vector2(facing * 7f, Random.Range(-0.6f, 0.6f)), 6, 1f, new Vector2(0.9f * facing, 0.55f), "Sprites/Proyectiles/flama");
                        f.life = 0.4f; f.pierce = true; f.rotateToVel = false; f.hitsGround = false;
                    }
                }
                break;
            case EnemyKind.Bombardero:
                {
                    float dir = facing;
                    transform.position = new Vector2(pos.x + dir * 3.2f * dt, Mathf.Max(home.y, pp.y + 5.5f) + Mathf.Sin(t * 3) * 0.2f);
                    if (pos.x < camX - 13f) facing = 1;
                    if (pos.x > camX + 13f) facing = -1;
                    if (cd <= 0 && dist < 4f)
                    {
                        Projectile b = Drop("Sprites/Proyectiles/bomba", 15);
                        b.explode = true; b.blastRadius = 1.4f;
                        cd = 0.9f;
                        Sfx.Play("bomba", 0.45f, 0.1f, 0.3f);
                    }
                }
                break;
            case EnemyKind.Escudo:
                rb.linearVelocity = new Vector2(dist > 1.5f ? facing * 1.2f : 0, rb.linearVelocity.y);
                if (cd <= 0 && dist < 8f) { Shoot(new Vector2(facing * 8f, 0), 12, 1f, new Vector2(0.6f * facing, 0.8f)); cd = 2.8f; }
                break;
            case EnemyKind.Elite:
                if (state > 0)
                {
                    state -= dt;
                    rb.linearVelocity = new Vector2(facing * 9f, rb.linearVelocity.y);
                    if (dist < 1.2f && contactCd <= 0) { p.Damage(20, pos); contactCd = 0.8f; }
                }
                else if (dist < 7f && cd <= 0) { state = 0.35f; cd = 1.5f; Sfx.Play("espada", 0.7f, 0.1f); }
                else rb.linearVelocity = new Vector2(dist > 3 ? facing * 2f : 0, rb.linearVelocity.y);
                if (pp.y > pos.y + 2f && Grounded() && Random.value < 0.01f) rb.linearVelocity = new Vector2(rb.linearVelocity.x, 11f);
                break;
            case EnemyKind.Copia:
                rb.linearVelocity = new Vector2(dist > 4.5f ? facing * 4f : dist < 3f ? -facing * 3f : 0, rb.linearVelocity.y);
                if (Grounded() && Random.value < 0.006f) rb.linearVelocity = new Vector2(rb.linearVelocity.x, 12f);
                if (cd <= 0 && dist < 10f) { burst = 3; burstT = 0; cd = 1.6f; }
                Burst(dt, new Vector2(facing, 0), 10, "Sprites/Proyectiles/bala_enemiga");
                break;
        }

        // daño por contacto
        if (contactCd <= 0 && def.kind != EnemyKind.Torreta && !(def.kind == EnemyKind.Insecto && hidden))
        {
            Bounds b = col.bounds;
            b.Expand(new Vector3(0.1f, 0.1f, 10));
            Vector3 c = p.transform.position + Vector3.up * 0.7f;
            if (b.Contains(new Vector3(c.x, c.y, b.center.z)) || b.Contains(new Vector3(p.transform.position.x, p.transform.position.y + 0.2f, b.center.z)))
            {
                p.Damage(10, pos);
                contactCd = 1f;
            }
        }

        // animación
        int f2 = (int)(t * 6) % 2;
        sr.sprite = frames[f2];
        float sx = def.miraDerecha ? facing : -facing;
        vis.localScale = new Vector3(sx * def.escala, def.escala, 1);
        sr.color = flash > 0 ? new Color(1f, 0.55f, 0.55f) : Color.white;
    }

    bool Grounded()
    {
        foreach (Collider2D c in Physics2D.OverlapBoxAll((Vector2)transform.position, new Vector2(0.6f, 0.15f), 0))
            if (c.GetComponent<Solid>() != null) return true;
        return false;
    }

    Vector2 AimAt(Vector2 target)
    {
        Vector2 d = (target - (Vector2)transform.position - Vector2.up * 0.55f).normalized;
        return d * 8f;
    }

    void Burst(float dt, Vector2 dir, int dmg, string sprite = "Sprites/Proyectiles/bala_enemiga")
    {
        if (burst <= 0) return;
        burstT -= dt;
        if (burstT > 0) return;
        burst--; burstT = 0.15f;
        Shoot(dir.normalized * 9f, dmg, 1f, new Vector2(0.8f * facing, 0.75f), sprite);
    }

    Projectile Shoot(Vector2 vel, int dmg, float speedMul, Vector2 offset, string sprite = "Sprites/Proyectiles/bala_enemiga")
    {
        Projectile p = Projectile.Spawn(sprite, (Vector2)transform.position + new Vector2(Mathf.Abs(offset.x) * facing, offset.y), vel * speedMul, Team.Enemy, dmg);
        p.life = 2.5f;
        if (!sprite.Contains("flama") && !sprite.Contains("acido")) Sfx.Play("enemigo_disparo", 0.4f, 0.12f, 0.05f);
        return p;
    }

    Projectile Drop(string sprite, int dmg)
    {
        Projectile p = Projectile.Spawn(sprite, (Vector2)transform.position + Vector2.down * 0.4f, new Vector2(0, -1f), Team.Enemy, dmg);
        p.gravity = 12f; p.rotateToVel = false; p.life = 3f;
        return p;
    }

    public void Damage(int amount, Vector2 from)
    {
        if (!Alive) return;
        if (def.kind == EnemyKind.Insecto && hidden) return;
        hp -= amount;
        flash = 0.1f;
        if (hp <= 0) Die();
        else Sfx.Play("enemigo_dano", 0.5f, 0.2f, 0.05f);
    }

    /// Elimina al enemigo sin dar puntos (limpieza al iniciar o terminar la pelea con el jefe).
    public void Vanish()
    {
        if (!Alive) return;
        hp = 0;
        Fx.Explosion(transform.position + Vector3.up * 0.5f, 0.6f, false);
        Destroy(gameObject);
    }

    void Die()
    {
        Fx.Explosion(transform.position + Vector3.up * 0.5f, def.vuela ? 0.8f : 0.7f, false);
        Sfx.Play("enemigo_muerte", 0.8f, 0.12f, 0.04f);
        if (Game.I != null) Game.I.EnemyKilled(transform.position);
        float r = Random.value;
        if (r < 0.10f) Pickup.Create(Pickup.Kind.Bateria, transform.position + Vector3.up * 0.5f, transform.parent);
        else if (r < 0.15f) Pickup.Create(Pickup.Kind.Granadas, transform.position + Vector3.up * 0.5f, transform.parent);
        Destroy(gameObject);
    }
}
