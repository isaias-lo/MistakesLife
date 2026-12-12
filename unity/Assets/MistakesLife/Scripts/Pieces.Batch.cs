#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de la tanda de momentos (P4g-2, aprobadas por Isaias el 11-12-2026): la hoja "Tu año
    /// en N momentos" (boceto 1A, idea 1 de With Life) con el clave timbrado primero (idea 5, de la
    /// bandeja de Football Manager) y la cartola timbrada del cierre (idea 8, de la cartola del banco).
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Ancho de la foto carnet de cada momento de la hoja.</summary>
        private const int BatchFaceWidth = 88;

        /// <summary>
        /// La hoja de la tanda: papel beige oscuro, lo que pasó en letra de máquina ("PASÓ UN AÑO") y
        /// cuántos momentos esperan en grande. Devuelve el papel, donde van las filas (<see cref="BatchMomentRow"/>).
        /// </summary>
        public static RectTransform MomentBatchSheet(Transform parent, string kicker, string title)
        {
            RectTransform sheet = PaperStack(parent, "Tu tanda de momentos", 8);
            UiFactory.Label(sheet, kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            UiFactory.Label(sheet, title, TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            RuleOf(sheet, Theme.PaperInk, 4);
            return sheet;
        }

        /// <summary>
        /// Un momento de la hoja: la foto carnet de quien está (o un papel en blanco si es sin nadie),
        /// el mes y el lugar en letra de máquina y el momento. El clave lleva su timbre rojo con la
        /// palabra ("CLAVE · VA PRIMERO"): el color nunca va solo.
        /// </summary>
        public static RectTransform BatchMomentRow(Transform parent, Texture? face, string head, string text, string? keyStamp)
        {
            RectTransform row = Line(parent, "Momento de la tanda");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 14, 14);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.UpperLeft;
            if (face != null)
            {
                Carnet(row, face, BatchFaceWidth);
            }
            else
            {
                RectTransform blank = Stack(row, "Sin nadie", 0);
                Image back = blank.gameObject.AddComponent<Image>();
                back.sprite = Straight;
                back.type = Image.Type.Sliced;
                back.color = Theme.PaperRule;
                back.raycastTarget = false;
                LayoutElement size = blank.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = BatchFaceWidth;
                size.minHeight = size.preferredHeight = BatchFaceWidth * 4 / 3;
                size.flexibleWidth = 0;
            }

            RectTransform words = Stack(row, "Qué pasó", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, head, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            TextMeshProUGUI line = UiFactory.Label(words, text, TextSize.Body, Theme.PaperInk);
            line.maxVisibleLines = 3;
            line.overflowMode = TextOverflowModes.Ellipsis;
            if (keyStamp != null)
            {
                SmallStamp(words, keyStamp, Theme.KeyInk);
            }

            RuleOf(parent, Theme.PaperRule, 2);
            return row;
        }

        /// <summary>
        /// La cartola del cierre de la tanda: papel beige oscuro con su título y el timbre "REGISTRADO"
        /// en la esquina. Devuelve el papel, donde van sus partes (<see cref="BatchClosingPart"/>).
        /// </summary>
        public static RectTransform BatchClosing(Transform parent, string title, string stamp)
        {
            RectTransform paper = PaperStack(parent, "Cartola de la tanda", 10);
            TextMeshProUGUI head = UiFactory.Label(paper, title, TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            head.margin = new Vector4(0f, 0f, StampRoom, 0f);
            RuleOf(paper, Theme.PaperInk, 4);
            Stamp(paper, stamp, new Vector2(1f, 1f), new Vector2(-28f, 18f), Theme.KeyInk, Theme.Paper, Face.Mono);
            return paper;
        }

        /// <summary>
        /// Una parte de la cartola: su nombre en letra de máquina con cuántos en grande ("LO QUE
        /// DECIDISTE TÚ · 4"), una línea por cosa con su mes y, si hay, una nota chica al pie.
        /// </summary>
        public static RectTransform BatchClosingPart(Transform paper, string label, int count, IEnumerable<(string Month, string Text)> lines, string? note)
        {
            RectTransform part = Stack(paper, label, 6);
            RectTransform top = Line(part, "Nombre y cuántos");
            TextMeshProUGUI name = UiFactory.Label(top, label, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI number = UiFactory.Label(top, count.ToString(), TextSize.Emphasis, Theme.PaperInk, FontStyles.Normal, Face.Title);
            KeepWhole(number);
            foreach ((string month, string text) in lines)
            {
                RectTransform line = Line(part, "Línea");
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                TextMeshProUGUI when = UiFactory.Label(line, month, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
                LayoutElement whenSize = when.gameObject.AddComponent<LayoutElement>();
                whenSize.minWidth = whenSize.preferredWidth = BatchMonthWidth;
                TextMeshProUGUI what = UiFactory.Label(line, text, TextSize.Body, Theme.PaperInk);
                what.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (note != null)
            {
                UiFactory.Label(part, note, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            RuleOf(paper, Theme.PaperRule, 2);
            return part;
        }

        /// <summary>Ancho de la columna del mes en la cartola ("septiembre" entra entero).</summary>
        private const int BatchMonthWidth = 190;

        /// <summary>Un papel beige oscuro con margen, en columna.</summary>
        private static RectTransform PaperStack(Transform parent, string name, int spacing)
        {
            RectTransform paper = Stack(parent, name, spacing);
            Image back = paper.gameObject.AddComponent<Image>();
            back.sprite = Straight;
            back.type = Image.Type.Sliced;
            back.color = Theme.Paper;
            back.raycastTarget = false;
            paper.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 28, 30);
            return paper;
        }

        /// <summary>Un timbre chico en la columna, con borde y la palabra en la tinta pedida.</summary>
        private static RectTransform SmallStamp(Transform parent, string text, Color ink)
        {
            RectTransform row = Line(parent, "Timbre chico");
            RectTransform stamp = Line(row, "Timbre");
            stamp.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(14, 14, 4, 4);
            stamp.localEulerAngles = new Vector3(0f, 0f, HabitStampTurn);
            RectTransform border = UiFactory.Child(stamp, "Borde");
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(border);
            Image frame = border.gameObject.AddComponent<Image>();
            frame.sprite = Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = ink;
            frame.raycastTarget = false;
            TextMeshProUGUI word = UiFactory.Label(stamp, text, TextSize.Note, ink, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            KeepWhole(word);
            UiFactory.Child(row, "Resto").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return stamp;
        }
    }
}
