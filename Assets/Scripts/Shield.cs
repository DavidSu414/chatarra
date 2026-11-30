using System.Collections.Generic;
using UnityEngine;

/// Escudo frontal (bloquea balas que vienen de frente).
public class Shield : MonoBehaviour
{
    public Enemy owner;
    public bool Blocks(Vector2 bulletVel)
    {
        if (owner == null || !owner.Alive) return false;
        return Mathf.Sign(bulletVel.x) == -owner.Facing;
    }
}
