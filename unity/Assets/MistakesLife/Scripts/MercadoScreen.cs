#nullable enable

using System;
using System.Collections.Generic;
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
    /// gráficos son barras quietas (nada parpadea ni corre).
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
        /// Hoy: el índice de la bolsa con su semana y su año, la semana día a día y el año semana a
        /// semana en barras, y las empresas que más subieron y más bajaron.
        /// </summary>
        private static void DrawToday(Frame frame, MercadoView view)
        {
            LifePresenter presenter = frame.Presenter;
            UiFactory.Label(frame.Body, view.Schedule, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono);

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
            Kicker(index, presenter.Text("ui.mercado.semana_dia_a_dia"));
            DayChart(index, view.IndexDays, presenter.Text("ui.mercado.dias").Split(','));
            Kicker(index, presenter.Text("ui.mercado.el_ano"));
            YearChart(index, view.IndexWeeks);

            if (view.BlockedNote.Length > 0)
            {
                Note(frame.Body, view.BlockedNote);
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
            ChangeLine(head, presenter.Text("ui.mercado.el_ultimo_dia"), card.Day);
            ChangeLine(head, presenter.Text("ui.mercado.esta_semana"), card.Row.Week);
            ChangeLine(head, presenter.Text("ui.mercado.en_el_ano"), card.Year);
            Space(head, 6f);
            Kicker(head, presenter.Text("ui.mercado.semana_dia_a_dia"));
            DayChart(head, card.Days, presenter.Text("ui.mercado.dias").Split(','));
            Kicker(head, presenter.Text("ui.mercado.el_ano"));
            YearChart(head, card.Weeks);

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
                frame.Open(Page.Buy, id);
            }, TextSize.Emphasis, 110, 16);
            if (card.Holding != null)
            {
                ActionButton(buttons, presenter.Text("ui.mercado.vender"), Theme.MercadoSoft, Theme.MercadoInk, () =>
                {
                    _units = 1;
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
            MercadoQuoteView? quote = presenter.MercadoQuote(instrumentId, _units, buying);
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

            UiFactory.Label(bill, presenter.Text("ui.mercado.a_mercado"), TextSize.Note, Theme.MercadoMuted);
            if (!quote.Possible)
            {
                UiFactory.Label(frame.Body, "× " + quote.Problem, TextSize.Body, Theme.MercadoDown, FontStyles.Bold);
            }

            int units = _units;
            Button confirm = ActionButton(frame.Body, presenter.Text(buying ? "ui.mercado.confirmar_compra" : "ui.mercado.confirmar_venta"),
                quote.Possible ? Theme.MercadoAccent : Theme.MercadoSoft, quote.Possible ? Theme.MercadoAccentInk : Theme.MercadoMuted, () =>
                {
                    _answer = buying ? presenter.BuyStock(instrumentId, units) : presenter.SellStock(instrumentId, units);
                    _units = 1;
                    frame.Changed();
                    frame.Open(Page.Yours, string.Empty);
                }, TextSize.Emphasis, 110, 16);
            confirm.interactable = quote.Possible;
            ActionButton(frame.Body, presenter.Text("ui.mercado.volver"), Theme.MercadoBack, Theme.MercadoMuted, () => frame.Open(Page.Card, instrumentId),
                TextSize.Note, 92, 8);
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

        /// <summary>Una persona de la empresa: su foto carnet, su nombre y qué hace ahí. Tu gente lleva su estrella.</summary>
        private static void Person(Frame frame, MercadoPersonView person, bool yours)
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
        }

        /// <summary>
        /// La semana día a día: una barra por día, del lunes al viernes. El alto es el cierre de ese
        /// día (entre el menor y el mayor de la semana); arriba de cada barra va su flecha (subió o
        /// bajó respecto del día anterior) y abajo la letra del día. El primer valor es el cierre de
        /// la semana pasada: solo sirve para saber si el lunes subió o bajó.
        /// </summary>
        private static void DayChart(RectTransform parent, IReadOnlyList<double> closes, string[] days)
        {
            if (closes.Count < 2)
            {
                return;
            }

            (double low, double high) = Range(closes);
            RectTransform chart = Row(parent, "Semana", 14);
            HorizontalLayoutGroup layout = chart.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerCenter;
            for (int i = 1; i < closes.Count; i++)
            {
                int sign = closes[i] > closes[i - 1] * 1.00005 ? 1 : closes[i] < closes[i - 1] * 0.99995 ? -1 : 0;
                Color color = sign > 0 ? Theme.MercadoUp : sign < 0 ? Theme.MercadoDown : Theme.MercadoMuted;
                RectTransform day = UiFactory.Column(chart, "Día", 0, 4);
                day.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.LowerCenter;
                UiFactory.Label(day, sign > 0 ? "▲" : sign < 0 ? "▼" : "=", TextSize.Note, color, FontStyles.Bold, Face.Mono).alignment = TextAlignmentOptions.Center;
                Bar(day, color, 24f + (96f * Fraction(closes[i], low, high)));
                UiFactory.Label(day, i - 1 < days.Length ? days[i - 1] : string.Empty, TextSize.Note, Theme.MercadoMuted, FontStyles.Normal, Face.Mono).alignment =
                    TextAlignmentOptions.Center;
            }
        }

        /// <summary>
        /// El año semana a semana: una barrita por semana, de la más antigua (izquierda) a esta
        /// (derecha). Las barras van todas en el mismo tono y la última en el color de Mercado; si el
        /// año subió o bajó se lee en la línea "En el año", no aquí.
        /// </summary>
        private static void YearChart(RectTransform parent, IReadOnlyList<double> closes)
        {
            if (closes.Count < 2)
            {
                return;
            }

            (double low, double high) = Range(closes);
            RectTransform chart = Row(parent, "Año", 3);
            chart.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerCenter;
            for (int i = 0; i < closes.Count; i++)
            {
                Bar(chart, i == closes.Count - 1 ? Theme.MercadoAccent : Theme.MercadoSoft, 16f + (104f * Fraction(closes[i], low, high)));
            }
        }

        private static void Bar(RectTransform parent, Color color, float height)
        {
            RectTransform bar = UiFactory.Child(parent, "Barra");
            Image image = bar.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
            size.preferredHeight = size.minHeight = height;
            size.flexibleHeight = 0;
            size.flexibleWidth = 1;
        }

        private static (double Low, double High) Range(IReadOnlyList<double> values)
        {
            double low = double.MaxValue;
            double high = double.MinValue;
            foreach (double value in values)
            {
                low = Math.Min(low, value);
                high = Math.Max(high, value);
            }

            return (low, high);
        }

        private static float Fraction(double value, double low, double high) =>
            high - low < 1e-9 ? 0.5f : (float)((value - low) / (high - low));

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
