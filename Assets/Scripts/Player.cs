using System.Collections.Generic;
using UnityEngine;

/// R-07: movimiento, salto doble, disparo, golpe, granadas, daño y animación.
public class Player : MonoBehaviour, IDamageable
{
    public static Player I;

    public const int VidaMax = 100;
    public int vida = VidaMax;
    public int granadas = 10;
    public float velocidad = 5f;
    public float alturaSalto = 3f;

    public readonly int[] municion = new int[WeaponDef.Todas.Length];
    public int arma; // índice en WeaponDef.Todas

    public Team Team { get { return Team.Player; } }
    public bool Alive { get { return !dead; } }
    public int Facing { get { return facing; } }
    public bool Invulnerable { get { return invuln > 0; } }
    public Vehicle vehicle;
    public bool autopilot, god;

    Rigidbody2D rb; BoxCollider2D col; SpriteRenderer sr; Transform vis;
    int facing = 1; bool grounded, crouch, aimUp, dead; int jumps;
    float fireCd, shootAnim, meleeAnim, hurtAnim, invuln, animT, deadT;
    readonly Dictionary<string, Sprite> spr = new Dictionary<string, Sprite>();
    float jumpV, stepT;
    Collider2D dropThrough; float dropT;

    public static Player Create(Vector2 pos, Transform parent)
    {
        GameObject go = new GameObject("R-07");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Player p = go.AddComponent<Player>();
        return p;
    }

    void Awake()
    {
        I = this;
        Build();
        jumpV = Mathf.Sqrt(2f * 9.81f * rb.gravityScale * alturaSalto);
        municion[0] = -1;
        granadas = Dificultad.Granadas;
    }

    /// Crea o completa los componentes (se puede llamar en el editor para prefabs y escenas).
    public void Build()
    {
        rb = Res.GetOrAdd<Rigidbody2D>(gameObject);
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        col = Res.GetOrAdd<BoxCollider2D>(gameObject);
        col.size = new Vector2(0.7f, 1.4f);
        col.offset = new Vector2(0, 0.72f);
        col.sharedMaterial = Res.NoFriction;
        vis = Res.Child(transform, "Visual");
        sr = Res.GetOrAdd<SpriteRenderer>(vis.gameObject);
        sr.sortingOrder = 10;
        string[] names = { "idle_0", "idle_1", "run_0", "run_1", "run_2", "run_3", "jump", "fall", "shoot", "shoot_up", "crouch", "hurt", "melee" };
        foreach (string n in names) spr[n] = Res.Spr("Sprites/Player/r07_" + n, 160, 0.5f, 0.03f);
        sr.sprite = spr["idle_0"];
    }

    void OnDestroy() { if (I == this) I = null; }

    public void ResetAt(Vector2 pos, bool full)
    {
        transform.position = pos;
        rb.linearVelocity = Vector2.zero;
        vida = VidaMax;
        dead = false; deadT = 0;
        invuln = 2f;
        col.enabled = true; rb.simulated = true;
        vis.localRotation = Quaternion.identity;
        sr.color = Color.white;
        if (full)
        {
            for (int i = 1; i < municion.Length; i++) municion[i] = 0;
            arma = 0;
            granadas = Dificultad.Granadas;
        }
    }

    public WeaponDef ArmaActual { get { return WeaponDef.Todas[arma]; } }

    void Update()
    {
        if (Game.I == null || Game.I.Paused) return;
        float dt = Time.deltaTime;
        if (dead)
        {
            deadT += dt;
            vis.localRotation = Quaternion.Euler(0, 0, -90 * Mathf.Clamp01(deadT * 3) * facing);
            if (deadT > 1.6f) Game.I.PlayerDied();
            return;
        }
        if (vehicle != null) { sr.enabled = false; return; }
        sr.enabled = true;

        fireCd -= dt; shootAnim -= dt; meleeAnim -= dt; hurtAnim -= dt; invuln -= dt; dropT -= dt;
        if (dropT <= 0 && dropThrough != null) { Physics2D.IgnoreCollision(col, dropThrough, false); dropThrough = null; }

        bool controls = Game.I.InputEnabled;
        float h = controls ? Keys.Horizontal() : 0;
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.F1)) { autopilot = !autopilot; Game.I.Toast(autopilot ? "PILOTO AUTOMÁTICO (F1)" : "Piloto automático apagado"); }
        if (Input.GetKeyDown(KeyCode.F3)) { god = !god; Game.I.Toast(god ? "INVENCIBLE (F3)" : "Invencibilidad apagada"); }
        if (autopilot && controls)
        {
            h = 1;
            Boss bs = Boss.Current;
            if (bs != null && bs.Alive && bs.gameObject.activeInHierarchy)
            {
                float d = bs.transform.position.x - transform.position.x;
                h = Mathf.Abs(d) < 4.5f ? -Mathf.Sign(d) : Mathf.Abs(d) > 7f ? Mathf.Sign(d) : 0;
                facing = d > 0 ? 1 : -1;
                if (Mathf.Abs(d) < 4.5f && grounded && Random.value < 0.05f) { rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpV); jumps = 1; grounded = false; }
            }
            if (fireCd <= 0) Shoot();
            bool wall = SolidAt((Vector2)transform.position + new Vector2(0.75f, 0.5f), new Vector2(0.4f, 0.6f));
            bool pit = !SolidAt((Vector2)transform.position + new Vector2(1.4f, -1.0f), new Vector2(0.3f, 2.4f));
            if ((wall || pit) && (grounded || (jumps < 2 && rb.linearVelocity.y < 0)))
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumps == 0 ? jumpV : jumpV * 0.85f);
                jumps++; grounded = false;
            }
        }
#endif
        crouch = controls && Keys.Down() && grounded;
        aimUp = controls && Keys.Up();
        if (h != 0 && !(autopilot && Boss.Current != null && Boss.Current.gameObject.activeInHierarchy)) facing = h > 0 ? 1 : -1;

        bool wasGrounded = grounded;
        float fallV = rb.linearVelocity.y;
        CheckGround();
        if (grounded && !wasGrounded && fallV < -5f) Sfx.Play("aterrizar", Mathf.Clamp01(-fallV / 18f) + 0.3f);
        if (grounded && Mathf.Abs(h) > 0.1f && !crouch)
        {
            stepT -= Time.deltaTime;
            if (stepT <= 0) { Sfx.Play("paso", 0.35f, 0.15f); stepT = 0.27f; }
        }
        float speed = crouch ? 0 : velocidad;
        rb.linearVelocity = new Vector2(h * speed, rb.linearVelocity.y);

        if (controls && Keys.Jump())
        {
            if (crouch && grounded) TryDropThrough();
            else if (grounded || jumps < 2)
            {
                if (!grounded && jumps == 0) jumps = 1;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumps == 0 ? jumpV : jumpV * 0.85f);
                Sfx.Play(jumps == 0 ? "salto" : "doble_salto", 0.7f);
                jumps++;
                grounded = false;
            }
        }
        if (!Keys.JumpHeld() && !autopilot && rb.linearVelocity.y > 2f) rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y - 15f * dt);

        if (controls && Keys.Swap()) NextWeapon();
        if (controls && Keys.Fire() && fireCd <= 0) Shoot();
        if (controls && Keys.Melee() && meleeAnim <= -0.1f) Melee();
        if (controls && Keys.Grenade() && granadas > 0) ThrowGrenade();

        if (transform.position.y < -8f) { if (god) { transform.position = Game.I.checkpoint + Vector2.up; rb.linearVelocity = Vector2.zero; } else Kill(); }
        Animate(dt, h);
    }

    static bool SolidAt(Vector2 c, Vector2 size)
    {
        foreach (Collider2D k in Physics2D.OverlapBoxAll(c, size, 0))
        {
            Solid so = k.GetComponent<Solid>();
            if (so != null && !so.oneWay) return true;
        }
        return false;
    }

    void CheckGround()
    {
        Vector2 p = (Vector2)transform.position + new Vector2(0, 0.02f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(p, new Vector2(0.6f, 0.12f), 0);
        bool g = false;
        foreach (Collider2D c in hits)
        {
            if (c == col || c.isTrigger || c == dropThrough) continue;
            if (c.GetComponent<Solid>() != null && rb.linearVelocity.y <= 0.1f) { g = true; break; }
        }
        grounded = g;
        if (grounded) jumps = 0;
    }

    void TryDropThrough()
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll((Vector2)transform.position, new Vector2(0.6f, 0.2f), 0);
        foreach (Collider2D c in hits)
        {
            Solid s = c.GetComponent<Solid>();
            if (s != null && s.oneWay)
            {
                dropThrough = c; dropT = 0.35f;
                Physics2D.IgnoreCollision(col, c, true);
                grounded = false;
                return;
            }
        }
    }

    public Vector2 Muzzle()
    {
        if (aimUp) return (Vector2)transform.position + new Vector2(0.34f * facing, 1.3f);
        if (crouch) return (Vector2)transform.position + new Vector2(0.72f * facing, 0.4f);
        return (Vector2)transform.position + new Vector2(0.72f * facing, 0.6f);
    }

    void Shoot()
    {
        WeaponDef w = ArmaActual;
        fireCd = w.cadencia;
        shootAnim = 0.15f;
        Vector2 dir = aimUp ? Vector2.up : new Vector2(facing, 0);
        Vector2 m = Muzzle();
        for (int i = 0; i < w.perdigones; i++)
        {
            float spread = w.perdigones > 1 ? Mathf.Lerp(-w.dispersion, w.dispersion, i / (float)(w.perdigones - 1)) : Random.Range(-w.dispersion, w.dispersion);
            Vector2 d = Quaternion.Euler(0, 0, spread) * dir;
            Projectile p = Projectile.Spawn(w.sprite, m, d * w.velocidad, Team.Player, w.dano);
            p.life = w.vida; p.pierce = w.atraviesa; p.homing = w.persigue; p.explode = w.explota;
            if (w.explota) p.blastRadius = 1.8f;
        }
        GameObject f = Fx.Sprite("Sprites/FX/fogonazo", new Vector3(m.x, m.y, -0.1f), 160, 16);
        f.transform.rotation = Quaternion.Euler(0, 0, aimUp ? 90 : facing > 0 ? 0 : 180);
        Destroy(f, 0.05f);
        Sfx.Play(w.sonido, w.id == "metralleta" ? 0.45f : 0.6f, 0.07f, 0.04f);
        if (w.municion != -1)
        {
            municion[arma]--;
            if (municion[arma] <= 0) { municion[arma] = 0; arma = 0; Game.I.Toast("Sin munición: cañón base"); Sfx.Play("sin_municion", 0.9f, 0f); }
        }
    }

    public void NextWeapon()
    {
        for (int k = 1; k <= municion.Length; k++)
        {
            int i = (arma + k) % municion.Length;
            if (i == 0 || municion[i] > 0) { if (i != arma) Sfx.Play("cambio_arma", 0.8f); else Sfx.Play("sin_municion", 0.6f, 0f); arma = i; return; }
        }
    }

    public void GiveWeapon(int idx)
    {
        WeaponDef w = WeaponDef.Todas[idx];
        municion[idx] += w.municion;
        arma = idx;
        Sfx.Play("arma", 0.9f, 0f);
        Game.I.Toast("¡" + w.nombre + "!");
    }

    void Melee()
    {
        meleeAnim = 0.25f;
        Sfx.Play("golpe", 0.8f);
        Vector2 c = (Vector2)transform.position + new Vector2(0.8f * facing, 0.8f);
        foreach (Collider2D h in Physics2D.OverlapBoxAll(c, new Vector2(1.1f, 1.2f), 0))
        {
            IDamageable d = h.GetComponentInParent<IDamageable>();
            if (d != null && d.Team == Team.Enemy && d.Alive) { d.Damage(25, transform.position); Fx.Spark(h.transform.position + Vector3.up * 0.5f); break; }
            Cage cage = h.GetComponent<Cage>();
            if (cage != null) cage.Open();
        }
    }

    void ThrowGrenade()
    {
        granadas--;
        Projectile p = Projectile.Spawn("Sprites/Proyectiles/granada", (Vector2)transform.position + new Vector2(0.4f * facing, 1.1f), new Vector2(7f * facing + rb.linearVelocity.x * 0.4f, 8f), Team.Player, 50);
        p.gravity = 20f; p.explode = true; p.blastRadius = 2f; p.life = 3f; p.rotateToVel = false;
        Sfx.Play("granada", 0.8f);
    }

    public void Heal(int v) { vida = Mathf.Min(VidaMax, vida + v); }

    public void Damage(int amount, Vector2 from)
    {
        if (dead || invuln > 0 || god || Game.I == null || !Game.I.InputEnabled) return;
        if (vehicle != null) { vehicle.Damage(amount, from); return; }
        int dmg = Mathf.Max(1, Mathf.RoundToInt(amount * Dificultad.DanoEnemigo));
        vida -= dmg;
        Game.I.stats.danoRecibido = true;
        hurtAnim = 0.3f; invuln = 1.0f;
        Sfx.Play("dano", 0.9f);
        Game.I.Shake(0.15f);
        rb.linearVelocity = new Vector2(Mathf.Sign(transform.position.x - from.x) * 4f, 5f);
        if (vida <= 0) Kill();
    }

    public void Kill()
    {
        if (dead) return;
        vida = 0;
        dead = true;
        if (vehicle != null) vehicle.Eject();
        Fx.Explosion(transform.position + Vector3.up * 0.7f, 0.8f, false);
        Sfx.Play("muerte", 1f, 0f);
        rb.linearVelocity = Vector2.zero;
        sr.sprite = spr["hurt"];
        sr.enabled = true;
        col.enabled = false; rb.simulated = false;
    }

    void Animate(float dt, float h)
    {
        animT += dt;
        string f;
        if (hurtAnim > 0) f = "hurt";
        else if (meleeAnim > 0) f = "melee";
        else if (!grounded) f = aimUp ? "shoot_up" : rb.linearVelocity.y > 0 ? "jump" : "fall";
        else if (crouch) f = "crouch";
        else if (aimUp) f = "shoot_up";
        else if (Mathf.Abs(h) > 0.1f) f = "run_" + ((int)(animT * 10) % 4);
        else if (shootAnim > 0) f = "shoot";
        else f = "idle_" + ((int)(animT * 2) % 2);
        sr.sprite = spr[f];
        vis.localScale = new Vector3(facing, 1, 1);
        sr.color = invuln > 0 && ((int)(Time.time * 15) % 2 == 0) ? new Color(1, 1, 1, 0.45f) : Color.white;
    }

    public void MountVisual(bool mounted)
    {
        sr.enabled = !mounted;
        col.enabled = !mounted;
        rb.simulated = !mounted;
    }
}
