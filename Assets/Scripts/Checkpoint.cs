using System.Collections.Generic;
using UnityEngine;

/// Punto de control: guarda la posición de reaparición.
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Posición relativa en el nivel (0.25, 0.5, 0.75). Fácil usa los 3, Normal solo 0.5, Difícil ninguno.")]
    public float fraccion = 0.5f;
    bool taken;

    void Awake()
    {
        bool ok = false;
        foreach (float f in Dificultad.Checkpoints) if (Mathf.Abs(f - fraccion) < 0.01f) ok = true;
        if (!ok) gameObject.SetActive(false);
    }
    public static Checkpoint Create(Vector2 pos, Transform parent)
    {
        GameObject go = new GameObject("PuntoDeControl");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Checkpoint c = go.AddComponent<Checkpoint>();
        c.Build();
        return c;
    }

    public void Build()
    {
        SpriteRenderer sr = Res.GetOrAdd<SpriteRenderer>(gameObject);
        sr.sprite = Res.Spr("Sprites/Items/punto_control", 120, 0.25f, 0.03f);
        sr.sortingOrder = 6;
        sr.color = new Color(0.6f, 0.6f, 0.7f);
    }

    void Update()
    {
        if (taken || Player.I == null || Game.I == null) return;
        if (Player.I.transform.position.x > transform.position.x)
        {
            taken = true;
            GetComponent<SpriteRenderer>().color = Color.white;
            Game.I.checkpoint = new Vector2(transform.position.x + 0.5f, transform.position.y + 0.5f);
            Fx.Floater(transform.position + Vector3.up * 2f, "PUNTO DE CONTROL", UIKit.Cian);
            Sfx.Play("checkpoint", 0.9f, 0f);
        }
    }
}
