using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IDamageable
{
    Team Team { get; }
    bool Alive { get; }
    void Damage(int amount, Vector2 from);
}




public static class Fx
{
    public static GameObject Sprite(string path, Vector3 pos, float ppu = 160f, int order = 5, Transform parent = null)
    {
        GameObject go = new GameObject(path);
        go.transform.position = pos;
        if (parent != null) go.transform.SetParent(parent, true);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Res.Spr(path, ppu);
        sr.sortingOrder = order;
        return go;
    }

    public static void Explosion(Vector3 pos, float size = 1f, bool sound = true)
    {
        GameObject go = new GameObject("Explosion");
        go.transform.position = pos + new Vector3(0, 0, -0.2f);
        go.transform.localScale = Vector3.one * size;
        go.AddComponent<SpriteRenderer>().sortingOrder = 20;
        go.AddComponent<FrameAnim>().Play("Sprites/FX/explosion_", 6, 18f, true);
        if (sound) Sfx.Play(size >= 1.4f ? "explosion_grande" : "explosion", Mathf.Clamp(size, 0.45f, 1f), 0.1f, 0.05f);
        if (Game.I != null) Game.I.Shake(0.12f * size);
    }

    public static void Spark(Vector3 pos)
    {
        GameObject go = Sprite("Sprites/FX/chispa", pos + new Vector3(0, 0, -0.1f), 160, 21);
        Object.Destroy(go, 0.08f);
    }

    public static void Floater(Vector3 pos, string text, Color c)
    {
        GameObject go = new GameObject("Floater");
        go.transform.position = pos + new Vector3(0, 0, -0.5f);
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.font = Res.Font;
        tm.text = text;
        tm.fontSize = 48;
        tm.characterSize = 0.05f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = c;
        tm.fontStyle = FontStyle.Bold;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = Res.Font.material;
        mr.sortingOrder = 40;
        go.AddComponent<FloatUp>();
    }

    /// Daño en área (granadas, cohetes, bombas).
    public static void Blast(Vector2 pos, float radius, int dmg, Team from)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos, radius);
        HashSet<IDamageable> done = new HashSet<IDamageable>();
        foreach (Collider2D h in hits)
        {
            IDamageable d = h.GetComponentInParent<IDamageable>();
            if (d == null || !d.Alive || d.Team == from || done.Contains(d)) continue;
            done.Add(d);
            d.Damage(dmg, pos);
        }
        Explosion(pos, radius * 0.9f);
    }
}

public class FloatUp : MonoBehaviour
{
    float t;
    void Update()
    {
        t += Time.deltaTime;
        transform.position += Vector3.up * Time.deltaTime * 1.2f;
        if (t > 0.9f) Destroy(gameObject);
    }
}

/// Animación por cuadros a partir de "prefijo_0..n".
public class FrameAnim : MonoBehaviour
{
    Sprite[] frames; float fps; bool destroyAtEnd; float t; SpriteRenderer sr;
    public void Play(string prefix, int count, float fps, bool destroyAtEnd, float ppu = 160f)
    {
        frames = new Sprite[count];
        for (int i = 0; i < count; i++) frames[i] = Res.Spr(prefix + i, ppu);
        this.fps = fps; this.destroyAtEnd = destroyAtEnd;
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = frames[0];
    }
    void Update()
    {
        if (frames == null) return;
        t += Time.deltaTime;
        int f = (int)(t * fps);
        if (f >= frames.Length)
        {
            if (destroyAtEnd) { Destroy(gameObject); return; }
            f %= frames.Length;
        }
        sr.sprite = frames[f];
    }
}

/// Proyectil genérico para jugador y enemigos.
public class Projectile : MonoBehaviour
{
    public Team team; public int dmg; public Vector2 vel; public float life = 2f, gravity;
    public bool pierce, homing, explode; public float blastRadius = 1.6f;
    public bool rotateToVel = true; public bool hitsGround = true;
    readonly HashSet<IDamageable> hitList = new HashSet<IDamageable>();

    public static Projectile Spawn(string sprite, Vector2 pos, Vector2 vel, Team team, int dmg, float ppu = 160f)
    {
        GameObject go = new GameObject("Proyectil");
        go.transform.position = new Vector3(pos.x, pos.y, -0.05f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Res.Spr(sprite, ppu);
        sr.sortingOrder = 15;
        CircleCollider2D c = go.AddComponent<CircleCollider2D>();
        c.isTrigger = true;
        c.radius = Mathf.Max(0.08f, Mathf.Min(sr.sprite.bounds.extents.x, sr.sprite.bounds.extents.y));
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        Projectile p = go.AddComponent<Projectile>();
        p.team = team; p.dmg = dmg; p.vel = vel;
        if (Game.I != null && Game.I.World != null) go.transform.SetParent(Game.I.World, true);
        return p;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (homing)
        {
            Transform target = FindTarget();
            if (target != null)
            {
                Vector2 want = ((Vector2)target.position + Vector2.up * 0.6f - (Vector2)transform.position).normalized * vel.magnitude;
                vel = Vector2.Lerp(vel, want, dt * 3f);
            }
        }
        vel += Vector2.down * gravity * dt;
        transform.position += (Vector3)(vel * dt);
        if (rotateToVel && vel.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
        life -= dt;
        if (life <= 0 || transform.position.y < -12) Finish(false);
    }

    Transform FindTarget()
    {
        Transform best = null; float bd = 14f;
        if (team == Team.Player)
        {
            foreach (Enemy e in Enemy.All)
            {
                if (e == null || !e.Alive) continue;
                float d = Vector2.Distance(e.transform.position, transform.position);
                if (d < bd) { bd = d; best = e.transform; }
            }
            if (Boss.Current != null && Boss.Current.Alive && Boss.Current.gameObject.activeInHierarchy)
            {
                float d = Vector2.Distance(Boss.Current.transform.position, transform.position);
                if (d < bd + 4) best = Boss.Current.transform;
            }
        }
        else if (Player.I != null) best = Player.I.transform;
        return best;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hitsGround)
        {
            Solid s = other.GetComponent<Solid>();
            if (s != null && !s.oneWay) { Finish(true); return; }
        }
        IDamageable d = other.GetComponentInParent<IDamageable>();
        if (d == null || d.Team == team || !d.Alive || hitList.Contains(d)) return;
        Shield sh = other.GetComponent<Shield>();
        if (sh != null && team == Team.Player && sh.Blocks(vel)) { Fx.Spark(transform.position); Sfx.Play("rebote", 0.7f, 0.15f, 0.06f); Destroy(gameObject); return; }
        hitList.Add(d);
        if (explode) { Finish(true); return; }
        d.Damage(dmg, transform.position);
        Fx.Spark(transform.position);
        if (team == Team.Player) Sfx.Play("impacto", 0.5f, 0.2f, 0.05f);
        if (!pierce) Destroy(gameObject);
    }

    void Finish(bool impact)
    {
        if (explode && impact) Fx.Blast(transform.position, blastRadius, dmg, team);
        else if (impact) Fx.Spark(transform.position);
        Destroy(gameObject);
    }
}



