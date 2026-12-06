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
    /// La primera impresión: el menú de inicio (continuar, nueva vida, cómo se juega),
    /// confirmar antes de perder una vida en curso y elegir entre algunos nacimientos (cada uno se
    /// juega altiro con la cara que heredó, o se le arma la cara pieza por pieza en <see cref="FaceEditor"/>).
    /// Es una capa que tapa la pantalla de la vida. Aquí no se decide nada del juego:
    /// las vidas las crea el núcleo (<see cref="LifeSession"/>) y los textos salen de las claves ui.*.
    /// </summary>
    public sealed class StartMenu
    {
        /// <summary>Cuántas vidas se ofrecen para elegir al empezar.</summary>
        public const int BirthChoices = 3;

        /// <summary>Cuadro del video de la portada que se usa como imagen quieta (con "Menos movimiento" se ve solo ese).</summary>
        private const long StillFrame = 179;

        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private RectTransform? _layer;
        private readonly FaceEditor _editor;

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
        /// Algunas vidas posibles, cada una con su nombre, lugar, hogar y padres.
        /// El jugador elige una o pide otras. Cada vida es una partida distinta del núcleo.
        /// </summary>
        public void ShowBirths()
        {
            RectTransform card = OpenLayer("Elegir vida");
            UiFactory.Label(card, Text("ui.nacer.titulo"), TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(card, Text("ui.nacer.ayuda"), TextSize.Note, Theme.MutedInk);

            // Fuera de la simulación sí se puede usar el reloj: solo elige los números de partida.
            ulong first = (ulong)DateTime.UtcNow.Ticks;
            var lives = new List<LifePresenter>();
            for (int i = 0; i < BirthChoices; i++)
            {
                lives.Add(new LifePresenter(new LifeSession(_content, first + (ulong)i * 7919UL), PlayerLanguage.Of(_content)));
            }

            foreach (LifePresenter life in lives)
            {
                DrawBirth(card, life);
            }

            UiFactory.MakeButton(card, Text("ui.nacer.otras"), Theme.Option, Theme.Ink, ShowBirths, TextSize.Note, UiFactory.MinButtonHeight, 20);
            UiFactory.MakeButton(card, Text("ui.boton.cancelar"), Theme.Card, Theme.MutedInk, ShowMenu, TextSize.Note, UiFactory.MinButtonHeight, 20);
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

        private void DrawBirth(RectTransform parent, LifePresenter life)
        {
            BirthView birth = life.Birth();
            RectTransform box = UiFactory.Column(parent, "Vida posible", 28, 6, Theme.Background);
            UiFactory.Label(box, $"{birth.Name} · {birth.SexLabel}", TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(box, birth.Place, TextSize.Note, Theme.MutedInk);
            UiFactory.Label(box, birth.HomeLabel, TextSize.Note, Theme.Ink);
            foreach (PersonView person in birth.Parents)
            {
                UiFactory.Label(box, $"{person.Relation}: {person.Name} ({person.AgeInYears})", TextSize.Note, Theme.Ink);
            }

            Space(box, 6);
            // Dos formas de empezar (acuerdo del 28-11-2026): jugar altiro con la cara que heredó, o armarla pieza por pieza.
            UiFactory.MakeButton(box, Text("ui.nacer.elegir"), Theme.Accent, Theme.AccentText, () => { Close(); LifeChosen?.Invoke(life); }, TextSize.Note, UiFactory.MinButtonHeight, 20);
            UiFactory.MakeButton(box, Text("ui.nacer.armar_cara"), Theme.Option, Theme.Ink,
                () =>
                {
                    Close();
                    _editor.Show(life, () => LifeChosen?.Invoke(life), ShowBirths);
                }, TextSize.Note, UiFactory.MinButtonHeight, 20);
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
