#nullable enable

using System.Text.RegularExpressions;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Leer en voz alta (Configuración, Ver mejor, boceto CF2: "Con la voz de tu celular"). Usa el lector de
    /// texto a voz que ya trae Android (TextToSpeech), con la voz y la velocidad que el jugador eligió en
    /// su celular: el juego no trae voces propias ni manda nada a internet. En el editor y en otros
    /// sistemas no hace nada. Lee solo cuando el ajuste está encendido; cada lectura nueva corta la anterior.
    /// </summary>
    public static class Voice
    {
        private static readonly Regex Tags = new Regex("<[^>]+>");

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string? _waiting;
        private static AndroidJavaObject? _speaker;
        private static bool _starting;
        private static bool _ready;

        /// <summary>Android avisa aquí cuando el lector del celular quedó listo (o no hay ninguno).</summary>
        private sealed class Ready : AndroidJavaProxy
        {
            public Ready()
                : base("android.speech.tts.TextToSpeech$OnInitListener")
            {
            }

            // Lo llama Android con ese nombre exacto.
            public void onInit(int status)
            {
                _ready = status == 0 && _speaker != null;
                if (!_ready)
                {
                    return;
                }

                using (var spanish = new AndroidJavaObject("java.util.Locale", "es"))
                {
                    _speaker!.Call<int>("setLanguage", spanish);
                }

                string? waiting = _waiting;
                _waiting = null;
                if (waiting != null)
                {
                    Say(waiting);
                }
            }
        }
#endif

        /// <summary>Lee este texto si el jugador encendió "Leer en voz alta".</summary>
        public static void Read(string text)
        {
            if (!Settings.ReadAloud)
            {
                return;
            }

            string clean = Tags.Replace(text, string.Empty).Trim();
            if (clean.Length > 0)
            {
                Say(clean);
            }
        }

        /// <summary>Calla lo que se estaba leyendo (al apagar el ajuste o cerrar la carta).</summary>
        public static void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _waiting = null;
            if (_speaker != null && _ready)
            {
                _speaker.Call<int>("stop");
            }
#endif
        }

        private static void Say(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_ready)
            {
                _waiting = text;
                Start();
                return;
            }

            using (var extras = new AndroidJavaObject("android.os.Bundle"))
            {
                // 0 = QUEUE_FLUSH: lo nuevo corta lo anterior.
                _speaker!.Call<int>("speak", text, 0, extras, "mistakeslife");
            }
#else
            Debug.Log("Leer en voz alta (solo en el celular): " + text);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void Start()
        {
            if (_starting)
            {
                return;
            }

            _starting = true;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                // El lector se crea en el hilo de Android, que es donde avisa cuando está listo.
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    _speaker = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new Ready());
                }));
            }
        }
#endif
    }
}
