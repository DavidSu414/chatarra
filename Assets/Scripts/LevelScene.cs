using System.Collections.Generic;
using UnityEngine;

/// Datos de un nivel ya construido (vive en la raíz de cada escena NivelN).
/// Mueve, borra o agrega objetos en la escena: el juego usa lo que esté guardado.
/// Mueve, borra o agrega objetos en la escena: el juego usa lo que esté guardado.
public class LevelScene : MonoBehaviour
{
    [Tooltip("Número de nivel (1 a 5).")]
    public int num = 1;
    public float length, arenaX0, arenaX1, endX;
    [Tooltip("Donde aparece R-07 al empezar.")]
    public Vector2 start = new Vector2(2f, 0.5f);
    public int prisioneros = 3;
    public GameObject arenaWalls;
    public Boss boss;
    public Player player;
    public GameObject skyObj;

    public LevelDef Def { get { return LevelDef.Todos[Mathf.Clamp(num, 1, 5) - 1]; } }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(start, 0.4f);
        Gizmos.color = new Color(1f, 0.3f, 0.4f);
        Gizmos.DrawWireCube(new Vector3((arenaX0 + arenaX1) / 2f, 5f, 0), new Vector3(arenaX1 - arenaX0, 10f, 0.1f));
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(endX, -2, 0), new Vector3(endX, 12, 0));
    }
}
