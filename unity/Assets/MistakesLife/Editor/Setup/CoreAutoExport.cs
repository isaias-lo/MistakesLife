using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MistakesLife.Unity.Editor
{
    /// <summary>
    /// Al abrir Unity (o al recargar los scripts), revisa si faltan el núcleo compilado
    /// o el archivo de paquetes, o si core/ o packs/ cambiaron después de la última copia
    /// (por ejemplo, después de bajar cambios con git). Si es así, los vuelve a armar solo.
    /// Esos dos archivos no se guardan en git (ver docs/trabajo-en-paralelo.md).
    /// En GitHub (modo sin ventana) no hace nada: allá los arma el flujo antes de abrir Unity.
    /// </summary>
    [InitializeOnLoad]
    public static class CoreAutoExport
    {
        private const string DllPath = "Assets/Plugins/MistakesLife/MistakesLife.Core.dll";
        private const string BundlePath = "Assets/MistakesLife/Resources/packs.bundle.json";

        static CoreAutoExport()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            // Se hace después de que el editor termine de cargar, para no trabarlo al abrir.
            EditorApplication.delayCall += CheckAndExport;
        }

        private static void CheckAndExport()
        {
            string unity = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string dll = Path.Combine(unity, DllPath);
            string bundle = Path.Combine(unity, BundlePath);

            bool missing = !File.Exists(dll) || !File.Exists(bundle);
            if (!missing && !SourcesChangedSince(Oldest(dll, bundle)))
            {
                return;
            }

            Debug.Log(missing
                ? "Faltan el núcleo o los paquetes en Unity: los armo ahora (tarda unos segundos)."
                : "El núcleo o los paquetes cambiaron: los vuelvo a copiar en Unity.");

            if (CoreExportMenu.Run())
            {
                AssetDatabase.Refresh();
            }
        }

        private static DateTime Oldest(string a, string b)
        {
            DateTime ta = File.GetLastWriteTimeUtc(a);
            DateTime tb = File.GetLastWriteTimeUtc(b);
            return ta < tb ? ta : tb;
        }

        /// <summary>¿Hay algún .cs del núcleo o .json de paquetes más nuevo que la última copia?</summary>
        private static bool SourcesChangedSince(DateTime lastExport)
        {
            string repo = CoreExportMenu.RepoRoot;
            return NewerThan(Path.Combine(repo, "core", "MistakesLife.Core"), "*.cs", lastExport)
                || NewerThan(Path.Combine(repo, "packs"), "*.json", lastExport);
        }

        private static bool NewerThan(string folder, string pattern, DateTime time)
        {
            if (!Directory.Exists(folder))
            {
                return false;
            }

            foreach (string file in Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories))
            {
                string sep = Path.DirectorySeparatorChar.ToString();
                if (file.Contains(sep + "bin" + sep) || file.Contains(sep + "obj" + sep))
                {
                    continue;
                }

                if (File.GetLastWriteTimeUtc(file) > time)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
