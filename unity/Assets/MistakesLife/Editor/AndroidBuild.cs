#nullable enable

using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MistakesLife.Unity.Editor
{
    /// <summary>
    /// Arma el juego para Android. Hay dos armados:
    /// - <see cref="Build"/>: el APK de prueba, para instalar directo en un celular
    ///   (.github/workflows/apk.yml y el menú "MistakesLife > Armar APK de prueba").
    /// - <see cref="BuildStore"/>: el paquete AAB que se sube a Google Play
    ///   (.github/workflows/tienda.yml y el menú "MistakesLife > Armar AAB para Google Play").
    /// Los dos usan el mismo nombre, id, versión mínima y objetivo de Android, para que
    /// lo que se prueba sea lo mismo que llega a la tienda. No es parte del juego.
    /// </summary>
    public static class AndroidBuild
    {
        /// <summary>La escena principal: vacía, porque la pantalla se arma sola desde código.</summary>
        public const string MainScene = "Assets/MistakesLife/Scenes/Main.unity";

        /// <summary>
        /// Nombre que se ve bajo el ícono del celular: "SoonLater", elegido por Isaias el 17-12-2026.
        /// En la ficha de Google Play el título es "SoonLater: Life Simulator"; bajo el ícono va solo
        /// "SoonLater" porque Android corta los nombres largos.
        /// </summary>
        public const string ProductName = "SoonLater";

        /// <summary>
        /// Nombre de quien publica. La cuenta de Google Play es personal (sin estudio), así que va
        /// el mismo nombre del juego.
        /// </summary>
        public const string CompanyName = "SoonLater";

        /// <summary>
        /// Id del paquete en Android: "com.soonlater.game", aprobado por Isaias el 17-12-2026
        /// (decisión 2 de docs/publicacion.md; cuenta personal, sin estudio en el id).
        /// Ojo: el primer AAB que se sube a Google Play deja este id fijo PARA SIEMPRE.
        /// </summary>
        public const string ApplicationId = "com.soonlater.game";

        /// <summary>
        /// Versión de Android a la que apunta el juego. Google Play exige 36 (Android 16)
        /// desde el 31-08-2026 y la sube cada año, normalmente en agosto.
        /// </summary>
        public const int TargetSdk = 36;

        /// <summary>Versión más vieja de Android que acepta el juego (26 = Android 8).</summary>
        public const int MinSdk = 26;

        private const string DefaultApkOutput = "Builds/Android/SoonLater.apk";
        private const string DefaultAabOutput = "Builds/Android/SoonLater.aab";

        [MenuItem("MistakesLife/Armar APK de prueba")]
        public static void BuildFromMenu() => Build();

        [MenuItem("MistakesLife/Armar AAB para Google Play")]
        public static void BuildStoreFromMenu() => BuildStore();

        /// <summary>
        /// Arma el APK de prueba (parámetro -executeMethod). Si hay llave de firma fija,
        /// la usa: así un APK nuevo se instala encima del anterior sin desinstalarlo.
        /// Si no la hay, Unity firma con su llave de prueba, como antes.
        /// </summary>
        public static void Build()
        {
            bool signed = ApplySigning(required: false);
            Run(appBundle: false, DefaultApkOutput, ".apk", signed);
        }

        /// <summary>
        /// Arma el AAB para Google Play (parámetro -executeMethod). Sin la llave de firma
        /// fija no se arma: Google Play rechazaría el archivo.
        /// </summary>
        public static void BuildStore()
        {
            bool signed = ApplySigning(required: true);
            if (!signed)
            {
                Fail("Falta la llave de firma: el AAB para Google Play no se arma sin ella. " +
                     "Ver 'Llave de firma' en docs/publicacion.md.");
                return;
            }

            Run(appBundle: true, DefaultAabOutput, ".aab", signed);
        }

        private static void Run(bool appBundle, string defaultOutput, string extension, bool signed)
        {
            EnsureMainScene();
            TextSetup.Ensure();
            ApplyCommonSettings();
            EditorUserBuildSettings.buildAppBundle = appBundle;

            string output = Argument("-customBuildPath") ?? defaultOutput;
            if (output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)
                || output.EndsWith(".aab", StringComparison.OrdinalIgnoreCase))
            {
                output = Path.ChangeExtension(output, extension);
            }
            else
            {
                output = Path.Combine(output, "MistakesLife" + extension);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
                // Solo el APK de prueba puede comprar de mentira en la Tienda (ver PurchaseStore); el AAB de Google Play, nunca.
                extraScriptingDefines = appBundle ? Array.Empty<string>() : new[] { "TIENDA_DE_PRUEBA" },
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"Armado {extension}: {report.summary.result}, {report.summary.totalSize} bytes en {output}. " +
                      $"Id {ApplicationId}, versión {PlayerSettings.bundleVersion} " +
                      $"(versionCode {PlayerSettings.Android.bundleVersionCode}), API objetivo {TargetSdk}, " +
                      (signed ? "firmado con la llave fija." : "firmado con la llave de prueba de Unity."));
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }

        /// <summary>Lo que es igual en el APK de prueba y en el AAB de la tienda.</summary>
        private static void ApplyCommonSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetSdk;

            // Cada subida a Google Play necesita un versionCode mayor que el anterior.
            // El armado de GitHub lo pasa con -androidVersionCode (número de la ejecución);
            // a mano en el computador queda el que tenga el proyecto.
            if (int.TryParse(Argument("-androidVersionCode"), out int versionCode) && versionCode > 0)
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;
            }

            // La versión que ve el jugador en la tienda ("0.1.12"), si el armado la pasa.
            string? version = Argument("-buildVersion");
            if (!string.IsNullOrWhiteSpace(version) && version != "none")
            {
                PlayerSettings.bundleVersion = version;
            }
        }

        /// <summary>
        /// Usa la llave de firma fija si el armado la trae. GitHub (game-ci) deja el archivo
        /// de la llave dentro de unity/ y pasa su nombre, su alias y sus claves como
        /// parámetros; las claves nunca se escriben en el proyecto.
        /// </summary>
        /// <returns>true si quedó firmando con la llave fija.</returns>
        private static bool ApplySigning(bool required)
        {
            string? keystore = Argument("-androidKeystoreName");
            string? keystorePass = Argument("-androidKeystorePass");
            string? alias = Argument("-androidKeyaliasName");
            string? aliasPass = Argument("-androidKeyaliasPass");

            bool complete = !string.IsNullOrEmpty(keystore) && File.Exists(keystore)
                && !string.IsNullOrEmpty(keystorePass)
                && !string.IsNullOrEmpty(alias)
                && !string.IsNullOrEmpty(aliasPass);

            if (!complete)
            {
                PlayerSettings.Android.useCustomKeystore = false;
                if (!required)
                {
                    Debug.Log("Sin llave de firma fija: el APK se firma con la llave de prueba de Unity.");
                }

                return false;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore!;
            PlayerSettings.Android.keystorePass = keystorePass!;
            PlayerSettings.Android.keyaliasName = alias!;
            PlayerSettings.Android.keyaliasPass = aliasPass!;
            return true;
        }

        private static void Fail(string message)
        {
            Debug.LogError(message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Crea la escena principal (con cámara) si todavía no existe.</summary>
        private static void EnsureMainScene()
        {
            if (File.Exists(MainScene))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(MainScene)!);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, MainScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
        }

        private static string? Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return null;
        }
    }
}
