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

        /// <summary>Una tarjeta de la pila que asoma por arriba de la tuya: su color de nivel, su nombre, lo que da o pide y su estado escrito.</summary>
        public static RectTransform CardEdge(Transform pile, int tier, string bankId, string name, string detail, string state)
        {
            Color ink = Theme.BankCardInk(tier);
            RectTransform edge = UiFactory.Column(pile, "Asoma " + name, 3, 0, Theme.BankCardEdge);
            RectTransform card = UiFactory.Column(edge, "Frente", 28, 4, Theme.BankCardFill(tier, bankId));
            RectTransform line = Line(card, "Nombre");
            UiFactory.Label(line, name, TextSize.Subtitle, ink, FontStyles.Normal, Face.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            KeepWhole(UiFactory.Label(line, state, TextSize.Note, ink, FontStyles.Bold, Face.Mono));
            UiFactory.Label(card, detail, TextSize.Note, Theme.BankCardMutedInk(tier));
            return edge;
        }

        /// <summary>Tu tarjeta de crédito abierta: lo que todavía puedes gastar, la barra del cupo y cuánto usaste.</summary>
        public static RectTransform CardOpen(Transform pile, int tier, string bankId, string name, string state, string caption, string left, float used, string usedText)
        {
            Color ink = Theme.BankCardInk(tier);
            Color muted = Theme.BankCardMutedInk(tier);
            RectTransform edge = UiFactory.Column(pile, "Tu tarjeta", 3, 0, Theme.BankCardEdge);
            RectTransform card = UiFactory.Column(edge, "Frente", 36, 12, Theme.BankCardFill(tier, bankId));
            RectTransform line = Line(card, "Nombre");
            UiFactory.Label(line, name, TextSize.Title, ink, FontStyles.Normal, Face.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            KeepWhole(UiFactory.Label(line, state, TextSize.Note, ink, FontStyles.Bold, Face.Mono));
            UiFactory.Label(card, caption, TextSize.Note, muted);
            FitOneLine(UiFactory.Label(card, left, TextSize.Amount, ink, FontStyles.Bold, Face.Mono), TextSize.Amount);
            RectTransform track = UiFactory.Child(card, "Barra");
            track.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
            track.gameObject.AddComponent<Image>().color = Theme.BankCardTrack;
            Zone(track, 0f, Mathf.Clamp01(used), ink);
            UiFactory.Label(card, usedText, TextSize.Note, muted);
            return edge;
        }

        /// <summary>Los gastos que puedes cargarle a la tarjeta, en cajas de a dos: su ícono, su nombre, lo que cuesta y Sí o No escrito.</summary>
        public static RectTransform CardExpenses(Transform parent, AppBrand brand, IReadOnlyList<CardExpenseView> expenses, UnityAction<CardExpenseView> onTap)
        {
            RectTransform column = Stack(parent, "Gastos en la tarjeta", 16);
            for (int i = 0; i < expenses.Count; i += 2)
            {
                RectTransform row = UiFactory.Child(column, "Fila de gastos");
                HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 16;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
                for (int j = i; j < Mathf.Min(i + 2, expenses.Count); j++)
                {
                    CardExpenseView expense = expenses[j];
                    RectTransform tile = UiFactory.Column(row, expense.Label, 22, 6, expense.OnCard ? brand.Card : brand.Screen);
                    LayoutElement size = tile.gameObject.AddComponent<LayoutElement>();
                    size.minHeight = TouchHeight;
                    EqualWidth(size);
                    Edge(tile, expense.OnCard ? brand.Accent : brand.Border);
                    RectTransform top = Line(tile, "Icono y respuesta");
                    Icons.Place(top, "banco.grupo." + expense.Group, 48f, expense.OnCard ? brand.Accent : brand.MutedInk);
                    UiFactory.Child(top, "Aire").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    KeepWhole(UiFactory.Label(top, (expense.OnCard ? "✓ " : string.Empty) + expense.AnswerLabel, TextSize.Note, expense.OnCard ? brand.Accent : brand.MutedInk, FontStyles.Bold, Face.Mono));
                    UiFactory.Label(tile, expense.Label, TextSize.Note, brand.Ink, FontStyles.Bold);
                    UiFactory.Label(tile, expense.AmountLabel, TextSize.Note, brand.MutedInk, FontStyles.Normal, Face.Mono);
                    TapBox(tile, () => onTap(expense));
                }
            }

            return column;
        }

        /// <summary>Hace que una caja entera se toque.</summary>
        private static void TapBox(RectTransform box, UnityAction onTap)
        {
            Image touch = box.GetComponent<Image>();
            touch.raycastTarget = true;
            UnityEngine.UI.Button button = box.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.onClick.AddListener(onTap);
        }

        /// <summary>El objeto en 3D de una meta de ahorro: la casa para el pie, la maleta para el viaje y la alcancía para las demás.</summary>
        private static void GoalPicture(Transform parent, string goalId, int side)
        {
            string picture = goalId == "meta.pie_casa" ? "casa" : goalId == "meta.viaje" ? "maleta" : "alcancia";
            Texture2D? texture = Resources.Load<Texture2D>("Banco/" + picture);
            if (texture == null)
            {
                return;
            }

            // Un lugar cuadrado, y adentro el dibujo con su forma (sin estirarse).
            RectTransform room = UiFactory.Child(parent, "Dibujo");
            LayoutElement size = room.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = side;
            RectTransform holder = UiFactory.Child(room, picture);
            RawImage image = holder.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            float scale = side / (float)Mathf.Max(texture.width, texture.height);
            holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(texture.width * scale, texture.height * scale);
            holder.anchoredPosition = Vector2.zero;
        }

        private const int GoalSide = 200;
        private const int NewGoalSide = 130;

        /// <summary>Una meta de ahorro: su objeto, cuánto lleva, la barra y de cuánto es. Devuelve la caja, para agregarle sus botones.</summary>
        public static RectTransform SavingsGoal(Transform parent, AppBrand brand, string goalId, string name, string balance, string target, int percent)
        {
            RectTransform card = AppCard(parent, brand);
            RectTransform line = Line(card, "Meta");
            GoalPicture(line, goalId, GoalSide);
            RectTransform words = Stack(line, "Cómo va", 8);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, name, TextSize.Emphasis, brand.Ink, FontStyles.Bold);
            FitOneLine(UiFactory.Label(words, balance, TextSize.Subtitle, brand.Ink, FontStyles.Bold, Face.Mono), TextSize.Subtitle);
            if (percent >= 0)
            {
                BankShare(words, brand, percent / 100f, percent >= 100 ? brand.Good : brand.Accent);
                UiFactory.Label(words, target, TextSize.Note, brand.MutedInk);
            }

            return card;
        }

        /// <summary>Una meta que puedes empezar: más apagada, con su objeto, su monto y cuándo llegarías. Se toca entera.</summary>
        public static RectTransform SavingsNewGoal(Transform parent, AppBrand brand, string goalId, string name, string target, string detail, UnityAction onTap)
        {
            RectTransform card = UiFactory.Column(parent, "Meta nueva", 26, 8, brand.Screen);
            Edge(card, brand.Border);
            RectTransform line = Line(card, "Meta");
            GoalPicture(line, goalId, NewGoalSide);
            RectTransform words = Stack(line, "Qué es", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, name + " ›", TextSize.Emphasis, brand.Ink, FontStyles.Bold);
            if (target.Length > 0)
            {
                UiFactory.Label(words, target, TextSize.Body, brand.Accent, FontStyles.Bold, Face.Mono);
            }

            UiFactory.Label(words, detail, TextSize.Note, brand.MutedInk);
            TapBox(card, onTap);
            return card;
        }

        /// <summary>La cabecera al elegir dónde guardar una meta: su objeto y la pregunta.</summary>
        public static RectTransform SavingsHead(Transform parent, AppBrand brand, string goalId, string question, string example)
        {
            RectTransform line = Line(parent, "Pregunta");
            GoalPicture(line, goalId, GoalSide);
            RectTransform words = Stack(line, "Qué se pregunta", 8);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, question, TextSize.Subtitle, brand.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(words, example, TextSize.Note, brand.MutedInk);
            return line;
        }

        /// <summary>
        /// Un producto de ahorro para elegir: a la izquierda una barra con lo que gana frente a los demás, su
        /// nombre, lo que gana en un año y ✓/▲. El elegido va con borde; el que conviene, con su franja.
        /// </summary>
        public static RectTransform SavingsProduct(Transform parent, AppBrand brand, SavingsProductView product, bool picked, bool suggested, UnityAction onTap)
        {
            RectTransform box = MomentBox(parent, picked ? brand.Card : brand.Screen, picked ? brand.Accent : brand.Border, suggested ? brand.Accent : (Color?)null);
            RectTransform line = Line(box, "Producto");
            RectTransform track = UiFactory.Child(line, "Barra");
            LayoutElement size = track.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = ProductBar;
            size.minHeight = size.preferredHeight = ProductBarHeight;
            track.gameObject.AddComponent<Image>().color = brand.Border;
            RectTransform fill = UiFactory.Child(track, "Gana");
            fill.gameObject.AddComponent<Image>().color = picked ? brand.Accent : brand.MutedInk;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(1f, Mathf.Clamp01(product.GainShare));
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            RectTransform words = Stack(line, "Qué gana", 8);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, (picked ? "✓ " : string.Empty) + product.Name, TextSize.Emphasis, brand.Ink, FontStyles.Bold);
            UiFactory.Label(words, product.GainLabel, TextSize.Emphasis, brand.Good, FontStyles.Bold, Face.Mono);
            if (product.Note.Length > 0)
            {
                UiFactory.Label(words, product.Note, TextSize.Note, brand.MutedInk);
            }

            MomentChips(box, product.Gains, product.Losses);
            TapBox(box, onTap);
            return box;
        }

        private const int ProductBar = 90;
        private const int ProductBarHeight = 170;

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
