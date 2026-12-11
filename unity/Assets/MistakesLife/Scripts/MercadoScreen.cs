#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Mercado, la app de inversiones del celular (bocetos aprobados el 03-12-2026, identidad A
    /// "Pizarra": https://claude.ai/artifact/L1sLjRj4XEid6arcvDViB1). Sigue el modo del juego:
    /// pizarra verde con menta en oscuro (nunca negro) y papel verdoso con verde botella en claro;
    /// titulares en Space Grotesk y los números en la letra de máquina. Páginas: Hoy (el índice y lo
    /// que más se movió), La bolsa (todo lo que se transa, por rubro), Lo tuyo, la ficha de una
    /// empresa (quién la dirige y tu gente que trabaja ahí) y Comprar o Vender. Regla: aquí no se
    /// decide nada; se dibuja lo que da <see cref="LifePresenter.Mercado"/> y se le pasan los toques.
    /// Accesible: todo lo que sube o baja lleva su flecha y su palabra (nunca solo el color) y los
    /// gráficos de línea están quietos (nada parpadea ni corre).
    /// </summary>
    public static class MercadoScreen
    {
        /// <summary>Id de la app.</summary>
        public const string AppId = StockMarketRules.AppId;

        /// <summary>Las páginas de la app.</summary>
        public enum Page
        {
            Today,
            Market,
            Yours,
            Card,
            Buy,
            Sell,
        }

        /// <summary>Lo que el celular le presta a Mercado para dibujarse.</summary>
        public sealed class Frame
        {
            public Frame(RectTransform body, LifePresenter presenter, Action<string> prepare, Action<Page, string> open, Action changed, Func<HomeMemberView, Texture> photo)
            {
                Body = body;
                Presenter = presenter;
                Prepare = prepare;
                Open = open;
                Changed = changed;
                Photo = photo;
            }

            /// <summary>Donde va lo que se ve (con scroll).</summary>
            public RectTransform Body { get; }

            public LifePresenter Presenter { get; }

            /// <summary>Limpia la pantalla y pone la barra con el título y los colores de Mercado.</summary>
            public Action<string> Prepare { get; }

            /// <summary>Abre otra página (con el id de lo que se transa, si es su ficha o su compra).</summary>
            public Action<Page, string> Open { get; }

            /// <summary>Avisa a la vida que algo cambió (tu plata).</summary>
            public Action Changed { get; }

            /// <summary>La foto carnet de una figura (su cara del 3D).</summary>
            public Func<HomeMemberView, Texture> Photo { get; }
        }

        /// <summary>Cuántas vas a comprar o vender (se elige en la página de la orden).</summary>
        private static int _units = 1;

        /// <summary>Si la orden es con precio límite (si no, al precio de hoy).</summary>
        private static bool _limit;

        /// <summary>El precio límite, en pasos de 1 % sobre (o bajo, si es negativo) el precio de hoy.</summary>
        private static int _limitSteps;

        /// <summary>El periodo elegido para los gráficos: 0 la semana, 1 el mes (el de partida) y 2 el año. Se recuerda entre páginas.</summary>
        public static int ChartPeriod { get; set; } = 1;

        /// <summary>Deja elegida una orden (cuántas, y si es con precio límite y a cuántos pasos de 1 %), para las capturas.</summary>
        public static void PrepareOrderForCapture(int units, bool limit, int limitSteps)
        {
            _units = units;
            _limit = limit;
            _limitSteps = limitSteps;
        }

        /// <summary>Para las capturas: deja la pantalla bajada hasta la tarjeta de la junta de accionistas.</summary>
        public static bool ShowMeetingForCapture { get; set; }

        /// <summary>Para las capturas: lleva la ficha hasta el camino a gerente general (parte 4c).</summary>
        public static bool ShowCareerForCapture { get; set; }

        /// <summary>Hasta dónde bajar en las capturas: la tarjeta de la junta en Hoy, y en la ficha quién vota (para que se vean los botones de votar).</summary>
        private static RectTransform? _meetingCard;

        /// <summary>Hasta dónde bajar en las capturas del camino a gerente general.</summary>
        private static RectTransform? _careerCard;

        /// <summary>Lo último del camino a gerente general (la otra persona, si hay): la captura baja hasta que se vea.</summary>
        private static RectTransform? _careerEnd;

        /// <summary>Lo que contestó la corredora a tu última orden (se muestra una vez, arriba de Lo tuyo).</summary>
        private static BankAnswerView? _answer;

        /// <summary>Dibuja una página de Mercado.</summary>
        public static void Draw(Frame frame, Page page, string instrumentId)
        {
            MercadoView? view = frame.Presenter.Mercado();
            frame.Prepare(frame.Presenter.Text(AppId));
            if (view == null)
            {
                return;
            }

            Tabs(frame, page);
            _meetingCard = null;
            _careerCard = null;
            _careerEnd = null;
            switch (page)
            {
                case Page.Market:
                    DrawMarket(frame, view);
                    break;
                case Page.Yours:
                    DrawYours(frame, view);
                    break;
                case Page.Card:
                    DrawCard(frame, view, instrumentId);
                    break;
                case Page.Buy:
                case Page.Sell:
                    DrawOrder(frame, view, instrumentId, page == Page.Buy);
                    break;
                default:
                    DrawToday(frame, view);
                    break;
            }

            if (ShowMeetingForCapture && _meetingCard != null)
            {
                ScrollTo(frame.Body, _meetingCard);
            }
            else if (ShowCareerForCapture && _careerCard != null)
            {
                ScrollTo(frame.Body, _careerCard, _careerEnd);
            }
        }

        /// <summary>Baja la lista hasta que esa tarjeta quede arriba (solo para las capturas: en el juego, el jugador baja con el dedo).</summary>
        private static void ScrollTo(RectTransform body, RectTransform target, RectTransform? end = null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            ScrollRect? scroll = body.GetComponentInParent<ScrollRect>();
            if (scroll == null)
            {
                return;
            }

            RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            float hidden = body.rect.height - viewport.rect.height;
            if (hidden <= 0f)
            {
                return;
            }

            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float top = body.rect.yMax - body.InverseTransformPoint(corners[1]).y;
            if (end != null)
            {
                // Si la tarjeta y lo que sigue no caben enteros, baja hasta que se vea el final: la búsqueda y la otra persona.
                end.GetWorldCorners(corners);
                float bottom = body.rect.yMax - body.InverseTransformPoint(corners[0]).y;
                top = Mathf.Max(top, bottom - viewport.rect.height + 80f);
            }

            scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - ((top - 40f) / hidden));
        }

        /// <summary>Las tres páginas arriba; la abierta va en el color de Mercado, en negrita y con un punto (nunca solo el color).</summary>
        private static void Tabs(Frame frame, Page current)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform tabs = Row(frame.Body, "Páginas", 10);
            Tab(frame, tabs, presenter.Text("ui.mercado.hoy"), Page.Today, current == Page.Today);
            Tab(frame, tabs, presenter.Text("ui.mercado.la_bolsa"), Page.Market, current == Page.Market || current == Page.Card || current == Page.Buy || current == Page.Sell);
            Tab(frame, tabs, presenter.Text("ui.mercado.lo_tuyo"), Page.Yours, current == Page.Yours);
            Space(frame.Body, 4f);
        }

        private static void Tab(Frame frame, RectTransform row, string text, Page page, bool chosen)
        {
            Button tab = ActionButton(row, chosen ? "• " + text : text, chosen ? Theme.MercadoAccent : Theme.MercadoCard,
                chosen ? Theme.MercadoAccentInk : Theme.MercadoInk, () => frame.Open(page, string.Empty), TextSize.Note, 92, 8);
            Brand(tab.GetComponentInChildren<TextMeshProUGUI>(), chosen);
        }

        /// <summary>
        /// Hoy: el índice de la bolsa con su semana y su año, su gráfico de línea (la semana, el mes
        /// o el año, a elección), y las empresas que más subieron y más bajaron.
        /// </summary>
        private static void DrawToday(Frame frame, MercadoView view)
        {
            LifePresenter presenter = frame.Presenter;

            RectTransform index = UiFactory.Column(frame.Body, "Índice", 24, 10, Theme.MercadoCard);
            Kicker(index, presenter.Text("ui.mercado.indice"));
            Title(index, view.IndexLabel, TextSize.Amount, Theme.MercadoInk);
            ChangeLine(index, presenter.Text("ui.mercado.esta_semana"), view.IndexWeek);
            ChangeLine(index, presenter.Text("ui.mercado.en_el_ano"), view.IndexYear);
            if (view.PhaseNote.Length > 0)
            {
                UiFactory.Label(index, "▼ " + view.PhaseNote, TextSize.Note, Theme.MercadoDown, FontStyles.Bold);
            }

            Space(index, 6f);
            Charts(frame, index, view.IndexCharts, Page.Today, string.Empty);

            if (view.BlockedNote.Length > 0)
            {
                Note(frame.Body, view.BlockedNote);
            }

            if (view.Tips.Count > 0)
            {
                Space(frame.Body, 6f);
                Kicker(frame.Body, presenter.Text("ui.mercado.datos"), Theme.MercadoYours);
                foreach (MercadoTipView tip in view.Tips)
                {
                    Tip(frame, tip, true);
                }
            }

            if (view.Meetings.Count > 0)
            {
                Space(frame.Body, 6f);
                Kicker(frame.Body, presenter.Text("ui.mercado.junta.titulo").ToUpperInvariant(), Theme.MercadoYours);
                foreach (MercadoMeetingView meeting in view.Meetings)
                {
                    Meeting(frame, meeting, true, Page.Today, string.Empty);
                }
            }

            Movers(frame, presenter.Text("ui.mercado.mas_subio"), view.Risers, presenter.Text("ui.mercado.nada_subio"));
            Movers(frame, presenter.Text("ui.mercado.mas_bajo"), view.Fallers, presenter.Text("ui.mercado.nada_bajo"));
        }

        private static void Movers(Frame frame, string title, IReadOnlyList<MercadoRowView> rows, string none)
        {
            Space(frame.Body, 6f);
            Kicker(frame.Body, title);
            if (rows.Count == 0)
            {
                UiFactory.Label(frame.Body, none, TextSize.Note, Theme.MercadoMuted);
                return;
            }

            foreach (MercadoRowView row in rows)
            {
                Instrument(frame, frame.Body, row);
            }
        }

        /// <summary>La bolsa: todo lo que se transa, ordenado por rubro; cada rubro con su ícono y su nombre.</summary>
        private static void DrawMarket(Frame frame, MercadoView view)
        {
            foreach (MercadoSectorView sector in view.Sectors)
            {
                RectTransform head = Row(frame.Body, "Rubro", 12);
                HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
                headLayout.childForceExpandWidth = false;
                headLayout.childAlignment = TextAnchor.MiddleLeft;
                if (sector.Icon.Length > 0)
                {
                    Pieces.EmojiIcon(head, sector.Icon, 48f);
                }

                Title(head, sector.Name, TextSize.Subtitle, Theme.MercadoInk);
                foreach (MercadoRowView row in sector.Rows)
                {
                    Instrument(frame, frame.Body, row);
                }

                Space(frame.Body, 8f);
            }
        }

        /// <summary>
        /// Lo tuyo: lo que vale hoy lo que tienes en la bolsa y cuánto llevas ganado o perdido, el
        /// saldo de tu cuenta del banco, cada cosa que tienes y tus últimos movimientos.
        /// </summary>
        private static void DrawYours(Frame frame, MercadoView view)
        {
            LifePresenter presenter = frame.Presenter;
            if (_answer != null)
            {
                RectTransform answer = UiFactory.Column(frame.Body, "Lo que pasó", 20, 6, Theme.MercadoSoft);
                Title(answer, (_answer.Opened ? "✓ " : "× ") + _answer.Title, TextSize.Emphasis, Theme.MercadoInk);
                if (_answer.Message.Length > 0)
                {
                    UiFactory.Label(answer, _answer.Message, TextSize.Note, Theme.MercadoInk);
                }

                _answer = null;
            }

            RectTransform total = UiFactory.Column(frame.Body, "Total", 24, 8, Theme.MercadoCard);
            Kicker(total, presenter.Text("ui.mercado.total"));
            Title(total, view.TotalLabel, TextSize.Amount, Theme.MercadoInk);
            if (view.Holdings.Count > 0)
            {
                UiFactory.Label(total, view.GainLabel + "   " + view.Gain.Label, TextSize.Body, ChangeColor(view.Gain), FontStyles.Bold, Face.Mono);
            }

            Line(total, presenter.Text("ui.mercado.tu_saldo"), view.CashLabel);
            if (view.BlockedNote.Length > 0)
            {
                Note(frame.Body, view.BlockedNote);
            }

            if (view.Holdings.Count == 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.mercado.sin_nada"), TextSize.Body, Theme.MercadoMuted);
                ActionButton(frame.Body, presenter.Text("ui.mercado.la_bolsa"), Theme.MercadoAccent, Theme.MercadoAccentInk,
                    () => frame.Open(Page.Market, string.Empty), TextSize.Emphasis, 110, 16);
            }

            foreach (MercadoHoldingView holding in view.Holdings)
            {
                string id = holding.Row.InstrumentId;
                RectTransform card = Card(frame.Body, "Lo que tienes", () => frame.Open(Page.Card, id));
                Tile(card, holding.Row.Icon);
                RectTransform text = UiFactory.Column(card, "Texto", 0, 4);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                Title(text, holding.Row.Name, TextSize.Emphasis, Theme.MercadoInk);
                UiFactory.Label(text, holding.UnitsLabel, TextSize.Note, Theme.MercadoYours, FontStyles.Bold, Face.Mono);
                UiFactory.Label(text, presenter.Text("ui.mercado.te_costo", holding.CostLabel), TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
                // En dos líneas: junto no cabe al lado del valor y se cortaba la palabra "sube" o "baja".
                UiFactory.Label(text, holding.GainLabel, TextSize.Note, ChangeColor(holding.Gain), FontStyles.Bold, Face.Mono);
                UiFactory.Label(text, holding.Gain.Label, TextSize.Note, ChangeColor(holding.Gain), FontStyles.Bold, Face.Mono);
                Right(card, holding.ValueLabel, TextSize.Emphasis, Theme.MercadoInk);
            }

            if (view.Orders.Count > 0)
            {
                Space(frame.Body, 6f);
                Kicker(frame.Body, presenter.Text("ui.mercado.ordenes"));
                foreach (MercadoOrderView order in view.Orders)
                {
                    int index = order.Index;
                    RectTransform card = Row(frame.Body, "Orden", 16);
                    UiFactory.RoundedImage(card.gameObject, Theme.MercadoCard).raycastTarget = false;
                    HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
                    layout.padding = new RectOffset(16, 16, 16, 16);
                    layout.childForceExpandWidth = false;
                    layout.childAlignment = TextAnchor.MiddleLeft;
                    Tile(card, order.Icon);
                    RectTransform text = UiFactory.Column(card, "Texto", 0, 4);
                    text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    Title(text, order.Title, TextSize.Body, Theme.MercadoInk);
                    UiFactory.Label(text, order.Detail, TextSize.Note, Theme.MercadoYours, FontStyles.Bold, Face.Mono);
                    UiFactory.Label(text, order.Expires, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
                    ActionButton(card, presenter.Text("ui.mercado.orden.retirar"), Theme.MercadoSoft, Theme.MercadoInk, () =>
                    {
                        _answer = presenter.CancelStockOrder(index);
                        frame.Changed();
                        frame.Open(Page.Yours, string.Empty);
                    }, TextSize.Note, 92, 12);
                }
            }

            if (view.TaxNote.Length > 0)
            {
                Note(frame.Body, view.TaxNote);
            }

            if (view.Trades.Count > 0)
            {
                Space(frame.Body, 6f);
                Kicker(frame.Body, presenter.Text("ui.mercado.movimientos"));
                RectTransform list = UiFactory.Column(frame.Body, "Movimientos", 20, 14, Theme.MercadoCard);
                foreach (MercadoTradeView trade in view.Trades)
                {
                    RectTransform row = Row(list, "Movimiento", 12);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                    RectTransform text = UiFactory.Column(row, "Texto", 0, 2);
                    text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    UiFactory.Label(text, trade.Title, TextSize.Body, Theme.MercadoInk, FontStyles.Bold);
                    UiFactory.Label(text, trade.Date + " · " + trade.Detail, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
                    Right(row, trade.Amount, TextSize.Body, trade.Income ? Theme.MercadoUp : Theme.MercadoInk);
                }
            }
        }

        /// <summary>
        /// La ficha de una empresa, un fondo o el dólar: su precio, cómo le fue el último día, la
        /// semana y el año, sus barras, el dividendo, quién la dirige, tu gente que trabaja ahí,
        /// lo que tienes y los botones Comprar y Vender.
        /// </summary>
        private static void DrawCard(Frame frame, MercadoView view, string instrumentId)
        {
            LifePresenter presenter = frame.Presenter;
            MercadoCardView? card = presenter.MercadoCard(instrumentId);
            if (card == null)
            {
                DrawMarket(frame, view);
                return;
            }

            RectTransform head = UiFactory.Column(frame.Body, "Ficha", 24, 10, Theme.MercadoCard);
            RectTransform top = Row(head, "Nombre", 16);
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childForceExpandWidth = false;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            Tile(top, card.Row.Icon);
            RectTransform name = UiFactory.Column(top, "Texto", 0, 2);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Title(name, card.Row.Name, TextSize.Title, Theme.MercadoInk);
            UiFactory.Label(name, card.KindLabel + " · " + card.Row.Ticker + " · " + card.Row.Sector, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
            if (card.Row.YourJob)
            {
                UiFactory.Label(head, "★ " + presenter.Text("ui.mercado.tu_pega"), TextSize.Note, Theme.MercadoYours, FontStyles.Bold, Face.Mono);
            }

            Title(head, card.Row.PriceLabel, TextSize.Amount, Theme.MercadoInk);
            ChangeLine(head, presenter.Text("ui.mercado.esta_semana"), card.Row.Week);
            ChangeLine(head, presenter.Text("ui.mercado.en_el_mes"), card.Month);
            ChangeLine(head, presenter.Text("ui.mercado.en_el_ano"), card.Year);
            Space(head, 6f);
            Charts(frame, head, card.Charts, Page.Card, card.Row.InstrumentId);

            if (card.Holding != null)
            {
                RectTransform yours = UiFactory.Column(frame.Body, "Lo tuyo aquí", 20, 6, Theme.MercadoCard);
                Kicker(yours, presenter.Text("ui.mercado.lo_tuyo").ToUpperInvariant(), Theme.MercadoYours);
                Line(yours, card.Holding.UnitsLabel, card.Holding.ValueLabel);
                UiFactory.Label(yours, presenter.Text("ui.mercado.te_costo", card.Holding.CostLabel), TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
                UiFactory.Label(yours, card.Holding.GainLabel + "   " + card.Holding.Gain.Label, TextSize.Note, ChangeColor(card.Holding.Gain), FontStyles.Bold, Face.Mono);
            }

            string id = card.Row.InstrumentId;
            RectTransform buttons = Row(frame.Body, "Comprar y vender", 16);
            ActionButton(buttons, presenter.Text("ui.mercado.comprar"), Theme.MercadoAccent, Theme.MercadoAccentInk, () =>
            {
                _units = 1;
                _limit = false;
                _limitSteps = 0;
                frame.Open(Page.Buy, id);
            }, TextSize.Emphasis, 110, 16);
            if (card.Holding != null)
            {
                ActionButton(buttons, presenter.Text("ui.mercado.vender"), Theme.MercadoSoft, Theme.MercadoInk, () =>
                {
                    _units = 1;
                    _limit = false;
                    _limitSteps = 0;
                    frame.Open(Page.Sell, id);
                }, TextSize.Emphasis, 110, 16);
            }

            if (card.MaxUnits > 0)
            {
                UiFactory.Label(frame.Body, card.MaxUnitsLabel, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
            }
            else if (view.BlockedNote.Length > 0)
            {
                Note(frame.Body, view.BlockedNote);
            }

            if (card.DividendLabel.Length > 0 || card.LastDividendLabel.Length > 0)
            {
                RectTransform dividend = UiFactory.Column(frame.Body, "Dividendo", 20, 6, Theme.MercadoCard);
                if (card.DividendLabel.Length > 0)
                {
                    UiFactory.Label(dividend, card.DividendLabel, TextSize.Note, Theme.MercadoInk);
                }

                if (card.LastDividendLabel.Length > 0)
                {
                    UiFactory.Label(dividend, card.LastDividendLabel, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
                }
            }

            if (card.Tip != null)
            {
                Kicker(frame.Body, presenter.Text("ui.mercado.datos"), Theme.MercadoYours);
                Tip(frame, card.Tip, false);
            }

            if (card.Meeting != null)
            {
                Kicker(frame.Body, presenter.Text("ui.mercado.junta.titulo").ToUpperInvariant(), Theme.MercadoYours);
                Meeting(frame, card.Meeting, false, Page.Card, instrumentId);
            }

            if (card.Career != null)
            {
                Career(frame, card.Career);
            }

            if (card.Manager != null)
            {
                Kicker(frame.Body, presenter.Text("ui.mercado.quien_manda"));
                Person(frame, card.Manager, false);
            }

            if (card.People.Count > 0)
            {
                Kicker(frame.Body, presenter.Text("ui.mercado.tu_gente"), Theme.MercadoYours);
                foreach (MercadoPersonView person in card.People)
                {
                    Person(frame, person, true);
                }
            }

            if (card.HiresLabel.Length > 0)
            {
                UiFactory.Label(frame.Body, card.HiresLabel, TextSize.Note, Theme.MercadoMuted);
            }

            ActionButton(frame.Body, presenter.Text("ui.mercado.volver"), Theme.MercadoBack, Theme.MercadoMuted, () => frame.Open(Page.Market, string.Empty),
                TextSize.Note, 92, 8);
        }

        /// <summary>
        /// Comprar o vender: eliges cuántas con los botones de más y menos y ves, antes de confirmar,
        /// el precio, el monto, lo que cobra la corredora y lo que sale de tu cuenta o llega a ella.
        /// Nada exige rapidez: el precio es el de la semana y no cambia mientras eliges.
        /// </summary>
        private static void DrawOrder(Frame frame, MercadoView view, string instrumentId, bool buying)
        {
            LifePresenter presenter = frame.Presenter;
            MercadoCardView? card = presenter.MercadoCard(instrumentId);
            if (card == null)
            {
                DrawMarket(frame, view);
                return;
            }

            int limit = buying ? card.MaxUnits : card.Row.Units;
            _units = Mathf.Clamp(_units, 1, Mathf.Max(1, limit));
            _limitSteps = Mathf.Clamp(_limitSteps, -LifePresenter.MercadoLimitSteps, LifePresenter.MercadoLimitSteps);
            MercadoQuoteView? quote = presenter.MercadoQuote(instrumentId, _units, buying, _limit ? _limitSteps : (int?)null);
            if (quote == null)
            {
                DrawMarket(frame, view);
                return;
            }

            Page page = buying ? Page.Buy : Page.Sell;
            RectTransform head = Row(frame.Body, "Qué", 16);
            HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
            headLayout.childForceExpandWidth = false;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            Tile(head, card.Row.Icon);
            RectTransform name = UiFactory.Column(head, "Texto", 0, 2);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Title(name, presenter.Text(buying ? "ui.mercado.comprar" : "ui.mercado.vender") + " " + card.Row.Name, TextSize.Subtitle, Theme.MercadoInk);
            UiFactory.Label(name, card.Row.Ticker + " · " + card.Row.PriceLabel, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);

            // Al precio de hoy o con precio límite: dos botones, el elegido marcado con punto y letra gruesa.
            RectTransform kinds = Row(frame.Body, "Tipo de orden", 10);
            OrderKind(frame, kinds, presenter.Text("ui.mercado.tipo.mercado"), false, page, instrumentId);
            OrderKind(frame, kinds, presenter.Text("ui.mercado.tipo.limite"), true, page, instrumentId);

            if (quote.Limit)
            {
                RectTransform price = UiFactory.Column(frame.Body, "Tu precio", 24, 10, Theme.MercadoCard);
                Kicker(price, presenter.Text("ui.mercado.limite.titulo"));
                Title(price, quote.PriceLabel, TextSize.BigTitle, Theme.MercadoInk).alignment = TextAlignmentOptions.Center;
                UiFactory.Label(price, quote.LimitLabel, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono).alignment = TextAlignmentOptions.Center;
                RectTransform steps = Row(price, "Más o menos", 10);
                PriceStep(frame, steps, presenter.Text("ui.mercado.limite.mas_barato"), -1, page, instrumentId);
                PriceStep(frame, steps, presenter.Text("ui.mercado.limite.mas_caro"), 1, page, instrumentId);
            }

            RectTransform amount = UiFactory.Column(frame.Body, "Cuántas", 24, 12, Theme.MercadoCard);
            Kicker(amount, presenter.Text("ui.mercado.cuantas"));
            Title(amount, quote.UnitsLabel, TextSize.BigTitle, Theme.MercadoInk).alignment = TextAlignmentOptions.Center;
            RectTransform small = Row(amount, "De a poco", 10);
            Step(frame, small, "−10", -10, limit, page, instrumentId);
            Step(frame, small, "−1", -1, limit, page, instrumentId);
            Step(frame, small, "+1", 1, limit, page, instrumentId);
            Step(frame, small, "+10", 10, limit, page, instrumentId);
            RectTransform big = Row(amount, "De a mucho", 10);
            Step(frame, big, "−100", -100, limit, page, instrumentId);
            Step(frame, big, "+100", 100, limit, page, instrumentId);
            if (limit > 0)
            {
                string all = buying ? card.MaxUnitsLabel : presenter.Text("ui.mercado.todas");
                ActionButton(amount, all, Theme.MercadoSoft, Theme.MercadoInk, () =>
                {
                    _units = limit;
                    frame.Open(page, instrumentId);
                }, TextSize.Note, 92, 8);
            }

            RectTransform bill = UiFactory.Column(frame.Body, "Cuenta", 24, 10, Theme.MercadoCard);
            Line(bill, presenter.Text("ui.mercado.precio"), quote.PriceLabel);
            Line(bill, presenter.Text("ui.mercado.monto"), quote.AmountLabel);
            UiFactory.Label(bill, presenter.Text("ui.mercado.comision_titulo") + ": " + quote.FeesLabel, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
            Line(bill, presenter.Text(buying ? "ui.mercado.sale" : "ui.mercado.llega"), quote.TotalLabel, true);
            if (quote.GainLabel.Length > 0)
            {
                UiFactory.Label(bill, (quote.Gains ? "▲ " : "▼ ") + quote.GainLabel, TextSize.Body, quote.Gains ? Theme.MercadoUp : Theme.MercadoDown, FontStyles.Bold, Face.Mono);
            }

            if (quote.TaxLabel.Length > 0)
            {
                UiFactory.Label(bill, quote.TaxLabel, TextSize.Note, Theme.MercadoMuted);
            }

            UiFactory.Label(bill, quote.Limit ? quote.LimitNote : presenter.Text("ui.mercado.a_mercado"), TextSize.Note, Theme.MercadoMuted);
            if (!quote.Possible)
            {
                UiFactory.Label(frame.Body, "× " + quote.Problem, TextSize.Body, Theme.MercadoDown, FontStyles.Bold);
            }

            int units = _units;
            bool withLimit = quote.Limit;
            int limitSteps = quote.LimitSteps;
            string confirmText = withLimit ? presenter.Text("ui.mercado.dejar_orden") : presenter.Text(buying ? "ui.mercado.confirmar_compra" : "ui.mercado.confirmar_venta");
            Button confirm = ActionButton(frame.Body, confirmText,
                quote.Possible ? Theme.MercadoAccent : Theme.MercadoSoft, quote.Possible ? Theme.MercadoAccentInk : Theme.MercadoMuted, () =>
                {
                    _answer = withLimit ? presenter.PlaceStockOrder(instrumentId, units, buying, limitSteps)
                        : buying ? presenter.BuyStock(instrumentId, units) : presenter.SellStock(instrumentId, units);
                    _units = 1;
                    _limit = false;
                    _limitSteps = 0;
                    frame.Changed();
                    frame.Open(Page.Yours, string.Empty);
                }, TextSize.Emphasis, 110, 16);
            confirm.interactable = quote.Possible;
            ActionButton(frame.Body, presenter.Text("ui.mercado.volver"), Theme.MercadoBack, Theme.MercadoMuted, () => frame.Open(Page.Card, instrumentId),
                TextSize.Note, 92, 8);
        }

        /// <summary>Un botón para elegir si la orden es al precio de hoy o con precio límite.</summary>
        private static void OrderKind(Frame frame, RectTransform row, string text, bool limit, Page page, string instrumentId)
        {
            bool chosen = _limit == limit;
            Button button = ActionButton(row, chosen ? "• " + text : text, chosen ? Theme.MercadoSoft : Theme.MercadoCard, chosen ? Theme.MercadoInk : Theme.MercadoMuted, () =>
            {
                _limit = limit;
                frame.Open(page, instrumentId);
            }, TextSize.Note, 96, 8);
            Brand(button.GetComponentInChildren<TextMeshProUGUI>(), chosen);
        }

        /// <summary>Sube o baja el precio límite en 1 % (hasta 30 % sobre o bajo el precio de hoy).</summary>
        private static void PriceStep(Frame frame, RectTransform row, string text, int change, Page page, string instrumentId)
        {
            int next = _limitSteps + change;
            bool valid = Mathf.Abs(next) <= LifePresenter.MercadoLimitSteps;
            Button button = ActionButton(row, text, Theme.MercadoSoft, valid ? Theme.MercadoInk : Theme.MercadoMuted, () =>
            {
                if (valid)
                {
                    _limitSteps = next;
                    frame.Open(page, instrumentId);
                }
            }, TextSize.Body, 96, 8);
            button.interactable = valid;
        }

        private static void Step(Frame frame, RectTransform row, string text, int change, int limit, Page page, string instrumentId)
        {
            int next = _units + change;
            bool valid = next >= 1 && next <= Mathf.Max(1, limit);
            Button button = ActionButton(row, text, Theme.MercadoSoft, valid ? Theme.MercadoInk : Theme.MercadoMuted, () =>
            {
                if (valid)
                {
                    _units = next;
                    frame.Open(page, instrumentId);
                }
            }, TextSize.Body, 96, 8);
            button.interactable = valid;
            TMP_FontAsset? mono = Fonts.Get(Face.Mono);
            if (mono != null)
            {
                button.GetComponentInChildren<TextMeshProUGUI>().font = mono;
            }
        }

        /// <summary>
        /// Una empresa, un fondo o el dólar en una línea que se toca: su ícono, su nombre con el
        /// nemotécnico abajo y, a la derecha, el precio y cómo le fue en la semana (flecha y palabra).
        /// Si trabajas ahí dice "TU PEGA" y, si tienes, cuántas.
        /// </summary>
        private static void Instrument(Frame frame, RectTransform parent, MercadoRowView row)
        {
            LifePresenter presenter = frame.Presenter;
            string id = row.InstrumentId;
            RectTransform card = Card(parent, "Lo que se transa", () => frame.Open(Page.Card, id));
            Tile(card, row.Icon);
            RectTransform text = UiFactory.Column(card, "Texto", 0, 2);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Title(text, row.Name, TextSize.Body, Theme.MercadoInk);
            UiFactory.Label(text, row.Ticker, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
            if (row.YourJob)
            {
                UiFactory.Label(text, "★ " + presenter.Text("ui.mercado.tu_pega"), TextSize.Note, Theme.MercadoYours, FontStyles.Bold, Face.Mono);
            }

            if (row.Units > 0)
            {
                UiFactory.Label(text, row.UnitsLabel, TextSize.Note, Theme.MercadoYours, FontStyles.Bold, Face.Mono);
            }

            RectTransform right = UiFactory.Column(card, "Precio", 0, 2);
            LayoutElement rightSize = right.gameObject.AddComponent<LayoutElement>();
            rightSize.flexibleWidth = 0;
            rightSize.minWidth = 300f;
            UiFactory.Label(right, row.PriceLabel, TextSize.Body, Theme.MercadoInk, FontStyles.Bold, Face.Mono).alignment = TextAlignmentOptions.TopRight;
            UiFactory.Label(right, row.Week.Label, TextSize.Note, ChangeColor(row.Week), FontStyles.Bold, Face.Mono).alignment = TextAlignmentOptions.TopRight;
        }

        /// <summary>
        /// Un dato que te contó alguien de tu gente, como su mensaje: su foto y su nombre, lo que
        /// te dijo en un globo, si dice que sube o baja (flecha y palabra, no solo el color), si
        /// es de adentro o un rumor, y lo que arriesgas si lo usas. En Hoy lleva el botón para
        /// ir a la empresa. Entra con un fundido corto (se apaga con los movimientos).
        /// </summary>
        private static void Tip(Frame frame, MercadoTipView tip, bool withLink)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = UiFactory.Column(frame.Body, "Dato", 20, 10, Theme.MercadoCard);
            RectTransform head = Row(card, "Quién", 16);
            HorizontalLayoutGroup layout = head.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            RectTransform photo = UiFactory.Column(head, "Foto", 0, 0);
            LayoutElement size = photo.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.minWidth = 130f;
            size.flexibleWidth = 0;
            Pieces.Photo(photo, frame.Photo(tip.Person.Figure), false, 170);
            RectTransform who = UiFactory.Column(head, "Texto", 0, 4);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Kicker(who, tip.KindLabel.ToUpperInvariant() + " · " + tip.InstrumentName, tip.Inside ? Theme.MercadoYours : Theme.MercadoMuted);
            Title(who, tip.Person.Name, TextSize.Emphasis, Theme.MercadoInk);
            UiFactory.Label(who, tip.Person.Role, TextSize.Note, Theme.MercadoMuted);

            RectTransform bubble = UiFactory.Column(card, "Globo", 20, 0, Theme.MercadoSoft);
            UiFactory.Label(bubble, tip.Quote, TextSize.Body, Theme.MercadoInk);
            UiFactory.Label(card, tip.DirectionLabel, TextSize.Body, tip.Up ? Theme.MercadoUp : Theme.MercadoDown, FontStyles.Bold, Face.Mono);
            UiFactory.Label(card, (tip.Inside ? "⚠ " : string.Empty) + tip.Warning, TextSize.Note, tip.Inside ? Theme.MercadoDown : Theme.MercadoMuted);
            if (withLink)
            {
                string id = tip.InstrumentId;
                ActionButton(card, presenter.Text("ui.mercado.dato.ver"), Theme.MercadoBack, Theme.MercadoInk, () => frame.Open(Page.Card, id), TextSize.Note, 92, 8);
            }

            Moves.FadeIn(card.gameObject);
        }

        /// <summary>
        /// La junta de accionistas de una empresa en la que tienes acciones (parte 4a): cuándo es,
        /// la tabla, el dividendo que proponen y lo que te tocaría, quién tiene los votos (cada
        /// parte con su nombre y su cifra, nunca solo el largo de la barra), cuánto se necesita para
        /// poner a alguien en el directorio, y los botones para votar desde el celular. En Hoy sale
        /// corta, con el botón para ir a la empresa. Entra con un fundido corto (se apaga con los movimientos).
        /// </summary>
        private static void Meeting(Frame frame, MercadoMeetingView meeting, bool compact, Page page, string instrumentId)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = UiFactory.Column(frame.Body, "Junta", 20, 10, Theme.MercadoCard);
            _meetingCard ??= card;
            Kicker(card, meeting.Name.ToUpperInvariant(), Theme.MercadoYours);
            Title(card, meeting.DateLabel, TextSize.Emphasis, Theme.MercadoInk);
            if (meeting.Held)
            {
                UiFactory.Label(card, "✓ " + presenter.Text("ui.mercado.junta.hecha"), TextSize.Note, Theme.MercadoMuted, FontStyles.Bold, Face.Mono);
            }

            if (!compact)
            {
                Kicker(card, presenter.Text("ui.mercado.junta.tabla"));
                for (int i = 0; i < meeting.Agenda.Count; i++)
                {
                    UiFactory.Label(card, (i + 1) + ". " + meeting.Agenda[i], TextSize.Note, Theme.MercadoInk);
                }
            }

            RectTransform dividend = UiFactory.Column(card, "Dividendo", 16, 0, Theme.MercadoSoft);
            UiFactory.Label(dividend, meeting.DividendLabel, TextSize.Note, Theme.MercadoInk);

            if (!compact)
            {
                Kicker(card, presenter.Text("ui.mercado.junta.quien_vota"));
                RectTransform owners = UiFactory.Column(card, "Quién vota", 0, 10);
                _meetingCard = owners;
                foreach (MercadoOwnerView owner in meeting.Owners)
                {
                    Owner(owners, owner);
                }

                UiFactory.Label(card, meeting.SeatLabel, TextSize.Note, Theme.MercadoMuted);
            }

            if (meeting.CanVote && !compact)
            {
                Kicker(card, presenter.Text("ui.mercado.junta.dividendo_pregunta"));
                RectTransform votes = Row(card, "Voto del dividendo", 8);
                _meetingCard = votes;
                VoteButton(frame, votes, presenter.Text("ui.mercado.junta.boton.a_favor"), meeting, StockMeetingVote.InFavor, meeting.Director, meeting.Vote == StockMeetingVote.InFavor, page, instrumentId);
                VoteButton(frame, votes, presenter.Text("ui.mercado.junta.boton.en_contra"), meeting, StockMeetingVote.Against, meeting.Director, meeting.Vote == StockMeetingVote.Against, page, instrumentId);
                VoteButton(frame, votes, presenter.Text("ui.mercado.junta.boton.abstencion"), meeting, StockMeetingVote.Abstain, meeting.Director, meeting.Vote == StockMeetingVote.Abstain, page, instrumentId);
                Kicker(card, presenter.Text("ui.mercado.junta.directorio_pregunta"));
                RectTransform seats = Row(card, "Voto del directorio", 8);
                VoteButton(frame, seats, presenter.Text("ui.mercado.junta.boton.independiente"), meeting, meeting.Vote, StockMeetingDirector.Independent, meeting.Director == StockMeetingDirector.Independent, page, instrumentId);
                VoteButton(frame, seats, presenter.Text("ui.mercado.junta.boton.controlador"), meeting, meeting.Vote, StockMeetingDirector.Controller, meeting.Director == StockMeetingDirector.Controller, page, instrumentId);
            }

            UiFactory.Label(card, meeting.VoteLabel, TextSize.Note, meeting.Vote != StockMeetingVote.None || meeting.Director != StockMeetingDirector.None ? Theme.MercadoYours : Theme.MercadoMuted, FontStyles.Bold);
            if (meeting.ResultLabel.Length > 0)
            {
                UiFactory.Label(card, meeting.ResultLabel, TextSize.Note, Theme.MercadoInk);
            }

            // Parte 4b: ir en persona al salón del hotel (opcional; se va a una sola junta) y, después, lo que dice el acta de ti.
            if (meeting.CanGoInPerson && !compact)
            {
                string id = meeting.InstrumentId;
                bool going = meeting.InPerson;
                Kicker(card, presenter.Text("ui.mercado.junta.en_persona_pregunta"));
                Button go = ActionButton(card, presenter.Text(going ? "ui.mercado.junta.boton.no_ir" : "ui.mercado.junta.boton.ir"), going ? Theme.MercadoBack : Theme.MercadoSoft,
                    going ? Theme.MercadoMuted : Theme.MercadoInk, () =>
                    {
                        presenter.GoToStockMeeting(id, !going);
                        frame.Open(page, instrumentId);
                    }, TextSize.Note, 96, 8);
                Brand(go.GetComponentInChildren<TextMeshProUGUI>(), !going);
            }

            if (meeting.InPersonLabel.Length > 0)
            {
                UiFactory.Label(card, "✓ " + meeting.InPersonLabel, TextSize.Note, Theme.MercadoYours, FontStyles.Bold, Face.Mono);
            }

            if (meeting.SpokeLabel.Length > 0)
            {
                RectTransform minutes = UiFactory.Column(card, "Acta", 16, 0, Theme.MercadoSoft);
                _meetingCard = minutes;
                UiFactory.Label(minutes, meeting.SpokeLabel, TextSize.Note, Theme.MercadoInk);
            }

            if (compact)
            {
                string id = meeting.InstrumentId;
                ActionButton(card, presenter.Text("ui.mercado.dato.ver"), Theme.MercadoBack, Theme.MercadoInk, () => frame.Open(Page.Card, id), TextSize.Note, 92, 8);
            }

            Moves.FadeIn(card.gameObject);
        }

        /// <summary>
        /// Parte 4c: tu camino a gerente general en la ficha de tu empresa. Lo que cumples va con ✓ y
        /// lo que falta con ·, siempre con palabras; si hay búsqueda, la otra persona con su cara. Si ya
        /// eres gerente general, el candado de tus acciones (con palabra, no solo color).
        /// </summary>
        private static void Career(Frame frame, MercadoCareerView career)
        {
            RectTransform card = UiFactory.Column(frame.Body, "Gerencia general", 20, 8, Theme.MercadoCard);
            _careerCard ??= card;
            Kicker(card, career.Title.ToUpperInvariant(), Theme.MercadoYours);
            UiFactory.Label(card, career.Subtitle, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
            foreach (MercadoCheckView check in career.Checks)
            {
                UiFactory.Label(card, (check.Done ? "✓ " : "· ") + check.Label, TextSize.Note, check.Done ? Theme.MercadoInk : Theme.MercadoMuted,
                    check.Done ? FontStyles.Bold : FontStyles.Normal, Face.Mono);
            }

            if (career.StatusLabel.Length > 0)
            {
                RectTransform status = UiFactory.Column(card, "Búsqueda", 16, 0, Theme.MercadoSoft);
                UiFactory.Label(status, career.StatusLabel, TextSize.Note, Theme.MercadoInk, FontStyles.Bold);
            }

            if (career.LockLabel.Length > 0)
            {
                RectTransform lockBox = UiFactory.Column(card, "Bloqueo", 16, 0, Theme.MercadoSoft);
                UiFactory.Label(lockBox, career.LockLabel, TextSize.Note, career.Locked ? Theme.MercadoDown : Theme.MercadoInk, career.Locked ? FontStyles.Bold : FontStyles.Normal);
            }

            Moves.FadeIn(card.gameObject);
            if (career.Rival != null)
            {
                _careerEnd ??= Person(frame, career.Rival, false);
            }
        }

        /// <summary>Quién tiene los votos: su nombre y su parte escrita, y debajo una barra quieta con su largo (la tuya en el color de lo tuyo y siempre visible).</summary>
        private static void Owner(RectTransform parent, MercadoOwnerView owner)
        {
            RectTransform line = Row(parent, "Quién vota", 12);
            UiFactory.Label(line, owner.Label, TextSize.Note, owner.IsPlayer ? Theme.MercadoYours : Theme.MercadoInk, owner.IsPlayer ? FontStyles.Bold : FontStyles.Normal);
            Right(line, owner.ShareLabel, TextSize.Note, owner.IsPlayer ? Theme.MercadoYours : Theme.MercadoInk);
            RectTransform bar = Row(parent, "Barra", 0);
            bar.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 14f;
            float share = Mathf.Clamp01((float)owner.Share);
            RectTransform fill = UiFactory.Child(bar, "Parte");
            UiFactory.RoundedImage(fill.gameObject, owner.IsPlayer ? Theme.MercadoYours : Theme.MercadoMuted).raycastTarget = false;
            LayoutElement fillSize = fill.gameObject.AddComponent<LayoutElement>();
            fillSize.flexibleWidth = share;
            fillSize.minWidth = owner.IsPlayer || share > 0 ? 10f : 0f;
            fillSize.preferredHeight = 14f;
            RectTransform rest = UiFactory.Child(bar, "Resto");
            UiFactory.RoundedImage(rest.gameObject, Theme.MercadoSoft).raycastTarget = false;
            LayoutElement restSize = rest.gameObject.AddComponent<LayoutElement>();
            restSize.flexibleWidth = 1f - share;
            restSize.preferredHeight = 14f;
        }

        /// <summary>Un botón de voto: el elegido lleva su punto y va en negrita (nunca solo el color). Votar no gasta nada y se puede cambiar.</summary>
        private static void VoteButton(Frame frame, RectTransform row, string text, MercadoMeetingView meeting, StockMeetingVote vote, StockMeetingDirector director, bool chosen, Page page, string instrumentId)
        {
            string id = meeting.InstrumentId;
            Button button = ActionButton(row, chosen ? "• " + text : text, chosen ? Theme.MercadoSoft : Theme.MercadoBack, chosen ? Theme.MercadoInk : Theme.MercadoMuted, () =>
            {
                frame.Presenter.VoteStockMeeting(id, vote, director);
                frame.Open(page, instrumentId);
            }, TextSize.Note, 96, 8);
            Brand(button.GetComponentInChildren<TextMeshProUGUI>(), chosen);
        }

        /// <summary>Una persona de la empresa: su foto carnet, su nombre y qué hace ahí. Tu gente lleva su estrella.</summary>
        private static RectTransform Person(Frame frame, MercadoPersonView person, bool yours)
        {
            RectTransform card = Row(frame.Body, "Persona", 16);
            UiFactory.RoundedImage(card.gameObject, Theme.MercadoCard).raycastTarget = false;
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            RectTransform photo = UiFactory.Column(card, "Foto", 0, 0);
            LayoutElement size = photo.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.minWidth = 130f;
            size.flexibleWidth = 0;
            Pieces.Photo(photo, frame.Photo(person.Figure), false, 170);
            RectTransform text = UiFactory.Column(card, "Texto", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Title(text, person.Name, TextSize.Emphasis, Theme.MercadoInk);
            UiFactory.Label(text, (yours ? "★ " : string.Empty) + person.Role, TextSize.Note, yours ? Theme.MercadoYours : Theme.MercadoMuted,
                yours ? FontStyles.Bold : FontStyles.Normal);
            return card;
        }

        /// <summary>
        /// El gráfico de línea con sus tres periodos para elegir (Semana, Mes y Año, pedido de
        /// Isaias del 04-12-2026): los botones arriba (el elegido con su punto y en negrita, nunca
        /// solo el color), la línea, y abajo cuánto cambió en el periodo con flecha y palabra y
        /// el máximo y el mínimo escritos. La línea va verde si el periodo sube y roja si baja.
        /// </summary>
        private static void Charts(Frame frame, RectTransform parent, IReadOnlyList<MercadoChartView> charts, Page page, string instrumentId)
        {
            if (charts.Count == 0)
            {
                return;
            }

            ChartPeriod = Mathf.Clamp(ChartPeriod, 0, charts.Count - 1);
            RectTransform periods = Row(parent, "Periodos", 10);
            for (int i = 0; i < charts.Count; i++)
            {
                int period = i;
                bool chosen = i == ChartPeriod;
                Button button = ActionButton(periods, chosen ? "• " + charts[i].Name : charts[i].Name, chosen ? Theme.MercadoSoft : Theme.MercadoCard,
                    chosen ? Theme.MercadoInk : Theme.MercadoMuted, () =>
                    {
                        ChartPeriod = period;
                        frame.Open(page, instrumentId);
                    }, TextSize.Note, 92, 6);
                // El elegido en la letra gruesa de Mercado y los otros en la normal (con negrita encima,
                // TextMeshPro cambiaba la letra por la del juego).
                Brand(button.GetComponentInChildren<TextMeshProUGUI>(), chosen);
            }

            MercadoChartView chart = charts[ChartPeriod];
            if (chart.Values.Count >= 2)
            {
                LineChart.Create(parent, chart.Values, ChangeColor(chart.Change), Theme.MercadoMuted, 300f,
                    chart.Marks.Select(m => (m.Index, m.Label)).ToList(), Theme.MercadoInk);
            }

            ChangeLine(parent, chart.ChangeTitle, chart.Change);
            if (chart.RangeLabel.Length > 0)
            {
                UiFactory.Label(parent, chart.RangeLabel, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);
            }

            // Lo que pasó en el periodo, con el número de su marca (en el índice, solo el desplome).
            if (chart.Events.Count > 0)
            {
                Kicker(parent, frame.Presenter.Text("ui.mercado.lo_que_paso"));
                foreach (MercadoEventView told in chart.Events)
                {
                    RectTransform row = Row(parent, "Hecho", 12);
                    HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                    layout.childForceExpandWidth = false;
                    layout.childAlignment = TextAnchor.UpperLeft;
                    TextMeshProUGUI number = UiFactory.Label(row, told.Number, TextSize.Emphasis, Theme.MercadoInk, FontStyles.Bold, Face.Mono);
                    number.alignment = TextAlignmentOptions.Top;
                    LayoutElement numberSize = number.gameObject.AddComponent<LayoutElement>();
                    numberSize.preferredWidth = numberSize.minWidth = 44f;
                    RectTransform text = UiFactory.Column(row, "Texto", 0, 2);
                    text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    UiFactory.Label(text, told.Title, TextSize.Body, Theme.MercadoInk, FontStyles.Bold);
                    UiFactory.Label(text, told.Date + " · " + frame.Presenter.Text("ui.mercado.hecho_dia", told.Change.Label), TextSize.Note, ChangeColor(told.Change), FontStyles.Bold, Face.Mono);
                    UiFactory.Label(text, told.News, TextSize.Note, Theme.MercadoMuted);
                }
            }
        }

        /// <summary>"Esta semana" a la izquierda y "▲ 1,2 % sube" a la derecha, en su color.</summary>
        private static void ChangeLine(RectTransform parent, string title, MercadoChangeView change)
        {
            RectTransform row = Row(parent, "Cambio", 12);
            UiFactory.Label(row, title, TextSize.Note, Theme.MercadoMuted);
            UiFactory.Label(row, change.Label, TextSize.Note, ChangeColor(change), FontStyles.Bold, Face.Mono).alignment = TextAlignmentOptions.TopRight;
        }

        /// <summary>Un dato a la izquierda y su monto a la derecha, en la letra de máquina.</summary>
        private static void Line(RectTransform parent, string title, string value, bool strong = false)
        {
            RectTransform row = Row(parent, "Dato", 12);
            UiFactory.Label(row, title, strong ? TextSize.Body : TextSize.Note, strong ? Theme.MercadoInk : Theme.MercadoMuted, strong ? FontStyles.Bold : FontStyles.Normal);
            UiFactory.Label(row, value, strong ? TextSize.Emphasis : TextSize.Body, Theme.MercadoInk, FontStyles.Bold, Face.Mono).alignment = TextAlignmentOptions.TopRight;
        }

        private static Color ChangeColor(MercadoChangeView change) =>
            change.Sign > 0 ? Theme.MercadoUp : change.Sign < 0 ? Theme.MercadoDown : Theme.MercadoMuted;

        /// <summary>Una tarjeta en una línea que se toca entera.</summary>
        private static RectTransform Card(RectTransform parent, string name, Action onClick)
        {
            RectTransform card = Row(parent, name, 16);
            Image back = UiFactory.RoundedImage(card.gameObject, Theme.MercadoCard);
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() => onClick());
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            card.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight;
            return card;
        }

        /// <summary>El ícono en su cuadro, como el de una app (si no tiene ícono, el cuadro va solo).</summary>
        private static void Tile(RectTransform parent, string icon)
        {
            if (icon.Length > 0)
            {
                Pieces.IconTile(parent, icon, 96f, Theme.MercadoSoft).GetComponent<LayoutElement>().flexibleWidth = 0;
            }
        }

        private static void Right(RectTransform row, string text, int size, Color color)
        {
            TextMeshProUGUI label = UiFactory.Label(row, text, size, color, FontStyles.Bold, Face.Mono);
            label.alignment = TextAlignmentOptions.TopRight;
            LayoutElement width = label.gameObject.AddComponent<LayoutElement>();
            width.flexibleWidth = 0;
            width.minWidth = 260f;
        }

        /// <summary>Una nota en su recuadro (por qué no puedes comprar todavía, el impuesto del año).</summary>
        private static void Note(RectTransform parent, string text)
        {
            RectTransform note = UiFactory.Column(parent, "Nota", 20, 0, Theme.MercadoSoft);
            UiFactory.Label(note, text, TextSize.Note, Theme.MercadoInk);
        }

        /// <summary>Un rótulo chico en mayúsculas, en la letra de máquina.</summary>
        private static void Kicker(RectTransform parent, string text, Color? color = null)
        {
            UiFactory.Label(parent, text, TextSize.Note, color ?? Theme.MercadoMuted, FontStyles.Bold, Face.Mono);
        }

        /// <summary>Un botón con la letra de Mercado (Space Grotesk), para que toda la app hable con la misma voz.</summary>
        private static Button ActionButton(Transform parent, string text, Color background, Color textColor, UnityEngine.Events.UnityAction onClick, int fontSize, int minHeight, int padding)
        {
            Button button = UiFactory.MakeButton(parent, text, background, textColor, onClick, fontSize, minHeight, padding);
            Brand(button.GetComponentInChildren<TextMeshProUGUI>(), true);
            return button;
        }

        /// <summary>Un titular en Space Grotesk, la letra de Mercado (si falta, la del juego).</summary>
        private static TextMeshProUGUI Title(Transform parent, string text, int size, Color color)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, text, size, color, FontStyles.Bold, Face.Title);
            Brand(label, true);
            return label;
        }

        private static void Brand(TextMeshProUGUI label, bool title)
        {
            TMP_FontAsset? brand = Fonts.Brand("mercado", title);
            if (brand != null)
            {
                label.font = brand;
                label.fontStyle = FontStyles.Normal;
            }
        }

        private static RectTransform Row(RectTransform parent, string name, float spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return row;
        }

        private static void Space(RectTransform parent, float height)
        {
            UiFactory.Child(parent, "Espacio").gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }
    }
}
