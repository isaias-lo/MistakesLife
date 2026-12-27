#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>Los sonidos de la interfaz (docs/archivo/diseno-app.md, versión 4: "cada cosa suena").</summary>
    public enum Sound
    {
        /// <summary>Abrir la libreta o cambiar de hoja: una hoja que se da vuelta.</summary>
        PageTurn,

        /// <summary>Una nota azul: toque de lápiz.</summary>
        PencilTap,

        /// <summary>Una nota roja: golpe grave y seco.</summary>
        RedMark,

        /// <summary>Aprobar el semestre o el año: dos notas que suben.</summary>
        Approved,

        /// <summary>Repetir: dos notas que bajan.</summary>
        Repeat,

        /// <summary>Tocar a alguien: clic suave de foto.</summary>
        PhotoClick,

        /// <summary>Alguien se fue: puerta que se cierra lejos.</summary>
        DoorFar,

        /// <summary>Pagar (el arancel, una cuenta): caja registradora apagada.</summary>
        Register,

        /// <summary>El botón amarillo: golpe de madera firme.</summary>
        WoodKnock,

        /// <summary>Una respuesta correcta al estudiar: lápiz claro y la barra que sube con dos notas cortas.</summary>
        Correct,

        /// <summary>Una prueba anunciada en tus ramos: una campanita de colegio, una sola vez.</summary>
        SchoolBell,

        /// <summary>El timbre "Registrado": la almohadilla de tinta y el golpe seco sobre el papel.</summary>
        Stamp,

        /// <summary>Llega una "Última hora": tres golpes cortos de teletipo.</summary>
        Breaking,

        /// <summary>Llega una buena noticia: tres notas claras que suben.</summary>
        GoodNews,

        /// <summary>Tomar un recorte de diario: el papel que cruje corto.</summary>
        Clipping,

        // Idea 11 de los logos: cada app suena distinto cuando llega su aviso (siempre con el aviso
        // escrito en pantalla: nada depende solo del sonido).

        /// <summary>Mensajito: dos burbujas cortas que suben.</summary>
        MessagePop,

        /// <summary>Correo: un soplido suave, la carta que entra.</summary>
        MailWhoosh,

        /// <summary>Llamadas: dos pulsos cortos del timbre del teléfono.</summary>
        CallRing,

        /// <summary>Flechazo: dos latidos graves y una nota clara.</summary>
        Heartbeat,

        /// <summary>MiTubo: dos notas que suben, como darle a reproducir.</summary>
        VideoPlay,

        /// <summary>Sonar: tres notas rápidas, un pedacito de melodía.</summary>
        MusicNotes,

        /// <summary>Mercado: dos golpes de teletipo y una nota alta, la pizarra que cambia.</summary>
        MarketTicker,

        /// <summary>Vacante y Laburo: el broche del maletín, dos clics y un golpe grave.</summary>
        JobLatch,

        /// <summary>Mi Techo y Mudate: dos golpes en la puerta.</summary>
        HomeKnock,

        /// <summary>Tocar cualquier botón que no tiene su propio sonido: la yema del dedo sobre papel grueso.</summary>
        Tap,

        /// <summary>El nombre del juego cae en la portada: un golpe hondo y dos notas que quedan sonando (idea 71).</summary>
        Entrance,
    }

    /// <summary>
    /// Toca los sonidos cortos de la interfaz, siempre con una vibración leve. No hay archivos de
    /// audio: cada sonido se arma por código (tonos y ruido con su forma), igual que las piezas de
    /// la interfaz se dibujan sin imágenes. Para cambiar cómo suena algo se cambia solo su caso en
    /// <see cref="Build"/>; quien lo toca no se entera. Más adelante se pueden reemplazar por
    /// grabaciones reales con el mismo nombre.
    /// </summary>
    public static class Sounds
    {
        private const int Rate = 44100;

        private static readonly Dictionary<Sound, AudioClip> Clips = new Dictionary<Sound, AudioClip>();
        private static AudioSource? _source;

        /// <summary>Si suenan (el volumen y la vibración se eligen en Configuración, ver <see cref="Settings"/>).</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>El cuadro en que sonó lo último, para no sumar el toque de un botón a un sonido propio.</summary>
        public static int LastFrame { get; private set; } = -1;

        /// <summary>Toca un sonido y da una vibración leve.</summary>
        public static void Play(Sound sound)
        {
            Emit(sound, 0.7f);
            LastFrame = Time.frameCount;
            if (sound == Sound.Breaking)
            {
                SoundScape.Hush();
            }

            if (Enabled && Application.isPlaying)
            {
                Haptics.Light();
            }
        }

        /// <summary>El toque de un botón común: más suave que los demás y sin vibrar, porque pasa a cada rato.</summary>
        public static void Tap() => Emit(Sound.Tap, 0.45f);

        private static void Emit(Sound sound, float loudness)
        {
            // Fuera del juego (las capturas automáticas corren en el editor) no suena nada.
            if (!Enabled || !Application.isPlaying)
            {
                return;
            }

            if (_source == null)
            {
                var go = new GameObject("Sonidos de la interfaz");
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
            }

            if (!Clips.TryGetValue(sound, out AudioClip? clip))
            {
                clip = Build(sound);
                Clips[sound] = clip;
            }

            // El volumen de los efectos se elige en Configuración (Básico); apagado no suena, pero vibra si se quiere.
            float volume = Settings.VolumeFactor;
            if (volume > 0f)
            {
                _source.PlayOneShot(clip, loudness * volume);
            }
        }

        /// <summary>
        /// El sonido del aviso de una app (idea 11 de los logos, aprobada por Isaias el 07-12-2026): así se
        /// sabe de dónde viene sin mirar, como en un celular de verdad. El aviso escrito sale igual.
        /// </summary>
        public static Sound ForApp(string appId) => appId switch
        {
            "app.mensajito" => Sound.MessagePop,
            "app.correo" => Sound.MailWhoosh,
            "app.llamadas" => Sound.CallRing,
            "app.flechazo" => Sound.Heartbeat,
            "app.instante" => Sound.PhotoClick,
            "app.mitubo" => Sound.VideoPlay,
            "app.sonar" => Sound.MusicNotes,
            "app.banco" => Sound.Register,
            "app.mercado" => Sound.MarketTicker,
            "app.vacante" => Sound.JobLatch,
            "app.mi_techo" => Sound.HomeKnock,
            _ => Sound.PencilTap,
        };

        /// <summary>Arma el sonido: cada uno dura menos de medio segundo y tiene su propia forma.</summary>
        private static AudioClip Build(Sound sound)
        {
            float[] samples = sound switch
            {
                // Ruido que sube y baja, filtrado: el roce del papel.
                Sound.PageTurn => Noise(0.22f, 0.35f, t => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.22f)), 7),
                // Clic agudo y muy corto, con un poco de madera.
                Sound.PencilTap => Mix(Noise(0.03f, 0.5f, t => Decay(t, 90f), 2), Tone(0.06f, 1800f, 0.25f, t => Decay(t, 70f))),
                // Golpe grave y seco.
                Sound.RedMark => Mix(Tone(0.18f, 95f, 0.9f, t => Decay(t, 22f)), Noise(0.04f, 0.3f, t => Decay(t, 60f), 4)),
                // Dos notas que suben (do y sol).
                Sound.Approved => Then(Tone(0.14f, 523f, 0.45f, t => Decay(t, 14f)), Tone(0.26f, 784f, 0.45f, t => Decay(t, 9f))),
                // Dos notas que bajan.
                Sound.Repeat => Then(Tone(0.14f, 440f, 0.45f, t => Decay(t, 14f)), Tone(0.26f, 311f, 0.45f, t => Decay(t, 9f))),
                // Clic de foto: dos golpecitos muy juntos.
                Sound.PhotoClick => Then(Noise(0.02f, 0.45f, t => Decay(t, 120f), 1), Noise(0.05f, 0.35f, t => Decay(t, 80f), 1)),
                // Puerta lejos: golpe grave, apagado y suave.
                Sound.DoorFar => Mix(Tone(0.35f, 70f, 0.5f, t => Decay(t, 9f)), Noise(0.3f, 0.12f, t => Decay(t, 12f), 12)),
                // Caja registradora apagada: el cajón (ruido) y una campanita lejana.
                Sound.Register => Mix(Noise(0.08f, 0.35f, t => Decay(t, 40f), 3), Then(Silence(0.05f), Tone(0.3f, 1320f, 0.18f, t => Decay(t, 12f)))),
                // Madera firme: tono medio que se apaga rápido.
                Sound.WoodKnock => Mix(Tone(0.12f, 220f, 0.7f, t => Decay(t, 35f)), Tone(0.08f, 660f, 0.25f, t => Decay(t, 50f))),
                // Lápiz claro y dos notas cortas que suben (mi y la): acertaste.
                Sound.Correct => Mix(Noise(0.03f, 0.45f, t => Decay(t, 90f), 2), Then(Tone(0.08f, 659f, 0.35f, t => Decay(t, 22f)), Tone(0.16f, 880f, 0.35f, t => Decay(t, 14f)))),
                // Campanita de colegio: una nota alta con su armónico que se apaga lento.
                Sound.SchoolBell => Mix(Tone(0.45f, 1568f, 0.22f, t => Decay(t, 7f)), Tone(0.45f, 3136f, 0.08f, t => Decay(t, 10f))),
                // Timbre: la almohadilla (ruido suave), una pausa mínima y el golpe grave sobre la mesa.
                Sound.Stamp => Then(Noise(0.05f, 0.2f, t => Decay(t, 50f), 6), Then(Silence(0.04f), Mix(Tone(0.2f, 80f, 0.95f, t => Decay(t, 20f)), Noise(0.05f, 0.4f, t => Decay(t, 70f), 3)))),
                // Teletipo: tres golpes metálicos cortos, parejos.
                Sound.Breaking => Then(Tick(), Then(Silence(0.05f), Then(Tick(), Then(Silence(0.05f), Tick())))),
                // Tres notas que suben (do, mi, sol).
                Sound.GoodNews => Then(Tone(0.1f, 523f, 0.4f, t => Decay(t, 18f)), Then(Tone(0.1f, 659f, 0.4f, t => Decay(t, 18f)), Tone(0.28f, 784f, 0.45f, t => Decay(t, 8f)))),
                // Papel que cruje: dos roces cortos.
                Sound.Clipping => Then(Noise(0.06f, 0.35f, t => Decay(t, 45f), 3), Noise(0.1f, 0.3f, t => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.1f)), 5)),
                // Idea 11 de los logos: el sonido de cada app.
                Sound.MessagePop => Then(Tone(0.06f, 880f, 0.4f, t => Decay(t, 40f)), Tone(0.1f, 1175f, 0.4f, t => Decay(t, 28f))),
                Sound.MailWhoosh => Mix(Noise(0.28f, 0.3f, t => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.28f)), 3), Then(Silence(0.18f), Tone(0.16f, 1047f, 0.15f, t => Decay(t, 16f)))),
                Sound.CallRing => Then(Mix(Tone(0.12f, 440f, 0.3f, t => 1f), Tone(0.12f, 480f, 0.3f, t => 1f)), Then(Silence(0.06f), Mix(Tone(0.12f, 440f, 0.3f, t => 1f), Tone(0.12f, 480f, 0.3f, t => 1f)))),
                Sound.Heartbeat => Then(Tone(0.1f, 65f, 0.9f, t => Decay(t, 30f)), Then(Tone(0.14f, 60f, 0.8f, t => Decay(t, 26f)), Tone(0.24f, 988f, 0.25f, t => Decay(t, 12f)))),
                Sound.VideoPlay => Then(Tone(0.08f, 587f, 0.4f, t => Decay(t, 25f)), Tone(0.2f, 880f, 0.4f, t => Decay(t, 12f))),
                Sound.MusicNotes => Then(Tone(0.08f, 440f, 0.35f, t => Decay(t, 22f)), Then(Tone(0.08f, 523f, 0.35f, t => Decay(t, 22f)), Tone(0.22f, 659f, 0.4f, t => Decay(t, 10f)))),
                Sound.MarketTicker => Then(Tick(), Then(Silence(0.04f), Then(Tick(), Then(Silence(0.03f), Tone(0.18f, 1397f, 0.25f, t => Decay(t, 14f)))))),
                Sound.JobLatch => Then(Tick(), Then(Silence(0.03f), Then(Tick(), Tone(0.16f, 110f, 0.6f, t => Decay(t, 24f))))),
                Sound.HomeKnock => Then(Mix(Tone(0.1f, 180f, 0.7f, t => Decay(t, 40f)), Noise(0.03f, 0.3f, t => Decay(t, 80f), 4)), Then(Silence(0.08f), Mix(Tone(0.12f, 180f, 0.7f, t => Decay(t, 40f)), Noise(0.03f, 0.3f, t => Decay(t, 80f), 4)))),
                // Dedo sobre papel: un golpecito medio y un roce, sin nota que canse.
                Sound.Tap => Mix(Tone(0.05f, 420f, 0.4f, t => Decay(t, 85f)), Noise(0.03f, 0.35f, t => Decay(t, 130f), 3)),
                Sound.Entrance => Mix(Tone(0.45f, 62f, 0.9f, t => Decay(t, 9f)), Then(Silence(0.09f), Then(Tone(0.12f, 392f, 0.35f, t => Decay(t, 14f)), Tone(0.6f, 587f, 0.4f, t => Decay(t, 5f))))),
                _ => Silence(0.01f),
            };

            AudioClip clip = AudioClip.Create("Sonido " + sound, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>Un golpe de teletipo: clic de metal muy corto.</summary>
        private static float[] Tick() => Mix(Noise(0.025f, 0.5f, t => Decay(t, 110f), 2), Tone(0.05f, 1250f, 0.3f, t => Decay(t, 60f)));

        private static float Decay(float t, float speed) => Mathf.Exp(-t * speed);

        private static float[] Tone(float seconds, float frequency, float volume, System.Func<float, float> shape)
        {
            var samples = new float[(int)(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * volume * shape(t) * Edge(i, samples.Length);
            }

            return samples;
        }

        /// <summary>Ruido suavizado (más suave cuanto más grande <paramref name="smooth"/>). Siempre el mismo: la semilla es fija.</summary>
        private static float[] Noise(float seconds, float volume, System.Func<float, float> shape, int smooth)
        {
            uint state = 7u;
            var samples = new float[(int)(seconds * Rate)];
            float last = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                state = (state * 1664525u) + 1013904223u;
                float white = (state >> 8) / 8388608f - 1f;
                last += (white - last) / Mathf.Max(1, smooth);
                samples[i] = last * volume * shape(t) * Edge(i, samples.Length) * Mathf.Sqrt(smooth);
            }

            return samples;
        }

        private static float[] Silence(float seconds) => new float[(int)(seconds * Rate)];

        /// <summary>Entra y sale en 2 ms, para que no haga clic al empezar ni al terminar.</summary>
        private static float Edge(int i, int length)
        {
            const int Fade = Rate / 500;
            return Mathf.Clamp01(Mathf.Min(i, length - 1 - i) / (float)Fade);
        }

        private static float[] Mix(float[] a, float[] b)
        {
            var samples = new float[Mathf.Max(a.Length, b.Length)];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = Mathf.Clamp((i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f), -1f, 1f);
            }

            return samples;
        }

        private static float[] Then(float[] a, float[] b)
        {
            var samples = new float[a.Length + b.Length];
            a.CopyTo(samples, 0);
            b.CopyTo(samples, a.Length);
            return samples;
        }
    }
}
