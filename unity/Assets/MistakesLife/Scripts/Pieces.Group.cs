#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas del grupo "Familia" de Mensajito (idea 34, boceto A elegido por Isaias el 27-12-2026): las caras de los
    /// que están, el mensaje fijado (idea 38), la burbuja con la cara y el nombre de quien habla, la encuesta con las
    /// caras de los que van (idea 36) y la respuesta que dice con flecha y palabras a quién le cae bien o mal.
    /// </summary>
    public static partial class Pieces
    {
        private const int GroupFace = 60;
        private const int GroupFacesShown = 5;
        private const int GroupVoteFace = 48;
        private const int GroupPhotoHeight = 380;
        private const int GroupBar = 16;

        /// <summary>
        /// Las caras de los que están en el grupo, en la barra de la app: así se ve con quién hablas aunque bajes por los
        /// mensajes. Los que no caben van como número ("+2").
        /// </summary>
        public static void GroupMembers(Transform bar, IReadOnlyList<Texture?> faces)
        {
            int shown = faces.Count > GroupFacesShown ? GroupFacesShown - 1 : faces.Count;
            for (int i = 0; i < shown; i++)
            {
                Carnet(bar, faces[i], GroupFace);
            }

            if (faces.Count > shown)
            {
                TextMeshProUGUI more = UiFactory.Label(bar, "+" + (faces.Count - shown), TextSize.Note, Color.white, FontStyles.Bold, Face.Mono);
                more.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        /// <summary>
        /// El mensaje fijado, que queda a la vista aunque bajes por los mensajes. Si te cambiaron un fin de semana, el
        /// horario de siempre va tachado y debajo el nuevo.
        /// </summary>
        public static RectTransform GroupPin(Transform parent, GroupPinView pin)
        {
            RectTransform bar = Line(parent, "Mensaje fijado");
            HorizontalLayoutGroup layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 14, 14);
            layout.spacing = 18;
            Image back = bar.gameObject.AddComponent<Image>();
            back.color = Theme.MailWhite;
            back.raycastTarget = false;
            EmojiIcon(bar, "📌", 44);
            RectTransform words = Stack(bar, "Lo fijado", 2);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, pin.Title, TextSize.Note, Theme.ChatGreen, FontStyles.Bold);
            if (pin.OldText != null)
            {
                UiFactory.Label(words, pin.OldText, TextSize.Note, Theme.PaperMutedInk, FontStyles.Strikethrough);
            }

            UiFactory.Label(words, pin.Text, TextSize.Note, Theme.PaperInk, pin.OldText != null ? FontStyles.Bold : FontStyles.Normal);
            return bar;
        }

        /// <summary>
        /// La burbuja de alguien del grupo: su cara a la izquierda, su nombre con lo que es tuyo y el mensaje. Devuelve la
        /// burbuja, para sumarle la encuesta o la foto.
        /// </summary>
        public static RectTransform GroupBubble(Transform parent, Texture? face, string who, string? forwarded, string text)
        {
            RectTransform row = Line(parent, "Mensaje del grupo");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.spacing = 14;
            Carnet(row, face, 72);
            RectTransform bubble = UiFactory.Column(row, "Burbuja", 20, 8, Theme.BubbleTheirs);
            bubble.GetComponent<Image>().pixelsPerUnitMultiplier = 1.4f;
            bubble.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(bubble, who, TextSize.Note, Theme.ChatGreen, FontStyles.Bold);
            if (forwarded != null)
            {
                RectTransform mark = Line(bubble, "Reenviado");
                mark.GetComponent<HorizontalLayoutGroup>().spacing = 10;
                EmojiIcon(mark, "📢", 34);
                UiFactory.Label(mark, forwarded, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            UiFactory.Label(bubble, text, TextSize.Body, Theme.PaperInk);
            return bubble;
        }

        /// <summary>Una opción de la encuesta: la palabra, las caras de los que la eligieron, cuántos son y su barra.</summary>
        public static RectTransform GroupVote(Transform bubble, string option, IReadOnlyList<Texture?> faces, int total)
        {
            RectTransform vote = Stack(bubble, "Voto", 6);
            RectTransform top = Line(vote, "Opción y caras");
            top.GetComponent<HorizontalLayoutGroup>().spacing = 8;
            TextMeshProUGUI word = UiFactory.Label(top, option, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            word.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            foreach (Texture? face in faces)
            {
                Carnet(top, face, GroupVoteFace);
            }

            TextMeshProUGUI count = UiFactory.Label(top, faces.Count.ToString(), TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            count.textWrappingMode = TextWrappingModes.NoWrap;

            RectTransform track = UiFactory.Child(vote, "Barra");
            LayoutElement size = track.gameObject.AddComponent<LayoutElement>();
            size.preferredHeight = size.minHeight = GroupBar;
            UiFactory.RoundedImage(track.gameObject, Theme.ChatPill).pixelsPerUnitMultiplier = 4f;
            if (faces.Count > 0 && total > 0)
            {
                RectTransform fill = UiFactory.Child(track, "Votos");
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = new Vector2((float)faces.Count / total, 1f);
                fill.offsetMin = fill.offsetMax = Vector2.zero;
                UiFactory.RoundedImage(fill.gameObject, Theme.ChatGreen).pixelsPerUnitMultiplier = 4f;
            }

            return vote;
        }

        /// <summary>La foto que alguien manda después (idea 36), con los que fueron.</summary>
        public static RawImage GroupPhoto(Transform bubble, Texture? picture) => Photo(bubble, picture, false, GroupPhotoHeight);

        /// <summary>
        /// Algo que puedes contestar en el grupo: el texto y debajo lo que sube (▲ verde) y lo que baja (▼ rojo), siempre
        /// con palabras.
        /// </summary>
        public static UnityEngine.UI.Button GroupReply(Transform parent, GroupReplyView reply, UnityAction onClick)
        {
            RectTransform card = UiFactory.Column(parent, "Respuesta", 22, 6, Theme.MailWhite);
            UnityEngine.UI.Button button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.onClick.AddListener(onClick);
            UiFactory.Label(card, reply.Text, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            if (reply.Effects.Count > 0)
            {
                RectTransform row = Line(card, "Lo que cambia");
                row.GetComponent<HorizontalLayoutGroup>().spacing = 26;
                foreach (GroupEffectView effect in reply.Effects)
                {
                    Color ink = effect.Up ? Theme.GoodPaperInk : Theme.BadPaperInk;
                    RectTransform change = Line(row, "Cambio");
                    change.GetComponent<HorizontalLayoutGroup>().spacing = 8;
                    UiFactory.Label(change, effect.Up ? "▲" : "▼", TextSize.Note, ink, FontStyles.Bold, Face.Mono);
                    TextMeshProUGUI who = UiFactory.Label(change, effect.Text, TextSize.Note, ink);
                    who.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }

            return button;
        }
    }
}
