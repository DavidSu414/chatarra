using System.Collections.Generic;
using UnityEngine;

/// Carga de recursos (sprites desde Resources), fuente y sonidos sintetizados.
public static class Res
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Font font;
    static Material spriteMat;

    /// Devuelve el sprite importado (asset) si coincide en PPU y pivote; si no, crea uno en memoria.
    public static Sprite Spr(string path, float ppu = 160f, float px = 0.5f, float py = 0.5f)
    {
        string key = path + "|" + ppu + "|" + px + "|" + py;
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;
        Sprite asset = Resources.Load<Sprite>(path);
        if (asset != null && Mathf.Abs(asset.pixelsPerUnit - ppu) < 0.05f)
        {
            Vector2 pv = new Vector2(asset.pivot.x / asset.rect.width, asset.pivot.y / asset.rect.height);
            if ((pv - new Vector2(px, py)).sqrMagnitude < 0.0004f) { cache[key] = asset; return asset; }
        }
        Texture2D t = Tex(path);
        s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(px, py), ppu, 0, SpriteMeshType.FullRect);
        s.name = path;
        cache[key] = s;
        return s;
    }

    public static void ClearCache() { cache.Clear(); texCache.Clear(); spriteMat = null; noFriction = null; }

    static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    public static Texture2D Tex(string path)
    {
        Texture2D t;
        if (texCache.TryGetValue(path, out t) && t != null) return t;
        t = Resources.Load<Texture2D>(path);
        if (t == null)
        {
            Debug.LogWarning("[Chatarra] Falta el recurso: " + path);
            t = Texture2D.whiteTexture;
        }
        texCache[path] = t;
        return t;
    }

    public static T GetOrAdd<T>(GameObject g) where T : Component
    {
        T c = g.GetComponent<T>();
        if (c == null) c = g.AddComponent<T>();
        return c;
    }

    /// Hijo con ese nombre (lo crea si no existe).
    public static Transform Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) return t;
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    static PhysicsMaterial2D noFriction;
    public static PhysicsMaterial2D NoFriction
    {
        get
        {
            if (noFriction == null) noFriction = Resources.Load<PhysicsMaterial2D>("Fisica/SinFriccion");
            if (noFriction == null) noFriction = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
            return noFriction;
        }
    }

    public static Font Font
    {
        get
        {
            if (font != null) return font;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
            if (font == null)
            {
                try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { font = null; }
            }
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            return font;
        }
    }

    public static Material SpriteMat
    {
        get
        {
            if (spriteMat != null) return spriteMat;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Unlit/Transparent");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            spriteMat = new Material(sh);
            return spriteMat;
        }
    }

    public static Material TexMat(string path, Color tint)
    {
        Material m = new Material(SpriteMat);
        Texture2D t = Tex(path);
        t.wrapMode = TextureWrapMode.Repeat;
        m.mainTexture = t;
        m.color = tint;
        return m;
    }
}

/// Audio del juego: efectos (Resources/Audio/Sfx) y música (Resources/Audio/Musica).
/// Si falta un archivo se usa un sonido sintetizado de respaldo.
public static class Sfx
{
    static Dictionary<string, AudioClip> clips;
    static readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();
    static AudioSource[] pool; static int poolIdx;
    static AudioSource musA, musB, jingle, loopSrc;
    static bool musOnA = true;
    static string currentMusic = "";
    static float duck = 1f;
    static MonoBehaviour host;
    public static float master = 0.8f, sfx = 0.9f, mus = 0.6f;
    static System.Random rng = new System.Random(7);
    const int SR = 22050;

    static readonly Dictionary<string, string> alias = new Dictionary<string, string> { { "enemigo", "enemigo_disparo" } };

    static float Noise() { return (float)(rng.NextDouble() * 2 - 1); }
    static float Sq(float ph) { return (ph % 1f) < 0.5f ? 1f : -1f; }

    static AudioClip Make(string name, float dur, System.Func<float, float> f)
    {
        int n = (int)(SR * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) { float t = (float)i / SR; d[i] = Mathf.Clamp(f(t) * (1f - t / dur), -1f, 1f) * 0.5f; }
        AudioClip c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    public static void Init(MonoBehaviour owner)
    {
        if (clips != null && host != null) return;
        currentMusic = ""; musOnA = true; duck = 1f; lastPlay.Clear();
        GameObject go = new GameObject("Audio");
        Object.DontDestroyOnLoad(go);
        MonoBehaviour h = go.AddComponent<AudioHost>();
        host = h;
        clips = new Dictionary<string, AudioClip>();
        foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Sfx")) clips[c.name] = c;
        foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Musica")) clips["m_" + c.name] = c;
        // respaldos sintetizados
        Fallback("disparo", 0.12f, t => Sq(t * (900 - 4000 * t)) * 0.5f);
        Fallback("explosion", 0.7f, t => Noise() * (0.9f - t));
        Fallback("salto", 0.15f, t => Sq(t * (300 + 2500 * t)) * 0.35f);
        Fallback("menu", 0.06f, t => Sq(t * 1500) * 0.25f);
        Fallback("aceptar", 0.15f, t => Sq(t * (t < 0.06f ? 990 : 1480)) * 0.3f);
        pool = new AudioSource[12];
        for (int i = 0; i < pool.Length; i++) { pool[i] = h.gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
        musA = NewSource(h, true); musB = NewSource(h, true); jingle = NewSource(h, false); loopSrc = NewSource(h, true);
        Load();
        Debug.Log("[Chatarra] Audio cargado: " + clips.Count + " sonidos.");
    }

    static AudioSource NewSource(MonoBehaviour h, bool loop)
    {
        AudioSource a = h.gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false; a.loop = loop; a.volume = 0;
        return a;
    }

    static void Fallback(string n, float d, System.Func<float, float> f) { if (!clips.ContainsKey(n)) clips[n] = Make(n, d, f); }

    /// Reproduce un efecto. pitchVar da variación aleatoria de tono para que no suene repetitivo.
    public static void Play(string name, float vol = 1f, float pitchVar = 0.06f, float minGap = 0.03f)
    {
        if (clips == null || pool == null) return;
        string a;
        if (alias.TryGetValue(name, out a)) name = a;
        AudioClip c;
        if (!clips.TryGetValue(name, out c)) return;
        float now = Time.unscaledTime, last;
        if (lastPlay.TryGetValue(name, out last) && now - last < minGap) return;
        lastPlay[name] = now;
        AudioSource s = pool[poolIdx];
        poolIdx = (poolIdx + 1) % pool.Length;
        s.pitch = 1f + (float)(rng.NextDouble() * 2 - 1) * pitchVar;
        s.PlayOneShot(c, vol * sfx * master);
    }

    /// Música en bucle con fundido cruzado. Nombres: menu, nivel1..nivel5, jefe, jefe_final.
    public static void Music(string name, float fade = 0.8f)
    {
        if (clips == null || name == currentMusic) return;
        currentMusic = name;
        AudioClip c = null;
        if (!string.IsNullOrEmpty(name)) clips.TryGetValue("m_" + name, out c);
        AudioSource from = musOnA ? musA : musB, to = musOnA ? musB : musA;
        musOnA = !musOnA;
        host.StartCoroutine(Fade(from, to, c, fade));
    }

    static System.Collections.IEnumerator Fade(AudioSource from, AudioSource to, AudioClip c, float time)
    {
        if (c != null) { to.clip = c; to.volume = 0; to.time = 0; to.Play(); }
        float t = 0, v0 = from.volume;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / time);
            from.volume = v0 * (1 - k);
            if (c != null) to.volume = MusicVol * k;
            yield return null;
        }
        from.Stop();
        if (c != null) to.volume = MusicVol;
    }

    static float MusicVol { get { return mus * master * duck * 0.8f; } }

    public static void StopMusic(float fade = 0.5f) { Music("", fade); }

    /// Jingle corto (victoria, game over, inicio de nivel). Detiene la música.
    public static void Jingle(string name)
    {
        if (clips == null) return;
        AudioClip c;
        if (!clips.TryGetValue("m_" + name, out c)) return;
        StopMusic(0.2f);
        jingle.Stop();
        jingle.clip = c; jingle.volume = mus * master; jingle.loop = false; jingle.Play();
    }

    /// Baja la música (pausa) sin detenerla.
    public static void Duck(bool on)
    {
        duck = on ? 0.3f : 1f;
        AudioSource cur = musOnA ? musA : musB;
        if (cur.isPlaying) cur.volume = MusicVol;
    }

    /// Sonido continuo (motor del vehículo). pitch según la velocidad.
    public static void Loop(string name, bool on, float pitch = 1f, float vol = 0.6f)
    {
        if (loopSrc == null) return;
        AudioClip c;
        if (!on || !clips.TryGetValue(name, out c)) { loopSrc.Stop(); return; }
        if (loopSrc.clip != c) loopSrc.clip = c;
        loopSrc.pitch = pitch;
        loopSrc.volume = vol * sfx * master;
        if (!loopSrc.isPlaying) loopSrc.Play();
    }

    public static void MusicOn(bool on, float pitch = 1f) { if (!on) StopMusic(); }

    public static void Apply()
    {
        AudioSource cur = musOnA ? musA : musB;
        if (cur != null && cur.isPlaying) cur.volume = MusicVol;
        PlayerPrefs.SetFloat("vol_master", master);
        PlayerPrefs.SetFloat("vol_sfx", sfx);
        PlayerPrefs.SetFloat("vol_mus", mus);
    }

    static void Load()
    {
        master = PlayerPrefs.GetFloat("vol_master", 0.8f);
        sfx = PlayerPrefs.GetFloat("vol_sfx", 0.9f);
        mus = PlayerPrefs.GetFloat("vol_mus", 0.6f);
    }
}

/// Objeto propio para las corrutinas de audio (fundidos), independiente del resto del juego.
public class AudioHost : MonoBehaviour { }
