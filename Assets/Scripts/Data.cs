using UnityEngine;

public enum EnemyKind { Rata, Dron, Soldado, Torreta, Insecto, Lanzallamas, Bombardero, Escudo, Elite, Copia }
public enum BossKind { Compactador, Arana, Serpiente, Halcon, Nexus }
public enum Team { Player, Enemy }

public class WeaponDef
{
    public string id, nombre, icono, sprite, sonido;
    public int dano, municion; // municion -1 = infinita
    public float cadencia, velocidad, vida;
    public int perdigones = 1; public float dispersion;
    public bool atraviesa, persigue, explota;
    public Color color = Color.white;

    public static readonly WeaponDef[] Todas =
    {
        new WeaponDef { id = "canon", nombre = "Cañón de brazo", icono = "UI/arma_canon", sprite = "Sprites/Proyectiles/bala", sonido = "disparo", dano = 10, municion = -1, cadencia = 0.22f, velocidad = 18, vida = 1.2f },
        new WeaponDef { id = "metralleta", nombre = "Metralleta de tuercas", icono = "UI/arma_metralleta", sprite = "Sprites/Proyectiles/tuerca", sonido = "metralla", dano = 8, municion = 200, cadencia = 0.07f, velocidad = 20, vida = 1.0f, dispersion = 4 },
        new WeaponDef { id = "escopeta", nombre = "Escopeta de vapor", icono = "UI/arma_escopeta", sprite = "Sprites/Proyectiles/perdigon", sonido = "escopeta", dano = 8, municion = 30, cadencia = 0.6f, velocidad = 16, vida = 0.4f, perdigones = 5, dispersion = 22 },
        new WeaponDef { id = "laser", nombre = "Láser", icono = "UI/arma_laser", sprite = "Sprites/Proyectiles/laser", sonido = "laser", dano = 30, municion = 60, cadencia = 0.35f, velocidad = 30, vida = 0.8f, atraviesa = true },
        new WeaponDef { id = "lanzacohetes", nombre = "Lanzacohetes imán", icono = "UI/arma_lanzacohetes", sprite = "Sprites/Proyectiles/cohete", sonido = "cohete", dano = 80, municion = 12, cadencia = 0.9f, velocidad = 11, vida = 2.5f, persigue = true, explota = true },
    };
}

public class EnemyDef
{
    public EnemyKind kind; public string nombre, sprite; public int hp; public bool vuela, miraDerecha; public float escala = 1f;

    public static EnemyDef Get(EnemyKind k)
    {
        switch (k)
        {
            case EnemyKind.Rata: return new EnemyDef { kind = k, nombre = "Rata mecánica", sprite = "rata", hp = 10, miraDerecha = true, escala = 0.85f };
            case EnemyKind.Dron: return new EnemyDef { kind = k, nombre = "Dron recolector", sprite = "dron", hp = 20, vuela = true };
            case EnemyKind.Soldado: return new EnemyDef { kind = k, nombre = "Soldado androide", sprite = "soldado", hp = 30 };
            case EnemyKind.Torreta: return new EnemyDef { kind = k, nombre = "Torreta", sprite = "torreta", hp = 50 };
            case EnemyKind.Insecto: return new EnemyDef { kind = k, nombre = "Insecto robot", sprite = "insecto", hp = 20, escala = 0.9f };
            case EnemyKind.Lanzallamas: return new EnemyDef { kind = k, nombre = "Androide lanzallamas", sprite = "lanzallamas", hp = 50 };
            case EnemyKind.Bombardero: return new EnemyDef { kind = k, nombre = "Dron bombardero", sprite = "bombardero", hp = 40, vuela = true };
            case EnemyKind.Escudo: return new EnemyDef { kind = k, nombre = "Robot con escudo", sprite = "escudo", hp = 70 };
            case EnemyKind.Elite: return new EnemyDef { kind = k, nombre = "Androide élite", sprite = "elite", hp = 90 };
            default: return new EnemyDef { kind = k, nombre = "Copia oscura de R-07", sprite = "copia", hp = 120, miraDerecha = true };
        }
    }
}

public class LevelDef
{
    public int num; public string nombre, tema, descripcion, consejo; public BossKind jefe; public string jefeNombre; public int jefeHp;
    public EnemyKind[] enemigos; public bool vehiculo; public Color acento;

    public static readonly LevelDef[] Todos =
    {
        new LevelDef { num = 1, nombre = "Basurero de chatarra", tema = "nivel1", jefe = BossKind.Compactador, jefeNombre = "Compactador", jefeHp = 500,
            enemigos = new[] { EnemyKind.Rata, EnemyKind.Dron }, acento = UIKit.Hex("#ff9a1f"),
            descripcion = "Montañas de desechos donde NEXUS recicla a los robots caídos. Abre paso hasta la planta de compactación.",
            consejo = "Pulsa salto en el aire para el doble salto y esquivar las garras de los drones." },
        new LevelDef { num = 2, nombre = "Ciudad en ruinas", tema = "nivel2", jefe = BossKind.Arana, jefeNombre = "Araña Grúa", jefeHp = 800,
            enemigos = new[] { EnemyKind.Soldado, EnemyKind.Torreta, EnemyKind.Rata }, vehiculo = true, acento = UIKit.Hex("#39d0ff"),
            descripcion = "Avenidas derrumbadas tomadas por soldados androides y torretas. Usa el Mecha-Carrito.",
            consejo = "Acércate al Mecha-Carrito y pulsa F para subir. Su blindaje te protege." },
        new LevelDef { num = 3, nombre = "Selva tóxica", tema = "nivel3", jefe = BossKind.Serpiente, jefeNombre = "Serpiente Taladro", jefeHp = 1100,
            enemigos = new[] { EnemyKind.Insecto, EnemyKind.Lanzallamas, EnemyKind.Dron }, acento = UIKit.Hex("#a8ff3e"),
            descripcion = "Vegetación mutante, charcos de ácido e insectos que salen del suelo.",
            consejo = "Los insectos se esconden bajo tierra: dispárales cuando asoman." },
        new LevelDef { num = 4, nombre = "Base aérea", tema = "nivel4", jefe = BossKind.Halcon, jefeNombre = "Halcón de Acero", jefeHp = 1500,
            enemigos = new[] { EnemyKind.Bombardero, EnemyKind.Escudo, EnemyKind.Soldado }, vehiculo = true, acento = UIKit.Hex("#ffd23f"),
            descripcion = "Pistas y hangares vigilados por drones bombarderos y robots con escudo.",
            consejo = "Los escudos bloquean disparos de frente: usa granadas (L) o salta por encima." },
        new LevelDef { num = 5, nombre = "Núcleo de NEXUS", tema = "nivel5", jefe = BossKind.Nexus, jefeNombre = "NEXUS", jefeHp = 2500,
            enemigos = new[] { EnemyKind.Elite, EnemyKind.Copia, EnemyKind.Torreta }, acento = UIKit.Hex("#c44bff"),
            descripcion = "El interior de la IA. Androides élite y copias oscuras de R-07 protegen el núcleo.",
            consejo = "NEXUS tiene 3 fases. En la última su núcleo queda expuesto: ¡ataca sin parar!" },
    };
}

public static class Dificultad
{
    public static int nivel = 1; // 0 fácil, 1 normal, 2 difícil
    public static readonly string[] Nombres = { "FÁCIL", "NORMAL", "DIFÍCIL" };
    public static float DanoEnemigo { get { return nivel == 0 ? 0.75f : nivel == 1 ? 1f : 1.5f; } }
    public static int Vidas { get { return nivel == 0 ? 5 : nivel == 1 ? 3 : 2; } }
    public static int Granadas { get { return nivel == 0 ? 15 : nivel == 1 ? 10 : 5; } }
    public static float[] Checkpoints { get { return nivel == 0 ? new[] { 0.25f, 0.5f, 0.75f } : nivel == 1 ? new[] { 0.5f } : new float[0]; } }
}
