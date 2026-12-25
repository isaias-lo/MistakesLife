#nullable enable

using System.IO;
using UnityEditor.Android;

namespace MistakesLife.Unity.Editor
{
    /// <summary>
    /// Leer en voz alta (<see cref="MistakesLife.Unity.Voice"/>) usa el lector de texto a voz del celular.
    /// Desde Android 11, una app tiene que declarar que lo va a buscar (elemento &lt;queries&gt; del
    /// manifiesto, guía "Package visibility" de Android); si no, el celular no se lo deja encontrar.
    /// Esto lo agrega al manifiesto que Unity arma, al armar el APK.
    /// </summary>
    public sealed class VoiceManifest : IPostGenerateGradleAndroidProject
    {
        private const string Queries =
            "  <queries>\n" +
            "    <intent>\n" +
            "      <action android:name=\"android.intent.action.TTS_SERVICE\" />\n" +
            "    </intent>\n" +
            "  </queries>\n";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest))
            {
                return;
            }

            string text = File.ReadAllText(manifest);
            if (text.Contains("android.intent.action.TTS_SERVICE"))
            {
                return;
            }

            int application = text.IndexOf("<application", System.StringComparison.Ordinal);
            int end = text.LastIndexOf("</manifest>", System.StringComparison.Ordinal);
            int at = application >= 0 ? application : end;
            if (at < 0)
            {
                return;
            }

            File.WriteAllText(manifest, text.Insert(at, Queries));
        }
    }
}
