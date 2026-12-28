#nullable enable

using System;
using System.Collections.Generic;
using MistakesLife.Core.Content;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Configuración en una sola hoja (boceto A, elegido por Isaias el 27-12-2026, docs/publicacion.md sección 5):
    /// el día o la noche con tu casa de muestra, el sonido en barras, la letra y tres filas que abren una ventanita.
    /// Se abre desde la portada y desde Tu historia. Solo cambia cómo se ve y cómo suena el juego (<see cref="Settings"/>);
    /// la forma de vivir y lo que te detiene los guarda el núcleo, porque son de cada vida.
    /// </summary>
    public sealed class SettingsScreen
    {
        /// <summary>Las ventanitas que se abren sobre la hoja.</summary>
        public enum Window
        {
            /// <summary>Ninguna: solo la hoja.</summary>
            None,

            /// <summary>El sonido de los lugares y el aviso de cada app.</summary>
            Sounds,

            /// <summary>Ver y oír mejor: las ayudas para leer.</summary>
            SeeAndHear,

            /// <summary>Qué te detiene el tiempo, los momentos difíciles y preguntar antes de volver al pasado.</summary>
            Stops,

            /// <summary>Tu forma de vivir: Vida intensa o Vida ágil.</summary>
            Pace,

            /// <summary>La pregunta antes de dejar todo como venía.</summary>
            Reset,
        }

        /// <summary>Las apps que tienen sonido propio en sus avisos (idea 11 de los logos), en el orden del celular.</summary>
        public static readonly string[] SoundApps =
        {
            "app.correo", "app.mensajito", "app.llamadas", "app.instante", "app.flechazo", "app.mitubo",
            "app.sonar", "app.banco", "app.mercado", "app.vacante", "app.mi_techo",
        };

        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private RectTransform? _layer;
        private RectTransform _page = null!;
        private RectTransform _foot = null!;
        private RectTransform? _windowLayer;
        private ScrollRect? _windowScroll;
        private Window _window;
        private Texture? _photo;

        public SettingsScreen(Transform parent, ContentDatabase content)
        {
            _parent = parent;
            _content = content;
        }

        /// <summary>La vida en curso, o null desde la portada sin vida.</summary>
        public Func<LifePresenter?>? CurrentLife { get; set; }

        /// <summary>Saca la foto que muestra el día y la noche (tu casa, o el barrio si todavía no hay una vida).</summary>
        public Func<Texture?>? TakePhoto { get; set; }

        /// <summary>Se llama al cerrar, para que lo de atrás se vuelva a dibujar con lo elegido.</summary>
        public Action? Closed { get; set; }

        /// <summary>Se llama al elegir el modo claro u oscuro.</summary>
        public Action? ThemeChanged { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre Configuración, y encima una ventanita si se pide (para las capturas).</summary>
        public void Show(Window window = Window.None)
        {
            Ensure();
            _photo = TakePhoto?.Invoke();
            _window = window;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw();
            _page.GetComponentInParent<ScrollRect>().verticalNormalizedPosition = 1f;
        }

        public void Close()
        {
            if (_layer == null || !_layer.gameObject.activeSelf)
            {
                return;
            }

            Sounds.Play(Sound.WoodKnock);
            _layer.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        // ─── La hoja ───

        private void Draw()
        {
            LifePresenter? life = Living();
            UiFactory.Clear(_page);
            UiFactory.Clear(_foot);
            DrawMode();
            DrawSound();
            string[] sizes = { Text("ui.config.tamano_0"), Text("ui.config.tamano_1"), Text("ui.config.tamano_2") };
            Pieces.LetterSizes(_page, sizes, (int)Settings.Letter, size =>
            {
                Sounds.Play(Sound.PencilTap);
                ChangeReading(() => Settings.Letter = (LetterSize)size);
            });
            DrawDoors(life);
            DrawFoot();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_page);
            DrawWindow(life);
        }

        /// <summary>El día y la noche, cada uno con tu casa como se vería.</summary>
        private void DrawMode()
        {
            RectTransform pair = Pieces.ChipRow(_page);
            bool night = Settings.NightMode;
            Pieces.ModeCard(pair, Icons.Sun, Text("ui.config.dia"), _photo, false, !night, () => PickMode(false));
            Pieces.ModeCard(pair, Icons.Moon, Text("ui.config.noche"), _photo, true, night, () => PickMode(true));
        }

        /// <summary>Cambia entre claro y oscuro: se guarda y el juego se vuelve a dibujar entero con los colores nuevos.</summary>
        private void PickMode(bool night)
        {
            if (Settings.NightMode == night)
            {
                return;
            }

            Sounds.Play(Sound.PencilTap);
            Settings.NightMode = night;
            ThemeChanged?.Invoke();
        }

        private void DrawSound()
        {
            RectTransform card = Pieces.SettingsCard(_page, "Sonido");
            Pieces.SettingVolume(card, Icons.Music, Icons.MusicOff, Text("ui.config.musica"), Settings.Music, Settings.TopVolume,
                level => Settings.Music = level);
            Pieces.SettingVolume(card, Icons.Sound, Icons.SoundOff, Text("ui.config.efectos"), Settings.Volume, Settings.TopVolume, level =>
            {
                Settings.Volume = level;
                Sounds.Play(Sound.PencilTap);
            });
            RectTransform vibration = Pieces.SettingRow(card, Icons.Vibration, Text("ui.config.vibracion"), null, 150);
            Switch(vibration, Settings.Vibration, on =>
            {
                Settings.Vibration = on;
                Haptics.Light();
                Draw();
            });
        }

        /// <summary>Las tres filas que abren una ventanita, cada una con cómo está hoy.</summary>
        private void DrawDoors(LifePresenter? life)
        {
            RectTransform card = Pieces.SettingsCard(_page, "Más detalle");
            int helps = Settings.ReadingHelps;
            Pieces.SettingDoor(card, Icons.Eye, Text("ui.config.ver_oir"),
                helps == 0 ? Text("ui.config.ayudas", Settings.AllReadingHelps) : Text("ui.config.ayudas_puestas", helps, Settings.AllReadingHelps),
                () => Open(Window.SeeAndHear));
            Pieces.SettingRule(card);

            string stops = string.Empty;
            if (life != null)
            {
                int on = 0;
                IReadOnlyList<StopTopicView> topics = life.StopTopics();
                foreach (StopTopicView topic in topics)
                {
                    on += topic.Stops ? 1 : 0;
                }

                stops = Text("ui.config.temas", on, topics.Count);
            }

            Pieces.SettingDoor(card, Icons.Stopwatch, Text("ui.config.detiene"), stops, () => Open(Window.Stops));
            Pieces.SettingRule(card);
            string pace = life == null ? string.Empty : Text(life.Session.Pace == LifePace.Intense ? "ui.config.forma_intensa" : "ui.config.forma_agil");
            Pieces.SettingDoor(card, Icons.Home, Text("ui.config.forma"), pace, () => Open(Window.Pace));
        }

        private void DrawFoot()
        {
            RectTransform foot = Pieces.Line(_foot, "Pie");
            foot.gameObject.AddComponent<LayoutElement>().minHeight = Pieces.ButtonHeight;
            TextMeshProUGUI reset = UiFactory.Label(foot, Text("ui.config.como_venia"), TextSize.Subtitle, Theme.Ink, FontStyles.Bold | FontStyles.Underline);
            reset.alignment = TextAlignmentOptions.MidlineLeft;
            LayoutElement touch = reset.gameObject.AddComponent<LayoutElement>();
            touch.minHeight = Pieces.ButtonHeight;
            touch.flexibleWidth = 1;
            reset.raycastTarget = true;
            Button button = reset.gameObject.AddComponent<Button>();
            button.targetGraphic = reset;
            button.onClick.AddListener(() => Open(Window.Reset));
            UiFactory.Label(foot, Text("ui.config.version", Application.version), TextSize.Emphasis, Theme.MutedInk).alignment = TextAlignmentOptions.MidlineRight;
        }

        // ─── Las ventanitas ───

        private void Open(Window window)
        {
            _window = window;
            DrawWindow(Living());
            Moves.FadeIn(_windowLayer!.gameObject, 0.18f);
        }

        private void CloseWindow()
        {
            Sounds.Play(Sound.PencilTap);
            // Lugares y apps se abre desde Ver y oír mejor: al cerrarla se vuelve ahí.
            _window = _window == Window.Sounds ? Window.SeeAndHear : Window.None;
            Draw();
        }

        /// <summary>Dibuja la ventanita abierta de nuevo, sin moverla de donde ibas leyendo.</summary>
        private void DrawWindow(LifePresenter? life)
        {
            float at = _windowScroll != null ? _windowScroll.verticalNormalizedPosition : 1f;
            bool again = _windowLayer != null;
            if (_windowLayer != null)
            {
                GameObject old = _windowLayer.gameObject;
                old.SetActive(false);
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(old);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(old);
                }

                _windowLayer = null;
                _windowScroll = null;
            }

            if (_window == Window.None)
            {
                return;
            }

            string title = Text(_window switch
            {
                Window.Sounds => "ui.config.lugares_apps",
                Window.SeeAndHear => "ui.config.ver_oir",
                Window.Stops => "ui.config.detiene",
                Window.Pace => "ui.config.forma",
                _ => "ui.config.como_venia_pregunta",
            });
            (RectTransform layer, RectTransform body) = Pieces.SettingsWindow(_layer!, title, CloseWindow);
            _windowLayer = layer;
            _windowScroll = body.GetComponentInParent<ScrollRect>();
            switch (_window)
            {
                case Window.Sounds:
                    DrawSounds(body, life);
                    break;
                case Window.SeeAndHear:
                    DrawSeeAndHear(body);
                    break;
                case Window.Stops:
                    DrawStops(body, life);
                    break;
                case Window.Pace:
                    DrawPace(body, life);
                    break;
                default:
                    DrawReset(body);
                    break;
            }

            Pieces.FitWindow(layer, body);
            _windowScroll.verticalNormalizedPosition = again ? at : 1f;
        }

        /// <summary>
        /// El sonido de los lugares y el aviso de cada app: se calla la que no quieras oír y el aviso escrito baja
        /// igual. "Oír" toca su sonido una vez (idea 56).
        /// </summary>
        private void DrawSounds(RectTransform body, LifePresenter? life)
        {
            Pieces.SettingVolume(body, Icons.Home, Icons.Home, Text("ui.config.ambiente"), Settings.Ambience, Settings.TopVolume,
                level => Settings.Ambience = level);
            UiFactory.Label(Part(body), Text("ui.config.sonido_apps_nota"), TextSize.Emphasis, Theme.MutedInk);
            foreach (string appId in SoundApps)
            {
                string id = appId;
                Pieces.SettingRule(body);
                RectTransform row = Pieces.SettingRow(body, null, life != null ? life.Text(id) : _content.Text(id));
                // El banco lleva el logo del tuyo; sin cuenta todavía, el dibujo del dinero.
                RectTransform logo = Pieces.AppLogo(row, AppLogos.ForApp(id, id == AppView.BankAppId ? life?.BankApp()?.BankId : null) ?? id, 96);
                logo.SetAsFirstSibling();
                if (logo.childCount == 0)
                {
                    Icons.Center(logo, Icons.Money, 60f, Theme.AppLogoInk(id));
                }


                Button hear = Pieces.CoverButton(row, Text("ui.config.oir"), false, () =>
                {
                    if (Settings.VolumeFactor > 0f)
                    {
                        Sounds.Play(id == AppView.BankAppId ? Sound.Register : Sounds.ForApp(id));
                    }
                });
                hear.GetComponentInChildren<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.NoWrap;
                // Todos del mismo ancho y sin tocar las rayas.
                LayoutElement hearSize = hear.GetComponent<LayoutElement>();
                hearSize.minHeight = Pieces.ButtonHeight;
                hearSize.flexibleWidth = 0;
                hearSize.minWidth = hearSize.preferredWidth = Settings.Scaled(230);
                Switch(row, Settings.AppSounds(id), on =>
                {
                    Settings.SetAppSounds(id, on);
                    Draw();
                });
            }
        }

        /// <summary>Las cinco ayudas para leer, con una muestra arriba que cambia en vivo (idea 27).</summary>
        private void DrawSeeAndHear(RectTransform body)
        {
            Pieces.ReadingSample(body, Text("ui.config.muestra_texto"), Text("ui.config.muestra_gana"), Text("ui.config.muestra_pierde"));
            Part(body);
            Help(body, "contraste", Settings.HighContrast, on => Settings.HighContrast = on);
            Help(body, "impresa", Settings.PrintedOnly, on => Settings.PrintedOnly = on);
            Help(body, "menos_movimiento", Settings.LessMotion, on => Settings.LessMotion = on);
            Help(body, "voz", Settings.ReadAloud, on =>
            {
                Settings.ReadAloud = on;
                // Al encenderla lee la muestra, para escuchar cómo suena.
                Voice.Read(Text("ui.config.muestra_texto"));
            });

            Pieces.SettingRule(body);
            RectTransform colors = Part(body);
            Subtitle(colors, "ui.config.filtro");
            string[] filters = { Text("ui.config.filtro_0"), Text("ui.config.filtro_1"), Text("ui.config.filtro_2"), Text("ui.config.filtro_3") };
            RectTransform row = null!;
            for (int i = 0; i < filters.Length; i++)
            {
                int filter = i;
                if (i % 2 == 0)
                {
                    row = Pieces.ChipRow(colors);
                }

                Pieces.SettingChip(row, filters[i], null, (int)Settings.ColorFilter == i, () => ChangeReading(() => Settings.ColorFilter = (ColorFilterMode)filter));
            }

            Part(body);
            Pieces.SettingRule(body);
            Pieces.SettingDoor(body, Icons.Sound, Text("ui.config.lugares_apps"), string.Empty, () => Open(Window.Sounds));
        }

        private void Help(RectTransform body, string id, bool on, Action<bool> change)
        {
            Pieces.SettingRule(body);
            RectTransform row = Pieces.SettingRow(body, null, Text("ui.config." + id), Text("ui.config." + id + "_linea"));
            Switch(row, on, value => ChangeReading(() => change(value)));
        }

        /// <summary>
        /// Cambia algo de la lectura y lo aplica en vivo a todo lo que ya está en pantalla (la vida de atrás), sin
        /// esperar a cerrar: así se ve al tiro cómo queda.
        /// </summary>
        private void ChangeReading(Action change)
        {
            float before = Settings.LetterScale;
            change();
            Settings.Apply();
            UiFactory.RescaleLetters(_parent.root, before, Settings.LetterScale);
            Fonts.RefreshHand(_parent.root);
            Draw();
        }

        /// <summary>
        /// Qué te detiene el tiempo: las siete partes de la vida, cada una con lo que cambia al apagarla. Lo guarda la
        /// vida (núcleo), no el teléfono. Debajo, los momentos difíciles y la pregunta antes de volver al pasado.
        /// </summary>
        private void DrawStops(RectTransform body, LifePresenter? life)
        {
            if (life == null)
            {
                UiFactory.Label(body, Text("ui.config.detiene_sin_vida"), TextSize.Emphasis, Theme.MutedInk);
            }
            else
            {
                RectTransform topics = Part(body);
                UiFactory.Label(topics, Text("ui.config.detiene_linea"), TextSize.Emphasis, Theme.MutedInk);
                DrawTopics(topics, life);
                UiFactory.Label(topics, Text("ui.config.detiene_clave"), TextSize.Emphasis, Theme.MutedInk);
            }

            Part(body);
            Pieces.SettingRule(body);
            Subtitle(Part(body), "ui.config.dificiles");
            RectTransform warn = Pieces.SettingRow(body, null, Text("ui.config.avisar_antes"), Text("ui.config.avisar_antes_linea"));
            Switch(warn, Settings.WarnDifficult, on =>
            {
                Settings.WarnDifficult = on;
                Draw();
            });
            Pieces.SettingRule(body);
            string help = life?.HelpLine() ?? Text(life == null ? "ui.config.linea_ayuda_pais" : "ui.config.linea_ayuda_sin");
            RectTransform line = Pieces.SettingRow(body, null, Text("ui.config.linea_ayuda"), help);
            Switch(line, Settings.ShowHelpLine, on =>
            {
                Settings.ShowHelpLine = on;
                Draw();
            });
            Pieces.SettingRule(body);
            RectTransform ask = Pieces.SettingRow(body, null, Text("ui.config.preguntar_volver"), Text("ui.config.preguntar_volver_linea"));
            Switch(ask, Settings.AskBeforeGoBack, on =>
            {
                Settings.AskBeforeGoBack = on;
                Draw();
            });
        }

        private void DrawTopics(RectTransform body, LifePresenter life)
        {
            IReadOnlyList<StopTopicView> topics = life.StopTopics();
            RectTransform row = null!;
            for (int i = 0; i < topics.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = Pieces.ChipRow(body);
                }

                StopTopicView topic = topics[i];
                string line = !topic.Stops ? Text("ui.config.detiene_apagado")
                    : topic.StoppedLastYear == 0 ? Text("ui.config.detiene_ninguna")
                    : topic.StoppedLastYear == 1 ? Text("ui.config.detiene_una")
                    : Text("ui.config.detiene_veces", topic.StoppedLastYear);
                Pieces.SettingChip(row, topic.Title, line, topic.Stops, () =>
                {
                    life.Session.SetQuietTopic(topic.Id, topic.Stops);
                    Draw();
                });
            }
        }

        /// <summary>
        /// Tu forma de vivir: Vida intensa o Vida ágil, cada una con su línea. El cambio rige al cerrar el año (regla
        /// aprobada por Isaias); mientras tanto la elegida lleva el timbre PENDIENTE y se puede anular (idea 28).
        /// </summary>
        private void DrawPace(RectTransform body, LifePresenter? life)
        {
            if (life == null)
            {
                UiFactory.Label(body, Text("ui.config.forma_sin_vida"), TextSize.Emphasis, Theme.MutedInk);
                return;
            }

            LifePace now = life.Session.Pace;
            LifePace? next = life.Session.NextPace;
            foreach (LifePace pace in new[] { LifePace.Intense, LifePace.Agile })
            {
                LifePace option = pace;
                bool current = now == pace;
                bool pending = next == pace;
                Pieces.SettingRule(body);
                string line = Text(PaceKey(pace) + "_linea") + " " + Text(current ? "ui.config.forma_ahora" : pending ? "ui.config.forma_pendiente" : "ui.config.forma_cambiar");
                Pieces.SettingRow(body, null, Text(PaceKey(pace)), line);
                if (pending)
                {
                    // Al lado del botón, para que no tape el nombre ni la línea.
                    RectTransform row = Pieces.ChipRow(Part(body, false, 33));
                    RectTransform room = UiFactory.Child(row, "Sello");
                    room.gameObject.AddComponent<LayoutElement>().minHeight = Pieces.ButtonHeight;
                    Pieces.Stamp(room, Text("ui.config.timbre_pendiente"), new Vector2(0.5f, 0.5f), Vector2.zero, Theme.Bad, Theme.Card, Face.Mono);
                    // Anular es volver a la que vives ahora (el núcleo borra el cambio pendiente).
                    Pieces.CoverButton(row, Text("ui.config.forma_anular"), false, () => PickPace(life, now));
                }
                else if (current)
                {
                    Pieces.CoverButton(Part(body, false, 33), "✓ " + Text("ui.config.forma_la_tuya"), true, () => PickPace(life, now));
                }
                else
                {
                    Pieces.CoverButton(Part(body, false, 33), Text("ui.config.forma_elegir"), false, () => PickPace(life, option));
                }
            }
        }

        private void PickPace(LifePresenter life, LifePace pace)
        {
            life.Session.ChangePace(pace);
            Draw();
        }

        private static string PaceKey(LifePace pace) => pace == LifePace.Intense ? "ui.nacer.intensa" : "ui.nacer.agil";

        /// <summary>Antes de borrar las ayudas que alguien necesita para leer, se pregunta.</summary>
        private void DrawReset(RectTransform body)
        {
            UiFactory.Label(body, Text("ui.config.como_venia_linea"), TextSize.Subtitle, Theme.Ink);
            RectTransform row = Pieces.ChipRow(Part(body));
            Pieces.CoverButton(row, Text("ui.config.como_venia_no"), false, CloseWindow);
            Pieces.CoverButton(row, Text("ui.config.como_venia_si"), true, () =>
            {
                bool night = Settings.NightMode;
                _window = Window.None;
                ChangeReading(Settings.Reset);
                if (night)
                {
                    ThemeChanged?.Invoke();
                }
            });
            Pieces.SameWidth(row);
        }

        // ─── Piezas de esta pantalla ───

        private void Switch(RectTransform row, bool on, UnityEngine.Events.UnityAction<bool> changed) =>
            Pieces.SettingSwitch(row, on, Text("ui.config.si"), Text("ui.config.no"), changed);

        /// <summary>
        /// Una parte de la ventanita que no es una fila (una frase, unas fichas, un botón), con aire arriba y abajo. Sin
        /// nada adentro, solo separa.
        /// </summary>
        private static RectTransform Part(RectTransform body, bool airAbove = true, int bottom = 10)
        {
            RectTransform part = UiFactory.Column(body, "Parte", 0, 24);
            part.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, airAbove ? 30 : 0, bottom);
            return part;
        }

        private void Subtitle(RectTransform body, string key) =>
            UiFactory.Label(body, Text(key), TextSize.Subtitle, Theme.Ink, FontStyles.Bold);

        private LifePresenter? Living()
        {
            LifePresenter? life = CurrentLife?.Invoke();
            return life != null && life.Session.World.Player.IsAlive ? life : null;
        }

        private string Text(string key, params object[] values)
        {
            LifePresenter? life = CurrentLife?.Invoke();
            string text = life != null ? life.Text(key) : _content.Text(key);
            return values.Length == 0 ? text : string.Format(System.Globalization.CultureInfo.InvariantCulture, text, values);
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Configuracion", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.padding = new RectOffset(44, 44, 50, 0);
            page.spacing = 36;
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            // El fondo llega hasta los bordes: junto a la cámara del celular no se ve lo de atrás.
            RectTransform back = UiFactory.Child(_layer, "Fondo");
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(back);
            back.gameObject.AddComponent<FullBleed>();
            back.gameObject.AddComponent<Image>().color = Theme.Background;

            RectTransform top = Pieces.Line(_layer, "Arriba");
            top.GetComponent<HorizontalLayoutGroup>().spacing = 32;
            Pieces.RoundButton(top, Icons.Previous, Theme.Card, Close);
            UiFactory.Label(top, Text("ui.config.titulo"), TextSize.SheetTitle, Theme.Ink, FontStyles.Normal, Face.Title)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            _page = UiFactory.ScrollColumn(_layer, "Hoja", 0, 36);
            _page.parent!.parent!.GetComponent<Image>().color = Color.clear;
            _foot = UiFactory.Column(_layer, "Abajo", 0, 0);
            _foot.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 40);
        }
    }
}
