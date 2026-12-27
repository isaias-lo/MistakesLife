#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de la carta del momento al centro (regla de Isaias del 11-12-2026, la carta A de
    /// la invitación del grupo): la etiqueta chica ("1 de 4", "Última hora"), la caja de una
    /// respuesta, las fichas de lo que ganas (✓) y pierdes (▲) y la burbuja de un chat. Las usa
    /// LifeScreen.MomentCard y cualquier carta nueva de decisión.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>
        /// Una etiqueta chica con fondo, en letra de máquina ("1 de 4", "Última hora"). Ocupa solo lo
        /// que mide su palabra.
        /// </summary>
        public static RectTransform MomentTag(Transform parent, string text, Color back, Color ink)
        {
            // En una columna, la etiqueta va dentro de una línea: si no, se estira a todo el ancho.
            VerticalLayoutGroup column = parent.GetComponent<VerticalLayoutGroup>();
            if (column != null && column.childForceExpandWidth)
            {
                parent = Line(parent, "Línea de etiqueta");
            }

            RectTransform tag = UiFactory.Child(parent, "Etiqueta");
            HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            UiFactory.RoundedImage(tag.gameObject, back).raycastTarget = false;
            LayoutElement size = tag.gameObject.AddComponent<LayoutElement>();
            size.flexibleWidth = 0;
            TextMeshProUGUI label = UiFactory.Label(tag, text, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return tag;
        }

        /// <summary>Ancho de la franja de la respuesta que te conviene.</summary>
        private const float MomentStripe = 14f;

        /// <summary>
        /// La caja de una respuesta: su fondo y su borde (del color de la app si está tocada). La que
        /// te conviene lleva una franja gruesa a la izquierda, sin palabras (Isaias, 11-12-2026: "con
        /// solo la franja de color ya se entiende"); la franja es una forma, no solo un color.
        /// </summary>
        public static RectTransform MomentBox(Transform parent, Color fill, Color border, Color? stripe = null)
        {
            RectTransform box = UiFactory.Column(parent, "Respuesta", 26, 12);
            UiFactory.RoundedImage(box.gameObject, fill);
            Edge(box, border);
            if (stripe.HasValue)
            {
                box.GetComponent<VerticalLayoutGroup>().padding.left = 26 + (int)MomentStripe;
                RectTransform band = UiFactory.Child(box, "Franja");
                band.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                band.anchorMin = new Vector2(0f, 0f);
                band.anchorMax = new Vector2(0f, 1f);
                band.pivot = new Vector2(0f, 0.5f);
                band.sizeDelta = new Vector2(MomentStripe, 0f);
                band.anchoredPosition = Vector2.zero;
                UiFactory.RoundedImage(band.gameObject, stripe.Value).raycastTarget = false;
            }

            return box;
        }

        /// <summary>
        /// Lo que te cambia una respuesta, una ficha por línea: ✓ lo que ganas en verde y ▲ lo que
        /// pierdes en rojo. La marca va escrita (en Plex Mono, la única letra que la tiene segura),
        /// así el color nunca va solo.
        /// </summary>
        public static void MomentChips(Transform parent, IEnumerable<string> gains, IEnumerable<string> losses)
        {
            foreach (string loss in losses)
            {
                MomentChip(parent, "▲", loss, Theme.MomentLoss, Theme.MomentLossInk);
            }

            foreach (string gain in gains)
            {
                MomentChip(parent, "✓", gain, Theme.MomentGain, Theme.MomentGainInk);
            }
        }

        private static void MomentChip(Transform parent, string mark, string text, Color back, Color ink)
        {
            RectTransform row = Line(parent, "Ficha");
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            RectTransform chip = UiFactory.Child(row, "Ficha " + mark);
            HorizontalLayoutGroup layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 20, 8, 8);
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            UiFactory.RoundedImage(chip.gameObject, back).raycastTarget = false;
            TextMeshProUGUI sign = UiFactory.Label(chip, mark, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
            sign.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.Label(chip, text, TextSize.Note, ink);
        }

        /// <summary>
        /// Una burbuja de chat dentro de una carta: la de otra persona a la izquierda con su cara y su
        /// nombre; la tuya a la derecha, sin cara (idea 62: tu respuesta como burbuja).
        /// </summary>
        public static RectTransform ChatBubble(Transform parent, Texture? face, string who, string text, Color whoInk, Color fill, Color ink, bool mine)
        {
            RectTransform row = Line(parent, mine ? "Tu respuesta" : "Mensaje");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.spacing = 16;
            if (mine)
            {
                RectTransform gap = UiFactory.Child(row, "Espacio");
                gap.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
            else
            {
                Carnet(row, face, 72);
            }

            RectTransform bubble = UiFactory.Column(row, "Burbuja", 24, 6);
            UiFactory.RoundedImage(bubble.gameObject, fill).raycastTarget = false;
            LayoutElement size = bubble.gameObject.AddComponent<LayoutElement>();
            size.flexibleWidth = mine ? 0 : 1;
            if (who.Length > 0)
            {
                UiFactory.Label(bubble, who, TextSize.Note, whoInk, FontStyles.Bold, Face.Mono);
            }

            UiFactory.Label(bubble, text, TextSize.Body, ink);
            return row;
        }
    }
}
