#nullable enable

using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>Las piezas de la Tienda del menú: la zona tocable de un objeto de la repisa, su etiqueta y las cajas de su ficha.</summary>
    public static partial class Pieces
    {
        /// <summary>
        /// Un objeto de la repisa: una zona tocable sobre la foto, con su etiqueta de papel colgando y, si ya
        /// es tuyo o espera el pago, su timbre (siempre con la palabra, nunca solo el color).
        /// </summary>
        /// <param name="spot">La zona, en partes de la foto: izquierda, arriba, ancho y alto (de 0 a 1).</param>
        /// <param name="waiting">Si espera el pago: su timbre va en amarillo y no en verde.</param>
        /// <param name="tag">A qué altura de la zona va la etiqueta (0 arriba, 1 abajo).</param>
        public static RectTransform ShelfSpot(Transform shelf, Rect spot, float tag, string name, string price, string? stamp, bool waiting, UnityAction onClick)
        {
            RectTransform zone = UiFactory.Child(shelf, name + ", " + price);
            zone.anchorMin = new Vector2(spot.x, 1f - spot.y - spot.height);
            zone.anchorMax = new Vector2(spot.x + spot.width, 1f - spot.y);
            zone.offsetMin = Vector2.zero;
            zone.offsetMax = Vector2.zero;
            Image touch = zone.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = zone.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);

            RectTransform paper = UiFactory.Child(zone, "Etiqueta");
            paper.anchorMin = paper.anchorMax = new Vector2(0.5f, 1f - tag);
            paper.pivot = new Vector2(0.5f, 1f);
            paper.anchoredPosition = Vector2.zero;
            Image back = paper.gameObject.AddComponent<Image>();
            back.sprite = Straight;
            back.type = Image.Type.Sliced;
            back.color = Theme.StoreTag;
            back.raycastTarget = false;
            VerticalLayoutGroup lines = paper.gameObject.AddComponent<VerticalLayoutGroup>();
            lines.padding = new RectOffset(24, 24, 12, 14);
            lines.childControlWidth = true;
            lines.childControlHeight = true;
            ContentSizeFitter fit = paper.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI title = UiFactory.Label(paper, name, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI cost = UiFactory.Label(paper, price, TextSize.Note, Theme.PaperInk, FontStyles.Normal, Face.Mono);
            cost.textWrappingMode = TextWrappingModes.NoWrap;
            cost.alignment = TextAlignmentOptions.Center;

            if (stamp != null)
            {
                Stamp(zone, stamp, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), waiting ? Theme.Accent : Theme.StoreOwned, Theme.StoreBack, Face.Mono);
            }

            return zone;
        }

        /// <summary>La foto de un objeto de la Tienda, de lado a lado, sin estirarse.</summary>
        /// <param name="aspect">Ancho dividido por alto de la foto original (Unity puede guardarla con otra medida).</param>
        public static RectTransform StorePhoto(Transform parent, string picture, float aspect, int height)
        {
            RectTransform frame = UiFactory.Child(parent, "Foto");
            frame.gameObject.AddComponent<RectMask2D>();
            LayoutElement size = frame.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
            CoverImage(frame, "Objeto", Resources.Load<Texture2D>(picture), 0.5f).GetComponent<CoverCrop>().SourceAspect = aspect;
            return frame;
        }

        /// <summary>Una caja con una idea: su título en negrita y una línea.</summary>
        public static RectTransform StoreBox(Transform parent, string title, string line)
        {
            RectTransform box = UiFactory.Column(parent, title, 30, 6, Theme.StoreCard);
            UiFactory.Label(box, title, TextSize.Body, Theme.BrandInk, FontStyles.Bold);
            UiFactory.Label(box, line, TextSize.Note, Theme.BrandInk);
            return box;
        }

        /// <summary>Una compra en Tus compras: su foto, qué es, para qué sirve y su timbre.</summary>
        public static RectTransform StorePurchase(Transform parent, string picture, float aspect, string name, string detail, string? stamp, bool waiting, UnityAction onClick)
        {
            RectTransform card = UiFactory.Child(parent, name);
            Image back = UiFactory.RoundedImage(card.gameObject, Theme.StoreCard);
            UnityEngine.UI.Button button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);
            HorizontalLayoutGroup row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(24, 28, 24, 24);
            row.spacing = 28;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            RectTransform photo = StorePhoto(card, picture, aspect, 210);
            LayoutElement size = photo.GetComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 210;
            RectTransform words = UiFactory.Column(card, "Palabras", 0, 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, name, TextSize.Emphasis, Theme.BrandInk, FontStyles.Bold);
            UiFactory.Label(words, detail, TextSize.Note, Theme.BrandInk);
            if (stamp != null)
            {
                // Un lugar propio debajo del texto, para que el timbre no tape ninguna palabra.
                RectTransform room = UiFactory.Child(words, "Lugar del timbre");
                room.gameObject.AddComponent<LayoutElement>().minHeight = 132;
                Stamp(room, stamp, new Vector2(0f, 0.5f), new Vector2(6f, 0f), waiting ? Theme.Accent : Theme.StoreOwned, Theme.StoreBack, Face.Mono);
            }

            return card;
        }
    }
}
