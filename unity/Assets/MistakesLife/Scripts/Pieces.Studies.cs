#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de Estudios (D16c, parte 2, bocetos aprobados por Isaias el 27-12-2026): la etiqueta de cuándo es
    /// la prueba, las caras para elegir con quién estudiar, tus notas en cuadritos y la libreta de papel.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Alto de la barra de cuánto dominas un ramo y de la de asistencia.</summary>
        private const float SoftBar = 28f;

        /// <summary>La primera línea de una tarjeta: la etiqueta amarilla ("Este mes") y, a la derecha, de qué se trata.</summary>
        public static RectTransform TagLine(Transform parent, string tag, string about, bool strong)
        {
            RectTransform line = Line(parent, "Etiqueta");
            RectTransform chip = UiFactory.Child(line, tag);
            Soft(chip.gameObject, strong ? Theme.Accent : Theme.Option, 22f).raycastTarget = false;
            HorizontalLayoutGroup inside = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            inside.padding = new RectOffset(24, 24, 6, 6);
            inside.childControlWidth = true;
            inside.childControlHeight = true;
            inside.childForceExpandWidth = false;
            chip.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            KeepWhole(UiFactory.Label(chip, tag, TextSize.Note, strong ? Theme.AccentText : Theme.Ink, FontStyles.Bold));
            TextMeshProUGUI right = UiFactory.Label(line, about, TextSize.Body, Theme.MutedInk);
            right.alignment = TextAlignmentOptions.Right;
            right.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return line;
        }

        /// <summary>Una barra gruesa con lo que mide escrito al lado: el color nunca va solo.</summary>
        public static RectTransform BarLine(Transform parent, float fraction, string words, Color fill)
        {
            RectTransform line = Line(parent, "Barra con palabras");
            SoftMeter(line, fraction, fill, Theme.BarBack, null);
            KeepWhole(UiFactory.Label(line, words, TextSize.Body, Theme.Ink, FontStyles.Bold));
            return line;
        }

        private static RectTransform SoftMeter(Transform parent, float fraction, Color fill, Color back, float? line, Color? lineInk = null)
        {
            RectTransform bar = UiFactory.Child(parent, "Barra");
            Soft(bar.gameObject, back, SoftBar / 2f).raycastTarget = false;
            LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = SoftBar;
            size.flexibleWidth = 1f;
            RectTransform inside = UiFactory.Child(bar, "Relleno");
            UiFactory.Stretch(inside);
            inside.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            Soft(inside.gameObject, fill, SoftBar / 2f).raycastTarget = false;
            inside.gameObject.SetActive(fraction > 0.04f);
            if (line.HasValue)
            {
                RectTransform mark = UiFactory.Child(bar, "Mínimo");
                mark.anchorMin = new Vector2(line.Value, 0f);
                mark.anchorMax = new Vector2(line.Value, 1f);
                mark.sizeDelta = new Vector2(6f, 24f);
                Image image = mark.gameObject.AddComponent<Image>();
                image.color = lineInk ?? Theme.Ink;
                image.raycastTarget = false;
            }

            return bar;
        }

        /// <summary>
        /// Una persona para elegir: su cara (o un dibujo, si es sin nadie) y su nombre. La elegida va con borde grueso y con
        /// su marca, para que se note sin depender del color.
        /// </summary>
        public static RectTransform PickTile(Transform parent, Texture? face, string name, bool chosen, UnityAction onClick)
        {
            RectTransform tile = UiFactory.Column(parent, name, 0, 8);
            VerticalLayoutGroup layout = tile.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 18, 16);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            LayoutElement width = tile.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            Image back = chosen ? Framed(tile.gameObject, Theme.LetterChosen, Theme.Background, 36f, 6f)
                : Framed(tile.gameObject, Theme.Rule, Theme.Card, 36f);
            if (face != null)
            {
                FaceShape(tile, face, 104f);
            }

            TextMeshProUGUI label = UiFactory.Label(tile, chosen ? "✓ " + name : name, TextSize.Note, Theme.Ink, FontStyles.Bold);
            OneLineCentered(label);
            Touch(tile, back, onClick);
            return tile;
        }

        /// <summary>Una nota en un cuadrito: el número grande y el ramo; la roja con borde y su palabra.</summary>
        public static RectTransform GradeTile(Transform parent, string mark, string subject, bool failing, string failingWord, UnityAction onClick)
        {
            RectTransform tile = UiFactory.Column(parent, subject, 0, 2);
            VerticalLayoutGroup layout = tile.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 16, 16);
            layout.childAlignment = TextAnchor.UpperCenter;
            LayoutElement width = tile.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            Image back = Soft(tile.gameObject, failing ? Theme.BadTint : Theme.Card, 36f);
            Color ink = failing ? Theme.BadPaperInk : Theme.Ink;
            OneLineCentered(UiFactory.Label(tile, mark, TextSize.BigTitle, ink, FontStyles.Normal, Face.Title));
            OneLineCentered(UiFactory.Label(tile, subject, TextSize.Note, failing ? Theme.PaperInk : Theme.Ink));
            if (failing)
            {
                OneLineCentered(UiFactory.Label(tile, failingWord, TextSize.Note, ink, FontStyles.Bold));
            }

            Touch(tile, back, onClick);
            return tile;
        }

        // ─── La libreta de papel ───

        /// <summary>La hoja de la libreta: papel con su lomo de color a la izquierda.</summary>
        public static RectTransform GradeBook(Transform parent)
        {
            RectTransform book = UiFactory.Column(parent, "Libreta", 0, 0);
            book.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(66, 40, 38, 36);
            Soft(book.gameObject, Theme.Paper, 40f).raycastTarget = false;
            RectTransform spine = UiFactory.Child(book, "Lomo");
            spine.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            spine.anchorMin = Vector2.zero;
            spine.anchorMax = new Vector2(0f, 1f);
            spine.pivot = new Vector2(0f, 0.5f);
            spine.sizeDelta = new Vector2(28f, 0f);
            Image color = spine.gameObject.AddComponent<Image>();
            color.color = Theme.BookSpine;
            color.raycastTarget = false;
            return book;
        }

        /// <summary>Arriba de la libreta: su nombre y de quién es; a la derecha, el promedio grande.</summary>
        public static RectTransform GradeBookHead(Transform book, string title, string about, string? averageLabel, string? average)
        {
            RectTransform line = Line(book, "Portada");
            RectTransform text = Stack(line, "Título", 2);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.Label(text, title, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(text, about, TextSize.Note, Theme.PaperMutedInk);
            if (average != null)
            {
                RectTransform number = Stack(line, "Promedio", 0);
                TextMeshProUGUI label = UiFactory.Label(number, averageLabel ?? string.Empty, TextSize.Note, Theme.PaperMutedInk);
                label.alignment = TextAlignmentOptions.Right;
                KeepWhole(label);
                TextMeshProUGUI value = UiFactory.Label(number, average, TextSize.Cover, Theme.PaperInk, FontStyles.Normal, Face.Title);
                value.alignment = TextAlignmentOptions.Right;
                KeepWhole(value);
            }

            return line;
        }

        /// <summary>Un ramo en la libreta: su nombre, cada nota y el promedio. El rojo lleva su timbre.</summary>
        public static RectTransform GradeBookRow(Transform book, string subject, IReadOnlyList<string> marks, string average, bool failing, string stamp)
        {
            RectTransform line = Line(book, subject);
            line.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 20, 20);
            RectTransform rule = UiFactory.Child(line, "Raya");
            rule.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rule.anchorMin = Vector2.zero;
            rule.anchorMax = new Vector2(1f, 0f);
            rule.sizeDelta = new Vector2(0f, 3f);
            Image ink = rule.gameObject.AddComponent<Image>();
            ink.color = Theme.PaperRule;
            ink.raycastTarget = false;

            RectTransform text = Stack(line, "Ramo", 2);
            LayoutElement room = text.gameObject.AddComponent<LayoutElement>();
            room.minWidth = 0f;
            room.flexibleWidth = 1f;
            UiFactory.Label(text, subject, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            // Pocas notas caben al lado, como en el boceto; con más, van debajo del ramo.
            bool beside = marks.Count <= (failing ? 2 : 3);
            if (marks.Count > 0 && !beside)
            {
                UiFactory.Label(text, string.Join("   ", marks), TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            }

            if (failing)
            {
                RectTransform place = UiFactory.Child(line, "Lugar del timbre");
                LayoutElement space = place.gameObject.AddComponent<LayoutElement>();
                space.minWidth = space.preferredWidth = 270f;
                space.minHeight = 70f;
                Stamp(place, stamp, new Vector2(0.5f, 0.5f), Vector2.zero, Theme.BadPaperInk, Theme.Paper, Face.Mono);
            }

            if (marks.Count > 0 && beside)
            {
                KeepWhole(UiFactory.Label(line, string.Join(" ", marks), TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Mono));
            }

            if (average.Length > 0)
            {
                KeepWhole(UiFactory.Label(line, average, TextSize.BigTitle, failing ? Theme.BadPaperInk : Theme.PaperInk, FontStyles.Normal, Face.Title));
            }

            return line;
        }

        /// <summary>Cómo cerró el año o el semestre: su timbre y la frase.</summary>
        public static RectTransform Verdict(Transform book, string stamp, string note, bool good)
        {
            RectTransform line = Line(book, "Cómo cerró");
            line.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 24, 16);
            RectTransform place = UiFactory.Child(line, "Lugar del timbre");
            LayoutElement space = place.gameObject.AddComponent<LayoutElement>();
            space.minWidth = space.preferredWidth = 340f;
            space.minHeight = 90f;
            Stamp(place, stamp, new Vector2(0.5f, 0.5f), Vector2.zero, good ? Theme.GoodPaperInk : Theme.BadPaperInk, Theme.Paper, Face.Mono);
            UiFactory.Label(line, note, TextSize.Body, Theme.PaperInk, FontStyles.Bold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return line;
        }

        /// <summary>Tu asistencia en la libreta, con la raya del mínimo que pide tu país y lo que significa.</summary>
        public static void Attendance(Transform book, string label, int percent, int minimum, string note)
        {
            RectTransform line = Line(book, "Asistencia");
            line.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 30, 12);
            KeepWhole(UiFactory.Label(line, label, TextSize.Body, Theme.PaperInk, FontStyles.Bold));
            SoftMeter(line, percent / 100f, percent >= minimum ? Theme.GoodPaperInk : Theme.BadPaperInk, Theme.PaperBarBack, minimum / 100f, Theme.PaperInk);
            KeepWhole(UiFactory.Label(line, percent + " %", TextSize.Body, Theme.PaperInk, FontStyles.Bold));
            UiFactory.Label(book, note, TextSize.Note, Theme.PaperMutedInk);
        }
    }
}
