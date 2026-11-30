#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Compila la versión web (WebGL) del juego, lista para GitHub Pages.
public static class ChatarraWebBuild
{
    public static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/WebGL"));

    [MenuItem("Chatarra/Compilar versión web (WebGL)", false, 50)]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("Chatarra", "Falta el módulo \"WebGL Build Support\".\nInstálalo desde Unity Hub → Installs → 6000.5 → Add modules.", "OK");
            return;
        }
        PlayerSettings.companyName = "David Suarez";
        PlayerSettings.productName = "Chatarra: El último protocolo";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;   // funciona en GitHub Pages sin cabeceras especiales
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.memorySize = 512;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = true;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) { ChatarraBuilder.BuildAll(); scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(); }
        Directory.CreateDirectory(OutDir);
        var opts = new BuildPlayerOptions { scenes = scenes, locationPathName = OutDir, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None };
        BuildReport r = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[Chatarra] WebGL: " + r.summary.result + " · " + (r.summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB · " + OutDir);
        if (r.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(OutDir);
    }
}
#endif
