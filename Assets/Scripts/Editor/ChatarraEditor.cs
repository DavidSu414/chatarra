using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Importa las imágenes como Sprites con el tamaño (PPU) y pivote que usa el juego,
/// así se pueden guardar en prefabs y escenas.
public class ChatarraTextureImport : AssetPostprocessor
{
    public override uint GetVersion() { return 3; }

    public static void SettingsFor(string path, out float ppu, out Vector2 pivot)
    {
        string f = Path.GetFileNameWithoutExtension(path);
        ppu = 100f; pivot = new Vector2(0.5f, 0.5f);
        if (path.Contains("/Sprites/Player/")) { ppu = 160; pivot = new Vector2(0.5f, 0.03f); }
        else if (path.Contains("/Sprites/Enemigos/")) { ppu = 160; pivot = f.StartsWith("dron") || f.StartsWith("bombardero") ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.05f); }
        else if (path.Contains("/Sprites/Jefes/")) { ppu = 100; pivot = f.StartsWith("halcon") ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.04f); }
        else if (path.Contains("/Sprites/Items/"))
        {
            if (f == "prisionero") { ppu = 200; pivot = new Vector2(0.5f, 0.03f); }
            else if (f == "jaula") ppu = 130;
            else if (f == "punto_control") { ppu = 120; pivot = new Vector2(0.25f, 0.03f); }
            else ppu = 140;
        }
        else if (path.Contains("/Sprites/Vehiculo/")) { ppu = 110; pivot = new Vector2(0.5f, 0.05f); }
        else if (path.Contains("/Sprites/Proyectiles/")) ppu = f == "rayo" ? 100 : 160;
        else if (path.Contains("/Sprites/FX/")) ppu = f == "humo" ? 80 : 160;
        else if (path.Contains("/Backgrounds/"))
        {
            if (f.EndsWith("_cielo")) ppu = 1;
            else if (f.EndsWith("_lejos")) { ppu = 1024f / 90f; pivot = new Vector2(0.5f, 0f); }
            else if (f.EndsWith("_medio")) { ppu = 1024f / 46f; pivot = new Vector2(0.5f, 0f); }
            else if (f.EndsWith("_cerca")) { ppu = 1024f / 26f; pivot = new Vector2(0.5f, 0f); }
            else if (f.EndsWith("_plataforma")) { ppu = 64; pivot = new Vector2(0.5f, 0.95f); }
        }
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/")) return;
        TextureImporter ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = assetPath.Contains("_suelo") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        ti.maxTextureSize = 2048;
        float ppu; Vector2 pivot;
        SettingsFor(assetPath, out ppu, out pivot);
        TextureImporterSettings st = new TextureImporterSettings();
        ti.ReadTextureSettings(st);
        st.spriteMode = (int)SpriteImportMode.Single;
        st.spritePixelsPerUnit = ppu;
        st.spriteAlignment = (int)SpriteAlignment.Custom;
        st.spritePivot = pivot;
        st.spriteMeshType = SpriteMeshType.FullRect;
        st.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(st);
    }
}

/// Música en streaming (no ocupa memoria) y efectos cargados en memoria para que suenen al instante.
public class ChatarraAudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/Audio/")) return;
        AudioImporter ai = (AudioImporter)assetImporter;
        AudioImporterSampleSettings st = ai.defaultSampleSettings;
        if (assetPath.Contains("/Musica/"))
        {
            st.loadType = AudioClipLoadType.Streaming;
            st.compressionFormat = AudioCompressionFormat.Vorbis;
            st.quality = 0.6f;
        }
        else
        {
            st.loadType = AudioClipLoadType.DecompressOnLoad;
            st.compressionFormat = AudioCompressionFormat.ADPCM;
            ai.forceToMono = true;
        }
        ai.defaultSampleSettings = st;
    }
}

[InitializeOnLoad]
public static class ChatarraSetup
{
    const string ScenePath = "Assets/Scenes/Juego.unity";

    static ChatarraSetup()
    {
        EditorApplication.delayCall += EnsureScene;
    }

    [MenuItem("Chatarra/Crear o abrir escena principal")]
    public static void EnsureScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = 40;
                cam.transform.position = new Vector3(0, 2.6f, -13f);
                cam.transform.rotation = Quaternion.Euler(6, 0, 0);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.06f, 0.18f);
            }
            new GameObject("Juego").AddComponent<Game>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Chatarra] Escena principal creada en " + ScenePath + ". Pulsa Play para jugar.");
        }
        else if (EditorSceneManager.GetActiveScene().path != ScenePath && string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path))
        {
            EditorSceneManager.OpenScene(ScenePath);
        }
        PlayerSettings.productName = "Chatarra: El último protocolo";
        PlayerSettings.companyName = "Univalle";
    }

    [MenuItem("Chatarra/Borrar progreso guardado")]
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteAll();
        Debug.Log("[Chatarra] Progreso borrado.");
    }

    [MenuItem("Chatarra/Desbloquear todos los niveles")]
    public static void UnlockAll()
    {
        PlayerPrefs.SetInt("desbloqueado", 5);
        PlayerPrefs.Save();
        Debug.Log("[Chatarra] Niveles 1-5 desbloqueados.");
    }
}

/// Construye los prefabs y las escenas Nivel1..Nivel5 para poder ver y editar el juego en el editor.
public static class ChatarraBuilder
{
    const string PrefabDir = "Assets/Prefabs";
    const string SceneDir = "Assets/Scenes/Niveles";

    [InitializeOnLoadMethod]
    static void AutoBuild()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(SceneDir + "/Nivel1.unity")) BuildAll();
        };
    }

    [MenuItem("Chatarra/Construir prefabs y escenas de niveles", false, 0)]
    public static void BuildAll()
    {
        try
        {
            EditorUtility.DisplayProgressBar("Chatarra", "Importando sprites...", 0.05f);
            AssetDatabase.ImportAsset("Assets/Resources/Sprites", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/Resources/Backgrounds", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/Resources/UI", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Res.ClearCache();
            EnsurePhysicsMaterial();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorUtility.DisplayProgressBar("Chatarra", "Creando prefabs...", 0.2f);
            BuildPrefabs();

            Level.EnemyFactory = (k, pos, parent) => { Enemy e = Inst<Enemy>("Enemigos/" + k, parent); e.transform.position = pos; return e; };
            Level.CageFactory = (pos, parent) => { Cage c = Inst<Cage>("Objetos/Jaula", parent); c.transform.position = pos; return c; };
            Level.PickupFactory = (k, pos, parent) => { Pickup p = Inst<Pickup>("Objetos/" + k, parent); p.transform.position = pos; return p; };
            Level.CheckpointFactory = (pos, parent) => { Checkpoint c = Inst<Checkpoint>("Objetos/PuntoDeControl", parent); c.transform.position = pos; return c; };
            Level.VehicleFactory = (pos, parent) => { Vehicle v = Inst<Vehicle>("Objetos/MechaCarrito", parent); v.transform.position = pos; return v; };
            Level.PlayerFactory = (pos, parent) => { Player p = Inst<Player>("Personajes/R-07", parent); p.transform.position = pos; return p; };
            Level.BossFactory = (lv, x0, x1, gy, parent) => { Boss b = Inst<Boss>("Jefes/" + lv.jefe, parent); b.Place(x0, x1, gy); return b; };

            Directory.CreateDirectory(SceneDir);
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene("Assets/Scenes/Juego.unity", true) };
            foreach (LevelDef lv in LevelDef.Todos)
            {
                EditorUtility.DisplayProgressBar("Chatarra", "Construyendo nivel " + lv.num + ": " + lv.nombre, 0.3f + lv.num * 0.13f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Level.ClearMaterialCache();
                GameObject root = new GameObject("Nivel " + lv.num + " - " + lv.nombre);
                Level.Generate(lv, root.transform);
                string path = SceneDir + "/Nivel" + lv.num + ".unity";
                EditorSceneManager.SaveScene(scene, path);
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Chatarra] Listo: prefabs en " + PrefabDir + " y escenas en " + SceneDir + ". Abre una escena NivelN para editarla; pulsa Play en ella para probar ese nivel, o abre Juego.unity para jugar desde el menú.");
        }
        finally
        {
            Level.EnemyFactory = Enemy.Create; Level.CageFactory = Cage.Create; Level.PickupFactory = Pickup.Create;
            Level.CheckpointFactory = Checkpoint.Create; Level.VehicleFactory = Vehicle.Create; Level.PlayerFactory = Player.Create;
            Level.BossFactory = Boss.Create;
            EditorUtility.ClearProgressBar();
        }
        EditorSceneManager.OpenScene(SceneDir + "/Nivel1.unity");
        SceneView sv = SceneView.lastActiveSceneView;
        if (sv != null) { sv.in2DMode = false; sv.LookAt(new Vector3(10f, 2.5f, 0f), Quaternion.Euler(5f, 0f, 0f), 12f); }
    }

    static void EnsurePhysicsMaterial()
    {
        const string p = "Assets/Resources/Fisica/SinFriccion.physicsMaterial2D";
        if (File.Exists(p)) return;
        Directory.CreateDirectory("Assets/Resources/Fisica");
        AssetDatabase.CreateAsset(new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f }, p);
        AssetDatabase.SaveAssets();
    }

    static T Inst<T>(string prefab, Transform parent) where T : Component
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + prefab + ".prefab");
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        return g.GetComponent<T>();
    }

    static void Save(GameObject go, string rel)
    {
        string path = PrefabDir + "/" + rel + ".prefab";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        go.transform.position = Vector3.zero;
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static void BuildPrefabs()
    {
        GameObject r = new GameObject("R-07");
        r.AddComponent<Player>().Build();
        Save(r, "Personajes/R-07");
        foreach (EnemyKind k in System.Enum.GetValues(typeof(EnemyKind)))
            Save(Enemy.Create(k, Vector2.zero, null).gameObject, "Enemigos/" + k);
        foreach (BossKind k in System.Enum.GetValues(typeof(BossKind)))
        {
            GameObject b = new GameObject("Jefe_" + k);
            Boss bc = b.AddComponent<Boss>();
            bc.kind = k;
            bc.Build();
            Save(b, "Jefes/" + k);
        }
        foreach (Pickup.Kind k in System.Enum.GetValues(typeof(Pickup.Kind)))
            Save(Pickup.Create(k, Vector3.zero, null).gameObject, "Objetos/" + k);
        Save(Cage.Create(Vector2.zero, null).gameObject, "Objetos/Jaula");
        Save(Checkpoint.Create(Vector2.zero, null).gameObject, "Objetos/PuntoDeControl");
        Save(Vehicle.Create(Vector2.zero, null).gameObject, "Objetos/MechaCarrito");
        AssetDatabase.SaveAssets();
    }
}
