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

        public StartMenu(Transform parent, ContentDatabase content)
        {
            _parent = parent;
            _content = content;
            _editor = new FaceEditor(parent, content);
        }

        /// <summary>Se llama con la vida elegida para empezar a jugarla.</summary>
        public Action<LifePresenter>? LifeChosen { get; set; }

        /// <summary>Se llama al tocar "Continuar".</summary>
        public Action? ContinueChosen { get; set; }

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

            // Tu familia, la tienda y Configuración todavía no tienen pantalla: avisan que llegan pronto.
            UnityEngine.Events.UnityAction Soon(string key) => () =>
            {
                soon.text = Text("ui.inicio.pronto", Text(key));
                soon.gameObject.SetActive(true);
            };
            Pieces.BottomBar(_layer, new (string, string, UnityEngine.Events.UnityAction)[]
            {
                (Icons.Family, Text("ui.inicio.tu_familia"), Soon("ui.inicio.tu_familia")),
                (Icons.Store, Text("ui.inicio.tienda"), Soon("ui.inicio.tienda")),
                (Icons.Settings, Text("ui.inicio.configuracion"), Soon("ui.inicio.configuracion")),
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
            UiFactory.MakeButton(card, Text("ui.inicio.reemplazar_si"), Theme.Bad, Theme.AccentText, ShowBirths);
            UiFactory.MakeButton(card, Text("ui.boton.cancelar"), Theme.Option, Theme.Ink, ShowMenu);
        }

        /// <summary>
        /// Nueva vida (P4b): la ficha del Registro Civil, una pregunta por pantalla. Empieza en
        /// "¿Cómo naces?" sin vida todavía; la vida se crea al pasar al paso 2.
        /// </summary>
        public void ShowBirths()
        {
            _newLife = null;
            ShowBirthStep(1);
        }

        /// <summary>Abre un paso de la ficha de Nueva vida con una vida ya creada, para las capturas.</summary>
        public void ShowBirthStepForCapture(LifePresenter life, int step)
        {
            _newLife = step > 1 ? life : null;
            ShowBirthStep(step);
        }

        /// <summary>
        /// Un paso de la ficha de Nueva vida (diseño 2, aprobado el 05 y 06-12-2026; ver
        /// docs/publicacion.md, sección 6.3): 1 ¿Cómo naces?, 2 ¿Desde cuándo la vives?, 3 ¿Cómo la
        /// vives? Lo que todavía no existe (Desde los 18, Vida ágil) se ve apagado y dice que llega pronto.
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
                    // Fuera de la simulación sí se puede usar el reloj: solo elige el número de la partida.
                    _newLife = new LifePresenter(BirthLottery.NewLife(_content, (ulong)DateTime.UtcNow.Ticks), PlayerLanguage.Of(_content));
                    if (_createLife)
                    {
                        // Crear tu vida (P4c) todavía es solo la cara: se arma y se sigue al paso 2.
                        LifePresenter life = _newLife;
                        Close();
                        _editor.Show(life, () => ShowBirthStep(2), () => ShowBirthStep(1));
                    }
                    else
                    {
                        ShowBirthStep(2);
                    }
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
                    : (Text("ui.nacer.fila.empieza"), Text("ui.nacer.fila.empieza_nacer", birth.BornMonth)));
                options = Pieces.BirthSheet(scroll, birth.Registry, birth.BornMonth, title, rows);
                if (step == 2)
                {
                    Option(options, "NuevaVida/pulsera", "ui.nacer.desde_nace", true, true, -3f, () => { });
                    Option(options, "NuevaVida/desde_18", "ui.nacer.desde_18", false, false, 4f, () => { });
                    next = () => ShowBirthStep(3);
                }
                else
                {
                    Option(options, "NuevaVida/intensa", "ui.nacer.intensa", true, true, -3f, () => { });
                    Option(options, "NuevaVida/agil", "ui.nacer.agil", false, false, 4f, () => { });
                    LifePresenter life = _newLife!;
                    next = () => { Close(); LifeChosen?.Invoke(life); };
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
