#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>Qué tan grande se ve la letra de todo el juego (pestaña "Ver mejor" de Configuración).</summary>
    public enum LetterSize
    {
        /// <summary>Como viene.</summary>
        Normal = 0,

        /// <summary>Un poco más grande.</summary>
        Large = 1,

        /// <summary>Lo más grande que cabe sin romper las pantallas.</summary>
        Larger = 2,
    }

    /// <summary>
    /// Configuración del juego (P3a, bocetos aprobados por Isaias el 06-12-2026, docs/publicacion.md
    /// sección 5): lo que el jugador elige para su celular, aparte de la partida. Se guarda en el
    /// teléfono (PlayerPrefs) y cada cambio se aplica al tiro a quien lo usa: el volumen y la
    /// vibración a <see cref="Sounds"/>, la letra a <see cref="UiFactory.Label"/> y
    /// <see cref="Fonts.Get"/>, el movimiento a <see cref="Moves"/>. Nada de esto cambia las reglas
    /// de la vida: solo cómo se ve y cómo suena.
    /// </summary>
    public static class Settings
    {
        private const string VolumeKey = "ajuste_volumen";
        private const string MusicKey = "ajuste_musica";
        private const string AmbienceKey = "ajuste_ambiente";
        private const string BeforeSilenceKey = "ajuste_antes_del_silencio";
        private const string VibrationKey = "ajuste_vibracion";
        private const string MutedAppsKey = "ajuste_apps_calladas";
        private const string LetterKey = "ajuste_letra";
        private const string PrintedKey = "ajuste_letra_impresa";
        private const string StillKey = "ajuste_menos_movimiento";
        private const string ContrastKey = "ajuste_alto_contraste";
        private const string ReadAloudKey = "ajuste_leer_voz";
        private const string ColorFilterKey = "ajuste_filtro_color";
        private const string AskGoBackKey = "ajuste_preguntar_volver";
        private const string WarnDifficultKey = "ajuste_avisar_dificiles";
        private const string HelpLineKey = "ajuste_linea_ayuda";
        private const string NightModeKey = "ajuste_modo_noche";
        private const string FirstTimeKey = "ajuste_primera_vez";

        /// <summary>Cuánto crece la letra en cada tamaño.</summary>
        private static readonly float[] LetterScales = { 1f, 1.12f, 1.24f };

        /// <summary>Los cuatro niveles del volumen de los efectos: apagado, bajo, medio y alto.</summary>
        public static readonly float[] VolumeLevels = { 0f, 0.35f, 0.7f, 1f };

        private static HashSet<string>? _mutedApps;

        /// <summary>El volumen de los efectos, de 0 (apagado) a 3 (alto). Viene en alto.</summary>
        public static int Volume
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 3), 0, VolumeLevels.Length - 1);
            set => Save(VolumeKey, Mathf.Clamp(value, 0, VolumeLevels.Length - 1));
        }

        /// <summary>Lo que multiplica a cada sonido (0 si está apagado).</summary>
        public static float VolumeFactor => VolumeLevels[Volume];

        /// <summary>El volumen de la música, de 0 (apagada) a 3 (alto). Viene en medio: acompaña, no manda.</summary>
        public static int Music
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(MusicKey, 2), 0, VolumeLevels.Length - 1);
            set => Save(MusicKey, Mathf.Clamp(value, 0, VolumeLevels.Length - 1));
        }

        /// <summary>Lo que multiplica a la música (0 si está apagada).</summary>
        public static float MusicFactor => VolumeLevels[Music];

        /// <summary>El volumen del sonido de cada lugar (la casa, la calle, la sala), de 0 a 3. Viene en alto: ya es suave.</summary>
        public static int Ambience
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(AmbienceKey, 3), 0, VolumeLevels.Length - 1);
            set => Save(AmbienceKey, Mathf.Clamp(value, 0, VolumeLevels.Length - 1));
        }

        /// <summary>Lo que multiplica al sonido del lugar (0 si está apagado).</summary>
        public static float AmbienceFactor => VolumeLevels[Ambience];

        /// <summary>
        /// El interruptor de Pausa: apaga efectos, música y ambiente de un toque, y al encender vuelve cada
        /// uno a como estaba.
        /// </summary>
        public static bool SoundOn
        {
            get => Volume > 0 || Music > 0 || Ambience > 0;
            set
            {
                if (value == SoundOn)
                {
                    return;
                }

                if (value)
                {
                    int before = PlayerPrefs.GetInt(BeforeSilenceKey, 323);
                    Volume = before / 100;
                    Music = before / 10 % 10;
                    Ambience = before % 10;
                    return;
                }

                Save(BeforeSilenceKey, (Volume * 100) + (Music * 10) + Ambience);
                Volume = 0;
                Music = 0;
                Ambience = 0;
            }
        }

        /// <summary>Si el celular vibra corto al tocar y en los timbres. Viene encendido.</summary>
        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(VibrationKey, 1) == 1;
            set => Save(VibrationKey, value ? 1 : 0);
        }

        /// <summary>El tamaño de la letra. Viene normal.</summary>
        public static LetterSize Letter
        {
            get => (LetterSize)Mathf.Clamp(PlayerPrefs.GetInt(LetterKey, 0), 0, LetterScales.Length - 1);
            set => Save(LetterKey, (int)value);
        }

        /// <summary>Lo que multiplica a cada tamaño de letra de <see cref="TextSize"/>.</summary>
        public static float LetterScale => LetterScales[(int)Letter];

        /// <summary>Todo en letra impresa: la letra a mano (anotaciones cortas) se cambia por la del texto.</summary>
        public static bool PrintedOnly
        {
            get => PlayerPrefs.GetInt(PrintedKey, 0) == 1;
            set => Save(PrintedKey, value ? 1 : 0);
        }

        /// <summary>Modo oscuro: el azul Pacífico en vez del día claro. Viene en claro (elegido por Isaias el 26-12-2026).</summary>
        public static bool NightMode
        {
            get => PlayerPrefs.GetInt(NightModeKey, 0) == 1;
            set => Save(NightModeKey, value ? 1 : 0);
        }

        /// <summary>Alto contraste: textos grises con la tinta principal y bordes más marcados (boceto CF2).</summary>
        public static bool HighContrast
        {
            get => PlayerPrefs.GetInt(ContrastKey, 0) == 1;
            set
            {
                Save(ContrastKey, value ? 1 : 0);
                Apply();
            }
        }

        /// <summary>Leer en voz alta las cartas de los momentos con la voz del celular (boceto CF2).</summary>
        public static bool ReadAloud
        {
            get => PlayerPrefs.GetInt(ReadAloudKey, 0) == 1;
            set
            {
                Save(ReadAloudKey, value ? 1 : 0);
                if (!value)
                {
                    Voice.Stop();
                }
            }
        }

        /// <summary>Filtro de color de toda la pantalla para daltonismo (idea 35).</summary>
        public static ColorFilterMode ColorFilter
        {
            get => (ColorFilterMode)Mathf.Clamp(PlayerPrefs.GetInt(ColorFilterKey, 0), 0, 3);
            set
            {
                Save(ColorFilterKey, (int)value);
                Apply();
            }
        }

        /// <summary>Menos movimiento: todo aparece quieto y la portada muestra su imagen quieta.</summary>
        public static bool LessMotion
        {
            get => PlayerPrefs.GetInt(StillKey, 0) == 1;
            set
            {
                Save(StillKey, value ? 1 : 0);
                Apply();
            }
        }

        /// <summary>Preguntar antes de Volver al pasado (muy importante para Isaias). Viene encendido.</summary>
        public static bool AskBeforeGoBack
        {
            get => PlayerPrefs.GetInt(AskGoBackKey, 1) == 1;
            set => Save(AskGoBackKey, value ? 1 : 0);
        }

        /// <summary>Momentos difíciles: avisar antes de una muerte, un asalto o un diagnóstico grave (boceto CF4). Viene encendido.</summary>
        public static bool WarnDifficult
        {
            get => PlayerPrefs.GetInt(WarnDifficultKey, 1) == 1;
            set => Save(WarnDifficultKey, value ? 1 : 0);
        }

        /// <summary>Momentos difíciles: mostrar la línea de ayuda real del país en el aviso. Viene encendido.</summary>
        public static bool ShowHelpLine
        {
            get => PlayerPrefs.GetInt(HelpLineKey, 1) == 1;
            set => Save(HelpLineKey, value ? 1 : 0);
        }

        /// <summary>Si ya se respondieron las tres preguntas de la primera vez (idea 37).</summary>
        public static bool FirstTimeDone
        {
            get => PlayerPrefs.GetInt(FirstTimeKey, 0) == 1;
            set => Save(FirstTimeKey, value ? 1 : 0);
        }

        /// <summary>Si suena el aviso de esa app ("app.mensajito"). Todas suenan hasta que el jugador las calla.</summary>
        public static bool AppSounds(string appId) => !MutedApps().Contains(appId);

        /// <summary>Calla o deja sonar el aviso de una app (el aviso escrito baja igual).</summary>
        public static void SetAppSounds(string appId, bool sounds)
        {
            HashSet<string> muted = MutedApps();
            if (sounds)
            {
                muted.Remove(appId);
            }
            else
            {
                muted.Add(appId);
            }

            PlayerPrefs.SetString(MutedAppsKey, string.Join(";", muted));
            PlayerPrefs.Save();
        }

        /// <summary>Cuántas de esas apps suenan.</summary>
        public static int SoundingApps(IEnumerable<string> appIds)
        {
            int count = 0;
            foreach (string id in appIds)
            {
                if (AppSounds(id))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Un tamaño de <see cref="TextSize"/> con la letra elegida.</summary>
        public static int Scaled(int size) => Mathf.RoundToInt(size * LetterScale);

        /// <summary>"Volver a como venía" de la pestaña Básico (idea 32).</summary>
        public static void ResetBasic()
        {
            PlayerPrefs.DeleteKey(VolumeKey);
            PlayerPrefs.DeleteKey(MusicKey);
            PlayerPrefs.DeleteKey(AmbienceKey);
            PlayerPrefs.DeleteKey(BeforeSilenceKey);
            PlayerPrefs.DeleteKey(VibrationKey);
            PlayerPrefs.DeleteKey(MutedAppsKey);
            _mutedApps = null;
            PlayerPrefs.Save();
        }

        /// <summary>"Volver a como venía" de la pestaña Ver mejor (idea 32).</summary>
        public static void ResetSeeBetter()
        {
            PlayerPrefs.DeleteKey(LetterKey);
            PlayerPrefs.DeleteKey(PrintedKey);
            PlayerPrefs.DeleteKey(StillKey);
            PlayerPrefs.DeleteKey(ContrastKey);
            PlayerPrefs.DeleteKey(ReadAloudKey);
            PlayerPrefs.DeleteKey(ColorFilterKey);
            Voice.Stop();
            PlayerPrefs.Save();
            Apply();
        }

        /// <summary>
        /// Los perfiles de un toque de Ver mejor (idea 26, de la accesibilidad de The Last of Us Parte II):
        /// 0 como viene, 1 leer más fácil (letra grande e impresa, alto contraste), 2 todo quieto (menos movimiento).
        /// </summary>
        public static void ApplyProfile(int profile)
        {
            Letter = profile == 1 ? LetterSize.Large : LetterSize.Normal;
            PrintedOnly = profile == 1;
            HighContrast = profile == 1;
            LessMotion = profile == 2;
        }

        /// <summary>El perfil que calza con lo elegido ahora, o -1 si el jugador lo armó a su medida.</summary>
        public static int CurrentProfile()
        {
            if (Letter == LetterSize.Normal && !PrintedOnly && !HighContrast && !LessMotion)
            {
                return 0;
            }

            if (Letter == LetterSize.Large && PrintedOnly && HighContrast && !LessMotion)
            {
                return 1;
            }

            return Letter == LetterSize.Normal && !PrintedOnly && !HighContrast && LessMotion ? 2 : -1;
        }

        /// <summary>Aplica lo guardado a quien lo usa (se llama al abrir el juego y al cambiar algo).</summary>
        public static void Apply()
        {
            Theme.LightMode = !NightMode;
            Moves.Enabled = !LessMotion;
            Theme.HighContrast = HighContrast;
            ScreenFilter.Set(ColorFilter);
        }

        private static HashSet<string> MutedApps()
        {
            if (_mutedApps == null)
            {
                _mutedApps = new HashSet<string>();
                foreach (string id in PlayerPrefs.GetString(MutedAppsKey, string.Empty).Split(';'))
                {
                    if (id.Length > 0)
                    {
                        _mutedApps.Add(id);
                    }
                }
            }

            return _mutedApps;
        }

        private static void Save(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
}
