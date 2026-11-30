using System.Collections.Generic;
using UnityEngine;

/// Jaula con robot prisionero. Se abre disparándole o golpeándola.
public class Cage : MonoBehaviour, IDamageable
{
    bool open; int hp = 20; Transform robot; float t;
    public Team Team { get { return Team.Enemy; } }
    public bool Alive { get { return !open; } }

    public static Cage Create(Vector2 pos, Transform parent)
    {
        GameObject go = new GameObject("Jaula");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Cage c = go.AddComponent<Cage>();
        c.Build();
        return c;
    }

    public void Build()
    {
        gameObject.name = "Jaula";
        Transform r = Res.Child(transform, "Robot");
        r.localPosition = new Vector3(0, 0, 0.05f);
        SpriteRenderer rs = Res.GetOrAdd<SpriteRenderer>(r.gameObject);
        rs.sprite = Res.Spr("Sprites/Items/prisionero", 200, 0.5f, 0.03f);
        rs.sortingOrder = 7;
        robot = r;
        Transform bars = Res.Child(transform, "Barrotes");
        bars.localPosition = new Vector3(0, 0.75f, -0.05f);
        SpriteRenderer bs = Res.GetOrAdd<SpriteRenderer>(bars.gameObject);
        bs.sprite = Res.Spr("Sprites/Items/jaula", 130);
        bs.sortingOrder = 9;
        BoxCollider2D bc = Res.GetOrAdd<BoxCollider2D>(gameObject);
        bc.isTrigger = true;
        bc.size = new Vector2(1.4f, 1.5f);
        bc.offset = new Vector2(0, 0.75f);
        Transform tag = Res.Child(transform, "Ayuda");
        tag.localPosition = new Vector3(0, 2.0f, -0.1f);
        TextMesh tm = Res.GetOrAdd<TextMesh>(tag.gameObject);
        tm.font = Res.Font; tm.text = "¡AYUDA!"; tm.fontSize = 40; tm.characterSize = 0.045f;
        tm.anchor = TextAnchor.MiddleCenter; tm.color = UIKit.Amarillo; tm.fontStyle = FontStyle.Bold;
        MeshRenderer mr = tag.GetComponent<MeshRenderer>();
        mr.sharedMaterial = Res.Font.material; mr.sortingOrder = 30;
    }

    void Awake() { robot = transform.Find("Robot"); }

    public void Damage(int amount, Vector2 from)
    {
        if (open) return;
        hp -= amount;
        if (hp <= 0) Open();
    }

    public void Open()
    {
        if (open) return;
        open = true;
        Transform bars = transform.Find("Barrotes");
        if (bars != null) Destroy(bars.gameObject);
        Transform tag = transform.Find("Ayuda");
        if (tag != null) Destroy(tag.gameObject);
        GetComponent<Collider2D>().enabled = false;
        Sfx.Play("jaula", 1f, 0.05f);
        Game.I.Rescued(transform.position + Vector3.up * 1.5f);
        if (Random.value < 0.6f) Pickup.Create(Pickup.Kind.Caja, transform.position + new Vector3(0.9f, 0.5f, 0), transform.parent);
        else Pickup.Create(Pickup.Kind.Granadas, transform.position + new Vector3(0.9f, 0.5f, 0), transform.parent);
    }

    void Update()
    {
        if (!open) return;
        t += Time.deltaTime;
        if (robot == null) return;
        robot.position += new Vector3(-2.5f * Time.deltaTime, 0, 0);
        robot.localPosition = new Vector3(robot.localPosition.x, Mathf.Abs(Mathf.Sin(t * 10)) * 0.08f, robot.localPosition.z);
        if (t > 2.5f) Destroy(gameObject);
    }
}
