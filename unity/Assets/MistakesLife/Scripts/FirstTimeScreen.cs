#nullable enable

using System;
using MistakesLife.Core.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La primera vez que se abre el juego (boceto A, elegido por Isaias el 27-12-2026): el barrio en 3D y el nombre
    /// están desde el primer segundo y las preguntas van encima, en una tarjeta. 1 "Tocar para empezar", 2 si
    /// tienes 18 años o más (el juego es solo para adultos), 3 "¿Cómo lees mejor?". El idioma sale solo y se
    /// revisa en el botón de arriba. Lo demás queda como viene y se cambia después en Configuración.
    /// </summary>
    public sealed class FirstTimeScreen
    {
        private readonly Transform _parent;
        private readonly ContentDatabase _content;
        private RectTransform? _layer;

        public FirstTimeScreen(Transform parent, ContentDatabase content)
        {
            _parent = parent;
            _content = content;
        }

        /// <summary>Se llama al terminar las preguntas.</summary>
        public Action? Done { get; set; }

        public bool IsOpen => _layer != null;

        /// <summary>Muestra un paso (1 a 3).</summary>
        public void Show(int step = 1)
        {
            if (step == 1)
            {
                Open(Pieces.CoverCut);
                Pieces.CoverPill(_layer!, Text("ui.config.idioma_espanol"), Language);
                Pieces.CoverMusic(_layer!);
                RectTransform foot = Pieces.CoverCard(_layer!);
                foot.GetComponent<Image>().color = Color.clear;
                Pieces.CoverButton(foot, Text("ui.primera.tocar"), true, () => Show(2));
            }
            else if (step == 2)
            {
                Age();
            }
            else
            {
                Reading();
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

        private void Open(float cut)
        {
            Close();
            _layer = UiFactory.Overlay(_parent, "Primera vez", Theme.Brand);
            Pieces.SplitCover(_layer, cut, Text("ui.inicio.nombre_1"), Text("ui.inicio.nombre_2"));
        }

        private RectTransform Card(string title, string? line)
        {
            RectTransform card = Pieces.CoverCard(_layer!);
            UiFactory.Label(card, title, TextSize.Amount, Theme.Ink, FontStyles.Normal, Face.Title);
            if (line != null)
            {
                UiFactory.Label(card, line, TextSize.Subtitle, Theme.MutedInk);
            }

            return card;
        }

        /// <summary>El idioma: hoy solo español (inglés y portugués son P11).</summary>
        private void Language()
        {
            Open(Pieces.CoverCut);
            RectTransform card = Card(Text("ui.config.idioma"), Text("ui.config.idioma_linea_pronto"));
            Pieces.CoverButton(card, "✓ " + Text("ui.config.idioma_espanol"), true, () => Show(1));
        }

        /// <summary>La edad: el juego es para mayores de 18. Si no, se dice claro y se puede salir o corregir.</summary>
        private void Age()
        {
            Open(Pieces.CoverCut);
            RectTransform card = Card(Text("ui.primera.edad"), Text("ui.primera.edad_linea"));
            RectTransform row = Pair(card);
            Pieces.CoverButton(row, Text("ui.primera.edad_no"), false, () =>
            {
                Open(Pieces.CoverCut);
                RectTransform later = Card(Text("ui.primera.menor"), Text("ui.primera.menor_linea"));
                RectTransform choices = Pair(later);
                Pieces.CoverButton(choices, Text("ui.primera.me_equivoque"), false, () => Show(2));
                Pieces.CoverButton(choices, Text("ui.primera.salir"), true, Application.Quit);
                Pieces.SameWidth(choices);
            });
            Pieces.CoverButton(row, Text("ui.primera.edad_si"), true, () => Show(3));
            Pieces.SameWidth(row);
        }

        /// <summary>¿Cómo lees mejor? Una frase del juego y los tres tamaños, con la letra en vivo.</summary>
        private void Reading()
        {
            Open(Pieces.CoverCutHigh);
            RectTransform card = Card(Text("ui.primera.leer"), null);
            RectTransform sample = UiFactory.Column(card, "Muestra", 40, 0);
            Pieces.Soft(sample.gameObject, Theme.Background, 39f).raycastTarget = false;
            UiFactory.Label(sample, Text("ui.inicio.lema"), TextSize.BigTitle, Theme.Ink);
            string[] sizes = { Text("ui.config.tamano_0"), Text("ui.config.tamano_1"), Text("ui.config.tamano_2") };
            Pieces.LetterSizes(card, sizes, (int)Settings.Letter, size =>
            {
                // Lo de atrás (la vida) también cambia en vivo.
                float before = Settings.LetterScale;
                Settings.Letter = (LetterSize)size;
                UiFactory.RescaleLetters(_parent.root, before, Settings.LetterScale);
                Show(3);
            });
            Pieces.CoverButton(card, Text("ui.primera.listo"), true, () =>
            {
                Settings.FirstTimeDone = true;
                Settings.Apply();
                Close();
                Done?.Invoke();
            });
        }

        /// <summary>Dos botones del mismo ancho, uno al lado del otro.</summary>
        private static RectTransform Pair(Transform parent)
        {
            RectTransform row = UiFactory.Child(parent, "Respuestas");
            HorizontalLayoutGroup across = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            across.spacing = 28;
            across.childControlWidth = true;
            across.childControlHeight = true;
            across.childForceExpandWidth = true;
            across.childForceExpandHeight = true;
            return row;
        }

        private string Text(string key) => _content.Text(key);
    }
}
