#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de "Tu infancia en un minuto" (Desde los 18, P4d; boceto aprobado por Isaias el 05-12-2026):
    /// la cabecera Pacífico, cada recuerdo con su foto chica en blanco y negro (ya pasó) y el papel "Llegas a
    /// 4° medio con", en dos columnas como una libreta (idea 19).
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Lado de la foto chica de un recuerdo de la infancia.</summary>
        private const int ChildhoodPhotoSide = 210;

        /// <summary>La cabecera Pacífico: arriba la línea de edades en letra de máquina y el título grande.</summary>
        public static RectTransform ChildhoodHeader(Transform parent, string range, string title)
        {
            RectTransform band = Stack(parent, "Cabecera de la infancia", 6);
            Image back = band.gameObject.AddComponent<Image>();
            back.color = Theme.Brand;
            back.raycastTarget = false;
            band.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(48, 48, 40, 36);
            UiFactory.Label(band, range, TextSize.Note, Theme.BrandInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(band, title, TextSize.ScreenTitle, Theme.BrandInk, FontStyles.Normal, Face.Title);
            return band;
        }

        /// <summary>
        /// Un recuerdo de la infancia: la foto chica en blanco y negro con borde de papel (si ese año tuvo foto),
        /// la edad en letra de máquina y lo que pasó. Lo que volvió de tu pasado lleva su palabra con flecha:
        /// el color nunca va solo.
        /// </summary>
        public static RectTransform ChildhoodMemory(Transform parent, string age, string text, string tag, RowTone tone, Texture? photo)
        {
            RectTransform row = Line(parent, "Recuerdo");
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

            RectTransform frame = Stack(row, "Foto chica", 0);
            LayoutElement frameSize = frame.gameObject.AddComponent<LayoutElement>();
            frameSize.minWidth = frameSize.preferredWidth = ChildhoodPhotoSide;
            frameSize.minHeight = frameSize.preferredHeight = ChildhoodPhotoSide;
            if (photo != null)
            {
                Image paper = frame.gameObject.AddComponent<Image>();
                paper.sprite = Straight;
                paper.type = Image.Type.Sliced;
                paper.color = Theme.Ink;
                paper.raycastTarget = false;
                frame.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(10, 10, 10, 10);
                Photo(frame, photo, true, ChildhoodPhotoSide - 20);
            }
            else
            {
                // Sin foto ese año: la edad grande ocupa su lugar, para que la columna no se corra.
                TextMeshProUGUI big = UiFactory.Label(frame, age, TextSize.Score, Theme.FadedInk, FontStyles.Bold, Face.Mono);
                big.alignment = TextAlignmentOptions.Center;
            }

            RectTransform words = Stack(row, "Qué pasó", 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, age, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            if (tag.Length > 0)
            {
                string arrow = tone == RowTone.Bad ? "▼ " : tone == RowTone.Good ? "▲ " : "↺ ";
                UiFactory.Label(words, arrow + tag, TextSize.Note, tone == RowTone.Bad ? Theme.Bad : tone == RowTone.Good ? Theme.Good : Theme.MutedInk,
                    FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            }

            UiFactory.Label(words, text, TextSize.Body, Theme.Ink, FontStyles.Normal, Face.Body);
            return row;
        }

        /// <summary>El papel "Llegas a 4° medio con": el título y lo que traes, en dos columnas como una libreta.</summary>
        public static RectTransform ChildhoodArrival(Transform parent, string title, IReadOnlyList<string> lines)
        {
            RectTransform paper = PaperStack(parent, "Llegas con", 14);
            UiFactory.Label(paper, title, TextSize.Emphasis, Theme.PaperInk, FontStyles.Normal, Face.Title);
            RectTransform pair = null!;
            for (int i = 0; i < lines.Count; i++)
            {
                if (i % 2 == 0)
                {
                    pair = Line(paper, "Par");
                    HorizontalLayoutGroup layout = pair.GetComponent<HorizontalLayoutGroup>();
                    layout.childAlignment = TextAnchor.UpperLeft;
                    layout.childForceExpandWidth = true;
                }

                TextMeshProUGUI label = UiFactory.Label(pair, lines[i], TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Body);
                LayoutElement size = label.gameObject.AddComponent<LayoutElement>();
                size.minWidth = 0;
                size.preferredWidth = 0;
                size.flexibleWidth = 1;
            }

            if (lines.Count % 2 == 1)
            {
                // La última sola no se estira a todo el ancho: queda en su columna.
                LayoutElement gap = UiFactory.Child(pair, "Hueco").gameObject.AddComponent<LayoutElement>();
                gap.minWidth = 0;
                gap.preferredWidth = 0;
                gap.flexibleWidth = 1;
            }

            return paper;
        }
    }
}
