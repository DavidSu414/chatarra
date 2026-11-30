using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Utilidades para construir la interfaz por código.
public static class UIKit
{
    public static readonly Color Fondo = Hex("#140f2e");
    public static readonly Color Panel = Hex("#1d1a45");
    public static readonly Color Borde = Hex("#6c5ce7");
    public static readonly Color Amarillo = Hex("#ffd23f");
    public static readonly Color Naranja = Hex("#ff9a1f");
    public static readonly Color Rojo = Hex("#ff2d3d");
    public static readonly Color Cian = Hex("#39d0ff");
    public static readonly Color Verde = Hex("#5ce65c");
    public static readonly Color Violeta = Hex("#c44bff");
    public static readonly Color Texto = Hex("#e8ecff");
    public static readonly Color Gris = Hex("#b9bde6");

    public static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString(h, out c);
        return c;
    }

    public static Canvas MakeCanvas(string name, int order)
    {
        GameObject go = new GameObject(name);
        Canvas cv = go.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = order;
        CanvasScaler sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280, 720);
        sc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        if (EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
            UnityEngine.Object.DontDestroyOnLoad(es);
        }
        return cv;
    }

    public static RectTransform Node(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// Posiciona con ancla en un punto (ax, ay de 0 a 1) y coordenadas en px de referencia 1280x720.
    public static RectTransform Place(RectTransform r, float ax, float ay, float x, float y, float w, float h, float px = 0.5f, float py = 0.5f)
    {
        r.anchorMin = r.anchorMax = new Vector2(ax, ay);
        r.pivot = new Vector2(px, py);
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    public static RectTransform Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    public static Image Img(Transform parent, Sprite s, Color c)
    {
        RectTransform r = Node(parent, "Img");
        Image im = r.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        if (s != null) im.preserveAspect = true;
        return im;
    }

    public static Image Box(Transform parent, Color c)
    {
        RectTransform r = Node(parent, "Box");
        Image im = r.gameObject.AddComponent<Image>();
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    /// Caja con borde (dos imágenes).
    public static RectTransform Frame(Transform parent, Color fill, Color border, float bw = 3)
    {
        Image b = Box(parent, border);
        Image f = Box(b.transform, fill);
        RectTransform fr = f.rectTransform;
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
        fr.offsetMin = new Vector2(bw, bw); fr.offsetMax = new Vector2(-bw, -bw);
        return b.rectTransform;
    }

    public static Text Txt(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool bold = false)
    {
        RectTransform r = Node(parent, "Txt");
        Text t = r.gameObject.AddComponent<Text>();
        t.font = Res.Font;
        t.text = s;
        t.fontSize = size;
        t.color = c;
        t.alignment = a;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Shadow sh = r.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.6f);
        sh.effectDistance = new Vector2(2, -2);
        return t;
    }

    /// Barra de progreso: devuelve la imagen de relleno (usar SetFill).
    public static Image Bar(Transform parent, Color fill, out RectTransform root)
    {
        root = Frame(parent, Fondo, Texto, 2);
        Image f = Box(root.GetChild(0), fill);
        RectTransform fr = f.rectTransform;
        fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(1, 1);
        fr.pivot = new Vector2(0, 0.5f);
        fr.offsetMin = new Vector2(2, 2); fr.offsetMax = new Vector2(-2, -2);
        return f;
    }

    public static void SetFill(Image fill, float v)
    {
        RectTransform r = fill.rectTransform;
        r.anchorMax = new Vector2(Mathf.Clamp01(v), 1);
    }
}

/// Lista de botones navegable con teclado (arriba/abajo o izquierda/derecha + Enter) y mouse.
public class MenuList : MonoBehaviour
{
    public class Item
    {
        public Image bg; public Text label; public Action onClick; public Action<int> onSide; public bool enabled = true;
    }

    public readonly List<Item> items = new List<Item>();
    public int index;
    public bool horizontal;
    public Action onBack;
    public Action<int> onChange;
    Sprite normal, active;
    float lastInput;

    void Awake()
    {
        normal = Res.Spr("UI/boton", 100);
        active = Res.Spr("UI/boton_activo", 100);
    }

    public Item Add(Transform parent, string label, float ax, float ay, float x, float y, float w, float h, Action onClick, int fontSize = 24)
    {
        RectTransform r = UIKit.Node(parent, "Btn_" + label);
        UIKit.Place(r, ax, ay, x, y, w, h);
        Image bg = r.gameObject.AddComponent<Image>();
        bg.sprite = normal;
        bg.type = Image.Type.Simple;
        bg.raycastTarget = true;
        Text t = UIKit.Txt(r, label, fontSize, UIKit.Texto, TextAnchor.MiddleCenter, true);
        UIKit.Stretch(t.rectTransform);
        Item it = new Item { bg = bg, label = t, onClick = onClick };
        int idx = items.Count;
        items.Add(it);
        Button btn = r.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        Navigation nav = new Navigation(); nav.mode = Navigation.Mode.None; btn.navigation = nav;
        btn.onClick.AddListener(() => { if (it.enabled) { index = idx; Refresh(); Fire(); } });
        EventTrigger et = r.gameObject.AddComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (it.enabled && index != idx) { index = idx; Refresh(); if (onChange != null) onChange(idx); } });
        et.triggers.Add(enter);
        Refresh();
        return it;
    }

    public void Refresh()
    {
        for (int i = 0; i < items.Count; i++)
        {
            bool sel = i == index;
            items[i].bg.sprite = sel ? active : normal;
            items[i].label.color = !items[i].enabled ? new Color(0.5f, 0.5f, 0.6f) : sel ? UIKit.Hex("#1a1200") : UIKit.Texto;
        }
    }

    void Fire()
    {
        if (index < 0 || index >= items.Count || !items[index].enabled) return;
        Sfx.Play("aceptar", 1f, 0f);
        Action a = items[index].onClick;
        if (a != null) a();
    }

    void Move(int d)
    {
        if (items.Count == 0) return;
        int start = index;
        do { index = (index + d + items.Count) % items.Count; } while (!items[index].enabled && index != start);
        Sfx.Play("menu", 1f, 0f);
        Refresh();
        if (onChange != null) onChange(index);
    }

    void Update()
    {
        if (Time.unscaledTime - lastInput < 0.12f) return;
        bool prev = horizontal ? Keys.LeftDown() : Keys.UpDown();
        bool next = horizontal ? Keys.RightDown() : Keys.DownDown();
        if (prev) { Move(-1); lastInput = Time.unscaledTime; }
        else if (next) { Move(1); lastInput = Time.unscaledTime; }
        else if (!horizontal && (Keys.LeftDown() || Keys.RightDown()))
        {
            Item it = items.Count > 0 ? items[index] : null;
            if (it != null && it.onSide != null) { it.onSide(Keys.LeftDown() ? -1 : 1); Sfx.Play("menu"); lastInput = Time.unscaledTime; }
        }
        else if (Keys.Accept()) { Fire(); lastInput = Time.unscaledTime; }
        else if (Keys.Back() && onBack != null) { Sfx.Play("atras", 1f, 0f); onBack(); lastInput = Time.unscaledTime; }
    }
}

/// Entrada de teclado centralizada (Input Manager clásico).
public static class Keys
{
    static bool K(KeyCode k) { return Input.GetKey(k); }
    static bool D(KeyCode k) { return Input.GetKeyDown(k); }

    public static float Horizontal()
    {
        float h = 0;
        if (K(KeyCode.A) || K(KeyCode.LeftArrow)) h -= 1;
        if (K(KeyCode.D) || K(KeyCode.RightArrow)) h += 1;
        float axis = 0;
        try { axis = Input.GetAxisRaw("Horizontal"); } catch { axis = 0; }
        if (h == 0 && Mathf.Abs(axis) > 0.4f) h = Mathf.Sign(axis);
        return h;
    }
    public static bool Up() { return K(KeyCode.W) || K(KeyCode.UpArrow); }
    public static bool Down() { return K(KeyCode.S) || K(KeyCode.DownArrow); }
    public static bool UpDown() { return D(KeyCode.W) || D(KeyCode.UpArrow); }
    public static bool DownDown() { return D(KeyCode.S) || D(KeyCode.DownArrow); }
    public static bool LeftDown() { return D(KeyCode.A) || D(KeyCode.LeftArrow); }
    public static bool RightDown() { return D(KeyCode.D) || D(KeyCode.RightArrow); }
    public static bool Jump() { return D(KeyCode.Space) || D(KeyCode.Z) || D(KeyCode.JoystickButton0); }
    public static bool JumpHeld() { return K(KeyCode.Space) || K(KeyCode.Z) || K(KeyCode.JoystickButton0); }
    public static bool Fire() { return K(KeyCode.J) || K(KeyCode.X) || K(KeyCode.JoystickButton2); }
    public static bool Melee() { return D(KeyCode.K) || D(KeyCode.C) || D(KeyCode.JoystickButton1); }
    public static bool Grenade() { return D(KeyCode.L) || D(KeyCode.V) || D(KeyCode.JoystickButton3); }
    public static bool Swap() { return D(KeyCode.Q) || D(KeyCode.E) || D(KeyCode.JoystickButton5); }
    public static bool Interact() { return D(KeyCode.F) || D(KeyCode.Return) || D(KeyCode.JoystickButton4); }
    public static bool Pause() { return D(KeyCode.Escape) || D(KeyCode.P) || D(KeyCode.JoystickButton7); }
    public static bool Accept() { return D(KeyCode.Return) || D(KeyCode.KeypadEnter) || D(KeyCode.Space) || D(KeyCode.JoystickButton0); }
    public static bool Back() { return D(KeyCode.Escape) || D(KeyCode.Backspace) || D(KeyCode.JoystickButton1); }
}
