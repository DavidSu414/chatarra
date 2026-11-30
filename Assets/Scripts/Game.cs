using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// Controlador principal: estados del juego, pantallas, HUD y flujo de niveles.
public class Game : MonoBehaviour
{
    public static Game I;

    public enum State { Menu, Dificultad, Niveles, Opciones, Controles, Creditos, Carga, Jugando, Pausa, GameOver, Victoria }
    public State state;

    public class Stats { public int kills, rescued, deaths; public bool boss, danoRecibido; public float time; }
    public Stats stats = new Stats();

    public Transform World;
    public int lives, campaignScore, levelScore;
    public Vector2 checkpoint;
    public bool Paused { get { return state == State.Pausa || ((state == State.Opciones || state == State.Controles) && World != null); } }
    public bool InputEnabled { get { return state == State.Jugando && !cinematic; } }
    public float CamX { get { return cam != null ? cam.transform.position.x : 0; } }

    Camera cam; CamRig rig;
    Canvas ui, hud;
    LevelDef current; LevelScene level; Boss boss; Player player;
    Scene levelScene; bool levelSceneLoaded; AsyncOperation pendingUnload;
    bool bossStarted, cinematic, levelEnding;
    int selLevel = 1;
    bool pauseSoundDone;
    float lowHpT;

    IEnumerator MusicLater(string name, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (state == State.Jugando || state == State.Pausa) Sfx.Music(name, 0.5f);
    }

    // HUD
    Text hudLives, hudHp, hudWeapon, hudAmmo, hudGren, hudScore, hudLevel, hudTime, hudRescue, hudToast, hudBossName, hudBossHp, hudArmor;
    Image hudHpFill, hudWeaponIcon, hudBossFill, hudArmorFill;
    GameObject hudBoss, hudArmorRoot;
    float toastT;

    // ------------------------------------------------------------------ arranque
    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Sfx.Init(this);
        cam = Camera.main;
        if (cam == null)
        {
            GameObject cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            cam = cg.AddComponent<Camera>();
            cg.AddComponent<AudioListener>();
        }
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        cam.orthographic = false;
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 400f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = UIKit.Fondo;
        rig = cam.gameObject.GetComponent<CamRig>();
        if (rig == null) rig = cam.gameObject.AddComponent<CamRig>();
        selLevel = Mathf.Clamp(PlayerPrefs.GetInt("desbloqueado", 1), 1, 5);
        Dificultad.nivel = PlayerPrefs.GetInt("dificultad", 1);
        ShowMenu();
        LevelScene pre = Object.FindAnyObjectByType<LevelScene>();
        if (pre != null) StartCoroutine(PlayPreloaded(pre));
    }


    int Unlocked { get { return Mathf.Clamp(PlayerPrefs.GetInt("desbloqueado", 1), 1, 5); } }

    // ------------------------------------------------------------------ utilidades UI
    Transform NewScreen(bool withBg = true, string tema = "nivel1", float dim = 0.45f)
    {
        if (ui != null) Destroy(ui.gameObject);
        ui = UIKit.MakeCanvas("Pantalla", 10);
        Transform r = ui.transform;
        if (withBg)
        {
            foreach (string layer in new[] { "cielo", "lejos", "medio", "cerca" })
            {
                Image im = UIKit.Img(r, Res.Spr("Backgrounds/" + tema + "_" + layer, 100), Color.white);
                im.preserveAspect = false;
                UIKit.Stretch(im.rectTransform);
                if (layer == "cerca") { im.rectTransform.anchorMax = new Vector2(1, 0.5f); }
            }
            Image d = UIKit.Box(r, new Color(0.05f, 0.03f, 0.12f, dim));
            UIKit.Stretch(d.rectTransform);
        }
        return r;
    }

    Text Title(Transform r, string text, float y, int size = 54)
    {
        Text t = UIKit.Txt(r, text, size, UIKit.Texto, TextAnchor.MiddleCenter, true);
        UIKit.Place(t.rectTransform, 0.5f, 1f, 0, y, 1200, 80);
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = UIKit.Hex("#2a1f5c"); o.effectDistance = new Vector2(3, -3);
        return t;
    }

    void Footer(Transform r, string text)
    {
        Image b = UIKit.Box(r, new Color(0.05f, 0.03f, 0.12f, 0.8f));
        UIKit.Place(b.rectTransform, 0.5f, 0f, 0, 0, 1280, 50, 0.5f, 0f);
        b.rectTransform.anchorMin = new Vector2(0, 0); b.rectTransform.anchorMax = new Vector2(1, 0);
        b.rectTransform.sizeDelta = new Vector2(0, 50);
        Text t = UIKit.Txt(b.transform, text, 18, UIKit.Gris);
        UIKit.Stretch(t.rectTransform);
    }

    MenuList Menu(Transform r)
    {
        return r.gameObject.AddComponent<MenuList>();
    }

    void SetState(State s)
    {
        state = s;
        Time.timeScale = Paused ? 0f : 1f;
    }

    // ------------------------------------------------------------------ pantallas
    public void ShowMenu()
    {
        StopAllCoroutines();
        UnloadLevel();
        SetState(State.Menu);
        Sfx.Duck(false);
        Sfx.Music("menu");
        Transform r = NewScreen(true, "nivel1", 0.25f);
        Image logo = UIKit.Img(r, Res.Spr("UI/logo", 100), Color.white);
        UIKit.Place(logo.rectTransform, 0f, 1f, 40, -20, 760, 211, 0f, 1f);
        Image robot = UIKit.Img(r, Res.Spr("Sprites/Player/r07_idle_0", 100), Color.white);
        UIKit.Place(robot.rectTransform, 0f, 0f, 120, 60, 400, 400, 0f, 0f);
        robot.gameObject.AddComponent<UIBob>();

        RectTransform panel = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.9f), UIKit.Borde, 3);
        UIKit.Place(panel, 1f, 0.5f, -70, 10, 380, 440, 1f, 0.5f);
        MenuList m = Menu(r);
        float y = 165;
        m.Add(panel, "JUGAR", 0.5f, 0.5f, 0, y, 320, 58, ShowDificultad); y -= 66;
        MenuList.Item cont = m.Add(panel, "CONTINUAR", 0.5f, 0.5f, 0, y, 320, 58, () => ShowNiveles()); y -= 66;
        cont.enabled = PlayerPrefs.GetInt("desbloqueado", 1) > 1 || PlayerPrefs.HasKey("mejor_1");
        m.Add(panel, "OPCIONES", 0.5f, 0.5f, 0, y, 320, 58, () => ShowOpciones(State.Menu)); y -= 66;
        m.Add(panel, "CONTROLES", 0.5f, 0.5f, 0, y, 320, 58, () => ShowControles(State.Menu)); y -= 66;
        m.Add(panel, "CRÉDITOS", 0.5f, 0.5f, 0, y, 320, 58, () => ShowCreditos()); y -= 66;
        if (Application.platform != RuntimePlatform.WebGLPlayer) m.Add(panel, "SALIR", 0.5f, 0.5f, 0, y, 320, 58, Quit);
        m.Refresh();
        Footer(r, "¡R-07... el último en resistir!        Flechas: navegar   ·   ENTER seleccionar        v1.0 · Unity 2.5D");
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowDificultad()
    {
        SetState(State.Dificultad);
        Transform r = NewScreen(true, "nivel2", 0.6f);
        Title(r, "SELECCIONA LA DIFICULTAD", -70, 46);
        string[] desc = { "Para aprender el ritmo.", "La experiencia pensada para R-07.", "Solo para chatarra veterana." };
        string[] dano = { "75%", "100%", "150%" };
        string[] vidas = { "5", "3", "2" };
        string[] gran = { "15", "10", "5" };
        string[] ctrl = { "Frecuentes", "Mitad de nivel", "Ninguno" };
        Color[] col = { UIKit.Verde, UIKit.Amarillo, UIKit.Hex("#ff4d5e") };
        MenuList m = Menu(r);
        m.horizontal = true;
        Image[] frames = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            float x = (i - 1) * 370;
            RectTransform card = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.94f), UIKit.Hex("#3a2f7a"), 3);
            UIKit.Place(card, 0.5f, 0.5f, x, 10, 330, 400);
            frames[i] = card.GetComponent<Image>();
            Image star = UIKit.Img(card, Res.Spr("UI/estrella", 100), col[i]);
            UIKit.Place(star.rectTransform, 0.5f, 1f, 0, -60, 70, 70);
            Text n = UIKit.Txt(card, Dificultad.Nombres[i], 34, col[i], TextAnchor.MiddleCenter, true);
            UIKit.Place(n.rectTransform, 0.5f, 1f, 0, -125, 300, 44);
            Text d = UIKit.Txt(card, desc[i], 18, UIKit.Gris);
            UIKit.Place(d.rectTransform, 0.5f, 1f, 0, -165, 300, 30);
            Text s = UIKit.Txt(card, "Daño enemigo: " + dano[i] + "\nVidas iniciales: " + vidas[i] + "\nGranadas: " + gran[i] + "\nPuntos de control: " + ctrl[i], 19, UIKit.Texto, TextAnchor.UpperLeft);
            UIKit.Place(s.rectTransform, 0.5f, 1f, 0, -200, 270, 140, 0.5f, 1f);
            s.lineSpacing = 1.3f;
            m.Add(card, "ELEGIR", 0.5f, 0f, 0, 40, 220, 50, () => { Dificultad.nivel = idx; PlayerPrefs.SetInt("dificultad", idx); ShowNiveles(); }, 20);
        }
        m.onChange = i => { for (int k = 0; k < 3; k++) frames[k].color = k == i ? UIKit.Amarillo : UIKit.Hex("#3a2f7a"); };
        m.index = Dificultad.nivel; m.Refresh(); m.onChange(m.index);
        m.onBack = ShowMenu;
        Footer(r, "Flechas: elegir   ·   ENTER confirmar   ·   ESC volver");
    }

    public void ShowNiveles()
    {
        SetState(State.Niveles);
        Transform r = NewScreen(false);
        Image bg = UIKit.Box(r, UIKit.Hex("#120d2a")); UIKit.Stretch(bg.rectTransform);
        Title(r, "MAPA DE OPERACIONES", -50, 42);
        Text info = UIKit.Txt(r, "Dificultad: " + Dificultad.Nombres[Dificultad.nivel] + "     Puntos totales: " + PlayerPrefs.GetInt("total", 0).ToString("000000"), 18, UIKit.Amarillo);
        UIKit.Place(info.rectTransform, 0.5f, 1f, 0, -100, 900, 30);
        MenuList m = Menu(r);
        m.horizontal = true;
        int unlocked = Unlocked;
        Image[] borders = new Image[5];
        RectTransform detail = UIKit.Frame(r, new Color(0.11f, 0.1f, 0.27f, 0.96f), UIKit.Amarillo, 3);
        UIKit.Place(detail, 0.5f, 0f, 0, 30, 1180, 170, 0.5f, 0f);
        Text dTitle = UIKit.Txt(detail, "", 30, UIKit.Texto, TextAnchor.UpperLeft, true);
        UIKit.Place(dTitle.rectTransform, 0f, 1f, 28, -16, 760, 40, 0f, 1f);
        Text dText = UIKit.Txt(detail, "", 18, UIKit.Gris, TextAnchor.UpperLeft);
        UIKit.Place(dText.rectTransform, 0f, 1f, 28, -60, 760, 100, 0f, 1f);
        Text dSide = UIKit.Txt(detail, "", 18, UIKit.Texto, TextAnchor.UpperLeft);
        UIKit.Place(dSide.rectTransform, 1f, 1f, -28, -18, 340, 140, 1f, 1f);
        for (int i = 0; i < 5; i++)
        {
            LevelDef lv = LevelDef.Todos[i];
            bool locked = lv.num > unlocked;
            float x = (i - 2) * 236;
            float y = i % 2 == 0 ? 90 : 10;
            RectTransform card = UIKit.Frame(r, UIKit.Panel, locked ? UIKit.Hex("#4b3f9a") : lv.acento, 3);
            UIKit.Place(card, 0.5f, 0.5f, x, y, 216, 250);
            borders[i] = card.GetComponent<Image>();
            RectTransform thumb = UIKit.Node(card.GetChild(0), "Mini");
            UIKit.Place(thumb, 0.5f, 1f, 0, 0, 210, 118, 0.5f, 1f);
            thumb.gameObject.AddComponent<RectMask2D>();
            foreach (string layer in new[] { "cielo", "lejos", "medio" })
            {
                Image im = UIKit.Img(thumb, Res.Spr("Backgrounds/" + lv.tema + "_" + layer, 100), locked ? new Color(0.35f, 0.35f, 0.45f) : Color.white);
                im.preserveAspect = false; UIKit.Stretch(im.rectTransform);
            }
            if (locked)
            {
                Image lk = UIKit.Img(thumb, Res.Spr("UI/candado", 100), Color.white);
                UIKit.Place(lk.rectTransform, 0.5f, 0.5f, 0, 0, 50, 50);
            }
            Text num = UIKit.Txt(card, "NIVEL " + lv.num, 16, lv.acento, TextAnchor.MiddleLeft, true);
            UIKit.Place(num.rectTransform, 0f, 1f, 14, -132, 190, 22, 0f, 1f);
            Text nm = UIKit.Txt(card, lv.nombre, 19, UIKit.Texto, TextAnchor.MiddleLeft, true);
            UIKit.Place(nm.rectTransform, 0f, 1f, 14, -156, 190, 26, 0f, 1f);
            int best = PlayerPrefs.GetInt("mejor_" + lv.num, -1);
            string est = locked ? "BLOQUEADO" : best >= 0 ? "COMPLETADO · " + best + " pts" : "DISPONIBLE";
            Text st = UIKit.Txt(card, est, 14, locked ? UIKit.Gris : best >= 0 ? UIKit.Verde : UIKit.Amarillo, TextAnchor.MiddleLeft, true);
            UIKit.Place(st.rectTransform, 0f, 1f, 14, -184, 190, 22, 0f, 1f);
            int n = lv.num;
            MenuList.Item it = m.Add(card, locked ? "—" : "ENTRAR", 0.5f, 0f, 0, 30, 150, 40, () => StartLevel(n), 18);
            it.enabled = !locked;
        }
        System.Action<int> show = i =>
        {
            LevelDef lv = LevelDef.Todos[i];
            for (int k = 0; k < 5; k++) borders[k].color = k == i ? UIKit.Amarillo : (LevelDef.Todos[k].num > unlocked ? UIKit.Hex("#4b3f9a") : LevelDef.Todos[k].acento);
            dTitle.text = "NIVEL " + lv.num + " · " + lv.nombre.ToUpper();
            dText.text = lv.descripcion;
            string en = "";
            foreach (EnemyKind k in lv.enemigos) en += (en.Length > 0 ? ", " : "") + EnemyDef.Get(k).nombre;
            dSide.text = "Enemigos: " + en + "\nJefe: " + lv.jefeNombre + " · " + lv.jefeHp + " HP\nRescates: 3 robots" + (lv.vehiculo ? "\nVehículo: Mecha-Carrito" : "");
        };
        m.onChange = show;
        m.index = Mathf.Clamp(selLevel, 1, unlocked) - 1;
        m.Refresh(); show(m.index);
        m.onBack = ShowMenu;
    }

    public void ShowOpciones(State back)
    {
        SetState(State.Opciones);
        Transform r = NewScreen(true, "nivel1", 0.65f);
        Title(r, "OPCIONES", -70, 46);
        MenuList m = Menu(r);
        RectTransform panel = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.94f), UIKit.Hex("#3a2f7a"), 3);
        UIKit.Place(panel, 0.5f, 0.5f, 0, -10, 620, 460);
        System.Func<string, float, string> lbl = (n, v) => n + "   < " + Mathf.RoundToInt(v * 100) + "% >";
        MenuList.Item a = null, b = null, c = null, d = null;
        a = m.Add(panel, lbl("Volumen general", Sfx.master), 0.5f, 1f, 0, -60, 540, 56, null, 22);
        a.onSide = s => { Sfx.master = Mathf.Clamp01(Sfx.master + s * 0.1f); Sfx.Apply(); a.label.text = lbl("Volumen general", Sfx.master); };
        b = m.Add(panel, lbl("Música", Sfx.mus), 0.5f, 1f, 0, -126, 540, 56, null, 22);
        b.onSide = s => { Sfx.mus = Mathf.Clamp01(Sfx.mus + s * 0.1f); Sfx.Apply(); b.label.text = lbl("Música", Sfx.mus); };
        c = m.Add(panel, lbl("Efectos", Sfx.sfx), 0.5f, 1f, 0, -192, 540, 56, null, 22);
        c.onSide = s => { Sfx.sfx = Mathf.Clamp01(Sfx.sfx + s * 0.1f); Sfx.Apply(); c.label.text = lbl("Efectos", Sfx.sfx); Sfx.Play("disparo"); };
        d = m.Add(panel, "Pantalla completa: " + (Screen.fullScreen ? "SÍ" : "NO"), 0.5f, 1f, 0, -258, 540, 56, null, 22);
        d.onClick = () => { Screen.fullScreen = !Screen.fullScreen; d.label.text = "Pantalla completa: " + (!Screen.fullScreen ? "SÍ" : "NO"); };
        d.onSide = s => d.onClick();
        System.Action back2 = () => { PlayerPrefs.Save(); if (back == State.Pausa) ShowPausa(); else ShowMenu(); };
        m.Add(panel, "VOLVER", 0.5f, 1f, 0, -360, 300, 56, back2, 22);
        m.onBack = back2;
        m.Refresh();
        Footer(r, "Arriba/Abajo: elegir   ·   Izq/Der: ajustar   ·   ESC volver");
    }

    public void ShowControles(State back)
    {
        SetState(State.Controles);
        Transform r = NewScreen(true, "nivel2", 0.65f);
        Title(r, "CONTROLES", -60, 46);
        RectTransform panel = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.94f), UIKit.Hex("#3a2f7a"), 3);
        UIKit.Place(panel, 0.5f, 0.5f, 120, 0, 820, 470);
        Image robot = UIKit.Img(r, Res.Spr("Sprites/Player/r07_shoot", 100), Color.white);
        UIKit.Place(robot.rectTransform, 0.5f, 0.5f, -440, 0, 260, 260);
        string[,] rows = {
            { "Moverse", "A / D   ó   flechas" }, { "Apuntar arriba", "W   ó   flecha arriba" }, { "Agacharse / bajar plataforma", "S   ó   flecha abajo  (+ salto)" },
            { "Saltar / doble salto", "ESPACIO   ó   Z" }, { "Disparar", "J   ó   X" }, { "Golpe (25 de daño)", "K   ó   C" },
            { "Lanzar granada (50)", "L   ó   V" }, { "Cambiar arma", "Q   ó   E" }, { "Subir/bajar del vehículo", "F   ó   ENTER" }, { "Pausa", "ESC   ó   P" } };
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            Text a = UIKit.Txt(panel, rows[i, 0], 20, UIKit.Texto, TextAnchor.MiddleLeft, true);
            UIKit.Place(a.rectTransform, 0f, 1f, 40, -30 - i * 41, 420, 36, 0f, 1f);
            Text b = UIKit.Txt(panel, rows[i, 1], 20, UIKit.Amarillo, TextAnchor.MiddleRight, true);
            UIKit.Place(b.rectTransform, 1f, 1f, -40, -30 - i * 41, 340, 36, 1f, 1f);
        }
        MenuList m = Menu(r);
        System.Action back2 = () => { if (back == State.Pausa) ShowPausa(); else ShowMenu(); };
        m.Add(r, "VOLVER", 0.5f, 0f, 120, 50, 260, 54, back2, 22);
        m.onBack = back2;
    }

    public void ShowCreditos(bool final = false)
    {
        SetState(State.Creditos);
        Sfx.Duck(false);
        Sfx.Music("menu");
        Transform r = NewScreen(true, "nivel5", 0.55f);
        Image robot = UIKit.Img(r, Res.Spr(final ? "Sprites/Player/r07_melee" : "Sprites/Player/r07_idle_0", 100), Color.white);
        UIKit.Place(robot.rectTransform, 0f, 0f, 60, 60, 320, 320, 0f, 0f);
        robot.gameObject.AddComponent<UIBob>();
        RectTransform panel = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.92f), UIKit.Hex("#3a2f7a"), 3);
        UIKit.Place(panel, 0.5f, 0.5f, 40, 0, 560, 660);
        string txt =
            (final ? "<color=#ffd23f><size=30><b>¡NEXUS HA CAÍDO!</b></size></color>\nLos robots vuelven a ser libres.\n\n" : "") +
            "<size=40><b>CHATARRA</b></size>\n<color=#ff9a1f><i>El último protocolo</i></color>\n\n" +
            "<color=#ff9a1f><size=14>DESARROLLO, ARTE 2.5D Y AUDIO</size></color>\n<b>Equipo Chatarra</b>\n\n" +
            "<color=#ff9a1f><size=14>INSTITUCIÓN</size></color>\n<b>Universidad Privada del Valle</b>\nIngeniería de Sistemas Informáticos · La Paz\n\n" +
            "<color=#ff9a1f><size=14>HECHO CON</size></color>\n<b>Unity · C#</b>";
        Text t = UIKit.Txt(panel, txt, 22, UIKit.Texto);
        t.supportRichText = true;
        UIKit.Place(t.rectTransform, 0.5f, 0.5f, 0, 0, 500, 620);
        MenuList m = Menu(r);
        m.Add(r, "VOLVER AL MENÚ", 1f, 0f, -170, 60, 280, 56, ShowMenu, 20);
        m.onBack = ShowMenu;
    }

    // ------------------------------------------------------------------ niveles
    public void StartLevel(int num)
    {
        selLevel = num;
        current = LevelDef.Todos[num - 1];
        if (state == State.Niveles || state == State.Victoria && num == 1) { lives = Dificultad.Vidas; }
        if (lives <= 0) lives = Dificultad.Vidas;
        StopAllCoroutines();
        StartCoroutine(LoadLevel());
    }

    IEnumerator LoadLevel()
    {
        SetState(State.Carga);
        Sfx.Duck(false);
        Sfx.StopMusic(0.6f);
        UnloadLevel();
        Transform r = NewScreen(true, current.tema, 0.35f);
        Image band = UIKit.Box(r, UIKit.Amarillo);
        UIKit.Place(band.rectTransform, 0.5f, 1f, 0, 0, 1280, 8, 0.5f, 1f);
        Text n = UIKit.Txt(r, "NIVEL " + current.num + "-1", 22, UIKit.Naranja, TextAnchor.MiddleLeft, true);
        UIKit.Place(n.rectTransform, 0f, 1f, 64, -60, 600, 30, 0f, 1f);
        Text t = UIKit.Txt(r, current.nombre.ToUpper(), 60, UIKit.Texto, TextAnchor.UpperLeft, true);
        UIKit.Place(t.rectTransform, 0f, 1f, 64, -96, 700, 160, 0f, 1f);
        t.gameObject.AddComponent<Outline>().effectColor = UIKit.Hex("#2a1f5c");
        Text d = UIKit.Txt(r, current.descripcion, 21, UIKit.Texto, TextAnchor.UpperLeft);
        UIKit.Place(d.rectTransform, 0f, 1f, 64, -250, 620, 100, 0f, 1f);
        RectTransform obj = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.92f), UIKit.Hex("#3a2f7a"), 3);
        UIKit.Place(obj, 1f, 1f, -64, -60, 400, 290, 1f, 1f);
        Text ot = UIKit.Txt(obj, "<color=#ffd23f><b>OBJETIVOS</b></color>\n\n□ Llegar al final del sector\n□ Rescatar 3 robots prisioneros\n□ Destruir al jefe (??? HP)", 19, UIKit.Texto, TextAnchor.UpperLeft);
        ot.supportRichText = true;
        UIKit.Place(ot.rectTransform, 0f, 1f, 22, -18, 360, 160, 0f, 1f);
        Image sil = UIKit.Img(obj, Res.Spr("Sprites/Jefes/" + current.jefe.ToString().ToLower() + "_0", 100), new Color(0, 0, 0, 0.9f));
        UIKit.Place(sil.rectTransform, 0f, 0f, 20, 14, 110, 100, 0f, 0f);
        Text jt = UIKit.Txt(obj, "Jefe: <color=#ff9a1f><b>???</b></color>\nSe revela al final.", 16, UIKit.Gris, TextAnchor.MiddleLeft);
        jt.supportRichText = true;
        UIKit.Place(jt.rectTransform, 0f, 0f, 140, 20, 240, 80, 0f, 0f);
        Image robot = UIKit.Img(r, Res.Spr("Sprites/Player/r07_run_0", 100), Color.white);
        UIKit.Place(robot.rectTransform, 0.5f, 0f, -40, 120, 220, 220, 0.5f, 0f);
        Text tip = UIKit.Txt(r, "<color=#39d0ff><b>CONSEJO:</b></color> " + current.consejo, 19, UIKit.Texto, TextAnchor.MiddleLeft);
        tip.supportRichText = true;
        UIKit.Place(tip.rectTransform, 0f, 0f, 64, 82, 1150, 30, 0f, 0f);
        RectTransform barRoot;
        Image fill = UIKit.Bar(r, UIKit.Amarillo, out barRoot);
        UIKit.Place(barRoot, 0f, 0f, 64, 36, 960, 26, 0f, 0f);
        Text pct = UIKit.Txt(r, "CARGANDO 0%", 18, UIKit.Texto, TextAnchor.MiddleRight, true);
        UIKit.Place(pct.rectTransform, 1f, 0f, -64, 36, 220, 26, 1f, 0f);

        float e = 0;
        int lastTick = -1;
        bool built = false;
        while (e < 2.2f || !built)
        {
            e += Time.unscaledDeltaTime;
            float v = Mathf.Clamp01(e / 2.2f);
            UIKit.SetFill(fill, v);
            pct.text = "CARGANDO " + Mathf.RoundToInt(v * 100) + "%";
            int tick = (int)(v * 10);
            if (tick != lastTick) { lastTick = tick; Sfx.Play("carga", 0.5f, 0f); }
            if (!built && e > 0.3f) { yield return BuildLevel(); built = true; }
            yield return null;
        }
        Destroy(ui.gameObject);
        BuildHud();
        SetState(State.Jugando);
        Sfx.Jingle("inicio");
        StartCoroutine(MusicLater("nivel" + current.num, 1.8f));
        Toast("¡ADELANTE, R-07!");
    }

    /// Carga la escena del nivel (Assets/Scenes/Niveles/NivelN). Si no existe, lo genera por código.
    IEnumerator BuildLevel()
    {
        ResetLevelState();
        while (pendingUnload != null && !pendingUnload.isDone) yield return null;
        pendingUnload = null;
        LevelScene ls = null;
        string sn = "Nivel" + current.num;
        if (Application.CanStreamedLevelBeLoaded(sn))
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(sn, LoadSceneMode.Additive);
            while (!op.isDone) yield return null;
            levelScene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            levelSceneLoaded = true;
            foreach (GameObject g in levelScene.GetRootGameObjects())
            {
                ls = g.GetComponent<LevelScene>();
                if (ls != null) break;
            }
        }
        if (ls == null)
        {
            GameObject w = new GameObject("Mundo");
            ls = Level.Generate(current, w.transform);
        }
        UseLevel(ls);
    }

    void ResetLevelState()
    {
        stats = new Stats();
        levelScore = 0;
        pauseSoundDone = false;
        bossStarted = false; levelEnding = false; cinematic = false;
    }

    void UseLevel(LevelScene ls)
    {
        level = ls;
        World = ls.transform;
        Vector2 st = ls.player != null ? (Vector2)ls.player.transform.position : ls.start;
        player = ls.player != null ? ls.player : Player.Create(ls.start, World);
        checkpoint = st;
        boss = ls.boss != null ? ls.boss : Boss.Create(current, ls.arenaX0, ls.arenaX1, 0f, World);
        boss.gameObject.SetActive(false);
        if (ls.arenaWalls != null) ls.arenaWalls.SetActive(false);
        if (ls.skyObj != null)
        {
            ls.skyObj.transform.SetParent(cam.transform, false);
            ls.skyObj.transform.localPosition = new Vector3(0, 0, 150f);
            ls.skyObj.transform.localRotation = Quaternion.identity;
        }
        rig.Setup(player.transform, 8.2f, ls.endX - 8.2f);
        rig.Snap();
        cam.backgroundColor = UIKit.Hex("#140f2e");
    }

    /// Jugar directamente el nivel abierto en el editor (pulsando Play dentro de una escena NivelN).
    IEnumerator PlayPreloaded(LevelScene pre)
    {
        yield return null;
        current = pre.Def;
        selLevel = current.num;
        lives = Dificultad.Vidas;
        if (ui != null) Destroy(ui.gameObject);
        ResetLevelState();
        UseLevel(pre);
        BuildHud();
        SetState(State.Jugando);
        Sfx.Music("nivel" + current.num);
        Toast("PRUEBA DE ESCENA · NIVEL " + current.num);
    }

    void UnloadLevel()
    {
        if (hud != null) Destroy(hud.gameObject);
        DestroyWorld();
        if (cam != null) { cam.transform.position = new Vector3(0, 2.6f, -13f); cam.transform.rotation = Quaternion.Euler(6, 0, 0); }
    }

    void DestroyWorld()
    {
        Sfx.Loop("motor", false);
        if (level != null && level.skyObj != null) Destroy(level.skyObj);
        if (levelSceneLoaded && levelScene.IsValid() && levelScene.isLoaded) pendingUnload = SceneManager.UnloadSceneAsync(levelScene);
        else if (World != null) Destroy(World.gameObject);
        levelSceneLoaded = false;
        World = null; level = null; player = null; boss = null;
        Enemy.All.Clear(); Vehicle.All.Clear();
        Boss.Current = null; Player.I = null;
        if (rig != null) rig.Setup(null, 0, 0);
    }

    void Update()
    {
        if (toastT > 0) { toastT -= Time.unscaledDeltaTime; if (toastT <= 0 && hudToast != null) hudToast.text = ""; }
        if (state == State.Jugando)
        {
            if (Keys.Pause()) { ShowPausa(); return; }
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.F2) && player != null && !bossStarted) { player.transform.position = new Vector3(level.arenaX0 - 3f, 1f, 0); checkpoint = new Vector2(level.arenaX0 - 3f, 1f); rig.Snap(); Toast("Saltando al jefe (F2)"); }
            if (Input.GetKeyDown(KeyCode.F4) && boss != null && bossStarted && boss.Alive) boss.Damage(boss.hp, boss.transform.position);
            if (Input.GetKeyDown(KeyCode.F5)) { PlayerPrefs.SetInt("desbloqueado", 5); Toast("Niveles desbloqueados (F5)"); }
#endif
            stats.time += Time.deltaTime;
            if (player != null && player.Alive && player.vida <= 25 && player.vehicle == null) { lowHpT -= Time.deltaTime; if (lowHpT <= 0) { Sfx.Play("vida_baja", 0.6f, 0f); lowHpT = 1.1f; } }
            if (player != null && !bossStarted && player.transform.position.x > level.arenaX0 + 1.5f) StartCoroutine(BossIntro());
            UpdateHud();
        }
        else if (state == State.Pausa && Keys.Pause()) Resume();
    }

    IEnumerator BossIntro()
    {
        bossStarted = true;
        cinematic = true;
        level.arenaWalls.SetActive(true);
        rig.Lock((level.arenaX0 + level.arenaX1) / 2f);
        Sfx.StopMusic(0.4f);
        Sfx.Play("alerta", 0.7f, 0f);
        boss.gameObject.SetActive(true);
        foreach (Enemy e in Enemy.All.ToArray())
            if (e != null && (e.transform.position.x < level.arenaX0 || e.transform.position.x > level.arenaX1 + 1f)) e.Vanish();
        Toast("¡ADVERTENCIA! " + current.jefeNombre.ToUpper());
        Shake(0.4f);
        if (player != null && player.vehicle == null) { }
        yield return new WaitForSeconds(1.2f);
        Sfx.Play("rugido", 0.9f, 0f);
        Shake(0.6f);
        yield return new WaitForSeconds(0.8f);
        cinematic = false;
        boss.Begin();
        Sfx.Music(current.jefe == BossKind.Nexus ? "jefe_final" : "jefe", 0.3f);
    }

    // ------------------------------------------------------------------ eventos de juego
    public void EnemyKilled(Vector3 pos)
    {
        stats.kills++;
        levelScore += 100;
        Fx.Floater(pos + Vector3.up * 1.2f, "+100", UIKit.Amarillo);
    }

    public void Rescued(Vector3 pos)
    {
        stats.rescued++;
        levelScore += 500;
        Sfx.Play("rescate", 0.9f, 0f);
        Fx.Floater(pos, "¡RESCATE! +500", UIKit.Cian);
    }

    public void BossKilled(Vector3 pos)
    {
        stats.boss = true;
        levelScore += 5000;
        Sfx.StopMusic(1.5f);
        Fx.Floater(pos, "+5000", UIKit.Amarillo);
        StartCoroutine(EndLevel());
    }

    IEnumerator EndLevel()
    {
        levelEnding = true;
        cinematic = true;
        Toast("¡SECTOR LIBERADO!");
        foreach (Enemy e in Enemy.All.ToArray()) if (e != null) e.Vanish();
        yield return new WaitForSeconds(2.5f);
        ShowVictoria();
    }

    public void PlayerDied()
    {
        if (state != State.Jugando && state != State.Pausa) return;
        if (levelEnding) { player.ResetAt(checkpoint, false); return; }
        lives--;
        stats.deaths++;
        if (lives <= 0) { ShowGameOver(); return; }
        Vector2 at = checkpoint;
        if (bossStarted) at = new Vector2(level.arenaX0 + 2f, 1f);
        player.ResetAt(at + Vector2.up * 0.5f, false);
        rig.Snap();
        Toast("Vidas restantes: " + lives);
    }

    public void Toast(string s)
    {
        if (hudToast == null) return;
        hudToast.text = s;
        toastT = 2.2f;
    }

    public void Shake(float a) { if (rig != null) rig.Shake(a); }

    // ------------------------------------------------------------------ pausa, game over, victoria
    public void ShowPausa()
    {
        SetState(State.Pausa);
        Transform r = NewScreen(false);
        Image dim = UIKit.Box(r, new Color(0.05f, 0.03f, 0.12f, 0.7f)); UIKit.Stretch(dim.rectTransform);
        RectTransform panel = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.97f), UIKit.Borde, 3);
        UIKit.Place(panel, 0.5f, 0.5f, -150, 0, 360, 480);
        Text t = UIKit.Txt(panel, "PAUSA", 44, UIKit.Texto, TextAnchor.MiddleCenter, true);
        UIKit.Place(t.rectTransform, 0.5f, 1f, 0, -50, 300, 60);
        MenuList m = Menu(r);
        m.Add(panel, "Continuar", 0.5f, 1f, 0, -120, 300, 54, Resume, 22);
        m.Add(panel, "Reiniciar nivel", 0.5f, 1f, 0, -184, 300, 54, () => { lives = Mathf.Max(lives, 1); StartLevel(current.num); }, 22);
        m.Add(panel, "Opciones", 0.5f, 1f, 0, -248, 300, 54, () => ShowOpciones(State.Pausa), 22);
        m.Add(panel, "Controles", 0.5f, 1f, 0, -312, 300, 54, () => ShowControles(State.Pausa), 22);
        m.Add(panel, "Menú principal", 0.5f, 1f, 0, -376, 300, 54, ShowMenu, 22);
        m.onBack = Resume;
        RectTransform side = UIKit.Frame(r, new Color(0.08f, 0.06f, 0.18f, 0.97f), UIKit.Hex("#3a2f7a"), 3);
        UIKit.Place(side, 0.5f, 0.5f, 210, 0, 320, 480);
        string s = "<color=#ff9a1f>NIVEL " + current.num + "</color>\n<b>" + current.nombre + "</b>\n\n" +
                   "Puntos:  <b>" + (campaignScore + levelScore).ToString("000000") + "</b>\n" +
                   "Enemigos:  <b>" + stats.kills + "</b>\nRescates:  <b>" + stats.rescued + "/" + level.prisioneros + "</b>\n" +
                   "Tiempo:  <b>" + FormatTime(stats.time) + "</b>\nVidas:  <b>" + lives + "</b>\nDificultad:  <b><color=#ffd23f>" + Dificultad.Nombres[Dificultad.nivel] + "</color></b>";
        Text st = UIKit.Txt(side, s, 20, UIKit.Texto, TextAnchor.UpperLeft);
        st.supportRichText = true; st.lineSpacing = 1.25f;
        UIKit.Place(st.rectTransform, 0f, 1f, 26, -26, 270, 420, 0f, 1f);
        if (state == State.Pausa && !pauseSoundDone) { Sfx.Play("pausa", 0.8f, 0f); Sfx.Duck(true); }
        pauseSoundDone = true;
        Sfx.Loop("motor", false);
    }

    void Resume()
    {
        if (ui != null) Destroy(ui.gameObject);
        SetState(State.Jugando);
        pauseSoundDone = false;
        Sfx.Play("pausa", 0.6f, 0f);
        Sfx.Duck(false);
    }

    void ShowGameOver()
    {
        SetState(State.GameOver);
        Sfx.Duck(false);
        Sfx.Loop("motor", false);
        Sfx.Jingle("gameover");
        Transform r = NewScreen(true, current.tema, 0.75f);
        Image red = UIKit.Box(r, new Color(0.35f, 0f, 0.06f, 0.35f)); UIKit.Stretch(red.rectTransform);
        Text t = UIKit.Txt(r, "GAME OVER", 120, UIKit.Rojo, TextAnchor.MiddleCenter, true);
        UIKit.Place(t.rectTransform, 0.5f, 1f, 0, -150, 1200, 140);
        Outline o = t.gameObject.AddComponent<Outline>(); o.effectColor = UIKit.Hex("#6b0a17"); o.effectDistance = new Vector2(5, -6);
        Text s = UIKit.Txt(r, "<i>Volver a intentarlo...</i>", 28, UIKit.Hex("#ffd0d4"));
        s.supportRichText = true;
        UIKit.Place(s.rectTransform, 0.5f, 1f, 0, -240, 800, 40);
        Text st = UIKit.Txt(r, "Puntos  " + (campaignScore + levelScore).ToString("000000") + "      Nivel " + current.num + " · " + current.nombre + "      Enemigos  " + stats.kills, 20, UIKit.Texto);
        UIKit.Place(st.rectTransform, 0.5f, 1f, 0, -300, 1100, 30);
        Image robot = UIKit.Img(r, Res.Spr("Sprites/Player/r07_hurt", 100), new Color(0.6f, 0.6f, 0.65f));
        UIKit.Place(robot.rectTransform, 0.5f, 0f, -220, 40, 260, 260, 0.5f, 0f);
        robot.rectTransform.localRotation = Quaternion.Euler(0, 0, 80);
        MenuList m = Menu(r);
        m.Add(r, "Reiniciar nivel", 0.5f, 0f, 220, 190, 320, 58, () => { lives = Dificultad.Vidas; campaignScore = PlayerPrefs.GetInt("total_sesion", 0); StartLevel(current.num); }, 22);
        m.Add(r, "Menú principal", 0.5f, 0f, 220, 120, 320, 58, ShowMenu, 22);
        if (hud != null) Destroy(hud.gameObject);
        UnloadLevelKeepUi();
    }

    void ShowVictoria()
    {
        SetState(State.Victoria);
        Sfx.Duck(false);
        Sfx.Loop("motor", false);
        Sfx.Jingle("victoria");
        int tiempoBonus = Mathf.Max(0, Mathf.RoundToInt((300f - stats.time) * 10f));
        tiempoBonus = tiempoBonus / 100 * 100;
        int sinMuertes = stats.deaths == 0 ? 1500 : 0;
        int total = stats.kills * 100 + stats.rescued * 500 + (stats.boss ? 5000 : 0) + tiempoBonus + sinMuertes;
        campaignScore += total;
        PlayerPrefs.SetInt("total_sesion", campaignScore);
        PlayerPrefs.SetInt("total", Mathf.Max(PlayerPrefs.GetInt("total", 0), campaignScore));
        int best = PlayerPrefs.GetInt("mejor_" + current.num, 0);
        if (total > best) PlayerPrefs.SetInt("mejor_" + current.num, total);
        if (current.num < 5 && Unlocked < current.num + 1) PlayerPrefs.SetInt("desbloqueado", current.num + 1);
        PlayerPrefs.Save();
        int stars = 1 + (stats.rescued >= level.prisioneros ? 1 : 0) + (stats.deaths == 0 ? 1 : 0);
        string rank = stars == 3 ? "S" : stars == 2 ? "A" : "B";

        if (hud != null) Destroy(hud.gameObject);
        Transform r = NewScreen(false);
        Image bg = UIKit.Box(r, UIKit.Hex("#3a1f08")); UIKit.Stretch(bg.rectTransform);
        Image rays = UIKit.Img(r, Res.Spr("Sprites/FX/explosion_2", 100), new Color(1, 0.8f, 0.3f, 0.25f));
        UIKit.Place(rays.rectTransform, 0f, 0.5f, 330, 0, 700, 700);
        rays.gameObject.AddComponent<UISpin>();
        Text t = UIKit.Txt(r, "VICTORIA", 96, UIKit.Amarillo, TextAnchor.MiddleLeft, true);
        UIKit.Place(t.rectTransform, 0f, 1f, 60, -40, 640, 120, 0f, 1f);
        Outline o = t.gameObject.AddComponent<Outline>(); o.effectColor = UIKit.Hex("#b06a10"); o.effectDistance = new Vector2(4, -5);
        Image robot = UIKit.Img(r, Res.Spr("Sprites/Player/r07_shoot_up", 100), Color.white);
        UIKit.Place(robot.rectTransform, 0f, 0f, 170, 90, 360, 360, 0f, 0f);
        robot.gameObject.AddComponent<UIBob>();
        Text g = UIKit.Txt(r, "<i>¡Gran trabajo, R-07!</i>", 30, Color.white);
        g.supportRichText = true;
        UIKit.Place(g.rectTransform, 0f, 0f, 60, 40, 560, 50, 0f, 0f);

        RectTransform panel = UIKit.Frame(r, new Color(0.12f, 0.06f, 0.02f, 0.94f), UIKit.Amarillo, 3);
        UIKit.Place(panel, 1f, 0.5f, -60, 10, 540, 600, 1f, 0.5f);
        Text h = UIKit.Txt(panel, "<color=#ff9a1f>NIVEL " + current.num + " COMPLETADO</color>\n<size=30><b>" + current.nombre.ToUpper() + "</b></size>", 18, Color.white, TextAnchor.UpperLeft);
        h.supportRichText = true;
        UIKit.Place(h.rectTransform, 0f, 1f, 28, -22, 480, 90, 0f, 1f);
        string[,] rows = {
            { "Enemigos destruidos (" + stats.kills + " × 100)", (stats.kills * 100).ToString() },
            { "Robots rescatados (" + stats.rescued + " × 500)", (stats.rescued * 500).ToString() },
            { "Jefe: " + current.jefeNombre, stats.boss ? "5000" : "0" },
            { "Bono de tiempo (" + FormatTime(stats.time) + ")", tiempoBonus.ToString() },
            { "Sin perder vidas", sinMuertes.ToString() } };
        for (int i = 0; i < 5; i++)
        {
            Text a = UIKit.Txt(panel, rows[i, 0], 19, UIKit.Hex("#ffe0b0"), TextAnchor.MiddleLeft);
            UIKit.Place(a.rectTransform, 0f, 1f, 28, -120 - i * 44, 360, 36, 0f, 1f);
            Text b = UIKit.Txt(panel, rows[i, 1], 20, Color.white, TextAnchor.MiddleRight, true);
            UIKit.Place(b.rectTransform, 1f, 1f, -28, -120 - i * 44, 130, 36, 1f, 1f);
        }
        Text tt = UIKit.Txt(panel, "TOTAL", 26, UIKit.Amarillo, TextAnchor.MiddleLeft, true);
        UIKit.Place(tt.rectTransform, 0f, 1f, 28, -350, 200, 40, 0f, 1f);
        Text tv = UIKit.Txt(panel, total.ToString("000000"), 30, UIKit.Amarillo, TextAnchor.MiddleRight, true);
        UIKit.Place(tv.rectTransform, 1f, 1f, -28, -350, 240, 40, 1f, 1f);
        for (int i = 0; i < 3; i++)
        {
            Image s = UIKit.Img(panel, Res.Spr(i < stars ? "UI/estrella" : "UI/estrella_vacia", 100), Color.white);
            UIKit.Place(s.rectTransform, 0.5f, 1f, -110 + i * 70, -420, i == 1 ? 64 : 52, i == 1 ? 64 : 52);
        }
        Text rk = UIKit.Txt(panel, "Rango: " + rank, 22, Color.white, TextAnchor.MiddleLeft, true);
        UIKit.Place(rk.rectTransform, 0.5f, 1f, 170, -420, 140, 40);
        MenuList m = Menu(r);
        if (current.num < 5)
        {
            int next = current.num + 1;
            m.Add(panel, "Siguiente nivel >", 1f, 0f, -150, 50, 250, 56, () => StartLevel(next), 20);
        }
        else m.Add(panel, "Ver final >", 1f, 0f, -150, 50, 250, 56, () => { campaignScore = 0; ShowCreditos(true); }, 20);
        m.Add(panel, "Menú", 0f, 0f, 120, 50, 180, 56, ShowMenu, 20);
        UnloadLevelKeepUi();
    }

    void UnloadLevelKeepUi() { DestroyWorld(); }

    static string FormatTime(float s) { int m = (int)(s / 60); int ss = (int)(s % 60); return m.ToString("00") + ":" + ss.ToString("00"); }

    // ------------------------------------------------------------------ HUD
    void BuildHud()
    {
        if (hud != null) Destroy(hud.gameObject);
        hud = UIKit.MakeCanvas("HUD", 5);
        Transform r = hud.transform;
        Color chip = new Color(0.05f, 0.03f, 0.12f, 0.78f);

        RectTransform pl = UIKit.Frame(r, chip, UIKit.Hex("#4b3f9a"), 2);
        UIKit.Place(pl, 0f, 1f, 20, -16, 320, 92, 0f, 1f);
        RectTransform portrait = UIKit.Frame(pl, UIKit.Hex("#2a2160"), UIKit.Borde, 2);
        UIKit.Place(portrait, 0f, 0.5f, 10, 0, 70, 70, 0f, 0.5f);
        Image face = UIKit.Img(portrait, Res.Spr("Sprites/Player/r07_idle_0", 100), Color.white);
        UIKit.Place(face.rectTransform, 0.5f, 0f, 0, -30, 120, 120, 0.5f, 0f);
        portrait.gameObject.AddComponent<RectMask2D>();
        hudLives = UIKit.Txt(pl, "R-07  x3", 18, Color.white, TextAnchor.MiddleLeft, true);
        UIKit.Place(hudLives.rectTransform, 0f, 1f, 92, -10, 220, 24, 0f, 1f);
        RectTransform hb;
        hudHpFill = UIKit.Bar(pl, UIKit.Verde, out hb);
        UIKit.Place(hb, 0f, 1f, 92, -38, 210, 18, 0f, 1f);
        hudHp = UIKit.Txt(pl, "VIDA 100 / 100", 14, UIKit.Gris, TextAnchor.MiddleLeft);
        UIKit.Place(hudHp.rectTransform, 0f, 1f, 92, -60, 220, 20, 0f, 1f);

        RectTransform wp = UIKit.Frame(r, chip, UIKit.Hex("#4b3f9a"), 2);
        UIKit.Place(wp, 0f, 1f, 20, -116, 320, 64, 0f, 1f);
        hudWeaponIcon = UIKit.Img(wp, Res.Spr("UI/arma_canon", 100), Color.white);
        UIKit.Place(hudWeaponIcon.rectTransform, 0f, 0.5f, 8, 0, 72, 46, 0f, 0.5f);
        hudWeapon = UIKit.Txt(wp, "Cañón", 14, UIKit.Gris, TextAnchor.MiddleLeft);
        UIKit.Place(hudWeapon.rectTransform, 0f, 1f, 88, -6, 150, 22, 0f, 1f);
        hudAmmo = UIKit.Txt(wp, "INF", 20, Color.white, TextAnchor.MiddleLeft, true);
        UIKit.Place(hudAmmo.rectTransform, 0f, 0f, 88, 6, 120, 28, 0f, 0f);
        Image gi = UIKit.Img(wp, Res.Spr("Sprites/Items/granadas", 100), Color.white);
        UIKit.Place(gi.rectTransform, 1f, 0.5f, -60, 0, 38, 38, 1f, 0.5f);
        hudGren = UIKit.Txt(wp, "x10", 20, Color.white, TextAnchor.MiddleLeft, true);
        UIKit.Place(hudGren.rectTransform, 1f, 0.5f, -8, 0, 52, 30, 1f, 0.5f);

        RectTransform sc = UIKit.Frame(r, chip, UIKit.Hex("#4b3f9a"), 2);
        UIKit.Place(sc, 0.5f, 1f, 0, -16, 220, 64, 0.5f, 1f);
        Text sl = UIKit.Txt(sc, "PUNTOS", 13, UIKit.Gris);
        UIKit.Place(sl.rectTransform, 0.5f, 1f, 0, -14, 200, 18);
        hudScore = UIKit.Txt(sc, "000000", 28, UIKit.Amarillo, TextAnchor.MiddleCenter, true);
        UIKit.Place(hudScore.rectTransform, 0.5f, 0f, 0, 20, 200, 34);

        RectTransform lv = UIKit.Frame(r, chip, UIKit.Hex("#4b3f9a"), 2);
        UIKit.Place(lv, 1f, 1f, -92, -16, 190, 64, 1f, 1f);
        hudLevel = UIKit.Txt(lv, "NIVEL " + current.num + "-1", 18, Color.white, TextAnchor.MiddleRight, true);
        UIKit.Place(hudLevel.rectTransform, 1f, 1f, -12, -18, 170, 24, 1f, 0.5f);
        hudTime = UIKit.Txt(lv, "Tiempo 00:00", 15, UIKit.Gris, TextAnchor.MiddleRight);
        UIKit.Place(hudTime.rectTransform, 1f, 0f, -12, 16, 170, 22, 1f, 0.5f);

        RectTransform pb = UIKit.Node(r, "BotonPausa");
        UIKit.Place(pb, 1f, 1f, -20, -16, 60, 60, 1f, 1f);
        Image pbi = pb.gameObject.AddComponent<Image>();
        pbi.sprite = Res.Spr("UI/pausa", 100);
        Button btn = pb.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() => { if (state == State.Jugando) ShowPausa(); });

        RectTransform rs = UIKit.Frame(r, chip, UIKit.Hex("#4b3f9a"), 2);
        UIKit.Place(rs, 1f, 0f, -20, 18, 220, 44, 1f, 0f);
        hudRescue = UIKit.Txt(rs, "Rescates 0/3", 18, UIKit.Cian, TextAnchor.MiddleCenter, true);
        UIKit.Stretch(hudRescue.rectTransform);

        hudToast = UIKit.Txt(r, "", 30, UIKit.Amarillo, TextAnchor.MiddleCenter, true);
        UIKit.Place(hudToast.rectTransform, 0.5f, 1f, 0, -190, 1000, 50);
        hudToast.gameObject.AddComponent<Outline>().effectColor = UIKit.Hex("#140f2e");

        hudBoss = UIKit.Frame(r, chip, UIKit.Violeta, 2).gameObject;
        RectTransform bt = (RectTransform)hudBoss.transform;
        UIKit.Place(bt, 0.5f, 1f, 0, -88, 640, 62, 0.5f, 1f);
        hudBossName = UIKit.Txt(bt, "JEFE", 20, UIKit.Hex("#f0c2ff"), TextAnchor.MiddleLeft, true);
        UIKit.Place(hudBossName.rectTransform, 0f, 1f, 14, -16, 300, 24, 0f, 0.5f);
        hudBossHp = UIKit.Txt(bt, "", 15, Color.white, TextAnchor.MiddleRight, true);
        UIKit.Place(hudBossHp.rectTransform, 1f, 1f, -14, -16, 300, 24, 1f, 0.5f);
        RectTransform bb;
        hudBossFill = UIKit.Bar(bt, UIKit.Violeta, out bb);
        UIKit.Place(bb, 0.5f, 0f, 0, 8, 612, 18, 0.5f, 0f);
        hudBoss.SetActive(false);

        hudArmorRoot = UIKit.Frame(r, chip, UIKit.Cian, 2).gameObject;
        RectTransform ar = (RectTransform)hudArmorRoot.transform;
        UIKit.Place(ar, 0f, 0f, 20, 18, 300, 54, 0f, 0f);
        hudArmor = UIKit.Txt(ar, "MECHA-CARRITO 200", 15, UIKit.Cian, TextAnchor.MiddleLeft, true);
        UIKit.Place(hudArmor.rectTransform, 0f, 1f, 12, -14, 280, 20, 0f, 0.5f);
        RectTransform arb;
        hudArmorFill = UIKit.Bar(ar, UIKit.Cian, out arb);
        UIKit.Place(arb, 0f, 0f, 12, 8, 274, 14, 0f, 0f);
        hudArmorRoot.SetActive(false);
    }

    void UpdateHud()
    {
        if (hud == null || player == null) return;
        hudLives.text = "R-07  x" + lives;
        UIKit.SetFill(hudHpFill, player.vida / (float)Player.VidaMax);
        hudHpFill.color = player.vida > 50 ? UIKit.Verde : player.vida > 25 ? UIKit.Amarillo : UIKit.Rojo;
        hudHp.text = "VIDA " + Mathf.Max(0, player.vida) + " / " + Player.VidaMax;
        WeaponDef w = player.ArmaActual;
        hudWeaponIcon.sprite = Res.Spr(w.icono, 100);
        hudWeapon.text = w.nombre;
        hudAmmo.text = w.municion == -1 ? "INF" : player.municion[player.arma].ToString();
        hudGren.text = "x" + player.granadas;
        hudScore.text = (campaignScore + levelScore).ToString("000000");
        hudTime.text = "Tiempo " + FormatTime(stats.time);
        hudRescue.text = "Rescates " + stats.rescued + "/" + (level != null ? level.prisioneros : 3);
        bool showBoss = bossStarted && boss != null;
        hudBoss.SetActive(showBoss);
        if (showBoss)
        {
            hudBossName.text = boss.nombre.ToUpper();
            hudBossHp.text = (boss.kind == BossKind.Nexus ? "FASE " + boss.Fase + "/3 · " : "") + boss.hp + " / " + boss.hpMax + " HP";
            UIKit.SetFill(hudBossFill, boss.hp / (float)boss.hpMax);
        }
        bool inVehicle = player.vehicle != null;
        hudArmorRoot.SetActive(inVehicle);
        if (inVehicle)
        {
            hudArmor.text = "MECHA-CARRITO  " + player.vehicle.armor + " / " + Vehicle.ArmorMax;
            UIKit.SetFill(hudArmorFill, player.vehicle.armor / (float)Vehicle.ArmorMax);
        }
    }
}

/// Cámara en perspectiva que sigue a R-07 (2.5D).
public class CamRig : MonoBehaviour
{
    Transform target; float minX, maxX; bool locked; float lockX; float shake;
    Vector3 vel;
    const float Dist = 13f, Height = 3.1f, Tilt = 2.5f;

    public void Setup(Transform t, float min, float max) { target = t; minX = min; maxX = max; locked = false; shake = 0; }
    public void Lock(float x) { locked = true; lockX = x; }
    public void Shake(float a) { shake = Mathf.Max(shake, a); }

    Vector3 Desired()
    {
        float x = locked ? lockX : Mathf.Clamp(target.position.x + 1.5f, minX, Mathf.Max(minX, maxX));
        float y = Height + Mathf.Max(0, target.position.y - 1f) * 0.7f;
        return new Vector3(x, y, -Dist);
    }

    public void Snap()
    {
        if (target == null) return;
        transform.position = Desired();
        transform.rotation = Quaternion.Euler(Tilt, 0, 0);
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 d = Desired();
        transform.position = Vector3.SmoothDamp(transform.position, d, ref vel, 0.15f);
        transform.rotation = Quaternion.Euler(Tilt, 0, 0);
        if (shake > 0)
        {
            transform.position += (Vector3)Random.insideUnitCircle * shake * 0.5f;
            shake = Mathf.Max(0, shake - Time.unscaledDeltaTime * 1.5f);
        }
    }
}

public class UIBob : MonoBehaviour
{
    Vector2 b; RectTransform r;
    void Start() { r = (RectTransform)transform; b = r.anchoredPosition; }
    void Update() { r.anchoredPosition = b + Vector2.up * Mathf.Sin(Time.unscaledTime * 2.2f) * 6f; }
}

public class UISpin : MonoBehaviour
{
    void Update() { transform.Rotate(0, 0, Time.unscaledDeltaTime * 12f); }
}
