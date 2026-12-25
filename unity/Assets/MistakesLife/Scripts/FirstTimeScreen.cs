#nullable enable

using System;
using MistakesLife.Core.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La primera vez que se abre el juego (idea 37, aprobada por Isaias el 06-12-2026; docs/publicacion.md
    /// sección 5): tres preguntas, una por pantalla, sobre el azul Pacífico y con el papel del juego, como la
    /// configuración inicial de un celular. 1 el idioma, 2 si tienes 18 años o más (el juego es solo para
    /// adultos: la tienda lo clasifica 18+ y esta pregunta lo recuerda), 3 "¿Cómo lees mejor?" con la muestra
    /// del diario que cambia en vivo. Lo demás queda como viene y se cambia después en Configuración.
    /// </summary>
    public sealed class FirstTimeScreen
    {
        private const int Steps = 3;

        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private RectTransform? _layer;

        public FirstTimeScreen(Transform parent, ContentDatabase content)
        {
            _parent = parent;
            _content = content;
        }

        /// <summary>Se llama al terminar las tres preguntas.</summary>
        public Action? Done { get; set; }

        public bool IsOpen => _layer != null;

        /// <summary>Muestra una pregunta (1 a 3).</summary>
        public void Show(int step = 1)
        {
            Close();
            _layer = UiFactory.Overlay(_parent, "Primera vez", Theme.SettingsBack);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.padding = new RectOffset(56, 56, 80, 64);
            page.spacing = 36;
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            UiFactory.Label(_layer, Text("ui.nacer.paso", step, Steps), TextSize.Note, Theme.BrandInk, FontStyles.Normal, Face.Mono);
            RectTransform paper = UiFactory.Column(_layer, "Papel", 52, 24, Theme.Paper);
            paper.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            if (step == 1)
            {
                Language(paper);
            }
            else if (step == 2)
            {
                Age(paper);
            }
            else
            {
                Reading(paper);
            }
        }

        public void Close()
        {
            if (_layer != null)
            {
                UnityEngine.Object.Destroy(_layer.gameObject);
                _layer = null;
            }
        }

        /// <summary>1. El idioma: hoy solo español (inglés y portugués son P11); se elige igual para que se sepa dónde está.</summary>
        private void Language(RectTransform paper)
        {
            Question(paper, Text("ui.primera.idioma"), Text("ui.primera.idioma_linea"));
            Pieces.SettingChoice(paper, new[] { Text("ui.config.idioma_espanol") }, 0, _ => { });
            UiFactory.Label(paper, Text("ui.config.idioma_linea_pronto"), TextSize.Note, Theme.PaperMutedInk);
            Grow(paper);
            Pieces.Button(paper, Text("ui.nacer.siguiente"), ButtonKind.Primary, () => Show(2));
        }

        /// <summary>2. La edad: el juego es para mayores de 18. Si no, se dice claro y se puede salir o corregir.</summary>
        private void Age(RectTransform paper)
        {
            Question(paper, Text("ui.primera.edad"), Text("ui.primera.edad_linea"));
            Grow(paper);
            Pieces.Button(paper, Text("ui.primera.edad_si"), ButtonKind.Primary, () => Show(3));
            Pieces.PaperButton(paper, Text("ui.primera.edad_no"), () =>
            {
                Close();
                _layer = UiFactory.Overlay(_parent, "Primera vez", Theme.SettingsBack);
                VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
                page.padding = new RectOffset(56, 56, 80, 64);
                page.childControlWidth = true;
                page.childControlHeight = true;
                page.childForceExpandWidth = true;
                page.childForceExpandHeight = false;
                RectTransform sheet = UiFactory.Column(_layer, "Papel", 52, 24, Theme.Paper);
                Question(sheet, Text("ui.primera.menor"), Text("ui.primera.menor_linea"));
                Pieces.Button(sheet, Text("ui.primera.salir"), ButtonKind.Primary, Application.Quit);
                Pieces.PaperButton(sheet, Text("ui.primera.me_equivoque"), () => Show(2));
            });
        }

        /// <summary>3. ¿Cómo lees mejor? La muestra del diario y los tres perfiles de un toque (idea 26), con la letra en vivo.</summary>
        private void Reading(RectTransform paper)
        {
            Question(paper, Text("ui.primera.leer"), Text("ui.primera.leer_linea"));
            Pieces.ReadingSample(paper, Text("ui.config.muestra_fecha"), Text("ui.config.muestra_texto"), Text("ui.config.muestra_nota"),
                Text("ui.config.muestra_gana"), Text("ui.config.muestra_pierde"));
            string[] sizes = { Text("ui.config.tamano_0"), Text("ui.config.tamano_1"), Text("ui.config.tamano_2") };
            Pieces.SettingChoice(paper, sizes, (int)Settings.Letter, size =>
            {
                // Lo de atrás (la vida, el menú) también cambia en vivo.
                float before = Settings.LetterScale;
                Settings.Letter = (LetterSize)size;
                UiFactory.RescaleLetters(_parent.root, before, Settings.LetterScale);
                Show(3);
            });
            RectTransform printed = Pieces.SettingRow(paper, Text("ui.config.impresa"), Text("ui.config.impresa_linea"));
            Pieces.SettingSwitch(printed, Settings.PrintedOnly, Text("ui.config.si"), Text("ui.config.no"), on =>
            {
                Settings.PrintedOnly = on;
                Fonts.RefreshHand(_parent.root);
                Show(3);
            });
            Grow(paper);
            UiFactory.Label(paper, Text("ui.primera.despues"), TextSize.Note, Theme.PaperMutedInk);
            Pieces.Button(paper, Text("ui.primera.listo"), ButtonKind.Primary, () =>
            {
                Settings.FirstTimeDone = true;
                Settings.Apply();
                Close();
                Done?.Invoke();
            });
        }

        private static void Question(RectTransform paper, string title, string line)
        {
            UiFactory.Label(paper, title, TextSize.BigTitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(paper, line, TextSize.Body, Theme.PaperMutedInk);
        }

        /// <summary>Empuja los botones al fondo del papel.</summary>
        private static void Grow(RectTransform paper)
        {
            UiFactory.Child(paper, "Espacio").gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
        }

        private string Text(string key, params object[] values) =>
            values.Length == 0 ? _content.Text(key) : string.Format(System.Globalization.CultureInfo.InvariantCulture, _content.Text(key), values);
    }
}
