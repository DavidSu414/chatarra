using System.Collections.Generic;
using UnityEngine;

/// Mecha-Carrito: 200 de blindaje y cañón giratorio.
public class Vehicle : MonoBehaviour, IDamageable
{
    public static readonly List<Vehicle> All = new List<Vehicle>();
    public int armor = 200; public const int ArmorMax = 200;
    public Team Team { get { return Team.Player; } }
    public bool Alive { get { return armor > 0; } }
    public bool Mounted { get { return driver != null; } }

    Rigidbody2D rb; BoxCollider2D col; SpriteRenderer sr; Transform vis, turret;
    Player driver; int facing = 1; float fireCd, mountCd, flash; float bob;

    public static Vehicle Create(Vector2 pos, Transform parent)
    {
        GameObject go = new GameObject("MechaCarrito");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Vehicle v = go.AddComponent<Vehicle>();
        if (!Application.isPlaying) v.Build();
        return v;
    }

    void Awake()
    {
        All.Add(this);
        Build();
    }

    public void Build()
    {
        gameObject.name = "MechaCarrito";
        vis = Res.Child(transform, "Visual");
        sr = Res.GetOrAdd<SpriteRenderer>(vis.gameObject);
        sr.sprite = Res.Spr("Sprites/Vehiculo/carrito", 110, 0.5f, 0.05f);
        sr.sortingOrder = 11;
        rb = Res.GetOrAdd<Rigidbody2D>(gameObject);
        rb.gravityScale = 3; rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        col = Res.GetOrAdd<BoxCollider2D>(gameObject);
        col.size = new Vector2(2.1f, 1.2f);
        col.offset = new Vector2(0, 0.7f);
        col.sharedMaterial = Res.NoFriction;
        Transform tag = Res.Child(transform, "Etiqueta");
        tag.localPosition = new Vector3(0, 2.4f, -0.1f);
        TextMesh tm = Res.GetOrAdd<TextMesh>(tag.gameObject);
        tm.font = Res.Font; tm.text = "F: SUBIR"; tm.fontSize = 40; tm.characterSize = 0.04f;
        tm.anchor = TextAnchor.MiddleCenter; tm.color = UIKit.Cian; tm.fontStyle = FontStyle.Bold;
        MeshRenderer mr = tag.GetComponent<MeshRenderer>();
        mr.sharedMaterial = Res.Font.material; mr.sortingOrder = 30;
    }

    void Start()
    {
        if (Player.I != null)
            foreach (Collider2D pc in Player.I.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(pc, col, true);
        foreach (Enemy e in Enemy.All)
            if (e != null) foreach (Collider2D ec in e.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(ec, col, true);
    }

    void OnDestroy() { All.Remove(this); }

    void Update()
    {
        if (Game.I == null || Game.I.Paused || !Alive) return;
        float dt = Time.deltaTime;
        fireCd -= dt; mountCd -= dt; flash -= dt;
        Player p = Player.I;
        Transform tag = transform.Find("Etiqueta");
        if (driver == null)
        {
            bool near = p != null && p.Alive && p.vehicle == null && Vector2.Distance(p.transform.position, transform.position) < 1.8f;
            if (tag != null) tag.gameObject.SetActive(near);
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            if (near && mountCd <= 0 && Keys.Interact()) Mount(p);
            return;
        }
        if (tag != null) tag.gameObject.SetActive(false);
        float h = Game.I.InputEnabled ? Keys.Horizontal() : 0;
        if (h != 0) facing = h > 0 ? 1 : -1;
        rb.linearVelocity = new Vector2(h * 6f, rb.linearVelocity.y);
        bool grounded = false;
        foreach (Collider2D c in Physics2D.OverlapBoxAll((Vector2)transform.position, new Vector2(1.8f, 0.15f), 0))
            if (c.GetComponent<Solid>() != null) grounded = true;
        if (Game.I.InputEnabled && Keys.Jump() && grounded) { rb.linearVelocity = new Vector2(rb.linearVelocity.x, 11f); Sfx.Play("salto", 0.5f, 0.05f); }
        Sfx.Loop("motor", true, 0.85f + Mathf.Abs(rb.linearVelocity.x) / 6f * 0.45f, 0.5f);
        bool up = Keys.Up();
        if (Game.I.InputEnabled && Keys.Fire() && fireCd <= 0)
        {
            fireCd = 0.28f;
            Vector2 dir = up ? new Vector2(facing * 0.35f, 1f).normalized : new Vector2(facing, 0.05f);
            Vector2 m = (Vector2)transform.position + (up ? new Vector2(0.1f * facing, 2.0f) : new Vector2(1.6f * facing, 1.35f));
            Projectile pr = Projectile.Spawn("Sprites/Proyectiles/bala", m, dir * 20f, Team.Player, 35);
            pr.transform.localScale = Vector3.one * 1.5f;
            Sfx.Play("canon", 0.7f, 0.08f);
        }
        if (Game.I.InputEnabled && Keys.Grenade() && p.granadas > 0)
        {
            p.granadas--;
            Projectile g = Projectile.Spawn("Sprites/Proyectiles/granada", (Vector2)transform.position + new Vector2(0, 2f), new Vector2(7f * facing, 8f), Team.Player, 50);
            g.gravity = 20f; g.explode = true; g.blastRadius = 2f; g.rotateToVel = false;
            Sfx.Play("granada", 0.8f);
        }
        if (Game.I.InputEnabled && Keys.Interact() && mountCd <= 0) { Eject(); return; }
        p.transform.position = transform.position;
        bob += dt * Mathf.Abs(h) * 12;
        vis.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(bob)) * 0.04f, 0);
        vis.localScale = new Vector3(facing, 1, 1);
        sr.color = flash > 0 ? new Color(1, 0.5f, 0.5f) : Color.white;
        if (transform.position.y < -8) { armor = 0; Explode(); }
    }

    void Mount(Player p)
    {
        driver = p; p.vehicle = this; p.MountVisual(true);
        mountCd = 0.4f;
        Sfx.Play("motor_arranque", 0.9f, 0f);
        Game.I.Toast("Mecha-Carrito: F para bajar");
    }

    public void Eject()
    {
        if (driver == null) return;
        Player p = driver;
        driver = null; p.vehicle = null;
        Sfx.Loop("motor", false);
        p.transform.position = transform.position + new Vector3(0, 1.2f, 0);
        p.MountVisual(false);
        mountCd = 0.6f;
    }

    public void Damage(int amount, Vector2 from)
    {
        if (!Alive) return;
        armor -= Mathf.RoundToInt(amount * Dificultad.DanoEnemigo);
        flash = 0.1f;
        Sfx.Play("impacto", 0.7f, 0.1f, 0.05f);
        if (armor <= 0) Explode();
    }

    void Explode()
    {
        armor = 0;
        Eject();
        Fx.Explosion(transform.position + Vector3.up, 1.6f);
        Destroy(gameObject);
    }
}
