using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Compila el ejecutable de Windows (64 bits) con la escena del juego.
public static class ConstruirWindows
{
    const string Salida = "Builds/Windows/SimulacroFICCT.exe";

    public static void Run()
    {
        bool soportado = BuildPipeline.IsBuildTargetSupported(
            BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        if (!soportado)
        {
            Debug.LogError("BUILD_WINDOWS FAIL: Windows Build Support no está instalado.");
            EditorApplication.Exit(1);
            return;
        }

        PlayerSettings.productName = "Simulacro FICCT";
        PlayerSettings.companyName = "FICCT";
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

        var escenas = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        // La escena del simulacro debe ser la primera.
        if (escenas.Length == 0 || escenas[0] != "Assets/Scenes/ficct_v1.unity")
        {
            escenas = new[] { "Assets/Scenes/ficct_v1.unity" }
                .Concat(escenas.Where(e => e != "Assets/Scenes/ficct_v1.unity"))
                .ToArray();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Salida));

        var opciones = new BuildPlayerOptions
        {
            scenes = escenas,
            locationPathName = Salida,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        Debug.Log("BUILD_WINDOWS: iniciando compilación con " + escenas.Length + " escena(s)");
        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        var resumen = reporte.summary;
        bool ok = resumen.result == BuildResult.Succeeded && File.Exists(Salida);

        Debug.Log($"BUILD_WINDOWS {(ok ? "PASS" : "FAIL")} resultado={resumen.result} " +
                  $"tamano={resumen.totalSize / (1024 * 1024)}MB errores={resumen.totalErrors} " +
                  $"duracion={resumen.totalTime} salida={Salida}");

        EditorApplication.Exit(ok ? 0 : 1);
    }
}
