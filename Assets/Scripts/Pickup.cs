using System.Collections.Generic;
using UnityEngine;

/// Objetos recogibles: batería, caja de armas, granadas, núcleo dorado.
public class Pickup : MonoBehaviour
{
    public enum Kind { Bateria, Caja, Granadas, Nucleo }
    [Tooltip("Qué objeto es.")]
    public Kind kind;
    Vector3 basePos; float t;

    public static string SpriteOf(Kind k)
    {
        return "Sprites/Items/" + (k == Kind.Bateria ? "bateria" : k == Kind.Caja ? "caja" : k == Kind.Granadas ? "granadas" : "nucleo");
    }

    public static Pickup Create(Kind k, Vector3 pos, Transform parent)
    {
        GameObject go = new GameObject("Objeto_" + k);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Pickup p = go.AddComponent<Pickup>();
        p.kind = k;
        p.Build();
        p.basePos = pos;
        return p;
    }

    public void Build()
    {
        gameObject.name = "Objeto_" + kind;
        SpriteRenderer sr = Res.GetOrAdd<SpriteRenderer>(gameObject);
        sr.sprite = Res.Spr(SpriteOf(kind), 140);
        sr.sortingOrder = 9;
    }

    void Start() { Build(); basePos = transform.position; }

    void Update()
    {
        t += Time.deltaTime;
        transform.position = basePos + Vector3.up * (Mathf.Sin(t * 3f) * 0.12f + 0.1f);
        Player p = Player.I;
        if (p == null || !p.Alive) return;
        Vector2 c = (Vector2)p.transform.position + Vector2.up * 0.7f;
        if (Vector2.Distance(c, transform.position) < 0.9f) Collect(p);
    }

    void Collect(Player p)
    {
        switch (kind)
        {
            case Kind.Bateria: p.Heal(30); Fx.Floater(transform.position, "+30 VIDA", UIKit.Verde); Sfx.Play("vida", 0.9f, 0f); break;
            case Kind.Granadas: p.granadas += 5; Fx.Floater(transform.position, "+5 GRANADAS", UIKit.Verde); Sfx.Play("municion", 0.9f, 0f); break;
            case Kind.Nucleo: Game.I.lives++; Fx.Floater(transform.position, "¡VIDA EXTRA!", UIKit.Amarillo); Sfx.Play("vida_extra", 1f, 0f); break;
            case Kind.Caja: p.GiveWeapon(Random.Range(1, WeaponDef.Todas.Length)); break;
        }
        Sfx.Play("recoger", 0.5f, 0f);
        Destroy(gameObject);
    }
}
