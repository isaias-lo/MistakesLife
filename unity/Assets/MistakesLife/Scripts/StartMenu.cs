#nullable enable

using System;
using System.Collections.Generic;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La primera impresión: la portada (continuar, nueva vida, cómo se juega), confirmar antes de
    /// perder una vida en curso y la ficha de Nueva vida en tres pasos (Al azar, o Crear tu vida,
    /// que por ahora es armar la cara pieza por pieza en <see cref="FaceEditor"/>).
    /// Es una capa que tapa la pantalla de la vida. Aquí no se decide nada del juego:
    /// las vidas las crea el núcleo (<see cref="LifeSession"/>) y los textos salen de las claves ui.*.
    /// </summary>
    public sealed class StartMenu
    {
        /// <summary>Cuántos pasos tiene la ficha de Nueva vida.</summary>
        public const int BirthSteps = 3;

        /// <summary>Cuadro del video de la portada que se usa como imagen quieta (con "Menos movimiento" se ve solo ese).</summary>
        private const long StillFrame = 179;

        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private RectTransform? _layer;
        private readonly FaceEditor _editor;

        /// <summary>La vida que se está armando en la ficha de Nueva vida (null en el paso 1).</summary>
        private LifePresenter? _newLife;

        /// <summary>Si en "¿Cómo naces?" se eligió Crear tu vida en vez de Al azar.</summary>
        private bool _createLife;

        /// <summary>La ficha de Crear tu vida (P4c), o null si todavía no se abre.</summary>
        private MistakesLife.Core.Worlds.BirthChoice? _choice;

        /// <summary>La cara armada en Crear tu vida (se pierde si cambia el sexo).</summary>
        private MistakesLife.Core.Characters.Face? _face;

        /// <summary>La forma de vivir elegida en el paso 3 (P4a): Vida intensa si no eligió otra.</summary>
        private MistakesLife.Core.Worlds.LifePace _pace;

        /// <summary>Si en "¿Desde cuándo la vives?" eligió Desde los 18 (P4d).</summary>
        private bool _fromEighteen;

        /// <summary>La foto de la cara de Crear tu vida: la persona de la ficha, de adulta, con el sexo elegido.</summary>
        private PlayerPortrait? _createPortrait;

        /// <summary>Lugar propio de esa foto, lejos de los otros retratos.</summary>
        private static readonly Vector3 CreateStudio = new Vector3(0f, -620f, 0f);

        /// <summary>El número de la partida de Crear tu vida: el mismo mientras se arma la ficha.</summary>
        private ulong _createSeed;

        public StartMenu(Transform parent, ContentDatabase content)
        {
            _parent = parent;
            _content = content;
            _editor = new FaceEditor(parent, content);
        }

        /// <summary>Se llama con la vida elegida para empezar a jugarla.</summary>
        public Action<LifePresenter>? LifeChosen { get; set; }

        /// <summary>
        /// Lo que se hace con una vida elegida "Desde los 18" (P4d): el simulador vive su infancia antes de
        /// entregarla. Si nadie lo escucha, la vida empieza al nacer.
        /// </summary>
        public Action<LifePresenter>? FromEighteenChosen { get; set; }

        /// <summary>Se llama al tocar "Continuar".</summary>
        public Action? ContinueChosen { get; set; }

        /// <summary>Se llama al tocar "Configuración".</summary>
        public Action? SettingsChosen { get; set; }

        /// <summary>Se llama al tocar "Tienda".</summary>
        public Action? StoreChosen { get; set; }

        /// <summary>Se llama al tocar "Cómo se juega".</summary>
        public Action? HelpChosen { get; set; }

        /// <summary>La vida en curso (para "Continuar"), o null si no hay.</summary>
        public Func<LifeSnapshot?>? CurrentLife { get; set; }

        public bool IsOpen => _layer != null;

        /// <summary>
        /// La portada (diseño A "dos vidas partidas", aprobado por Isaias el 05 y 06-12-2026; ver
        /// docs/publicacion.md, sección 6): arriba una vida que salió así y abajo otra que salió
        /// así, cada una con su video en bucle hecho en Blender; al medio el nombre del juego,
        /// "Continuar" (si hay una vida en curso) y "Nueva vida"; abajo la franja con Tu familia,
        /// Tienda, Configuración y Cómo se juega.
        /// </summary>
        public void ShowMenu()
        {
            LifeSnapshot? current = CurrentLife?.Invoke();
            Close();
            _layer = UiFactory.Overlay(_parent, "Portada", Theme.Brand);
            VerticalLayoutGroup stack = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            RectTransform above = Pieces.LoopingScene(_layer, "Menu/arriba", "Menu/arriba_video", 0.38f, Text("ui.inicio.escena_arriba"), false, StillFrame);
            Grow(above, 1.3f, 420);

            RectTransform middle = UiFactory.Column(_layer, "Menu", 48, 26);
            middle.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(56, 56, 44, 48);
            UiFactory.Label(middle, Text("ui.inicio.titulo"), TextSize.Cover, Theme.BrandInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(middle, Text("ui.inicio.lema"), TextSize.Body, Theme.BrandInk);

            bool canContinue = current != null && current.Phase != LifePhase.Over;
            if (canContinue)
            {
                string detail = Text("ui.inicio.continuar_detalle", current!.PlayerName, current.AgeLabel, current.Place, current.DateLabel);
                ContinueCard(middle, detail, () => { Close(); ContinueChosen?.Invoke(); });
            }

            Pieces.Button(middle, Text("ui.inicio.nueva_vida"), ButtonKind.Primary,
                () =>
                {
                    if (canContinue)
                    {
                        ShowReplaceWarning();
                    }
                    else
                    {
                        ShowBirths();
                    }
                });
            TextMeshProUGUI soon = UiFactory.Label(middle, string.Empty, TextSize.Note, Theme.BrandInk);
            soon.gameObject.SetActive(false);

            RectTransform below = Pieces.LoopingScene(_layer, "Menu/abajo", "Menu/abajo_video", 0.28f, Text("ui.inicio.escena_abajo"), true, StillFrame);
            Grow(below, 1f, 320);

            // Tu familia todavía no tiene pantalla: avisa que llega pronto.
            UnityEngine.Events.UnityAction Soon(string key) => () =>
            {
                soon.text = Text("ui.inicio.pronto", Text(key));
                soon.gameObject.SetActive(true);
            };
            Pieces.BottomBar(_layer, new (string, string, UnityEngine.Events.UnityAction)[]
            {
                (Icons.Family, Text("ui.inicio.tu_familia"), Soon("ui.inicio.tu_familia")),
                (Icons.Store, Text("ui.inicio.tienda"), () => StoreChosen?.Invoke()),
                (Icons.Settings, Text("ui.inicio.configuracion"), () => SettingsChosen?.Invoke()),
                (Icons.Help, Text("ui.inicio.como_jugar"), () => HelpChosen?.Invoke()),
            }, -1);
        }

        /// <summary>"Continuar" en papel beige: el nombre del botón y, debajo, quién eres, dónde y cuándo.</summary>
        private void ContinueCard(Transform parent, string detail, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform card = UiFactory.Child(parent, "Continuar");
            Image paper = card.gameObject.AddComponent<Image>();
            paper.color = Theme.Paper;
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = paper;
            button.onClick.AddListener(onClick);
            VerticalLayoutGroup lines = card.gameObject.AddComponent<VerticalLayoutGroup>();
            lines.padding = new RectOffset(40, 40, 28, 28);
            lines.spacing = 6;
            lines.childControlWidth = true;
            lines.childControlHeight = true;
            lines.childForceExpandWidth = true;
            lines.childForceExpandHeight = false;
            card.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight;
            UiFactory.Label(card, Text("ui.inicio.continuar_titulo"), TextSize.Emphasis, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(card, detail, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
        }

        /// <summary>Cuánto crece una escena para llenar el alto que sobra (la de arriba un poco más).</summary>
        private static void Grow(RectTransform scene, float weight, int minHeight)
        {
            LayoutElement size = scene.gameObject.AddComponent<LayoutElement>();
            size.flexibleHeight = weight;
            size.minHeight = minHeight;
        }

        /// <summary>Antes de empezar otra vida se avisa que la vida en curso se pierde.</summary>
        private void ShowReplaceWarning()
        {
            RectTransform card = OpenLayer("Confirmar nueva vida");
            UiFactory.Label(card, Text("ui.inicio.reemplazar"), TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
            Space(card, 12);
            UiFactory.MakeButton(card, Text("ui.inicio.reemplazar_si"), Theme.Bad, Theme.BreakingInk, ShowBirths);
            UiFactory.MakeButton(card, Text("ui.boton.cancelar"), Theme.Option, Theme.Ink, ShowMenu);
        }

        /// <summary>
        /// Nueva vida (P4b): la ficha del Registro Civil, una pregunta por pantalla. Empieza en
        /// "¿Cómo naces?" sin vida todavía; la vida se crea al pasar al paso 2.
        /// </summary>
        public void ShowBirths()
        {
            _newLife = null;
            _choice = null;
            _face = null;
            _pace = MistakesLife.Core.Worlds.LifePace.Intense;
            _fromEighteen = false;
            ShowBirthStep(1);
        }

        /// <summary>
        /// Abre un paso de la ficha de Nueva vida con una vida ya creada, para las capturas: 1 a 3 los
        /// pasos, 4 la ficha de Crear tu vida, 5 su lista de comunas, 6 y 7 los pasos 2 y 3 con Desde los 18.
        /// </summary>
        public void ShowBirthStepForCapture(LifePresenter life, int step)
        {
            // 6 y 7: los pasos 2 y 3 con Desde los 18 elegido (P4d).
            if (step >= BirthSteps + 3)
            {
                _newLife = life;
                _fromEighteen = true;
                ShowBirthStep(step - BirthSteps - 1);
                return;
            }

            _newLife = step > 1 && step <= BirthSteps ? life : null;
            if (step > BirthSteps)
            {
                _createLife = true;
                _createSeed = 4242;
                _choice = BirthChoiceRules.Pick(_content, BirthChoiceRules.Roll(_content, 4242), BirthField.Country, "pais.chile", 4242);
                if (step == BirthSteps + 2)
                {
                    ShowBirthPicker(BirthField.Commune);
                    return;
                }

                ShowCreateLife();
                return;
            }

            ShowBirthStep(step);
        }

        /// <summary>
        /// Crear tu vida (P4c, boceto aprobado el 05-12-2026): la ficha "¿Quién eres?" con una fila
        /// por dato. Se toca la fila para elegir de una lista o el dado para dejarla al azar (con los
        /// mismos datos reales que Al azar). La clase social sale de la comuna. "Armar mi cara" abre el
        /// editor: la familia de sangre se parece a la cara que armes.
        /// </summary>
        private void ShowCreateLife()
        {
            if (_choice == null)
            {
                // Fuera de la simulación sí se puede usar el reloj: solo elige el número de la partida.
                _createSeed = (ulong)DateTime.UtcNow.Ticks;
                _choice = BirthChoiceRules.Roll(_content, _createSeed);
            }

            Close();
            _layer = UiFactory.Overlay(_parent, "Crear tu vida", Theme.Brand);
            RectTransform page = UiFactory.Column(_layer, "Pagina", 0, 32);
            UiFactory.Stretch(page);
            page.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 40, 56);
            Pieces.BirthSteps(page, 1, BirthSteps, Text("ui.nacer.crear"), Text("ui.nacer.volver"), () => ShowBirthStep(1));

            RectTransform scroll = UiFactory.ScrollColumn(page, "Ficha con scroll", 0, 0);
            scroll.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(12, 12, 24, 48);
            scroll.parent.parent.GetComponent<Image>().color = Color.clear;

            RectTransform rows = Pieces.BirthSheet(scroll, Text("ui.nacer.registro." + _choice.CountryId), Text("ui.crear.inscripcion"),
                Text("ui.crear.titulo"), Array.Empty<(string, string)>());
            rows.GetComponent<VerticalLayoutGroup>().spacing = 0;
            foreach (BirthFieldView row in BirthChoiceRules.View(_content, _choice))
            {
                BirthField field = row.Field;
                Pieces.BirthFieldRow(rows, row.Label, row.Value, row.Note, Text("ui.crear.dado", row.Label),
                    () => ShowBirthPicker(field),
                    () => ChangeChoice(field, BirthChoiceRules.Reroll(_content, _choice!, field, (ulong)DateTime.UtcNow.Ticks)));
            }

            UiFactory.Child(rows, "Espacio").gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
            Pieces.BirthOption(rows, CreatedFacePhoto(), Text("ui.crear.cara"),
                Text(_face != null ? "ui.crear.cara_lista" : "ui.crear.cara_linea"), _face != null ? Text("ui.nacer.elegida") : null, true, -2f, OpenCreatedFace);
            UiFactory.Label(rows, Text("ui.crear.talento") + ": " + Text("ui.crear.talento_pronto"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);

            Pieces.Button(page, Text("ui.nacer.siguiente"), ButtonKind.Primary, () =>
            {
                _newLife = CreatedLife();
                ShowBirthStep(2);
            });
        }

        /// <summary>La lista de una fila de Crear tu vida: se elige uno y se vuelve a la ficha.</summary>
        private void ShowBirthPicker(BirthField field)
        {
            Close();
            BirthFieldView row = BirthChoiceRules.View(_content, _choice!)[(int)field];
            _layer = UiFactory.Overlay(_parent, "Elegir " + row.Label, Theme.Brand);
            RectTransform page = UiFactory.Column(_layer, "Pagina", 0, 32);
            UiFactory.Stretch(page);
            page.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 40, 56);
            Pieces.BirthSteps(page, 1, BirthSteps, Text("ui.nacer.crear"), Text("ui.nacer.volver"), ShowCreateLife);

            RectTransform scroll = UiFactory.ScrollColumn(page, "Lista con scroll", 0, 0);
            scroll.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(12, 12, 24, 48);
            scroll.parent.parent.GetComponent<Image>().color = Color.clear;
            RectTransform list = Pieces.BirthSheet(scroll, Text("ui.nacer.registro." + _choice!.CountryId), Text("ui.crear.inscripcion"),
                row.Label, Array.Empty<(string, string)>());
            list.GetComponent<VerticalLayoutGroup>().spacing = 4;
            foreach ((string value, string label) in BirthChoiceRules.Options(_content, _choice, field))
            {
                string picked = value;
                Pieces.BirthPickRow(list, label, label == row.Value || value == row.Value,
                    () => ChangeChoice(field, BirthChoiceRules.Pick(_content, _choice!, field, picked, (ulong)DateTime.UtcNow.Ticks)));
            }

            Pieces.Button(page, Text("ui.crear.cerrar"), ButtonKind.Secondary, ShowCreateLife);
        }

        /// <summary>Guarda lo nuevo de la ficha; si cambió el sexo, la cara armada ya no sirve.</summary>
        private void ChangeChoice(BirthField field, MistakesLife.Core.Worlds.BirthChoice next)
        {
            if (_choice != null && next.Sex != _choice.Sex)
            {
                _face = null;
            }

            _choice = next;
            ShowCreateLife();
        }

        /// <summary>La vida de Crear tu vida, nacida con lo elegido y, si la armó, con su cara.</summary>
        private LifePresenter CreatedLife()
        {
            var life = new LifePresenter(new LifeSession(_content, _createSeed, _choice!), PlayerLanguage.Of(_content));
            if (_face != null && life.Session.CanChooseFace)
            {
                life.Session.ChooseFace(_face);
            }

            return life;
        }

        /// <summary>
        /// Saca la foto de la cara que tendrá la persona de la ficha, como en el editor (de adulta): la
        /// que armaste o, si no armaste ninguna, la que le toca al nacer. Así la foto siempre calza con
        /// el sexo elegido.
        /// </summary>
        private Texture CreatedFacePhoto()
        {
            LifePresenter life = CreatedLife();
            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            var preview = new HomeMemberView(player.Id, string.Empty, string.Empty, FaceEditor.PreviewAge,
                LifeStage.Adult, player.Sex == MistakesLife.Core.Characters.Sex.Female, false)
            {
                Face = life.Session.FaceOf(player),
            };
            _createPortrait ??= new PlayerPortrait(_parent, CreateStudio);
            _createPortrait.Show(preview, true);
            return _createPortrait.Texture;
        }

        /// <summary>Abre el editor de la cara para la vida de la ficha; al terminar guarda la cara y vuelve.</summary>
        private void OpenCreatedFace()
        {
            LifePresenter life = CreatedLife();
            Close();
            _editor.Show(life, () =>
            {
                _face = life.Session.FaceOf(life.Session.World.Player).Copy();
                ShowCreateLife();
            }, ShowCreateLife);
        }

        /// <summary>
        /// Un paso de la ficha de Nueva vida (diseño 2, aprobado el 05 y 06-12-2026; ver
        /// docs/publicacion.md, sección 6.3): 1 ¿Cómo naces?, 2 ¿Desde cuándo la vives?, 3 ¿Cómo la
        /// vives? Lo que todavía no existe se ve apagado y dice que llega pronto.
        /// </summary>
        private void ShowBirthStep(int step)
        {
            Close();
            _layer = UiFactory.Overlay(_parent, "Nueva vida " + step, Theme.Brand);
            RectTransform page = UiFactory.Column(_layer, "Pagina", 0, 32);
            UiFactory.Stretch(page);
            page.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 40, 56);

            UnityEngine.Events.UnityAction back = () => ShowBirthStep(step - 1);
            if (step == 1)
            {
                back = ShowMenu;
            }
            Pieces.BirthSteps(page, step, BirthSteps, Text("ui.nacer.paso", step, BirthSteps), Text("ui.nacer.volver"), back);

            RectTransform scroll = UiFactory.ScrollColumn(page, "Ficha con scroll", 0, 0);
            scroll.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(12, 12, 24, 48);
            scroll.parent.parent.GetComponent<Image>().color = Color.clear;

            BirthView? birth = _newLife?.Birth();
            RectTransform options;
            UnityEngine.Events.UnityAction next;
            if (step == 1)
            {
                options = Pieces.BirthSheet(scroll, Text("ui.nacer.registro"), string.Empty, Text("ui.nacer.como_naces"), new[]
                {
                    (Text("ui.nacer.fila.pais"), Text("ui.nacer.fila.pais_azar")),
                    (Text("ui.nacer.fila.comuna"), Text("ui.nacer.fila.comuna_azar")),
                    (Text("ui.nacer.fila.familia"), Text("ui.nacer.fila.familia_azar")),
                });
                Option(options, "NuevaVida/pulsera", "ui.nacer.al_azar", !_createLife, true, -4f, () => { _createLife = false; ShowBirthStep(1); });
                Option(options, "NuevaVida/cara", "ui.nacer.crear", _createLife, true, 3f, () => { _createLife = true; ShowBirthStep(1); });
                next = () =>
                {
                    if (_createLife)
                    {
                        ShowCreateLife();
                        return;
                    }

                    // Fuera de la simulación sí se puede usar el reloj: solo elige el número de la partida.
                    _newLife = new LifePresenter(BirthLottery.NewLife(_content, (ulong)DateTime.UtcNow.Ticks), PlayerLanguage.Of(_content));
                    ShowBirthStep(2);
                };
            }
            else
            {
                string title = Text(step == 2 ? "ui.nacer.desde_cuando" : "ui.nacer.como_vives");
                var rows = new List<(string, string)>
                {
                    (Text("ui.nacer.fila.nombre"), birth!.Name),
                    (Text("ui.nacer.fila.comuna"), birth.Commune),
                };
                rows.Add(step == 2
                    ? (Text("ui.nacer.fila.familia"), birth.Family)
                    : (Text("ui.nacer.fila.empieza"), _fromEighteen ? _newLife!.TakeOverMoment() : Text("ui.nacer.fila.empieza_nacer", birth.BornMonth)));
                options = Pieces.BirthSheet(scroll, birth.Registry, birth.BornMonth, title, rows);
                if (step == 2)
                {
                    // Desde que nace o Desde los 18 (P4d): se elige tocando.
                    Option(options, "NuevaVida/pulsera", "ui.nacer.desde_nace", !_fromEighteen, true, -3f, () => { _fromEighteen = false; ShowBirthStep(2); });
                    Option(options, "NuevaVida/desde_18", "ui.nacer.desde_18", _fromEighteen, true, 4f, () => { _fromEighteen = true; ShowBirthStep(2); });
                    next = () => ShowBirthStep(3);
                }
                else
                {
                    // Las dos formas de vivir (P4a): se elige tocando; la vida nace con la elegida.
                    bool agile = _pace == MistakesLife.Core.Worlds.LifePace.Agile;
                    Option(options, "NuevaVida/intensa", "ui.nacer.intensa", !agile, true, -3f,
                        () => { _pace = MistakesLife.Core.Worlds.LifePace.Intense; ShowBirthStep(3); });
                    Option(options, "NuevaVida/agil", "ui.nacer.agil", agile, true, 4f,
                        () => { _pace = MistakesLife.Core.Worlds.LifePace.Agile; ShowBirthStep(3); });
                    LifePresenter life = _newLife!;
                    next = () =>
                    {
                        life.Session.StartWithPace(_pace);
                        Close();
                        if (_fromEighteen && FromEighteenChosen != null)
                        {
                            FromEighteenChosen(life);
                            return;
                        }

                        LifeChosen?.Invoke(life);
                    };
                }
            }

            Pieces.Button(page, Text(step == BirthSteps ? "ui.nacer.nacer" : "ui.nacer.siguiente"), ButtonKind.Primary, next);
        }

        /// <summary>Una opción de la ficha con su foto 3D; si no está disponible dice que llega pronto.</summary>
        private void Option(Transform parent, string picture, string key, bool chosen, bool available, float turn, UnityEngine.Events.UnityAction onClick)
        {
            string line = available ? Text(key + "_linea") : Text(key + "_linea") + " " + Text("ui.nacer.pronto");
            Pieces.BirthOption(parent, Resources.Load<Texture2D>(picture), Text(key), line, chosen ? Text("ui.nacer.elegida") : null, available, turn, onClick);
        }

        /// <summary>Abre el editor de caras para una vida (las capturas automáticas lo usan para sacarle foto).</summary>
        public void ShowFaceEditor(LifePresenter life, string tab)
        {
            Close();
            _editor.Show(life, () => LifeChosen?.Invoke(life), ShowBirths, tab);
        }

        public void Close()
        {
            if (_layer != null)
            {
                UnityEngine.Object.Destroy(_layer.gameObject);
                _layer = null;
            }
        }

        /// <summary>Abre una capa nueva (cerrando la anterior) con una columna centrada con scroll.</summary>
        private RectTransform OpenLayer(string name)
        {
            Close();
            _layer = UiFactory.Overlay(_parent, name, Theme.Background);
            RectTransform page = UiFactory.Column(_layer, "Pagina", 48, 0);
            UiFactory.Stretch(page);
            RectTransform scroll = UiFactory.ScrollColumn(page, "Contenido", 40, 22);
            return scroll;
        }

        private static void Space(Transform parent, int height)
        {
            UiFactory.Child(parent, "Espacio").gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        private string Text(string key, params object[] values) =>
            values.Length == 0 ? _content.Text(key, PlayerLanguage.Of(_content)) : string.Format(System.Globalization.CultureInfo.InvariantCulture, _content.Text(key, PlayerLanguage.Of(_content)), values);
    }
}
