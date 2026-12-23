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
        private const int FamilyFaceWidth = 170;

        /// <summary>Ancho de cada persona del árbol (más que la foto, para que "tu hermanastra" quepa en una línea).</summary>
        private const int FamilyNodeWidth = 220;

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
        /// máquina; tú vas con la raya amarilla. Con un hermano dice en qué punto están (idea 33: compiten, se toleran,
        /// aliados). Se toca para abrir su ficha en Tu gente.
        /// </summary>
        public static RectTransform FamilyNode(Transform parent, Texture? face, bool past, string name, string relation, string note,
            bool blood, string? atHome, bool isYou, UnityAction? onClick, string? stage = null, string? stageKey = null)
        {
            RectTransform node = Stack(parent, "Persona del árbol", 6);
            LayoutElement width = node.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = FamilyNodeWidth;
            VerticalLayoutGroup column = node.GetComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(8, 8, 0, 0);
            // La foto y su raya quedan de su ancho, a la izquierda; las palabras usan todo el ancho.
            column.childForceExpandWidth = false;
            column.childAlignment = TextAnchor.UpperLeft;

            Carnet(node, face, FamilyFaceWidth, past);
            FamilyBloodLine(node, blood, FamilyFaceWidth);

            FamilyWords(node, name, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Body);
            FamilyWords(node, relation, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Body);
            if (note.Length > 0)
            {
                FamilyWords(node, note, TextSize.Note, Theme.FadedInk, FontStyles.Italic, Face.Body);
            }

            if (!string.IsNullOrEmpty(atHome))
            {
                FamilyWords(node, atHome!.ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Bold, Face.Mono);
            }

            if (!string.IsNullOrEmpty(stage))
            {
                // Idea 33: con un hermano, en qué punto están. La palabra siempre va; el color solo la acompaña.
                Color ink = stageKey == "aliados" ? Theme.Good : stageKey == "compiten" ? Theme.Bad : Theme.MutedInk;
                FamilyWords(node, stage!.ToUpperInvariant(), TextSize.Note, ink, FontStyles.Bold, Face.Mono);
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

        /// <summary>Una línea de palabras de una persona del árbol: todo el ancho, y nunca se aprieta hasta desaparecer.</summary>
        private static void FamilyWords(Transform parent, string text, int size, Color color, FontStyles style, Face face)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, text, size, color, style, face);
            LayoutElement room = label.gameObject.AddComponent<LayoutElement>();
            room.minWidth = room.preferredWidth = FamilyNodeWidth - 16;
            room.minHeight = size * 1.2f;
        }

        /// <summary>La leyenda del árbol: la raya llena es "de sangre", la punteada "llegó a tu familia", cada una con su palabra.</summary>
        public static RectTransform FamilyLegend(Transform parent, string blood, string arrived)
        {
            RectTransform line = Line(parent, "Leyenda del árbol");
            line.GetComponent<HorizontalLayoutGroup>().spacing = 16;
            foreach ((bool isBlood, string word) in new[] { (true, blood), (false, arrived) })
            {
                FamilyBloodLine(line, isBlood, 64);
                TextMeshProUGUI label = UiFactory.Label(line, word, TextSize.Note, Theme.MutedInk);
                LayoutElement room = label.gameObject.AddComponent<LayoutElement>();
                room.flexibleWidth = 0;
                room.preferredWidth = label.preferredWidth + 24;
            }

            return line;
        }

        /// <summary>
        /// La raya de bajo la foto: llena (de sangre) o con puntos separados (llegó a tu familia). La diferencia está en
        /// la forma, no en el color, para que se vea igual con cualquier vista. Los puntos se ponen a mano (sin armado
        /// automático), para que siempre midan lo mismo.
        /// </summary>
        private static void FamilyBloodLine(Transform parent, bool blood, int width)
        {
            RectTransform line = UiFactory.Child(parent, blood ? "Raya llena" : "Raya punteada");
            LayoutElement size = line.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = FamilyLine;
            size.minWidth = size.preferredWidth = width;
            size.flexibleWidth = 0;
            size.flexibleHeight = 0;
            int pieces = blood ? 1 : (FamilyDots * 2) - 1;
            for (int i = 0; i < pieces; i += blood ? 1 : 2)
            {
                RectTransform piece = UiFactory.Child(line, blood ? "Raya" : "Punto");
                piece.anchorMin = new Vector2((float)i / pieces, 0f);
                piece.anchorMax = new Vector2((float)(i + 1) / pieces, 1f);
                piece.offsetMin = piece.offsetMax = Vector2.zero;
                Image ink = piece.gameObject.AddComponent<Image>();
                ink.color = Theme.Ink;
                ink.raycastTarget = false;
            }
        }

        /// <summary>
        /// Un papel oficial impreso (tu ficha del Registro Civil): a la izquierda lo que se anota (NOMBRE, NÚMERO) y a la
        /// derecha el dato, en letra de máquina con la tinta del papel, entre dos líneas finas.
        /// </summary>
        public static RectTransform PaperFile(Transform parent, IEnumerable<(string Label, string Value)> lines)
        {
            RectTransform file = Stack(parent, "Datos del papel", 10);
            file.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 16, 16);
            foreach ((string label, string value) in lines)
            {
                RectTransform line = Line(file, label);
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                TextMeshProUGUI name = UiFactory.Label(line, label, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
                LayoutElement nameSize = name.gameObject.AddComponent<LayoutElement>();
                nameSize.minWidth = nameSize.preferredWidth = 250;
                TextMeshProUGUI text = UiFactory.Label(line, value, TextSize.Note, Theme.PaperInk, FontStyles.Bold, Face.Mono);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            return file;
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
