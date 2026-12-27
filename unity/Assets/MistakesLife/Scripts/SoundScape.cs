#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La música, el sonido del lugar y el toque de los botones (D16b, idea 4 aprobada por Isaias el
    /// 26-12-2026: "Tu casa suena"). Mira qué se está viendo y elige qué se oye:
    /// <list type="bullet">
    /// <item>en el menú, su tema, que se repite;</item>
    /// <item>mientras vives, un tema suave que termina, deja un silencio largo y vuelve con otro, para no cansar;</item>
    /// <item>el fondo del lugar que muestra el 3D (<see cref="HomeScene.Heard"/>), con detalles sueltos al azar:
    /// loza, un auto, un pajarito.</item>
    /// </list>
    /// Los archivos están en Resources/Sonido y se arman con tools/sonido (son obra del proyecto). Si falta
    /// uno, simplemente no suena. Nada del juego depende de oírlo. El azar de aquí es solo de sonido: no
    /// toca la vida del jugador.
    /// </summary>
    public sealed class SoundScape : MonoBehaviour
    {
        /// <summary>El sonido de una casa donde vive más gente: la tele en la otra pieza y la calle.</summary>
        public const string Home = "casa";

        /// <summary>Una pieza callada: si vives solo, una casa en venta o una oficina de trámites.</summary>
        public const string QuietRoom = "casa_vacia";

        /// <summary>La calle de tu barrio.</summary>
        public const string Street = "barrio";

        /// <summary>Una sala de clases.</summary>
        public const string Classroom = "sala";

        private const string Park = "parque";
        private const string Office = "oficina";
        private const string Cafe = "cafe";
        private const string Crowd = "gente";

        private const string Folder = "Sonido/";
        private const string MenuTheme = "musica.menu";
        private const float MenuVolume = 0.95f;
        private const float LifeVolume = 0.7f;
        private const float MusicFade = 1.6f;
        private const float PlaceFade = 0.7f;

        /// <summary>Con "Leer en voz alta" encendido, todo baja para que la voz se entienda.</summary>
        private const float UnderVoice = 0.35f;

        private static readonly string[] LifeThemes = { "musica.vida_1", "musica.vida_2" };

        /// <summary>Lo que se oye de vez en cuando en cada lugar, y su volumen.</summary>
        private static readonly Dictionary<string, (string[] Clips, float Volume)> Details = new Dictionary<string, (string[], float)>
        {
            [Home] = (new[] { "detalle.loza_1", "detalle.loza_2", "detalle.loza_3", "detalle.auto_1" }, 0.4f),
            [QuietRoom] = (new[] { "detalle.auto_1", "detalle.auto_2", "detalle.pajaro_3" }, 0.25f),
            [Street] = (new[] { "detalle.auto_1", "detalle.auto_2", "detalle.pajaro_1", "detalle.pajaro_2" }, 0.7f),
            [Park] = (new[] { "detalle.pajaro_1", "detalle.pajaro_2", "detalle.pajaro_3" }, 0.7f),
            [Office] = (new[] { "detalle.telefono", "detalle.silla" }, 0.4f),
            [Classroom] = (new[] { "detalle.silla" }, 0.5f),
            [Cafe] = (new[] { "detalle.taza_1", "detalle.taza_2" }, 0.5f),
        };

        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private static SoundScape? _instance;

        private AudioSource _music = null!;
        private AudioSource _place = null!;
        private AudioSource _detail = null!;
        private Func<bool> _inMenu = () => true;
        private Func<string?> _where = () => null;

        private string? _theme;
        private float _musicLevel;
        private int _nextLife;
        private float _silence;
        private string? _heard;
        private float _placeLevel;
        private float _nextDetail;
        private Vector2? _pressed;

        /// <summary>
        /// Empieza a sonar siguiendo la pantalla. Se llama cada vez que se arma (también al cambiar de
        /// claro a oscuro): la música no se corta.
        /// </summary>
        /// <param name="inMenu">Si se está viendo el menú inicial.</param>
        /// <param name="where">Qué lugar se ve en el 3D (un nombre de esta clase).</param>
        public static void Follow(Func<bool> inMenu, Func<string?> where)
        {
            // Las capturas automáticas corren fuera del juego: ahí no suena nada.
            if (!Application.isPlaying)
            {
                return;
            }

            if (_instance == null)
            {
                var go = new GameObject("Musica y ambiente");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SoundScape>();
                _instance._music = Source(go);
                _instance._place = Source(go);
                _instance._detail = Source(go);
                _instance._place.loop = true;
                _instance._nextLife = Random.Range(0, LifeThemes.Length);
            }

            _instance._inMenu = inMenu;
            _instance._where = where;
        }

        /// <summary>
        /// Llega algo grave: la música se apaga sola y vuelve después de un buen rato, para que una mala
        /// noticia no suene con un tema alegre detrás. El lugar se sigue oyendo.
        /// </summary>
        public static void Hush()
        {
            if (_instance != null && _instance._theme != MenuTheme)
            {
                _instance._theme = null;
                _instance._silence = Random.Range(60f, 100f);
            }
        }

        /// <summary>Cómo suena una casa: con más gente hay tele y loza; si vives solo es más callada.</summary>
        public static string OfHome(int people) => people > 1 ? Home : QuietRoom;

        /// <summary>Cómo suena un trabajo, según el lugar que se dibuja (<see cref="OfficeBuilder.PlaceOf"/>).</summary>
        public static string OfWork(string place) => place switch
        {
            "oficina" => Office,
            "oficina_abierta" => Office,
            "oficina_cubiculos" => Office,
            "tienda" => Crowd,
            "restoran" => Cafe,
            "obra" => Street,
            _ => QuietRoom,
        };

        /// <summary>Cómo suena una salida, según su forma. Una notaría, un juzgado o una consulta quedan calladas.</summary>
        public static string OfOuting(string shape) => shape switch
        {
            "plaza" => Park,
            "parque" => Park,
            "cancha_futbol5" => Park,
            "mall" => Crowd,
            "gimnasio" => Crowd,
            "fonda" => Crowd,
            "junta_accionistas" => Crowd,
            "cesfam" => Crowd,
            "cafe" => Cafe,
            "bar" => Cafe,
            "casa" => Home,
            "casa_amigos" => Home,
            "colegio" => Classroom,
            "oficina" => Office,
            _ => QuietRoom,
        };

        private static AudioSource Source(GameObject go)
        {
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private void Update()
        {
            float seconds = Time.unscaledDeltaTime;
            float voice = Settings.ReadAloud ? UnderVoice : 1f;
            bool menu = _inMenu();
            UpdateMusic(menu, seconds, voice);
            UpdatePlace(menu ? null : _where(), seconds, voice);
        }

        private void UpdateMusic(bool menu, float seconds, float voice)
        {
            if (menu)
            {
                _theme = MenuTheme;
                _silence = 0f;
            }
            else if (_theme == MenuTheme)
            {
                // Se entra a la vida: el tema del menú se va y, tras un respiro, llega el de la vida.
                _theme = null;
                _silence = 6f;
            }
            else if (_theme != null && _musicLevel >= 1f && !_music.isPlaying && Application.isFocused)
            {
                // El tema terminó: un silencio largo antes del siguiente.
                _theme = null;
                _silence = Random.Range(45f, 100f);
            }
            else if (_theme == null && _musicLevel <= 0f)
            {
                _silence -= seconds;
                if (_silence <= 0f)
                {
                    _theme = LifeThemes[_nextLife];
                    _nextLife = (_nextLife + 1) % LifeThemes.Length;
                }
            }

            _musicLevel = Fade(_music, _theme, _musicLevel, seconds / MusicFade);
            _music.loop = _theme == MenuTheme;
            _music.volume = _musicLevel * (_music.clip != null && _music.clip.name == MenuTheme ? MenuVolume : LifeVolume) * Settings.MusicFactor * voice;
        }

        private void UpdatePlace(string? heard, float seconds, float voice)
        {
            if (heard != _heard)
            {
                _heard = heard;
                _nextDetail = Random.Range(5f, 12f);
            }

            float volume = Settings.AmbienceFactor * voice;
            _placeLevel = Fade(_place, heard == null ? null : "ambiente." + heard, _placeLevel, seconds / PlaceFade);
            _place.volume = _placeLevel * volume;
            if (heard == null || !Details.TryGetValue(heard, out (string[] Clips, float Volume) details))
            {
                return;
            }

            _nextDetail -= seconds;
            if (_nextDetail > 0f)
            {
                return;
            }

            _nextDetail = Random.Range(9f, 24f);
            AudioClip? clip = Resources.Load<AudioClip>(Folder + details.Clips[Random.Range(0, details.Clips.Length)]);
            if (clip != null && volume > 0f)
            {
                _detail.panStereo = Random.Range(-0.4f, 0.4f);
                _detail.PlayOneShot(clip, details.Volume * volume * Random.Range(0.7f, 1f));
            }
        }

        /// <summary>
        /// Lleva una fuente a lo que debe sonar: si suena otra cosa, primero la apaga de a poco, y recién
        /// en silencio cambia. Devuelve qué tan arriba va, de 0 a 1.
        /// </summary>
        private static float Fade(AudioSource source, string? wanted, float level, float step)
        {
            bool same = wanted != null && source.clip != null && source.clip.name == wanted;
            if (same && level > 0f)
            {
                return Mathf.Min(1f, level + step);
            }

            level = Mathf.Max(0f, level - step);
            if (level > 0f)
            {
                return level;
            }

            source.Stop();
            source.clip = wanted == null ? null : Resources.Load<AudioClip>(Folder + wanted);
            if (source.clip == null)
            {
                return 0f;
            }

            source.volume = 0f;
            source.Play();
            return Mathf.Min(1f, step);
        }

        /// <summary>
        /// El toque de los botones: todo lo que se toca suena, sin escribirlo botón por botón. Va después de
        /// que el botón hizo lo suyo: si ese botón ya tocó su propio sonido, este no se suma.
        /// </summary>
        private void LateUpdate()
        {
            if (Input.GetMouseButtonDown(0))
            {
                _pressed = OnButton(Input.mousePosition) ? (Vector2)Input.mousePosition : (Vector2?)null;
            }

            if (!Input.GetMouseButtonUp(0) || !_pressed.HasValue)
            {
                return;
            }

            // Si el dedo se corrió, estaba deslizando la lista y no tocando.
            float moved = ((Vector2)Input.mousePosition - _pressed.Value).magnitude;
            _pressed = null;
            EventSystem? events = EventSystem.current;
            if (events != null && moved <= events.pixelDragThreshold && Sounds.LastFrame != Time.frameCount)
            {
                Sounds.Tap();
            }
        }

        private static bool OnButton(Vector2 at)
        {
            EventSystem? events = EventSystem.current;
            if (events == null)
            {
                return false;
            }

            Hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = at }, Hits);
            if (Hits.Count == 0)
            {
                return false;
            }

            Button? button = Hits[0].gameObject.GetComponentInParent<Button>();
            return button != null && button.IsInteractable();
        }
    }
}
