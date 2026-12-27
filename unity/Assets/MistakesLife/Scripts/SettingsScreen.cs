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
    /// Configuración (P3a y parte de P3b; bocetos CF1 a CF7 aprobados por Isaias el 06-12-2026 y el 14-12-2026,
    /// docs/publicacion.md sección 5): una carpeta de archivador sobre el azul Pacífico con cuatro pestañas.
    /// <list type="bullet">
    /// <item>Básico: idioma, cómo se ve, íconos de las apps, volumen de efectos, música y ambiente, vibración y el sonido de cada app.</item>
    /// <item>Ver mejor: la muestra del diario que cambia en vivo, perfiles de un toque, letra, letra impresa y menos movimiento.</item>
    /// <item>Tu vida: tu forma de vivir (con el timbre PENDIENTE hasta cerrar el año) y preguntar antes de Volver al pasado.</item>
    /// <item>Cuenta: tu vida guardada, Cómo se juega y la versión.</item>
    /// </list>
    /// Se abre desde la portada y desde Pausa. Solo cambia cómo se ve y cómo suena el juego (<see cref="Settings"/>);
    /// la forma de vivir la cambia el núcleo (<see cref="MistakesLife.Core.Game.LifeSession.ChangePace"/>).
    /// </summary>
    public sealed class SettingsScreen
    {
        /// <summary>Las pestañas, en orden.</summary>
        public const int Basic = 0;
        public const int SeeBetter = 1;
        public const int YourLife = 2;
        public const int Account = 3;

        /// <summary>Las apps que tienen sonido propio en sus avisos (idea 11 de los logos), en el orden del celular.</summary>
        public static readonly string[] SoundApps =
        {
            "app.correo", "app.mensajito", "app.llamadas", "app.instante", "app.flechazo", "app.mitubo",
            "app.sonar", "app.banco", "app.mercado", "app.vacante", "app.mi_techo",
        };

        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private RectTransform? _layer;
        private RectTransform _tabs = null!;
        private RectTransform _paper = null!;
        private TextMeshProUGUI _title = null!;
        private int _tab;
        private bool _appSounds;
        private RectTransform _searchBox = null!;
        private TMP_InputField _search = null!;
        private bool _searching;
        private Image _glass = null!;
        private TextMeshProUGUI _closeMark = null!;
        private string _query = string.Empty;

        /// <summary>
        /// Lo que encuentra el buscador (idea 31): cada ajuste con su pestaña, su nombre, su línea y la parte donde
        /// está. Se busca en las palabras que ve el jugador (nombre, línea y parte), sin tildes ni mayúsculas.
        /// </summary>
        private static readonly (int Tab, string Title, string? Line, string Section)[] Findable =
        {
            (Basic, "ui.config.idioma", "ui.config.idioma_linea", "ui.config.idioma"),
            (Basic, "ui.config.como_se_ve", "ui.config.oscuro", "ui.config.como_se_ve"),
            (Basic, "ui.config.iconos", "ui.config.iconos_linea", "ui.config.como_se_ve"),
            (Basic, "ui.config.efectos", "ui.config.efectos_linea", "ui.config.sonido"),
            (Basic, "ui.config.musica", "ui.config.musica_linea", "ui.config.sonido"),
            (Basic, "ui.config.ambiente", "ui.config.ambiente_linea", "ui.config.sonido"),
            (Basic, "ui.config.vibracion", "ui.config.vibracion_linea", "ui.config.sonido"),
            (Basic, "ui.config.sonido_apps", "ui.config.sonido_apps_nota", "ui.config.sonido"),
            (SeeBetter, "ui.config.perfiles", null, "ui.config.perfiles"),
            (SeeBetter, "ui.config.tamano", "ui.config.tamano_linea", "ui.config.letra"),
            (SeeBetter, "ui.config.impresa", "ui.config.impresa_linea", "ui.config.letra"),
            (SeeBetter, "ui.config.contraste", "ui.config.contraste_linea", "ui.config.letra"),
            (SeeBetter, "ui.config.filtro", "ui.config.filtro_linea", "ui.config.colores"),
            (SeeBetter, "ui.config.voz", "ui.config.voz_linea", "ui.config.escuchar"),
            (SeeBetter, "ui.config.menos_movimiento", "ui.config.menos_movimiento_linea", "ui.config.movimiento"),
            (YourLife, "ui.config.forma", null, "ui.config.forma"),
            (YourLife, "ui.config.detiene", "ui.config.detiene_linea", "ui.config.detiene"),
            (YourLife, "ui.config.avisar_antes", "ui.config.avisar_antes_linea", "ui.config.dificiles"),
            (YourLife, "ui.config.linea_ayuda", null, "ui.config.dificiles"),
            (YourLife, "ui.config.preguntar_volver", "ui.config.preguntar_volver_linea", "ui.config.pasado"),
            (Account, "ui.config.tu_vida_guardada", null, "ui.config.tu_vida_guardada"),
            (Account, "ui.tienda.ajustes", "ui.tienda.ajustes_linea", "ui.tienda.titulo"),
            (Account, "ui.config.ayuda", "ui.config.como_jugar_linea", "ui.config.ayuda"),
            (Account, "ui.config.version", null, "ui.config.ayuda"),
        };

        public SettingsScreen(Transform parent, ContentDatabase content)
        {
            _parent = parent;
            _content = content;
        }

        /// <summary>La vida en curso (para Tu vida y Cuenta), o null desde la portada sin vida.</summary>
        public Func<LifePresenter?>? CurrentLife { get; set; }

        /// <summary>Se llama al tocar "Cómo se juega".</summary>
        public Action? HelpChosen { get; set; }

        /// <summary>Se llama al tocar "Tienda y tus compras".</summary>
        public Action? StoreChosen { get; set; }

        /// <summary>Se llama al cerrar, para que lo de atrás se vuelva a dibujar con lo elegido.</summary>
        public Action? Closed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre Configuración en una pestaña.</summary>
        /// <summary>Para las capturas: abre una pestaña bajada hasta el fondo (en Tu vida, qué te detiene y momentos difíciles).</summary>
        public void ShowScrolledForCapture(int tab)
        {
            Show(tab);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_paper);
            ScrollRect? scroll = _paper.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                scroll.verticalNormalizedPosition = 0f;
            }
        }

        public void Show(int tab = Basic)
        {
            Ensure();
            _tab = Mathf.Clamp(tab, Basic, Account);
            _appSounds = false;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Draw();
        }

        /// <summary>Abre la hoja del sonido de cada app (para las capturas y desde Básico).</summary>
        public void ShowAppSounds()
        {
            Show(Basic);
            _appSounds = true;
            Draw();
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

        private void Back()
        {
            if (_searching)
            {
                ToggleSearch();
                return;
            }

            if (_appSounds)
            {
                _appSounds = false;
                Draw();
                return;
            }

            Close();
        }

        /// <summary>La lupa: abre o cierra el buscador (idea 31). Al cerrarlo se borra lo escrito.</summary>
        private void ToggleSearch()
        {
            Sounds.Play(Sound.PencilTap);
            _searching = !_searching;
            _query = string.Empty;
            _search.SetTextWithoutNotify(string.Empty);
            _searchBox.gameObject.SetActive(_searching);
            Draw();
            if (_searching)
            {
                _search.ActivateInputField();
            }
        }

        /// <summary>Para las capturas: abre el buscador con algo ya escrito.</summary>
        public void ShowSearchForCapture(string query)
        {
            Show(Basic);
            _searching = true;
            _searchBox.gameObject.SetActive(true);
            _query = query;
            _search.SetTextWithoutNotify(query);
            Draw();
        }

        /// <summary>Los ajustes que calzan con lo escrito y, al tocar uno, su pestaña bajada hasta esa fila.</summary>
        private void DrawFound()
        {
            string query = Plain(_query);
            string[] tabs = { Text("ui.config.basico"), Text("ui.config.ver_mejor"), Text("ui.config.tu_vida"), Text("ui.config.cuenta") };
            int found = 0;
            foreach ((int tab, string titleKey, string? lineKey, string sectionKey) in Findable)
            {
                string title = Text(titleKey);
                string line = lineKey == null ? string.Empty : Text(lineKey);
                string section = Text(sectionKey);
                if (!Plain(title + " " + line + " " + section + " " + tabs[tab]).Contains(query))
                {
                    continue;
                }

                found++;
                Pieces.SettingFound(_paper, title, Text("ui.config.buscar_donde", tabs[tab], section), () =>
                {
                    _searching = false;
                    _query = string.Empty;
                    _search.SetTextWithoutNotify(string.Empty);
                    _searchBox.gameObject.SetActive(false);
                    _tab = tab;
                    _appSounds = false;
                    Draw();
                    ScrollTo(title);
                });
            }

            if (found == 0)
            {
                UiFactory.Label(_paper, Text("ui.config.buscar_nada", _query.Trim()), TextSize.Body, Theme.PaperMutedInk);
            }
        }

        /// <summary>Baja el papel hasta el texto que dice eso (la fila o la parte que se buscó).</summary>
        private void ScrollTo(string text)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_paper);
            ScrollRect scroll = ((RectTransform)_paper.parent!.parent!).GetComponent<ScrollRect>();
            RectTransform viewport = (RectTransform)_paper.parent!;
            foreach (TextMeshProUGUI label in _paper.GetComponentsInChildren<TextMeshProUGUI>())
            {
                if (label.text != text)
                {
                    continue;
                }

                float room = _paper.rect.height - viewport.rect.height;
                if (room <= 0f)
                {
                    return;
                }

                // Cuánto hay desde arriba del papel hasta el texto, dejando un poco de aire arriba.
                Vector3 top = _paper.InverseTransformPoint(label.rectTransform.TransformPoint(new Vector3(0f, label.rectTransform.rect.yMax, 0f)));
                float fromTop = Mathf.Max(0f, (_paper.rect.yMax - top.y) - 120f);
                scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - (fromTop / room));
                return;
            }
        }

        /// <summary>Un texto sin tildes ni mayúsculas, para buscar "musica" y encontrar "Música".</summary>
        private static string Plain(string text)
        {
            string decomposed = text.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
            var plain = new System.Text.StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    plain.Append(c);
                }
            }

            return plain.ToString();
        }

        private void Draw()
        {
            UiFactory.Clear(_tabs);
            UiFactory.Clear(_paper);
            ((RectTransform)_paper.parent!.parent!).GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
            _title.text = Text("ui.config.titulo");
            string[] names = { Text("ui.config.basico"), Text("ui.config.ver_mejor"), Text("ui.config.tu_vida"), Text("ui.config.cuenta") };
            Pieces.FolderTabs(_tabs, names, _tab, tab =>
            {
                _tab = tab;
                _appSounds = false;
                Draw();
            });

            LifePresenter? life = CurrentLife?.Invoke();
            FolderHead(life);
            // Mientras se busca, las pestañas se esconden: los resultados son de todas.
            bool showingFound = _searching && _query.Trim().Length > 0;
            _tabs.gameObject.SetActive(!showingFound);
            _glass.gameObject.SetActive(!_searching);
            _closeMark.gameObject.SetActive(_searching);
            if (_searching && _query.Trim().Length > 0)
            {
                DrawFound();
            }
            else if (_appSounds)
            {
                DrawAppSounds(life);
            }
            else if (_tab == Basic)
            {
                DrawBasic();
            }
            else if (_tab == SeeBetter)
            {
                DrawSeeBetter();
            }
            else if (_tab == YourLife)
            {
                DrawYourLife(life);
            }
            else
            {
                DrawAccount(life);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_paper);
        }

        /// <summary>Arriba del papel, como en una carpeta de verdad: "Archivo personal" y de quién es.</summary>
        private void FolderHead(LifePresenter? life)
        {
            RectTransform head = UiFactory.Child(_paper, "Encabezado");
            HorizontalLayoutGroup row = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(0, 0, 0, 14);
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;
            UiFactory.Label(head, Text("ui.config.archivo"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            if (life != null && life.Session.World.Player.IsAlive)
            {
                TextMeshProUGUI owner = UiFactory.Label(head, life.Snapshot().PlayerName, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
                owner.alignment = TextAlignmentOptions.Right;
            }

            RectTransform rule = UiFactory.Child(head, "Raya");
            rule.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rule.gameObject.AddComponent<Image>().color = Theme.PaperInk;
            rule.anchorMin = Vector2.zero;
            rule.anchorMax = new Vector2(1f, 0f);
            rule.offsetMin = Vector2.zero;
            rule.offsetMax = new Vector2(0f, 4f);
        }

        // ─── Básico ───

        private void DrawBasic()
        {
            Pieces.SettingsSection(_paper, Text("ui.config.idioma"));
            Pieces.SettingInfo(_paper, Text("ui.config.idioma"), Text("ui.config.idioma_linea"), Text("ui.config.idioma_espanol"));

            Pieces.SettingsSection(_paper, Text("ui.config.como_se_ve"));
            RectTransform themes = UiFactory.Child(_paper, "Temas");
            HorizontalLayoutGroup pair = themes.gameObject.AddComponent<HorizontalLayoutGroup>();
            pair.padding = new RectOffset(0, 0, 24, 18);
            pair.spacing = 28;
            pair.childControlWidth = true;
            pair.childControlHeight = true;
            pair.childForceExpandWidth = true;
            pair.childForceExpandHeight = false;
            bool night = Settings.NightMode;
            Pieces.ThemeSample(themes, Text("ui.config.claro"), Theme.DaySample, Theme.BrandInk, night ? null : Text("ui.config.elegido"), !night, true, () => PickTheme(false));
            Pieces.ThemeSample(themes, Text("ui.config.oscuro"), Theme.Brand, Theme.NightSampleCard, night ? Text("ui.config.elegido") : null, night, true, () => PickTheme(true));

            RectTransform icons = Pieces.SettingRow(_paper, Text("ui.config.iconos"), Text("ui.config.iconos_linea"));
            Pieces.SettingChoice(icons, new[] { Text("ui.config.iconos_color"), Text("ui.config.iconos_uno") }, PhoneScreen.OneColorIcons ? 1 : 0, choice =>
            {
                PhoneScreen.OneColorIcons = choice == 1;
                Draw();
            }).gameObject.AddComponent<LayoutElement>().preferredWidth = 470;

            Pieces.SettingsSection(_paper, Text("ui.config.sonido"));
            Pieces.SettingRow(_paper, Text("ui.config.efectos"), Text("ui.config.efectos_linea"));
            string[] levels = { Text("ui.config.volumen_0"), Text("ui.config.volumen_1"), Text("ui.config.volumen_2"), Text("ui.config.volumen_3") };
            Pieces.SettingChoice(_paper, levels, Settings.Volume, level =>
            {
                Settings.Volume = level;
                Sounds.Play(Sound.PencilTap);
                Draw();
            });
            Pieces.SettingRow(_paper, Text("ui.config.musica"), Text("ui.config.musica_linea"));
            Pieces.SettingChoice(_paper, levels, Settings.Music, level =>
            {
                Settings.Music = level;
                Draw();
            });
            Pieces.SettingRow(_paper, Text("ui.config.ambiente"), Text("ui.config.ambiente_linea"));
            Pieces.SettingChoice(_paper, levels, Settings.Ambience, level =>
            {
                Settings.Ambience = level;
                Draw();
            });
            RectTransform vibration = Pieces.SettingRow(_paper, Text("ui.config.vibracion"), Text("ui.config.vibracion_linea"));
            Switch(vibration, Settings.Vibration, on =>
            {
                Settings.Vibration = on;
                Haptics.Light();
                Draw();
            });
            string count = Text("ui.config.apps_suenan", Settings.SoundingApps(SoundApps), SoundApps.Length);
            Pieces.SettingLink(_paper, Text("ui.config.sonido_apps"), count, Text("ui.config.elegir"), () =>
            {
                _appSounds = true;
                Draw();
            });

            Reset(() => Settings.ResetBasic());
        }

        /// <summary>Cambia entre claro y oscuro: se guarda y el juego se vuelve a dibujar entero con los colores nuevos.</summary>
        private void PickTheme(bool night)
        {
            if (Settings.NightMode == night)
            {
                return;
            }

            Sounds.Play(Sound.PencilTap);
            Settings.NightMode = night;
            ThemeChanged?.Invoke();
        }

        /// <summary>Se llama al elegir el modo claro u oscuro.</summary>
        public Action? ThemeChanged { get; set; }

        /// <summary>
        /// El sonido de cada app (pedido del hilo de los logos, PR 359): cada aviso suena distinto; aquí se calla la
        /// app que no quieras oír y el aviso escrito baja igual. "Oír" toca su sonido una vez (idea 56).
        /// </summary>
        private void DrawAppSounds(LifePresenter? life)
        {
            Pieces.SettingsSection(_paper, Text("ui.config.sonido_apps"));
            UiFactory.Label(_paper, Text("ui.config.sonido_apps_nota"), TextSize.Note, Theme.PaperMutedInk);
            foreach (string appId in SoundApps)
            {
                string id = appId;
                RectTransform row = Pieces.SettingRow(_paper, AppName(life, id), null);
                string? logo = AppLogos.ForApp(id);
                Pieces.AppLogo(row, logo ?? id, 96).SetAsFirstSibling();
                Pieces.Button(row, Text("ui.config.oir"), ButtonKind.Secondary, () =>
                {
                    float before = Settings.VolumeFactor;
                    if (before > 0f)
                    {
                        Sounds.Play(id == AppView.BankAppId ? Sound.Register : Sounds.ForApp(id));
                    }
                });
                RecolorButton(row);
                Switch(row, Settings.AppSounds(id), on =>
                {
                    Settings.SetAppSounds(id, on);
                    Draw();
                });
            }

            Pieces.PaperButton(_paper, Text("ui.config.volver_basico"), () =>
            {
                _appSounds = false;
                Draw();
            });
        }

        // ─── Ver mejor ───

        private void DrawSeeBetter()
        {
            Pieces.ReadingSample(_paper, Text("ui.config.muestra_fecha"), Text("ui.config.muestra_texto"), Text("ui.config.muestra_nota"),
                Text("ui.config.muestra_gana"), Text("ui.config.muestra_pierde"));

            Pieces.SettingsSection(_paper, Text("ui.config.perfiles"));
            string[] profiles = { Text("ui.config.perfil_0"), Text("ui.config.perfil_1"), Text("ui.config.perfil_2") };
            Pieces.SettingChoice(_paper, profiles, Settings.CurrentProfile(), profile => ChangeReading(() => Settings.ApplyProfile(profile)));

            Pieces.SettingsSection(_paper, Text("ui.config.letra"));
            Pieces.SettingRow(_paper, Text("ui.config.tamano"), Text("ui.config.tamano_linea"));
            string[] sizes = { Text("ui.config.tamano_0"), Text("ui.config.tamano_1"), Text("ui.config.tamano_2") };
            Pieces.SettingChoice(_paper, sizes, (int)Settings.Letter, size => ChangeReading(() => Settings.Letter = (LetterSize)size));
            RectTransform printed = Pieces.SettingRow(_paper, Text("ui.config.impresa"), Text("ui.config.impresa_linea"));
            Switch(printed, Settings.PrintedOnly, on => ChangeReading(() => Settings.PrintedOnly = on));

            RectTransform contrast = Pieces.SettingRow(_paper, Text("ui.config.contraste"), Text("ui.config.contraste_linea"));
            Switch(contrast, Settings.HighContrast, on => ChangeReading(() => Settings.HighContrast = on));

            // Filtros para daltonismo (idea 35): toda la pantalla, con la muestra de arriba para ver cómo queda.
            Pieces.SettingsSection(_paper, Text("ui.config.colores"));
            Pieces.SettingRow(_paper, Text("ui.config.filtro"), Text("ui.config.filtro_linea"));
            string[] filters = { Text("ui.config.filtro_0"), Text("ui.config.filtro_1"), Text("ui.config.filtro_2"), Text("ui.config.filtro_3") };
            Pieces.SettingChoice(_paper, filters, (int)Settings.ColorFilter, filter => ChangeReading(() => Settings.ColorFilter = (ColorFilterMode)filter));

            // Leer en voz alta (boceto CF2): al encenderlo lee la muestra, para escuchar cómo suena.
            Pieces.SettingsSection(_paper, Text("ui.config.escuchar"));
            RectTransform voice = Pieces.SettingRow(_paper, Text("ui.config.voz"), Text("ui.config.voz_linea"));
            Switch(voice, Settings.ReadAloud, on =>
            {
                Settings.ReadAloud = on;
                Voice.Read(Text("ui.config.muestra_texto"));
                Draw();
            });

            Pieces.SettingsSection(_paper, Text("ui.config.movimiento"));
            RectTransform still = Pieces.SettingRow(_paper, Text("ui.config.menos_movimiento"), Text("ui.config.menos_movimiento_linea"));
            Switch(still, Settings.LessMotion, on => ChangeReading(() => Settings.LessMotion = on));
            UiFactory.Label(_paper, Text("ui.config.sin_rapidez"), TextSize.Note, Theme.PaperMutedInk);

            Reset(() => ChangeReading(Settings.ResetSeeBetter));
        }

        /// <summary>
        /// Cambia algo de la lectura y lo aplica en vivo a todo lo que ya está en pantalla (la muestra, la vida de
        /// atrás), sin esperar a cerrar: así se ve al tiro cómo queda (idea 27).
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

        // ─── Tu vida ───

        private void DrawYourLife(LifePresenter? life)
        {
            bool living = life != null && life.Session.World.Player.IsAlive;
            Pieces.SettingsSection(_paper, Text("ui.config.forma"));
            if (living)
            {
                DrawPace(life!);
            }
            else
            {
                UiFactory.Label(_paper, Text("ui.config.forma_sin_vida"), TextSize.Note, Theme.PaperMutedInk);
            }

            DrawStops(living ? life : null);
            DrawDifficult(life);

            Pieces.SettingsSection(_paper, Text("ui.config.pasado"));
            RectTransform ask = Pieces.SettingRow(_paper, Text("ui.config.preguntar_volver"), Text("ui.config.preguntar_volver_linea"));
            Switch(ask, Settings.AskBeforeGoBack, on =>
            {
                Settings.AskBeforeGoBack = on;
                Draw();
            });
        }

        /// <summary>
        /// Qué te detiene el tiempo (boceto CF4): las siete partes de la vida en fichas de a dos, cada una con lo que
        /// cambia al apagarla (cuántas veces te detuvo el último año, o "Al diario"); abajo, con candado, que los
        /// momentos clave detienen siempre. Lo guarda la vida (núcleo), no el teléfono: es parte de cómo la vives.
        /// </summary>
        private void DrawStops(LifePresenter? life)
        {
            Pieces.SettingsSection(_paper, Text("ui.config.detiene"));
            if (life == null)
            {
                UiFactory.Label(_paper, Text("ui.config.detiene_sin_vida"), TextSize.Note, Theme.PaperMutedInk);
                return;
            }

            UiFactory.Label(_paper, Text("ui.config.detiene_linea"), TextSize.Note, Theme.PaperMutedInk);
            IReadOnlyList<StopTopicView> topics = life.StopTopics();
            for (int i = 0; i < topics.Count; i += 2)
            {
                RectTransform pair = UiFactory.Child(_paper, "Partes");
                HorizontalLayoutGroup layout = pair.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 18;
                layout.padding = new RectOffset(0, 0, 9, 9);
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
                for (int j = i; j < i + 2; j++)
                {
                    if (j >= topics.Count)
                    {
                        // La última ficha sola ocupa la mitad, como las demás.
                        LayoutElement gap = UiFactory.Child(pair, "Hueco").gameObject.AddComponent<LayoutElement>();
                        gap.preferredWidth = 0;
                        gap.flexibleWidth = 1;
                        continue;
                    }

                    StopTopicView topic = topics[j];
                    string line = !topic.Stops ? Text("ui.config.detiene_apagado")
                        : topic.StoppedLastYear == 0 ? Text("ui.config.detiene_ninguna")
                        : topic.StoppedLastYear == 1 ? Text("ui.config.detiene_una")
                        : Text("ui.config.detiene_veces", topic.StoppedLastYear);
                    string id = topic.Id;
                    Pieces.SettingTopic(pair, topic.Title, line, topic.Stops, on =>
                    {
                        life.Session.SetQuietTopic(id, !on);
                        Draw();
                    });
                }
            }

            RectTransform key = UiFactory.Child(_paper, "Clave");
            HorizontalLayoutGroup keyRow = key.gameObject.AddComponent<HorizontalLayoutGroup>();
            keyRow.spacing = 16;
            keyRow.padding = new RectOffset(0, 0, 12, 12);
            keyRow.childAlignment = TextAnchor.UpperLeft;
            keyRow.childControlWidth = true;
            keyRow.childControlHeight = true;
            keyRow.childForceExpandWidth = false;
            keyRow.childForceExpandHeight = false;
            Icons.Place(key, Icons.Lock, 40f, Theme.PaperMutedInk);
            UiFactory.Label(key, Text("ui.config.detiene_clave"), TextSize.Note, Theme.PaperMutedInk).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>
        /// Momentos difíciles (boceto CF4): avisar antes de una muerte, un asalto o un diagnóstico grave, y mostrar la
        /// línea de ayuda real del país (Chile: *4141). Se guardan en el teléfono, como el resto de cómo se ve el juego.
        /// </summary>
        private void DrawDifficult(LifePresenter? life)
        {
            Pieces.SettingsSection(_paper, Text("ui.config.dificiles"));
            RectTransform warn = Pieces.SettingRow(_paper, Text("ui.config.avisar_antes"), Text("ui.config.avisar_antes_linea"));
            Switch(warn, Settings.WarnDifficult, on =>
            {
                Settings.WarnDifficult = on;
                Draw();
            });
            string? help = life?.HelpLine();
            RectTransform line = Pieces.SettingRow(_paper, Text("ui.config.linea_ayuda"), help ?? Text(life == null ? "ui.config.linea_ayuda_pais" : "ui.config.linea_ayuda_sin"));
            Switch(line, Settings.ShowHelpLine, on =>
            {
                Settings.ShowHelpLine = on;
                Draw();
            });
        }

        /// <summary>
        /// Tu forma de vivir: Vida intensa o Vida ágil, cada una con su línea. El cambio rige al cerrar el año
        /// (regla aprobada por Isaias); mientras tanto la elegida lleva el timbre PENDIENTE y se puede anular (idea 28).
        /// </summary>
        private void DrawPace(LifePresenter life)
        {
            LifePace now = life.Session.Pace;
            LifePace? next = life.Session.NextPace;
            foreach (LifePace pace in new[] { LifePace.Intense, LifePace.Agile })
            {
                LifePace option = pace;
                bool current = now == pace;
                bool pending = next == pace;
                string key = pace == LifePace.Intense ? "ui.nacer.intensa" : "ui.nacer.agil";
                string line = Text(key + "_linea") + " " + Text(current ? "ui.config.forma_ahora" : pending ? "ui.config.forma_pendiente" : "ui.config.forma_cambiar");
                RectTransform row = Pieces.SettingRow(_paper, Text(key), line);
                if (pending)
                {
                    // Arriba, al medio de la fila: no tapa el botón Anular ni la línea.
                    Pieces.Stamp(row, Text("ui.config.timbre_pendiente"), new Vector2(0.55f, 1f), new Vector2(0f, 26f));
                }

                string word = current ? "✓ " + Text("ui.config.forma_la_tuya") : Text(pending ? "ui.config.forma_anular" : "ui.config.forma_elegir");
                UnityEngine.UI.Button choose = Pieces.Button(row, word, current ? ButtonKind.Primary : ButtonKind.Secondary, () =>
                {
                    if (current && next == null)
                    {
                        return;
                    }

                    // Anular es volver a la que vives ahora (el núcleo borra el cambio pendiente).
                    life.Session.ChangePace(pending ? now : option);
                    Draw();
                });
                // La palabra en una sola línea ("Anular" se partía en dos en la captura).
                choose.GetComponentInChildren<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.NoWrap;
                if (!current)
                {
                    RecolorButton(row);
                }
            }
        }

        // ─── Cuenta ───

        private void DrawAccount(LifePresenter? life)
        {
            Pieces.SettingsSection(_paper, Text("ui.config.tu_vida_guardada"));
            if (life != null)
            {
                LifeSnapshot snapshot = life.Snapshot();
                string line = Text("ui.inicio.continuar_detalle", snapshot.PlayerName, snapshot.AgeLabel, snapshot.Place, snapshot.DateLabel);
                RectTransform saved = Pieces.SettingRow(_paper, Text("ui.config.guardada_en_celular"), line);
                Pieces.Stamp(saved, Text("ui.config.timbre_guardada"), new Vector2(1f, 1f), new Vector2(-10f, 44f), Theme.SettingsOn, Theme.Paper, Face.Mono);
            }
            else
            {
                UiFactory.Label(_paper, Text("ui.config.sin_vida_guardada"), TextSize.Note, Theme.PaperMutedInk);
            }

            UiFactory.Label(_paper, Text("ui.config.respaldo_pronto"), TextSize.Note, Theme.PaperMutedInk);

            Pieces.SettingsSection(_paper, Text("ui.tienda.titulo"));
            Pieces.SettingLink(_paper, Text("ui.tienda.ajustes"), Text("ui.tienda.ajustes_linea"), string.Empty, () => StoreChosen?.Invoke());

            Pieces.SettingsSection(_paper, Text("ui.config.ayuda"));
            Pieces.SettingLink(_paper, Text("ui.inicio.como_jugar"), Text("ui.config.como_jugar_linea"), string.Empty, () =>
            {
                Close();
                HelpChosen?.Invoke();
            });
            Pieces.SettingInfo(_paper, Text("ui.config.version"), null, Application.version);
        }

        // ─── Piezas de esta pantalla ───

        private void Switch(RectTransform row, bool on, UnityEngine.Events.UnityAction<bool> changed) =>
            Pieces.SettingSwitch(row, on, Text("ui.config.si"), Text("ui.config.no"), changed);

        /// <summary>"Volver a como venía", al fondo de la pestaña (idea 32).</summary>
        private void Reset(Action reset)
        {
            RectTransform gap = UiFactory.Child(_paper, "Espacio");
            gap.gameObject.AddComponent<LayoutElement>().minHeight = 30;
            Pieces.PaperButton(_paper, Text("ui.config.como_venia"), () =>
            {
                reset();
                Draw();
            });
        }

        /// <summary>Un botón sin relleno dentro de una fila de papel lleva la tinta del papel, no la clara del fondo oscuro.</summary>
        private static void RecolorButton(RectTransform row)
        {
            UnityEngine.UI.Button[] buttons = row.GetComponentsInChildren<UnityEngine.UI.Button>();
            UnityEngine.UI.Button last = buttons[buttons.Length - 1];
            if (last.GetComponent<Image>() is Image frame && frame.fillCenter == false)
            {
                frame.color = Theme.PaperInk;
                foreach (TextMeshProUGUI label in last.GetComponentsInChildren<TextMeshProUGUI>())
                {
                    label.color = Theme.PaperInk;
                }
            }
        }

        private string AppName(LifePresenter? life, string appId) => life != null ? life.Text(appId) : _content.Text(appId);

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

            _layer = UiFactory.Overlay(_parent, "Configuracion", Theme.SettingsBack);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.padding = new RectOffset(36, 36, 36, 36);
            page.spacing = 24;
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            // Arriba, compacto: el botón Volver y el nombre, sin franja (pedido de Isaias del 14-12-2026).
            RectTransform top = UiFactory.Child(_layer, "Arriba");
            HorizontalLayoutGroup row = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 28;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            RectTransform back = UiFactory.Child(top, "Volver");
            Image backImage = UiFactory.RoundedImage(back.gameObject, Theme.BrandBack);
            UnityEngine.UI.Button button = back.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = backImage;
            button.onClick.AddListener(Back);
            LayoutElement backSize = back.gameObject.AddComponent<LayoutElement>();
            backSize.minWidth = backSize.preferredWidth = Pieces.ButtonHeight;
            backSize.minHeight = backSize.preferredHeight = Pieces.ButtonHeight;
            TextMeshProUGUI arrow = UiFactory.Label(back, "‹", TextSize.BigTitle, Theme.BrandInk, FontStyles.Bold);
            UiFactory.Stretch(arrow.rectTransform);
            arrow.alignment = TextAlignmentOptions.Center;
            _title = UiFactory.Label(top, string.Empty, TextSize.Title, Theme.BrandInk, FontStyles.Normal, Face.Title);
            _title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            // La lupa (idea 31): abre la caja de buscar debajo.
            RectTransform find = UiFactory.Child(top, "Buscar");
            Image findImage = UiFactory.RoundedImage(find.gameObject, Theme.BrandBack);
            UnityEngine.UI.Button findButton = find.gameObject.AddComponent<UnityEngine.UI.Button>();
            findButton.targetGraphic = findImage;
            findButton.onClick.AddListener(ToggleSearch);
            LayoutElement findSize = find.gameObject.AddComponent<LayoutElement>();
            findSize.minWidth = findSize.preferredWidth = Pieces.ButtonHeight;
            findSize.minHeight = findSize.preferredHeight = Pieces.ButtonHeight;
            _glass = Icons.Place(find, Icons.Search, 56f, Theme.BrandInk);
            _glass.raycastTarget = false;

            // Con el buscador abierto, la lupa pasa a ser una × para cerrarlo.
            _closeMark = UiFactory.Label(find, "×", TextSize.BigTitle, Theme.BrandInk, FontStyles.Bold);
            UiFactory.Stretch(_closeMark.rectTransform);
            _closeMark.alignment = TextAlignmentOptions.Center;
            _closeMark.raycastTarget = false;
            _closeMark.gameObject.SetActive(false);

            _search = Pieces.SettingsSearchBox(_layer, Text("ui.config.buscar"), text =>
            {
                _query = text;
                Draw();
            });
            _searchBox = (RectTransform)_search.transform;
            _searchBox.gameObject.SetActive(false);

            RectTransform folder = UiFactory.Child(_layer, "Carpeta");
            VerticalLayoutGroup stack = folder.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            stack.spacing = -12;
            folder.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            _tabs = UiFactory.Child(folder, "Pestañas");
            VerticalLayoutGroup tabsLayout = _tabs.gameObject.AddComponent<VerticalLayoutGroup>();
            tabsLayout.childControlWidth = true;
            tabsLayout.childControlHeight = true;
            tabsLayout.childForceExpandWidth = true;
            tabsLayout.childForceExpandHeight = false;
            _paper = UiFactory.ScrollColumn(folder, "Papel", 48, 6);
            ((RectTransform)_paper.parent!.parent!).GetComponent<Image>().color = Theme.Paper;
        }
    }
}
