using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MistakesLife.Unity.Editor
{
    /// <summary>
    /// Menú "MistakesLife > Actualizar núcleo y paquetes": corre tools/MistakesLife.UnityExport
    /// (necesita el SDK de .NET 8 instalado) y recarga los archivos.
    /// Vive en su propio ensamblado (MistakesLife.Unity.Setup), que no usa el núcleo:
    /// así funciona aunque el núcleo todavía no esté copiado en Unity.
    /// No es parte del juego: solo ayuda dentro del editor.
    /// </summary>
    public static class CoreExportMenu
    {
        /// <summary>Carpeta del repositorio (la que contiene unity/, core/ y packs/).</summary>
        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        [MenuItem("MistakesLife/Actualizar núcleo y paquetes")]
        public static void Export()
        {
            if (Run())
            {
                AssetDatabase.Refresh();
            }
        }

        /// <summary>Corre el exportador. Devuelve true si terminó bien.</summary>
        public static bool Run()
        {
            var start = new ProcessStartInfo("dotnet", "run --project tools/MistakesLife.UnityExport")
            {
                WorkingDirectory = RepoRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            try
            {
                using Process process = Process.Start(start)!;
                string output = process.StandardOutput.ReadToEnd();
                string errors = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode == 0)
                {
                    Debug.Log(output);
                    return true;
                }

                Debug.LogError(output + errors);
                return false;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                Debug.LogError("No encontré el comando dotnet. Instala el SDK de .NET 8 desde https://dotnet.microsoft.com/download.");
                return false;
            }
        }
    }
}
