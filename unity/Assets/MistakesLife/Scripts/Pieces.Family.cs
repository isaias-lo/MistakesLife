#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de tu familia (familias F4b, bocetos 1, 2, 3 y 6 aprobados por Isaias el 21-12-2026): la ficha de
    /// cada persona en el árbol, con la raya llena de la sangre o la punteada de la familia que llega; la leyenda de
    /// esas dos rayas; los botones de la foto (hoy o hace unos años) y la foto impresa del álbum con lo que cambió.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Ancho de la foto carnet de cada persona en el árbol.</summary>
        private const int FamilyFaceWidth = 150;

        /// <summary>Alto de la raya de bajo la foto (llena o punteada).</summary>
        private const int FamilyLine = 8;

        /// <summary>Cuántos puntos tiene la raya punteada de la familia que llega.</summary>
        private const int FamilyDots = 6;

        /// <summary>Alto de la foto 3D de tu familia en la portada.</summary>
        public const int FamilyPhotoHeight = 520;

        /// <summary>Alto de la foto 3D de un año en el álbum.</summary>
        private const int FamilyAlbumPhotoHeight = 380;

        /// <summary>
        /// Una persona en el árbol (ideas 1 y 29): su foto carnet (en blanco y negro si murió), debajo la raya llena si
        /// es de tu sangre o punteada si llegó a tu familia (la palabra va en la leyenda: el dibujo nunca va solo), su
        /// nombre, qué es tuyo y una línea corta (dónde vive o a qué edad tuya murió). Si vive contigo lo dice en letra de
        /// máquina; tú vas con la raya amarilla. Se toca para abrir su ficha en Tu gente.
        /// </summary>
        public static RectTransform FamilyNode(Transform parent, Texture? face, bool past, string name, string relation, string note,
            bool blood, string? atHome, bool isYou, UnityAction? onClick)
        {
            RectTransform node = Stack(parent, "Persona del árbol", 6);
            LayoutElement width = node.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = FamilyFaceWidth + 20;
            node.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(10, 10, 0, 0);

            Carnet(node, face, FamilyFaceWidth, past);
            FamilyBloodLine(node, blood, FamilyFaceWidth);

            TextMeshProUGUI who = UiFactory.Label(node, name, TextSize.Body, Theme.Ink, FontStyles.Bold);
            who.textWrappingMode = TextWrappingModes.NoWrap;
            who.overflowMode = TextOverflowModes.Ellipsis;
            UiFactory.Label(node, relation, TextSize.Note, Theme.MutedInk);
            if (note.Length > 0)
            {
                UiFactory.Label(node, note, TextSize.Note, past ? Theme.MutedInk : Theme.FadedInk, FontStyles.Italic);
            }

            if (!string.IsNullOrEmpty(atHome))
            {
                UiFactory.Label(node, atHome!.ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Bold, Face.Mono);
            }

            if (isYou)
            {
                MarkYours(node);
            }

            if (onClick != null)
            {
                Image touch = node.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                UnityEngine.UI.Button button = node.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(onClick);
            }

            return node;
        }

        /// <summary>La leyenda del árbol: la raya llena es "de sangre", la punteada "llegó a tu familia".</summary>
        public static RectTransform FamilyLegend(Transform parent, string blood, string arrived)
        {
            RectTransform line = Line(parent, "Leyenda del árbol");
            line.GetComponent<HorizontalLayoutGroup>().spacing = 18;
            foreach ((bool isBlood, string word) in new[] { (true, blood), (false, arrived) })
            {
                RectTransform sample = Stack(line, "Muestra", 0);
                sample.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                LayoutElement size = sample.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 64;
                FamilyBloodLine(sample, isBlood, 64);
                UiFactory.Label(line, word, TextSize.Note, Theme.MutedInk);
            }

            return line;
        }

        /// <summary>
        /// La raya de bajo la foto: llena (de sangre) o con puntos separados (llegó a tu familia). La diferencia está en
        /// la forma, no en el color, para que se vea igual con cualquier vista.
        /// </summary>
        private static void FamilyBloodLine(Transform parent, bool blood, int width)
        {
            RectTransform line = UiFactory.Child(parent, blood ? "Raya llena" : "Raya punteada");
            LayoutElement size = line.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = FamilyLine;
            size.minWidth = size.preferredWidth = width;
            if (blood)
            {
                Image full = line.gameObject.AddComponent<Image>();
                full.color = Theme.Ink;
                full.raycastTarget = false;
                return;
            }

            HorizontalLayoutGroup dots = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            float dotWidth = Mathf.Min(FamilyLine * 1.6f, width / ((FamilyDots * 2f) - 1f));
            dots.spacing = (width - (FamilyDots * dotWidth)) / (FamilyDots - 1);
            dots.childControlWidth = true;
            dots.childControlHeight = true;
            dots.childForceExpandWidth = false;
            dots.childForceExpandHeight = true;
            for (int i = 0; i < FamilyDots; i++)
            {
                RectTransform dot = UiFactory.Child(line, "Punto");
                dot.gameObject.AddComponent<LayoutElement>().preferredWidth = dotWidth;
                Image ink = dot.gameObject.AddComponent<Image>();
                ink.color = Theme.Ink;
                ink.raycastTarget = false;
            }
        }

        /// <summary>
        /// La foto de un año en el álbum (ideas 3 y 31): impresa, con borde de papel, la foto 3D de quienes vivían
        /// contigo, abajo el año a mano (frase corta) y, si cambió algo, quién llegó (verde, con "+") y quién ya no sale
        /// (rojo, con "-" y por qué), siempre con la palabra.
        /// </summary>
        public static RectTransform FamilyAlbumPhoto(Transform parent, Texture? picture, string caption,
            IReadOnlyList<(string Name, string Why, bool Arrived)> changes, string arrivedWord, string leftWord)
        {
            RectTransform print = Stack(parent, "Foto del álbum", 8);
            Image paper = print.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            print.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(YearPhotoBorder, YearPhotoBorder, YearPhotoBorder, YearPhotoBorder + 6);
            Photo(print, picture, false, FamilyAlbumPhotoHeight);
            TextMeshProUGUI words = UiFactory.Label(print, caption, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Hand);
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.overflowMode = TextOverflowModes.Ellipsis;

            foreach ((string name, string why, bool arrived) in changes)
            {
                string text = (arrived ? "+ " + arrivedWord + ": " : "- " + leftWord + ": ") + name + (why.Length > 0 ? " · " + why : string.Empty);
                UiFactory.Label(print, text, TextSize.Note, arrived ? Theme.GoodPaperInk : Theme.BadPaperInk, FontStyles.Bold, Face.Mono);
            }

            return print;
        }
    }
}
