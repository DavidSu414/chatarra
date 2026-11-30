using UnityEngine;

/// Arranca el juego automáticamente al pulsar Play en cualquier escena.
public static class Boot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start()
    {
        if (Game.I != null) return;
        GameObject go = new GameObject("Juego");
        go.AddComponent<Game>();
    }
}
