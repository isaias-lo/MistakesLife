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
    /// Las piezas de la app de tu banco (bocetos aprobados por Isaias el 26-12-2026,
    /// https://claude.ai/artifact/Epc8AxrzymsFmtKj2G7LHR): lo que más conviene mirar hoy, lo que puedes
    /// hacer en cajas con su verbo, en qué se fue la plata del mes, lo que pide cada banco y lo que mueve
    /// tu puntaje. Todo toma los colores de la marca de tu banco (<see cref="Theme.Bank"/>).
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Alto mínimo de una caja de lo que puedes hacer.</summary>
        private const int BankTileHeight = 230;

        /// <summary>Lado del cuadro con el ícono de un grupo de gastos.</summary>
        private const int BankGroupIcon = 92;

        /// <summary>Lado de la alcancía de "te quedaron".</summary>
        private const int BankPiggy = 190;

        /// <summary>
        /// Lo que más conviene mirar hoy, relleno del color del banco: la alcancía si te quedó plata, el
        /// monto grande, una frase y su botón. Si es algo por arreglar, va con borde rojo y su aviso "▲".
        /// </summary>
        public static RectTransform BankHighlight(Transform parent, AppBrand brand, BankHighlightView today, UnityAction onTap)
        {
            Color fill = today.Good ? brand.Accent : brand.Card;
            Color ink = today.Good ? brand.AccentInk : brand.Ink;
            RectTransform card = UiFactory.Column(parent, "Lo de hoy", 32, 20, fill);
            if (!today.Good)
            {
                Edge(card, brand.Bad);
            }

            RectTransform line = Line(card, "Qué pasa");
            Texture2D? piggy = today.Good ? Resources.Load<Texture2D>("Banco/alcancia") : null;
            if (piggy != null)
            {
                RectTransform holder = UiFactory.Child(line, "Alcancia");
                RawImage picture = holder.gameObject.AddComponent<RawImage>();
                picture.texture = piggy;
                picture.raycastTarget = false;
                LayoutElement size = holder.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = BankPiggy * piggy.width / (float)Mathf.Max(piggy.width, piggy.height);
                size.minHeight = size.preferredHeight = BankPiggy * piggy.height / (float)Mathf.Max(piggy.width, piggy.height);
            }

            RectTransform words = Stack(line, "Palabras", 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, (today.Good ? string.Empty : "▲ ") + today.Title, TextSize.Body, ink, FontStyles.Bold);
            FitOneLine(UiFactory.Label(words, today.AmountLabel, TextSize.Amount, today.Good ? ink : brand.Bad, FontStyles.Bold, Face.Mono), TextSize.Amount);
            UiFactory.Label(words, today.Note, TextSize.Note, ink);
            UiFactory.MakeButton(card, today.Button, today.Good ? brand.AccentInk : brand.Accent, today.Good ? brand.Accent : brand.AccentInk, onTap);
            return card;
        }

        /// <summary>
        /// Lo que puedes hacer en tu banco, en cajas de a dos: el ícono, el verbo y un dato de hoy. Lo que
        /// todavía no puedes va más apagado, con el candado y lo que te falta escrito.
        /// </summary>
        public static RectTransform BankActions(Transform parent, AppBrand brand, IReadOnlyList<BankActionView> actions, UnityAction<string> onTap)
        {
            RectTransform column = Stack(parent, "Qué puedes hacer", 20);
            for (int i = 0; i < actions.Count; i += 2)
            {
                RectTransform row = UiFactory.Child(column, "Fila de cajas");
                HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 20;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
                BankTile(row, brand, actions[i], onTap);
                if (i + 1 < actions.Count)
                {
                    BankTile(row, brand, actions[i + 1], onTap);
                }
            }

            return column;
        }

        private static void BankTile(Transform row, AppBrand brand, BankActionView action, UnityAction<string> onTap)
        {
            string door = action.Door;
            RectTransform tile = UiFactory.Column(row, action.Title, 28, 10, action.Locked ? brand.Screen : brand.Card);
            LayoutElement size = tile.gameObject.AddComponent<LayoutElement>();
            size.minHeight = BankTileHeight;
            EqualWidth(size);
            Edge(tile, action.Bad ? brand.Bad : brand.Border);
            Image touch = tile.GetComponent<Image>();
            touch.raycastTarget = true;
            UnityEngine.UI.Button button = tile.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.onClick.AddListener(() => onTap(door));

            RectTransform top = Line(tile, "Icono");
            Icons.Place(top, "banco." + action.Icon, 60f, action.Locked ? brand.MutedInk : brand.Accent);
            if (action.Locked)
            {
                UiFactory.Child(top, "Aire").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                Icons.Place(top, Icons.Lock, 48f, brand.MutedInk);
            }

            UiFactory.Label(tile, action.Title, TextSize.Emphasis, action.Locked ? brand.MutedInk : brand.Ink, FontStyles.Bold);
            UiFactory.Label(tile, (action.Bad ? "▲ " : string.Empty) + action.Fact, TextSize.Note, action.Bad ? brand.Bad : brand.MutedInk, action.Bad ? FontStyles.Bold : FontStyles.Normal);
        }

        /// <summary>
        /// En qué se fue la plata del mes: el ícono del grupo en su color, su nombre, el monto, una barra
        /// con su parte y cuánto de cada $100 se llevó. Al tocarlo se abre con sus movimientos y, si se
        /// puede, el botón para cambiar esos gastos. Devuelve el bloque.
        /// </summary>
        public static RectTransform BankGroup(Transform parent, AppBrand brand, BankMonthGroupView group, bool open, UnityAction onToggle, UnityAction onChange)
        {
            Color color = Theme.BankGroup(group.Id);
            RectTransform card = AppCard(parent, brand, 28, 16);
            RectTransform head = Line(card, "Grupo");
            Image touch = head.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = head.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onToggle);

            RectTransform square = UiFactory.Child(head, "Cuadro");
            LayoutElement side = square.gameObject.AddComponent<LayoutElement>();
            side.minWidth = side.preferredWidth = side.minHeight = side.preferredHeight = BankGroupIcon;
            UiFactory.RoundedImage(square.gameObject, color).raycastTarget = false;
            Image icon = Icons.Place(square, "banco.grupo." + group.Id, 60f, Theme.BankGroupInk);
            icon.GetComponent<LayoutElement>().ignoreLayout = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;

            RectTransform words = Stack(head, "Datos", 8);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform top = Line(words, "Nombre y monto");
            UiFactory.Label(top, group.Title, TextSize.Emphasis, brand.Ink, FontStyles.Bold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            KeepWhole(UiFactory.Label(top, group.AmountLabel, TextSize.Emphasis, brand.Ink, FontStyles.Bold, Face.Mono));
            RectTransform bar = UiFactory.Child(words, "Barra");
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 20;
            Image back = bar.gameObject.AddComponent<Image>();
            back.color = brand.Border;
            back.raycastTarget = false;
            Zone(bar, 0f, Mathf.Clamp(group.Percent / 100f, 0.01f, 1f), color);
            UiFactory.Label(words, group.ShareLabel, TextSize.Note, brand.MutedInk);
            KeepWhole(UiFactory.Label(head, open ? "−" : "+", TextSize.BigTitle, brand.MutedInk, FontStyles.Bold, Face.Mono));

            if (!open)
            {
                return card;
            }

            foreach (MoneyLineView movement in group.Lines)
            {
                RuleOf(card, brand.Border, 2);
                BankMovement(card, brand, movement, false);
            }

            if (group.ChangeLabel.Length > 0)
            {
                AppButton(card, brand, group.ChangeLabel, true, onChange);
            }

            return card;
        }

        /// <summary>Un movimiento de la cuenta: qué fue, cuándo y cuánto (lo que entra, en verde y con su "+").</summary>
        public static RectTransform BankMovement(Transform parent, AppBrand brand, MoneyLineView movement, bool bold)
        {
            RectTransform line = Line(parent, "Movimiento");
            RectTransform words = Stack(line, "Qué", 2);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, movement.Label, TextSize.Body, brand.Ink, bold ? FontStyles.Bold : FontStyles.Normal);
            if (movement.Note.Length > 0)
            {
                UiFactory.Label(words, movement.Note, TextSize.Note, brand.MutedInk);
            }

            KeepWhole(UiFactory.Label(line, movement.AmountLabel, TextSize.Body, movement.IsIncome ? brand.Good : brand.Ink, FontStyles.Bold, Face.Mono));
            return line;
        }

        /// <summary>
        /// La cabecera de un mes de la cartola: el nombre grande entre dos flechas del tamaño de un botón.
        /// La flecha que no lleva a ningún mes queda apagada.
        /// </summary>
        public static RectTransform BankMonthHead(Transform parent, AppBrand brand, string title, bool before, bool after, UnityAction onBefore, UnityAction onAfter)
        {
            RectTransform line = Line(parent, "Mes");
            MonthArrow(line, brand, "‹", before, onBefore);
            TextMeshProUGUI name = UiFactory.Label(line, title, TextSize.Title, brand.Ink, FontStyles.Normal, Face.Title);
            name.alignment = TextAlignmentOptions.Center;
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            MonthArrow(line, brand, "›", after, onAfter);
            return line;
        }

        private static void MonthArrow(Transform line, AppBrand brand, string sign, bool on, UnityAction onTap)
        {
            UnityEngine.UI.Button arrow = UiFactory.MakeButton(line, sign, brand.Card, on ? brand.Ink : brand.Border, onTap, TextSize.BigTitle, ButtonHeight, 8);
            Edge((RectTransform)arrow.transform, brand.Border);
            arrow.interactable = on;
            LayoutElement size = arrow.GetComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = ButtonHeight;
            size.flexibleWidth = 0;
        }

        /// <summary>
        /// Los datos que se comparan de un banco, en dos cajas (lo que cobra y lo que presta): el nombre
        /// chico y el valor grande.
        /// </summary>
        public static RectTransform BankFacts(Transform parent, AppBrand brand, IReadOnlyList<(string Title, string Value, bool Good)> facts)
        {
            RectTransform row = UiFactory.Child(parent, "Datos del banco");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            foreach ((string title, string value, bool good) in facts)
            {
                RectTransform box = UiFactory.Column(row, title, 22, 6, brand.Screen);
                EqualWidth(box.gameObject.AddComponent<LayoutElement>());
                Edge(box, brand.Border);
                UiFactory.Label(box, title, TextSize.Note, brand.MutedInk);
                FitOneLine(UiFactory.Label(box, value, TextSize.Subtitle, good ? brand.Good : brand.Ink, FontStyles.Bold, Face.Mono), TextSize.Subtitle);
            }

            return row;
        }

        /// <summary>
        /// Algo que se pide, con su marca y su palabra: "✓ Lo tienes" en verde o "× Te falta" en rojo
        /// (nunca solo el color).
        /// </summary>
        public static RectTransform BankNeed(Transform parent, AppBrand brand, string text, bool met, string word)
        {
            RectTransform line = Line(parent, "Requisito");
            UiFactory.Label(line, text, TextSize.Body, brand.Ink).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            KeepWhole(UiFactory.Label(line, (met ? "✓ " : "× ") + word, TextSize.Note, met ? brand.Good : brand.Bad, FontStyles.Bold, Face.Mono));
            return line;
        }

        /// <summary>Una barra: qué parte de algo se lleva (la cuota de tu sueldo). El dato va siempre escrito al lado.</summary>
        public static RectTransform BankShare(Transform parent, AppBrand brand, float share, Color fill)
        {
            RectTransform track = UiFactory.Child(parent, "Barra");
            track.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
            track.gameObject.AddComponent<Image>().color = brand.Border;
            Zone(track, 0f, Mathf.Clamp01(share), fill);
            return track;
        }

        /// <summary>
        /// El papel con lo que mira el banco antes de prestarte: cada cosa con tu dato de hoy y su timbre con la
        /// palabra (cumples o te falta; nunca solo el color).
        /// </summary>
        public static RectTransform BankPaper(Transform parent, IReadOnlyList<BankRequirementView> checks, string met, string missing)
        {
            RectTransform paper = UiFactory.Column(parent, "Papel del banco", 28, 18);
            Image back = paper.gameObject.AddComponent<Image>();
            back.sprite = Straight;
            back.type = Image.Type.Sliced;
            back.color = Theme.Paper;
            back.raycastTarget = false;
            foreach (BankRequirementView check in checks)
            {
                RectTransform line = Line(paper, "Requisito");
                RectTransform words = Stack(line, "Qué", 2);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(words, check.Text, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
                if (check.Detail.Length > 0)
                {
                    UiFactory.Label(words, check.Detail, TextSize.Note, Theme.PaperMutedInk);
                }

                RectTransform room = UiFactory.Child(line, "Lugar del timbre");
                LayoutElement size = room.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = PaperStampWidth;
                size.minHeight = PaperStampHeight;
                Stamp(room, check.Met ? met : missing, new Vector2(1f, 0.5f), Vector2.zero, check.Met ? Theme.GoodPaperInk : Theme.KeyInk, Theme.Paper, Face.Mono);
            }

            return paper;
        }

        /// <summary>Lo que ocupa el timbre de cada línea del papel del banco.</summary>
        private const int PaperStampWidth = 270;
        private const int PaperStampHeight = 96;

        /// <summary>El banco de al lado, que asoma a un costado: su color y su logo. Al tocarlo pasa al centro.</summary>
        public static RectTransform BankPeek(Transform parent, AppBrand brand, UnityAction onTap)
        {
            RectTransform peek = UiFactory.Child(parent, "Asoma " + brand.Id);
            Image fill = UiFactory.RoundedImage(peek.gameObject, brand.Card);
            fill.raycastTarget = true;
            LayoutElement size = peek.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = BankPeekWidth;
            size.flexibleHeight = 1;
            UnityEngine.UI.Button button = peek.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = fill;
            button.onClick.AddListener(onTap);
            RectTransform logo = AppLogo(peek, brand.Id, BankPeekWidth - 24);
            logo.anchorMin = logo.anchorMax = logo.pivot = new Vector2(0.5f, 0.5f);
            logo.sizeDelta = new Vector2(BankPeekWidth - 24, BankPeekWidth - 24);
            logo.anchoredPosition = Vector2.zero;
            return peek;
        }

        /// <summary>Ancho del banco que asoma: el de un botón, para poder tocarlo.</summary>
        private const int BankPeekWidth = 112;

        /// <summary>Lo que mueve tu puntaje: qué es, cómo vas y, a la derecha, cuántos puntos (con su signo).</summary>
        public static RectTransform BankFactor(Transform parent, AppBrand brand, string title, string detail, string points, RowTone tone)
        {
            Color ink = tone == RowTone.Bad ? brand.Bad : tone == RowTone.Good ? brand.Good : brand.MutedInk;
            RectTransform card = AppCard(parent, brand, 28, 6);
            RectTransform line = Line(card, "Factor");
            RectTransform words = Stack(line, "Qué", 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, title, TextSize.Emphasis, brand.Ink, FontStyles.Bold);
            if (detail.Length > 0)
            {
                UiFactory.Label(words, detail, TextSize.Note, brand.MutedInk);
            }

            if (points.Length > 0)
            {
                KeepWhole(UiFactory.Label(line, points, TextSize.Emphasis, ink, FontStyles.Bold, Face.Mono));
            }

            return card;
        }

        /// <summary>Las cajas de una fila quedan del mismo ancho, digan lo que digan adentro.</summary>
        private static void EqualWidth(LayoutElement size)
        {
            size.minWidth = 0;
            size.preferredWidth = 1;
            size.flexibleWidth = 1;
        }

        /// <summary>Un monto que nunca se parte en dos líneas: si no cabe, se achica hasta la letra de nota.</summary>
        private static void FitOneLine(TextMeshProUGUI label, int biggest)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = TextSize.Note;
            label.fontSizeMax = biggest;
        }
    }
}
