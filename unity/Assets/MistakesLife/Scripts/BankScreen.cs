#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La app de tu banco (D6-1c; rehecha por dentro el 26-12-2026 con los bocetos que aprobó Isaias:
    /// https://claude.ai/artifact/Epc8AxrzymsFmtKj2G7LHR). Es una sola app: se abre igual desde Tu
    /// dinero y desde el ícono del celular, con los colores de tu banco. Sin cuenta, los bancos de tu
    /// país se ven de a uno, con lo que cobran, lo que prestan y lo que te falta. Con cuenta, arriba va
    /// tu tarjeta, lo que más conviene mirar hoy y lo que puedes hacer, cada cosa con su verbo. La
    /// cartola muestra en qué se fue la plata. Solo dibuja lo que da el núcleo (LifePresenter.Bank(),
    /// CreditScore(), BankOffers()...): nada se inventa aquí.
    /// </summary>
    public sealed class BankScreen
    {
        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _scroll = null!;

        // El título de la franja de arriba.
        private string _title = string.Empty;

        // Donde dibujan las hojas: la hoja de papel de la puerta abierta, o la pantalla misma.
        private RectTransform _body = null!;
        private LifePresenter? _presenter;

        // Lo que está mirando: la puerta (ninguna = la tarjeta y las puertas), el mes de la cartola
        // (0 = el más nuevo), si ve el año y el detalle de lo que sale.
        private bool _movements;
        private bool _statement;
        private bool _score;
        private bool _loan;
        private bool _cards;
        private bool _savings;

        // D8-E2c: la página de tu reclamo por fraude (Ley 21.673).
        private bool _claim;

        // D7b-3d: la puerta "Tu dividendo" (al día, o atrasado con el camino al remate) y lo que respondió el pago.
        private bool _dividend;
        private HousingAnswerView? _dividendAnswer;
        private PeoplePhotos? _faces;

        /// <summary>Cuántos años alargar al repactar en Tu dividendo: el paso elegido (por defecto el del medio).</summary>
        private int _rescheduleStep = 1;

        // En la pestaña "Ahorro": la meta que estás abriendo (eliges dónde guardarla) y lo último que pasó.
        private string? _openingGoal;
        private string _savingsNote = string.Empty;
        private bool _savingsNoteGood;
        private decimal _loanAmount;
        private int _loanTerm;
        private int _month;
        private bool _year;

        // Sin cuenta: cuál banco está al centro. En la cartola: qué grupo está abierto (null = el más
        // caro; vacío = ninguno).
        private int _offer;
        private string? _openGroup;

        // Los colores de la app: los de tu banco o los del banco que estás mirando.
        private AppBrand _brand = Theme.OwnHome;

        public BankScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Abre la página para vender tu casa ("Venderla antes", en Tu cuota).</summary>
        public System.Action<LifePresenter>? OpenSellHome { get; set; }

        /// <summary>Se llama cuando abriste tu cuenta, para que la cabecera deje de mostrar efectivo.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Abre tu presupuesto (desde la cartola, para cambiar un gasto).</summary>
        public System.Action<LifePresenter>? OpenBudget { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre tu cuenta (si tienes) o los bancos para elegir (si no).</summary>
        public void Show(LifePresenter presenter, bool statement = false)
        {
            Ensure();
            _presenter = presenter;
            _statement = statement;
            _movements = false;
            _score = false;
            _loan = false;
            _cards = false;
            _savings = false;
            _dividend = false;
            _dividendAnswer = null;
            _openingGoal = null;
            _savingsNote = string.Empty;
            _loanAmount = 0;
            _loanTerm = 0;
            _month = 0;
            _year = false;
            _offer = 0;
            _openGroup = null;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Redraw();

            // Los avisos que se ven al entrar ya quedaron vistos: el globo del celular se apaga.
            if (presenter.BankApp() is BankAppView app && app.Notices.Count > 0 && app.Notices[0].IsNew)
            {
                presenter.ReadBankNotices();
                Changed?.Invoke();
            }
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>Para las capturas: abre la pestaña del ahorro (y, si se pide, la hoja para elegir dónde guardar la primera meta).</summary>
        public void ShowSavingsForCapture(bool choosing)
        {
            _statement = false;
            _score = false;
            _loan = false;
            _savings = true;
            _openingGoal = choosing ? _presenter?.Savings()?.NewGoals.FirstOrDefault()?.Id : null;
            Redraw();
        }

        /// <summary>Para las capturas: abre la primera meta, guarda en ella, abre un depósito a plazo para otra y aparta el 10 % del sueldo.</summary>
        public void SaveForCapture()
        {
            LifePresenter? presenter = _presenter;
            SavingsGoalKindView? kind = presenter?.Savings()?.NewGoals.FirstOrDefault();
            if (presenter == null || kind == null)
            {
                return;
            }

            presenter.OpenSavingsGoal(kind.Id, kind.ProductId);
            SavingsGoalView? goal = presenter.Savings()?.Goals.FirstOrDefault();
            if (goal != null && goal.Deposits.Count > 0)
            {
                presenter.SaveInGoal(goal.Id, goal.Deposits[goal.Deposits.Count - 1].Amount);
            }

            // Y un depósito a plazo para otra meta, con lo más chico que se pueda guardar, para ver el certificado en la mesa.
            SavingsView? now = presenter.Savings();
            SavingsProductView? deposit = now?.Products.FirstOrDefault(p => p.TermsDays.Count > 0);
            SavingsGoalKindView? other = now?.NewGoals.FirstOrDefault(g => g.ProductId == deposit?.Id);
            if (deposit != null && other != null)
            {
                presenter.OpenSavingsGoal(other.Id, deposit.Id, deposit.TermsDays[deposit.TermsDays.Count - 1]);
                SavingsGoalView? opened = presenter.Savings()?.Goals.FirstOrDefault(g => g.Name == other.Name);
                if (opened != null && opened.Deposits.Count > 0)
                {
                    presenter.SaveInGoal(opened.Id, opened.Deposits[0].Amount);
                }
            }

            SavingsAsideView? aside = presenter.Savings()?.AsideOptions.FirstOrDefault(a => a.Rate > 0.09 && a.Rate < 0.11);
            if (aside != null)
            {
                presenter.SetSavingsAside(aside.Rate);
            }

            ShowSavingsForCapture(false);
        }

        /// <summary>Para las capturas: abre la puerta de lo que entra y sale.</summary>
        public void ShowMovementsForCapture()
        {
            Home();
            _movements = true;
            Redraw();
        }

        /// <summary>Para las capturas: abre la pestaña del puntaje.</summary>
        public void ShowScoreForCapture()
        {
            _savings = false;
            _statement = false;
            _score = true;
            Redraw();
        }

        /// <summary>Para las capturas: abre la pestaña del crédito con un monto y plazo ya elegidos.</summary>
        public void ShowLoanForCapture(decimal amount, int term)
        {
            _savings = false;
            _statement = false;
            _score = false;
            _loan = true;
            _cards = false;
            _loanAmount = amount;
            _loanTerm = term;
            Redraw();
        }

        /// <summary>Para las capturas: abre las tarjetas de crédito, dentro de la pestaña del crédito.</summary>
        public void ShowCardsForCapture()
        {
            _savings = false;
            _statement = false;
            _score = false;
            _loan = true;
            _cards = true;
            Redraw();
        }

        /// <summary>Para las capturas: pide la primera tarjeta que te darían, para ver la respuesta.</summary>
        public void RequestCardForCapture()
        {
            CardOfferView? card = _presenter?.Cards()?.Cards.FirstOrDefault(c => c.Approved);
            if (card != null)
            {
                RequestCard(card.Id);
            }
        }

        /// <summary>Para las capturas: pide el crédito que está simulado, para ver la respuesta.</summary>
        public void TakeLoanForCapture()
        {
            if (_presenter?.Loan() != null)
            {
                TakeLoan(_loanAmount, _loanTerm);
            }
        }

        /// <summary>Para las capturas: elige el primer banco que te abriría la cuenta y lo pide, para ver la respuesta.</summary>
        public void OpenFirstForCapture()
        {
            BankOfferView? offer = _presenter?.BankOffers().FirstOrDefault(o => o.CanOpen);
            if (offer != null)
            {
                Open(offer);
            }
        }

        /// <summary>Arma una sola vez: a pantalla completa, la franja de arriba y las hojas con scroll.</summary>
        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu banco", Theme.Background);
            VerticalLayoutGroup page = _layer.gameObject.AddComponent<VerticalLayoutGroup>();
            page.childControlWidth = true;
            page.childControlHeight = true;
            page.childForceExpandWidth = true;
            page.childForceExpandHeight = false;

            _top = UiFactory.Column(_layer, "Arriba", 0, 0);
            _scroll = UiFactory.ScrollColumn(_layer, "Banco", 48, 24);
            ((RectTransform)_scroll.parent!.parent!).GetComponent<Image>().color = Color.clear;
            _body = _scroll;
        }

        /// <summary>Si está mirando la tarjeta y las puertas (ninguna puerta abierta).</summary>
        private bool AtHome => !_movements && !_statement && !_score && !_loan && !_savings && !_claim && !_dividend;

        /// <summary>Vuelve a la tarjeta y las puertas.</summary>
        private void Home()
        {
            _movements = false;
            _statement = false;
            _score = false;
            _loan = false;
            _cards = false;
            _savings = false;
            _claim = false;
            _dividend = false;
            _dividendAnswer = null;
            _openingGoal = null;
            _savingsNote = string.Empty;
            _month = 0;
            _openGroup = null;
        }

        /// <summary>Un paso atrás: de una puerta a la tarjeta y las puertas; de ahí, cerrar.</summary>
        private void Back()
        {
            if (_presenter?.Bank() == null || AtHome)
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
                return;
            }

            if (_movements)
            {
                // Lo que te entra se abre desde la cartola: se vuelve a ella.
                OpenDoor(BankDoorView.Statement);
                return;
            }

            Sounds.Play(Sound.PageTurn);
            Home();
            Redraw();
        }

        /// <summary>Abre una puerta del banco.</summary>
        private void OpenDoor(string id)
        {
            Sounds.Play(Sound.PageTurn);
            Home();
            _movements = id == BankDoorView.Movements;
            _statement = id == BankDoorView.Statement;
            _score = id == BankDoorView.Score;
            _loan = id == BankDoorView.Credit || id == BankDoorView.Cards;
            _cards = id == BankDoorView.Cards;
            _claim = id == BankDoorView.Claim;
            _savings = id == BankDoorView.Savings;
            _dividend = id == BankDoorView.Dividend;
            Redraw();
        }

        /// <summary>Para las capturas: abre la puerta "Tu dividendo".</summary>
        public void ShowDividendForCapture()
        {
            Home();
            _dividend = true;
            Redraw();
        }

        /// <summary>
        /// Tu dividendo (D7b-3d): si estás al día, lo que pagas al mes y la tira del año; si no, el recibo
        /// ATRASADO, el camino al remate y el botón para ponerte al día (el mismo dibujo que en Tu casa).
        /// </summary>
        private void DrawDividend(LifePresenter presenter)
        {
            AppBrand brand = _brand;
            if (_dividendAnswer != null)
            {
                RectTransform said = Pieces.AppCard(_body, brand);
                UiFactory.Label(said, _dividendAnswer.Title, TextSize.Subtitle, _dividendAnswer.Done ? brand.Good : brand.Bad, FontStyles.Bold);
                UiFactory.Label(said, _dividendAnswer.Message, TextSize.Body, brand.Ink);
            }

            PeoplePhotos faces = _faces ??= new PeoplePhotos(_parent);
            ForeclosureDrawing.DrawQuota(_body, brand, presenter.HomeQuota(), id => faces.Of(presenter, id));
            if (presenter.HomeForeclosure() is HomeForeclosureView late)
            {
                Texture? face = late.PersonId is int id ? faces.Of(presenter, id) : null;
                ForeclosureDrawing.Draw(_body, brand, late, face, () => DividendAction(presenter.CatchUpHome()), onPaper: true);
            }
            else if (presenter.OwnedHome() is OwnedHomeView owned && owned.Dividends.Count > 0)
            {
                // En su caja oscura: suelta sobre la hoja beige, su título no se lee.
                Pieces.MonthStrip(Pieces.AppCard(_body, brand), brand, owned.DividendsTitle, owned.Dividends.Select(m => (m.Label, m.Paid)).ToList(), owned.Dividends.Select(m => m.Late).ToList());
            }

            // Las salidas si estás atrasado; al día quedan las que sirven para no atrasarse (el seguro de cesantía
            // del crédito, sumar a tu pareja y, si la cuota ya no te da, venderla).
            if (presenter.HomeExits() is HomeExitsView exits)
            {
                ForeclosureDrawing.DrawExits(_body, brand, exits, presenter.Text("ui.remate.salidas"), _rescheduleStep, id => faces.Of(presenter, id),
                    step =>
                    {
                        _rescheduleStep = step;
                        Redraw();
                    },
                    years => DividendAction(presenter.AskReschedule(years)),
                    id => DividendAction(presenter.AskHomeLoan(id)),
                    () => DividendAction(presenter.ContractHomeInsurance()),
                    () => DividendAction(presenter.CancelHomeInsurance()),
                    () => DividendAction(presenter.AskPartnerPay()),
                    OpenSellHome is System.Action<LifePresenter> openSell ? () => openSell(presenter) : (UnityEngine.Events.UnityAction?)null, onPaper: true);
            }
        }

        /// <summary>Lo que contesta el banco, tu gente o la aseguradora en Tu dividendo: se muestra arriba y suena.</summary>
        private void DividendAction(HousingAnswerView answer)
        {
            _dividendAnswer = answer;
            Sounds.Play(answer.Done ? Sound.Approved : Sound.RedMark);
            Haptics.Light();
            if (answer.Done)
            {
                Changed?.Invoke();
            }

            Redraw();
        }

        /// <summary>Para las capturas: abre tu reclamo por fraude.</summary>
        public void ShowClaimForCapture()
        {
            Home();
            _claim = true;
            Redraw();
        }

        /// <summary>
        /// Tu reclamo por fraude (pantalla F de la noche): lo que te devolvieron al tiro en un recibo con
        /// su timbre, el resto en otro recibo (Suspendido, Ganaste, Perdiste) con la razón, lo que viene
        /// y los cuidados que usa el banco, con ✓ o ×.
        /// </summary>
        private void DrawClaim(LifePresenter presenter, FraudClaimView claim)
        {
            UiFactory.Label(_body, claim.Law, TextSize.Note, _brand.MutedInk, FontStyles.UpperCase, Face.Mono);
            var refunded = new List<(string Text, string Amount, bool Income, UnityEngine.Events.UnityAction? OnClick)>
            {
                (claim.RefundedLabel, claim.Refunded, true, null),
            };
            RectTransform first = Pieces.Receipt(_body, presenter.Text("ui.noche.reclamo.al_tiro"), null, refunded, null, null);
            Moves.StampHit(Pieces.ReceiptStamp(first, claim.RefundedStamp, claim.Unclaimed, true), 0.4f);

            if (claim.Rest != null)
            {
                var rest = new List<(string Text, string Amount, bool Income, UnityEngine.Events.UnityAction? OnClick)>
                {
                    (presenter.Text("ui.noche.reclamo.el_resto"), claim.Rest, claim.RestGood, null),
                };
                RectTransform second = Pieces.Receipt(_body, presenter.Text("ui.noche.reclamo.el_resto"), null, rest, null, claim.RestReason);
                Moves.StampHit(Pieces.ReceiptStamp(second, claim.RestStamp, !claim.RestGood, true), 0.8f);
            }

            if (claim.Next.Length > 0)
            {
                UiFactory.Label(_body, claim.Next, TextSize.Body, _brand.Ink, FontStyles.Bold);
            }

            UiFactory.Label(_body, presenter.Text("ui.noche.reclamo.lo_que_usa"), TextSize.Note, _brand.MutedInk, FontStyles.UpperCase, Face.Mono);
            foreach ((string care, bool done) in claim.Cares.Select(c => (c.Text, c.Done)))
            {
                UiFactory.Label(_body, (done ? "✓ " : "× ") + care, TextSize.Body, done ? _brand.Good : _brand.Bad, FontStyles.Normal, Face.Mono);
            }
        }

        /// <summary>Una columna nueva en la pantalla, con el aire de las páginas del banco.</summary>
        private void Sheet()
        {
            _body = UiFactory.Column(_scroll, "Página del banco", 0, 20);
        }

        /// <summary>Cada hoja empieza arriba: se arma el largo de una vez y el scroll queda al principio.</summary>
        private void ToTop()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll);
            if (_scroll.GetComponentInParent<ScrollRect>() is ScrollRect scroll)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>
        /// Borra la pantalla y pone la franja de arriba con el logo del banco y en qué página estás. Sin
        /// banco todavía (<paramref name="brand"/> null), la franja es la del juego.
        /// </summary>
        private void Begin(string title, AppBrand? brand)
        {
            _title = title;
            _brand = brand ?? _brand;
            _layer!.GetComponent<Image>().color = brand == null ? Theme.Background : brand.Screen;
            UiFactory.Clear(_top);
            UiFactory.Clear(_scroll);
            _body = _scroll;
            if (brand == null)
            {
                Pieces.TopBar(_top, title, Back);
            }
            else
            {
                Pieces.AppTopBar(_top, brand, title, Back);
            }
        }

        private void Redraw(bool keepScroll = false)
        {
            float at = keepScroll ? _scroll.anchoredPosition.y : 0f;
            Draw();
            if (keepScroll)
            {
                // Abrir un grupo de la cartola no te saca de donde estabas mirando.
                _scroll.anchoredPosition = new Vector2(_scroll.anchoredPosition.x, at);
            }
        }

        private void Draw()
        {
            LifePresenter presenter = _presenter!;
            BankView? bank = presenter.Bank();
            if (bank == null)
            {
                Begin(presenter.Text("ui.banco.inicio"), null);
                Sheet();
                DrawOffers(presenter);
                ToTop();
                return;
            }

            AppBrand brand = Theme.Bank(bank.BankId);
            CreditScoreView? score = presenter.CreditScore();
            LoanView? loan = presenter.Loan();
            CardsView? cards = presenter.Cards();
            SavingsView? savings = presenter.Savings();
            FraudClaimView? claim = presenter.FraudClaim();
            if (_dividend)
            {
                Begin(presenter.Text("ui.banco.puerta.dividendo"), brand);
                Sheet();
                DrawDividend(presenter);
            }
            else if (_claim && claim != null)
            {
                Begin(presenter.Text("ui.noche.reclamo.titulo"), brand);
                Sheet();
                DrawClaim(presenter, claim);
            }
            else if (_savings && savings != null)
            {
                Begin(presenter.Text("ui.banco.ahorro"), brand);
                Sheet();
                DrawSavings(presenter, savings);
            }
            else if (_loan && (loan != null || cards != null))
            {
                // Arriba se elige entre el crédito de consumo y la tarjeta de crédito.
                bool showCards = cards != null && (_cards || loan == null);
                Begin(presenter.Text(showCards ? "ui.tarjeta.tarjeta" : "ui.tarjeta.consumo"), brand);
                Sheet();
                if (loan != null && cards != null)
                {
                    RectTransform kinds = Row(_body, "Crédito o tarjeta", 12);
                    Chip(kinds, presenter.Text("ui.tarjeta.consumo"), !showCards, () => _cards = false);
                    Chip(kinds, presenter.Text("ui.tarjeta.tarjeta"), showCards, () => _cards = true);
                }

                if (showCards)
                {
                    DrawCards(presenter, cards!);
                }
                else
                {
                    DrawLoan(presenter, loan!);
                }
            }
            else if (_score && score != null)
            {
                Begin(presenter.Text("ui.puntaje.titulo"), brand);
                DrawScore(presenter, score);
            }
            else if (_statement)
            {
                Begin(presenter.Text("ui.banco.cartola"), brand);
                Sheet();
                DrawStatement(presenter, bank);
            }
            else if (_movements)
            {
                Begin(presenter.Text("ui.banco.entra"), brand);
                Sheet();
                DrawMovements(presenter, bank);
            }
            else
            {
                Home();
                Begin(presenter.Text("ui.banco.tu_cuenta"), brand);
                DrawHome(presenter, bank);
            }

            ToTop();
        }

        /// <summary>
        /// La entrada del banco (opción 2A, 26-12-2026): tu tarjeta con el saldo, lo que más conviene
        /// mirar hoy con su botón, lo que puedes hacer (cada cosa con su verbo y un dato de hoy; lo que
        /// todavía no, apagado con lo que te falta), la línea de crédito, el Seguro de Cesantía y los
        /// últimos avisos.
        /// </summary>
        private void DrawHome(LifePresenter presenter, BankView bank)
        {
            RectTransform card = Pieces.BankCard(_scroll, bank.CardTier, bank.BankId, bank.BankName, bank.AccountLabel,
                bank.CardName.Length > 0 ? bank.CardName : presenter.Text("ui.banco.tarjeta.debito"),
                presenter.Text("ui.banco.saldo"), bank.BalanceLabel,
                presenter.Text("ui.banco.tarjeta.titular"), bank.HolderName,
                bank.CardBlocked ? presenter.Text("ui.banco.tarjeta.bloqueada") : null);
            Moves.FadeIn(card.gameObject);

            if (bank.Highlight != null)
            {
                string door = bank.Highlight.Door;
                Moves.FadeIn(Pieces.BankHighlight(_scroll, _brand, bank.Highlight, () => OpenDoor(door)).gameObject, delay: 0.1f);
            }

            Pieces.AppKicker(_scroll, _brand, presenter.Text("ui.banco.que_hacer"));
            Pieces.BankActions(_scroll, _brand, bank.Actions, OpenDoor);

            // La línea de crédito (D6-2d): la trae la cuenta corriente y se usa sola si no te alcanza.
            CreditLineView? creditLine = presenter.CreditLine();
            if (creditLine != null && creditLine.HasLine)
            {
                RectTransform line = Pieces.AppCard(_scroll, _brand);
                Pieces.AppKicker(line, _brand, presenter.Text("ui.linea.titulo"));
                UiFactory.Label(line, creditLine.LimitLabel, TextSize.Body, _brand.Ink, FontStyles.Bold);
                foreach (string note in new[] { creditLine.UsedLabel, creditLine.AvailableLabel, creditLine.Note }.Where(n => n.Length > 0))
                {
                    UiFactory.Label(line, note, TextSize.Note, _brand.MutedInk);
                }

                if (creditLine.LateLabel.Length > 0)
                {
                    UiFactory.Label(line, "▲ " + creditLine.LateLabel, TextSize.Note, _brand.Bad, FontStyles.Bold);
                }
            }

            // El Seguro de Cesantía, con lo que llevas ahorrado.
            if (bank.UnemploymentFundLabel.Length > 0)
            {
                RectTransform fund = Pieces.AppCard(_scroll, _brand);
                Pieces.AppKicker(fund, _brand, presenter.Text("ui.dinero.seguro_cesantia"));
                UiFactory.Label(fund, bank.UnemploymentFundLabel, TextSize.Subtitle, _brand.Ink, FontStyles.Bold, Face.Mono);
                UiFactory.Label(fund, presenter.Text("ui.banco.seguro_nota"), TextSize.Note, _brand.MutedInk);
            }

            // Los últimos avisos: los nuevos lo dicen con su palabra.
            BankAppView? app = presenter.BankApp();
            if (app != null && app.Notices.Count > 0)
            {
                RectTransform notices = Pieces.AppCard(_scroll, _brand);
                Pieces.AppKicker(notices, _brand, presenter.Text("ui.banco.avisos"));
                foreach (BankNoticeView notice in app.Notices.Take(HomeNotices))
                {
                    UiFactory.Label(notices, notice.Text, TextSize.Body, _brand.Ink, notice.IsNew ? FontStyles.Bold : FontStyles.Normal);
                    UiFactory.Label(notices, notice.IsNew ? presenter.Text("ui.celular.nueva") + " · " + notice.DateLabel : notice.DateLabel, TextSize.Note,
                        notice.IsNew ? _brand.Accent : _brand.MutedInk, notice.IsNew ? FontStyles.Bold : FontStyles.Normal);
                }
            }

            UiFactory.Label(_scroll, bank.OpenedLabel, TextSize.Note, _brand.MutedInk, FontStyles.Italic);
        }

        /// <summary>Cuántos avisos se ven en la entrada del banco.</summary>
        private const int HomeNotices = 3;

        /// <summary>Lo que te entra: en el último mes o en el año, con cada ingreso y su total.</summary>
        private void DrawMovements(LifePresenter presenter, BankView bank)
        {
            Pieces.Steps(_body, _brand, new[] { (presenter.Text("ui.banco.mes"), string.Empty), (presenter.Text("ui.banco.ano"), string.Empty) }, _year ? 1 : 0, pick =>
            {
                Sounds.Play(Sound.PencilTap);
                _year = pick == 1;
                Redraw();
            });

            IncomeView month = presenter.Income();
            IReadOnlyList<MoneyLineView> income = _year ? bank.YearIncome : month.Lines;
            string total = _year ? bank.YearIncomeLabel : month.TotalLabel;
            RectTransform card = Pieces.AppCard(_body, _brand);
            if (total.Length > 0)
            {
                UiFactory.Label(card, presenter.Text("ui.banco.total"), TextSize.Note, _brand.MutedInk);
                UiFactory.Label(card, total, TextSize.BigTitle, _brand.Good, FontStyles.Bold, Face.Mono);
            }

            if (income.Count == 0)
            {
                UiFactory.Label(card, presenter.Text(_year ? "ui.banco.sin_ingresos_ano" : "ui.banco.sin_ingresos"), TextSize.Body, _brand.Ink);
            }

            foreach (MoneyLineView line in income)
            {
                Pieces.BankMovement(card, _brand, line, false);
            }
        }

        /// <summary>
        /// Tu puntaje: el dial con los tramos del país y la aguja en tu número, cuánto te falta para el
        /// tramo que sigue, lo que lo mueve con sus puntos, lo que cuesta atrasarse y lo que ya te abre.
        /// </summary>
        private void DrawScore(LifePresenter presenter, CreditScoreView score)
        {
            DialGraph dial = Pieces.Dial(_scroll, score.Score, score.Max, score.BandStarts, score.BandPhrases, score.Band, presenter.Text("ui.puntaje.estas_aqui"));
            Moves.Run(dial.gameObject, 0.9f, t => dial.Shown = t, 0.15f);
            foreach ((string text, bool strong) in new[] { (score.NextLabel, true), (score.YearLabel, false) }.Where(l => l.Item1.Length > 0))
            {
                UiFactory.Label(_scroll, text, strong ? TextSize.Body : TextSize.Note, strong ? _brand.Ink : _brand.MutedInk, strong ? FontStyles.Bold : FontStyles.Italic)
                    .alignment = TextAlignmentOptions.Center;
            }

            if (score.RegistryMessage.Length > 0)
            {
                UiFactory.Label(_scroll, "▲ " + score.RegistryMessage, TextSize.Body, _brand.Bad, FontStyles.Bold);
            }

            Pieces.AppKicker(_scroll, _brand, presenter.Text("ui.puntaje.lo_mueve"));
            foreach (CreditFactorView factor in score.Factors)
            {
                RowTone tone = factor.Trend == CreditFactorView.Down ? RowTone.Bad
                    : factor.Trend == CreditFactorView.Even ? RowTone.Normal
                    : RowTone.Good;
                Pieces.BankFactor(_scroll, _brand, factor.Title, factor.Detail,
                    factor.PointsLabel.Length > 0 ? factor.PointsLabel : presenter.Text("ui.puntaje.tendencia." + factor.Trend), tone);
            }

            if (score.LateCostLabel.Length > 0)
            {
                UiFactory.Label(_scroll, "▲ " + score.LateCostLabel, TextSize.Body, _brand.Bad, FontStyles.Bold);
            }

            if (score.Opens.Count > 0)
            {
                RectTransform opens = Pieces.AppCard(_scroll, _brand);
                Pieces.AppKicker(opens, _brand, presenter.Text("ui.puntaje.lo_que_abre"));
                foreach (BankRequirementView open in score.Opens)
                {
                    Pieces.BankNeed(opens, _brand, open.Text, open.Met, presenter.Text(open.Met ? "ui.banco.pide.si" : "ui.banco.pide.no"));
                }
            }

            // Lo que más lo sube es pagar a tiempo: si tienes tarjeta, ahí se decide.
            if (presenter.Cards()?.Use != null)
            {
                Pieces.AppButton(_scroll, _brand, presenter.Text("ui.puntaje.ir_tarjeta"), true, () => OpenDoor(BankDoorView.Cards));
            }
        }

        /// <summary>
        /// La pestaña "Crédito" (D6-2b): eliges cuánto y en cuántas cuotas, y al tiro ves la cuota,
        /// cuántos días de tu sueldo son, lo que pagas en total y si el banco te lo presta. Si no,
        /// el motivo y lo más que sí te presta.
        /// </summary>
        private void DrawLoan(LifePresenter presenter, LoanView loan)
        {
            UiFactory.Label(_body, presenter.Text("ui.credito.titulo"), TextSize.Subtitle, _brand.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, loan.RateLabel, TextSize.Note, _brand.MutedInk);
            if (loan.CurrentLabel.Length > 0)
            {
                RectTransform current = UiFactory.Column(_body, "Tu crédito", 24, 4, _brand.Card);
                UiFactory.Label(current, loan.CurrentLabel, TextSize.Note, _brand.Ink);
            }

            if (loan.Amounts.Count == 0)
            {
                return;
            }

            if (!loan.Amounts.Contains(_loanAmount) && _loanAmount <= 0)
            {
                _loanAmount = loan.Amounts[System.Math.Min(2, loan.Amounts.Count - 1)];
            }

            if (!loan.Terms.Contains(_loanTerm))
            {
                _loanTerm = loan.Terms[loan.Terms.Count / 2];
            }

            // ¿Cuánto? en filas de tres botones; ¿en cuántas cuotas? en una fila.
            Caption(presenter.Text("ui.credito.cuanto"));
            RectTransform? row = null;
            for (int i = 0; i < loan.Amounts.Count; i++)
            {
                if (i % 3 == 0)
                {
                    row = Row(_body, "Montos", 12);
                }

                decimal amount = loan.Amounts[i];
                Chip(row!, loan.AmountLabels[i], amount == _loanAmount, () => _loanAmount = amount);
            }

            Caption(presenter.Text("ui.credito.plazo"));
            RectTransform terms = Row(_body, "Plazos", 12);
            foreach (int term in loan.Terms)
            {
                int pick = term;
                Chip(terms, term.ToString(), term == _loanTerm, () => _loanTerm = pick);
            }

            LoanQuoteView? quote = presenter.LoanQuote(_loanAmount, _loanTerm);
            if (quote == null)
            {
                return;
            }

            // La simulación, como la hoja que te muestra el ejecutivo.
            RectTransform sheet = UiFactory.Column(_body, "Simulación", 28, 6, _brand.Card);
            UiFactory.Label(sheet, presenter.Text("ui.credito.tu_cuota").ToUpperInvariant(), TextSize.Note, _brand.MutedInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, quote.InstallmentLabel, TextSize.ScreenTitle, _brand.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, quote.TermLabel, TextSize.Note, _brand.Ink);
            if (quote.DaysLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.DaysLabel, TextSize.Note, _brand.Bad, FontStyles.Bold);
            }

            RectTransform total = Row(sheet, "Total", 12);
            TextMeshProUGUI totalTitle = UiFactory.Label(total, presenter.Text("ui.credito.total"), TextSize.Body, _brand.Ink);
            totalTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI totalAmount = UiFactory.Label(total, quote.TotalLabel, TextSize.Body, _brand.Ink, FontStyles.Bold, Face.Mono);
            totalAmount.textWrappingMode = TextWrappingModes.NoWrap;
            if (quote.TaxLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.TaxLabel, TextSize.Note, _brand.MutedInk, FontStyles.Italic);
            }

            if (quote.PreviousLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.PreviousLabel, TextSize.Note, _brand.MutedInk, FontStyles.Italic);
            }

            if (quote.Approved)
            {
                decimal amount = _loanAmount;
                int term = _loanTerm;
                UiFactory.MakeButton(_body, presenter.Text("ui.credito.pedir"), _brand.Accent, _brand.AccentInk, () => TakeLoan(amount, term));
                return;
            }

            UiFactory.Label(_body, quote.Reason, TextSize.Body, _brand.Bad, FontStyles.Bold);
            if (quote.Offer > 0)
            {
                decimal offer = quote.Offer;
                UiFactory.Label(_body, presenter.Text("ui.credito.oferta_nota"), TextSize.Note, _brand.MutedInk);
                UiFactory.MakeButton(_body, quote.OfferLabel, _brand.Card, _brand.Ink, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    _loanAmount = offer;
                    Redraw();
                });
            }
        }

        /// <summary>
        /// Las tarjetas de crédito de tu banco (D6-2c): la que tienes y, de la más simple a la más
        /// alta, cada una con su cupo, lo que pide y el botón para pedirla o por qué no te la dan.
        /// </summary>
        private void DrawCards(LifePresenter presenter, CardsView cards)
        {
            UiFactory.Label(_body, presenter.Text("ui.tarjeta.titulo"), TextSize.Subtitle, _brand.Ink, FontStyles.Normal, Face.Title);
            RectTransform current = UiFactory.Column(_body, "Tu tarjeta", 24, 4, _brand.Card);
            UiFactory.Label(current, cards.CurrentLabel, TextSize.Note, _brand.Ink);
            if (cards.Use != null)
            {
                DrawCardUse(presenter, cards.Use);
            }

            UiFactory.Label(_body, presenter.Text("ui.tarjeta.nota"), TextSize.Note, _brand.MutedInk);
            foreach (CardOfferView card in cards.Cards)
            {
                RectTransform sheet = UiFactory.Column(_body, card.Name, 28, 6, _brand.Card);
                RectTransform top = Row(sheet, "Nombre y cupo", 12);
                TextMeshProUGUI name = UiFactory.Label(top, card.Name, TextSize.Subtitle, _brand.Ink, FontStyles.Bold, Face.Title);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI limit = UiFactory.Label(top, card.LimitLabel, TextSize.Note, _brand.Ink, FontStyles.Bold, Face.Mono);
                limit.textWrappingMode = TextWrappingModes.NoWrap;
                UiFactory.Label(sheet, card.RequirementLabel, TextSize.Note, _brand.MutedInk);
                if (card.IsYours)
                {
                    UiFactory.Label(sheet, card.RequestLabel, TextSize.Note, _brand.Good, FontStyles.Bold);
                }
                else if (card.Approved)
                {
                    string id = card.Id;
                    UiFactory.MakeButton(sheet, card.RequestLabel, _brand.Accent, _brand.AccentInk, () => RequestCard(id));
                }
                else
                {
                    UiFactory.Label(sheet, card.Reason, TextSize.Note, _brand.Bad, FontStyles.Bold);
                }
            }
        }

        /// <summary>
        /// Tu tarjeta en uso: el cupo que te queda, lo del mes, lo que debes y el último estado de
        /// cuenta; si pagas el total o el mínimo; qué gastos del mes le cargas y lo último que cargaste.
        /// </summary>
        private void DrawCardUse(LifePresenter presenter, CardUseView use)
        {
            RectTransform sheet = UiFactory.Column(_body, "Tu tarjeta en uso", 28, 6, _brand.Card);
            UiFactory.Label(sheet, use.AvailableLabel, TextSize.Subtitle, _brand.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, use.UnbilledLabel, TextSize.Note, _brand.Ink);
            if (use.DebtLabel.Length > 0)
            {
                UiFactory.Label(sheet, use.DebtLabel, TextSize.Note, _brand.Bad, FontStyles.Bold);
            }

            if (use.StatementLabel.Length > 0)
            {
                UiFactory.Label(sheet, use.StatementLabel, TextSize.Note, _brand.MutedInk, FontStyles.Italic);
            }

            Caption(presenter.Text("ui.tarjeta.como_pagas"));
            RectTransform pay = Row(_body, "Total o mínimo", 12);
            Chip(pay, use.FullLabel, use.PaysFull, () => presenter.SetCardPaysFull(true));
            Chip(pay, use.MinimumLabel, !use.PaysFull, () => presenter.SetCardPaysFull(false));
            if (use.MinimumNote.Length > 0)
            {
                UiFactory.Label(_body, use.MinimumNote, TextSize.Note, _brand.MutedInk);
            }

            Caption(presenter.Text("ui.tarjeta.gastos"));
            if (use.Expenses.Count == 0)
            {
                UiFactory.Label(_body, use.ExpensesNote, TextSize.Note, _brand.MutedInk);
            }
            else
            {
                foreach (CardExpenseView expense in use.Expenses)
                {
                    // Cada gasto es un botón que se marca o desmarca: marcado va oscuro.
                    string key = expense.Key;
                    bool onCard = expense.OnCard;
                    RectTransform row = Row(_body, expense.Label, 12);
                    Chip(row, expense.Label + "  " + expense.AmountLabel, onCard, () => presenter.SetCardExpense(key, !onCard));
                }

                UiFactory.Label(_body, presenter.Text("ui.tarjeta.gastos_nota"), TextSize.Note, _brand.MutedInk);
            }

            if (use.Movements.Count > 0)
            {
                Caption(presenter.Text("ui.tarjeta.compras"));
                foreach (MoneyLineView movement in use.Movements)
                {
                    Line(movement, _brand.Ink);
                }
            }

            Rule();
        }

        /// <summary>Pide la tarjeta y muestra lo que contesta el banco.</summary>
        private void RequestCard(string cardId)
        {
            LifePresenter presenter = _presenter!;
            ShowAnswer(presenter.Text("ui.tarjeta.titulo"), presenter.Bank(), presenter.RequestCard(cardId));
        }

        /// <summary>Pide el crédito y muestra lo que contesta el banco.</summary>
        private void TakeLoan(decimal amount, int term)
        {
            LifePresenter presenter = _presenter!;
            BankView? bank = presenter.Bank();
            ShowAnswer(presenter.Text("ui.credito.titulo"), bank, presenter.TakeLoan(amount, term));
        }

        /// <summary>La respuesta del banco, como una carta: quién contesta, sí o no, y el detalle.</summary>
        private void ShowAnswer(string title, BankView? bank, BankAnswerView answer)
        {
            LifePresenter presenter = _presenter!;
            Sounds.Play(answer.Opened ? Sound.Register : Sound.RedMark);
            if (answer.Opened)
            {
                Changed?.Invoke();
            }

            Begin(_title, _brand);
            Sheet();
            ToTop();
            UiFactory.Label(_body, title, TextSize.Title, _brand.Ink, FontStyles.Normal, Face.Title);
            RectTransform card = Pieces.AppCard(_body, _brand);
            if (bank != null)
            {
                UiFactory.Label(card, presenter.Text("ui.banco.respuesta", bank.BankName), TextSize.Body, _brand.MutedInk);
            }

            UiFactory.Label(card, answer.Title, TextSize.Title, answer.Opened ? _brand.Good : _brand.Bad, FontStyles.Bold);
            UiFactory.Label(card, answer.Message, TextSize.Body, _brand.Ink);
            UiFactory.MakeButton(_body, presenter.Text(answer.Opened ? "ui.banco.ver_cuenta" : "ui.boton.volver"), answer.Opened ? _brand.Accent : _brand.Card, answer.Opened ? _brand.AccentInk : _brand.Ink, () =>
            {
                Sounds.Play(Sound.PageTurn);
                if (answer.Opened)
                {
                    _loan = false;
                    _cards = false;
                    _statement = false;
                }

                Redraw();
            });
        }

        /// <summary>Un botón para elegir un monto o un plazo: el elegido va oscuro.</summary>
        private void Chip(Transform parent, string text, bool selected, System.Action select)
        {
            Button chip = UiFactory.MakeButton(parent, text, selected ? _brand.Accent : _brand.Card, selected ? _brand.AccentInk : _brand.Ink, () =>
            {
                Sounds.Play(Sound.PencilTap);
                select();
                Redraw();
            }, TextSize.Note, 0, 18);
            chip.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>
        /// La pestaña "Ahorro" (D6-3c, bocetos D6-3 elegidos por Isaias el 28-11-2026): lo que tienes
        /// ahorrado, tus metas con lo que llevan, abrir una nueva (eligiendo dónde guardarla, con los
        /// productos lado a lado), cuánto del sueldo se aparta apenas llega y la comparación de los
        /// productos. Al abrir una meta se ve la hoja para elegir dónde guardarla.
        /// </summary>
        private void DrawSavings(LifePresenter presenter, SavingsView savings)
        {
            SavingsGoalKindView? opening = _openingGoal == null ? null : savings.NewGoals.FirstOrDefault(g => g.Id == _openingGoal);
            if (opening != null)
            {
                DrawSavingsChooser(presenter, savings, opening);
                return;
            }

            UiFactory.Label(_body, presenter.Text("ui.ahorro.titulo"), TextSize.Subtitle, _brand.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, savings.TotalLabel, TextSize.Emphasis, _brand.Ink, FontStyles.Bold, Face.Mono);
            if (_savingsNote.Length > 0)
            {
                UiFactory.Label(_body, _savingsNote, TextSize.Note, _savingsNoteGood ? _brand.Good : _brand.Bad, FontStyles.Bold);
            }

            if (savings.Goals.Count > 0)
            {
                Rule();
                Caption(presenter.Text("ui.ahorro.metas"));
                foreach (SavingsGoalView goal in savings.Goals)
                {
                    DrawSavingsGoal(presenter, goal);
                }
            }

            if (savings.NewGoals.Count > 0)
            {
                Rule();
                Caption(presenter.Text("ui.ahorro.nueva"));
                UiFactory.Label(_body, presenter.Text("ui.ahorro.nueva_nota"), TextSize.Note, _brand.MutedInk);
                foreach (SavingsGoalKindView kind in savings.NewGoals)
                {
                    RectTransform card = UiFactory.Column(_body, "Meta nueva", 24, 4, _brand.Card);
                    RectTransform top = Row(card, "Nombre y monto", 12);
                    TextMeshProUGUI name = UiFactory.Label(top, kind.Name, TextSize.Body, _brand.Ink, FontStyles.Bold);
                    name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    if (kind.TargetLabel.Length > 0)
                    {
                        TextMeshProUGUI target = UiFactory.Label(top, kind.TargetLabel, TextSize.Body, _brand.Ink, FontStyles.Bold, Face.Mono);
                        target.textWrappingMode = TextWrappingModes.NoWrap;
                    }

                    if (kind.Note.Length > 0)
                    {
                        UiFactory.Label(card, kind.Note, TextSize.Note, _brand.MutedInk);
                    }

                    string id = kind.Id;
                    UiFactory.MakeButton(card, presenter.Text("ui.ahorro.empezar"), _brand.Screen, _brand.Ink, () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        _openingGoal = id;
                        _savingsNote = string.Empty;
                        Redraw();
                    }, TextSize.Note, 0, 18);
                }
            }

            // Apartar del sueldo apenas llega.
            Rule();
            Caption(presenter.Text("ui.ahorro.apartar"));
            RectTransform rates = Row(_body, "Apartar", 10);
            foreach (SavingsAsideView aside in savings.AsideOptions)
            {
                double rate = aside.Rate;
                Chip(rates, aside.Label, aside.Selected, () =>
                {
                    presenter.SetSavingsAside(rate);
                    _savingsNote = string.Empty;
                });
            }

            if (savings.AsideLabel.Length > 0)
            {
                UiFactory.Label(_body, savings.AsideLabel, TextSize.Note, _brand.Ink);
            }

            GainsAndLosses(_body, savings.AsideGains, savings.AsideLosses);

            // Los productos lado a lado, para comparar.
            Rule();
            Caption(presenter.Text("ui.ahorro.productos"));
            UiFactory.Label(_body, savings.ExampleLabel, TextSize.Note, _brand.MutedInk);
            foreach (SavingsProductView product in savings.Products)
            {
                SavingsProductCard(product, false);
            }
        }

        /// <summary>Una meta tuya: lo que lleva de cuánto, dónde está, y guardar, sacar o cerrarla.</summary>
        private void DrawSavingsGoal(LifePresenter presenter, SavingsGoalView goal)
        {
            RectTransform card = UiFactory.Column(_body, "Meta", 24, 6, _brand.Card);
            RectTransform top = Row(card, "Nombre y saldo", 12);
            TextMeshProUGUI name = UiFactory.Label(top, goal.Name, TextSize.Emphasis, _brand.Ink, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI balance = UiFactory.Label(top, goal.BalanceLabel, TextSize.Body, _brand.Ink, FontStyles.Bold, Face.Mono);
            balance.textWrappingMode = TextWrappingModes.NoWrap;
            if (goal.Percent >= 0)
            {
                RectTransform progress = Row(card, "Avance", 12);
                RectTransform back = UiFactory.Child(progress, "Barra");
                back.gameObject.AddComponent<Image>().color = _brand.Border;
                LayoutElement size = back.gameObject.AddComponent<LayoutElement>();
                size.flexibleWidth = 1;
                size.preferredHeight = 18;
                RectTransform fill = UiFactory.Child(back, "Relleno");
                fill.gameObject.AddComponent<Image>().color = goal.Percent >= 100 ? _brand.Good : _brand.Accent;
                UiFactory.Stretch(fill);
                UiFactory.SetBar(fill, goal.Percent);
                TextMeshProUGUI target = UiFactory.Label(progress, goal.TargetLabel, TextSize.Note, _brand.MutedInk, FontStyles.Normal, Face.Mono);
                target.textWrappingMode = TextWrappingModes.NoWrap;
            }

            UiFactory.Label(card, goal.Detail, TextSize.Note, _brand.MutedInk);
            if (goal.Status.Length > 0)
            {
                UiFactory.Label(card, goal.Status, TextSize.Note, _brand.Ink, FontStyles.Bold);
            }

            GainsAndLosses(card, goal.Gains, System.Array.Empty<string>());
            RectTransform? row = null;
            for (int i = 0; i < goal.Deposits.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = Row(card, "Guardar", 10);
                }

                SavingsAmountView deposit = goal.Deposits[i];
                int id = goal.Id;
                Button button = UiFactory.MakeButton(row!, deposit.Label, _brand.Accent, _brand.AccentInk, () =>
                {
                    Haptics.Light();
                    SavingsAnswer(presenter.SaveInGoal(id, deposit.Amount));
                }, TextSize.Note, 0, 14);
                button.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (goal.WithdrawLabel.Length > 0)
            {
                int id = goal.Id;
                UiFactory.MakeButton(card, goal.WithdrawLabel, _brand.Screen, _brand.Ink, () => SavingsAnswer(presenter.WithdrawFromGoal(id)), TextSize.Note, 0, 14);
            }

            if (goal.CanClose)
            {
                int id = goal.Id;
                UiFactory.MakeButton(card, presenter.Text("ui.ahorro.cerrar"), _brand.Screen, _brand.MutedInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    presenter.CloseSavingsGoal(id);
                    _savingsNote = string.Empty;
                    Redraw();
                }, TextSize.Note, 0, 14);
            }
        }

        /// <summary>
        /// La hoja para abrir una meta: los productos lado a lado, el que conviene con borde amarillo,
        /// y en cada uno el botón para guardar ahí (en el depósito, uno por plazo).
        /// </summary>
        private void DrawSavingsChooser(LifePresenter presenter, SavingsView savings, SavingsGoalKindView kind)
        {
            UiFactory.Label(_body, kind.Name, TextSize.Subtitle, _brand.Ink, FontStyles.Normal, Face.Title);
            if (kind.Note.Length > 0)
            {
                UiFactory.Label(_body, kind.Note, TextSize.Note, _brand.MutedInk);
            }

            Caption(presenter.Text("ui.ahorro.elegir_donde"));
            UiFactory.Label(_body, savings.ExampleLabel, TextSize.Note, _brand.MutedInk);
            foreach (SavingsProductView product in savings.Products)
            {
                RectTransform inner = SavingsProductCard(product, product.Id == kind.ProductId);
                string goalId = kind.Id;
                string productId = product.Id;
                if (product.TermsDays.Count == 0)
                {
                    UiFactory.MakeButton(inner, presenter.Text("ui.ahorro.guardar_aqui"), _brand.Accent, _brand.AccentInk, () => OpenGoal(presenter, goalId, productId, 0), TextSize.Body, 0, 18);
                    continue;
                }

                RectTransform terms = Row(inner, "Plazos", 10);
                foreach (int days in product.TermsDays)
                {
                    int term = days;
                    Button button = UiFactory.MakeButton(terms, presenter.TermLabel(term), _brand.Accent, _brand.AccentInk, () => OpenGoal(presenter, goalId, productId, term), TextSize.Note, 0, 14);
                    button.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
                }
            }

            UiFactory.MakeButton(_body, presenter.Text("ui.boton.volver"), _brand.Card, _brand.Ink, () =>
            {
                Sounds.Play(Sound.PageTurn);
                _openingGoal = null;
                Redraw();
            });
        }

        /// <summary>Un producto de ahorro en su papel (con borde amarillo si es el que conviene): nombre, cuánto tendrías en un año, cuándo se saca y lo que ganas y pierdes.</summary>
        private RectTransform SavingsProductCard(SavingsProductView product, bool suggested)
        {
            RectTransform card = UiFactory.Column(_body, "Producto", 20, 6, suggested ? _brand.Accent : _brand.Border);
            RectTransform inner = UiFactory.Column(card, "Dentro", 20, 6, _brand.Card);
            RectTransform top = Row(inner, "Nombre y año", 12);
            TextMeshProUGUI name = UiFactory.Label(top, product.Name, TextSize.Emphasis, _brand.Ink, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI year = UiFactory.Label(top, product.YearLabel, TextSize.Body, _brand.Ink, FontStyles.Bold, Face.Mono);
            year.textWrappingMode = TextWrappingModes.NoWrap;
            if (product.Note.Length > 0)
            {
                UiFactory.Label(inner, product.Note.ToUpperInvariant(), TextSize.Note, _brand.MutedInk, FontStyles.Bold, Face.Mono);
            }

            GainsAndLosses(inner, product.Gains, product.Losses);
            return inner;
        }

        /// <summary>Abre la meta en ese producto y vuelve a tus metas con lo que pasó.</summary>
        private void OpenGoal(LifePresenter presenter, string goalId, string productId, int days)
        {
            _openingGoal = null;
            SavingsAnswer(presenter.OpenSavingsGoal(goalId, productId, days));
        }

        /// <summary>Lo que contestó el banco, como una línea arriba de tus metas (verde si se hizo).</summary>
        private void SavingsAnswer(BankAnswerView answer)
        {
            Sounds.Play(answer.Opened ? Sound.Register : Sound.RedMark);
            _savingsNote = answer.Message.Length > 0 ? answer.Title + ". " + answer.Message : answer.Title;
            _savingsNoteGood = answer.Opened;
            if (answer.Opened)
            {
                Changed?.Invoke();
            }

            Redraw();
        }

        /// <summary>Lo que ganas (en verde, con +) y lo que pierdes (en rojo, con −).</summary>
        private void GainsAndLosses(Transform parent, IReadOnlyList<string> gains, IReadOnlyList<string> losses)
        {
            foreach (string gain in gains)
            {
                UiFactory.Label(parent, "+ " + gain, TextSize.Note, _brand.Good);
            }

            foreach (string loss in losses)
            {
                UiFactory.Label(parent, "− " + loss, TextSize.Note, _brand.Bad);
            }
        }

        /// <summary>
        /// La cartola (opción 3A, 26-12-2026): el mes entre dos flechas, lo que entró y lo que salió en dos
        /// cajas, y en qué se fue la plata, por grupos: el más caro abierto con sus movimientos y el botón
        /// para cambiar esos gastos. Al final, lo que te entró.
        /// </summary>
        private void DrawStatement(LifePresenter presenter, BankView bank)
        {
            if (bank.Months.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.banco.sin_cartola"), TextSize.Body, _brand.Ink);
                return;
            }

            _month = Mathf.Clamp(_month, 0, bank.Months.Count - 1);
            BankMonthView month = bank.Months[_month];
            Pieces.BankMonthHead(_body, _brand, month.Title, _month < bank.Months.Count - 1, _month > 0, () => TurnMonth(1), () => TurnMonth(-1));
            Pieces.InAndOut(_body, _brand, (presenter.Text("ui.banco.entro"), month.InLabel.Length > 0 ? month.InLabel : presenter.Text("ui.banco.nada"), month.InShare),
                (presenter.Text("ui.banco.salio"), month.OutLabel.Length > 0 ? month.OutLabel : presenter.Text("ui.banco.nada"), month.OutShare), string.Empty, string.Empty, true);

            if (month.Groups.Count > 0)
            {
                Pieces.AppKicker(_body, _brand, presenter.Text("ui.banco.cada_cien_titulo"));
                string open = _openGroup ?? month.Groups[0].Id;
                foreach (BankMonthGroupView group in month.Groups)
                {
                    string id = group.Id;
                    bool isOpen = open == id;
                    Pieces.BankGroup(_body, _brand, group, isOpen, () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        _openGroup = isOpen ? string.Empty : id;
                        Redraw(keepScroll: true);
                    }, () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        OpenBudget?.Invoke(presenter);
                    });
                }
            }

            RectTransform income = Pieces.AppCard(_body, _brand);
            Pieces.AppKicker(income, _brand, presenter.Text("ui.banco.entra"));
            if (month.InLabel.Length == 0)
            {
                UiFactory.Label(income, presenter.Text("ui.banco.sin_ingresos"), TextSize.Body, _brand.Ink);
            }

            foreach (MoneyLineView line in month.Lines.Where(l => l.IsIncome))
            {
                Pieces.BankMovement(income, _brand, line, false);
            }

            Pieces.AppButton(income, _brand, presenter.Text("ui.banco.ver_ano"), false, () =>
            {
                OpenDoor(BankDoorView.Movements);
                _year = true;
                Redraw();
            });
        }

        /// <summary>Pasa al mes de antes (1) o al que sigue (-1).</summary>
        private void TurnMonth(int step)
        {
            Sounds.Play(Sound.PageTurn);
            _month += step;
            _openGroup = null;
            Redraw();
        }

        /// <summary>
        /// Sin cuenta: los bancos de tu país de a uno, cada uno con sus colores, lo que cobra, lo que presta
        /// y lo que pide (con si ya lo tienes). Los otros asoman a los lados y al tocarlos pasan al centro.
        /// </summary>
        private void DrawOffers(LifePresenter presenter)
        {
            IReadOnlyList<BankOfferView> offers = presenter.BankOffers();
            UiFactory.Label(_body, presenter.Text("ui.banco.elegir"), TextSize.ScreenTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, presenter.Text("ui.banco.elegir_nota", offers.Count, offers.Count(o => o.CanOpen)), TextSize.Body, Theme.MutedInk);
            if (offers.Count == 0)
            {
                return;
            }

            _offer = Mathf.Clamp(_offer, 0, offers.Count - 1);
            BankOfferView offer = offers[_offer];
            AppBrand brand = Theme.Bank(offer.BankId);
            RectTransform deck = UiFactory.Child(_body, "Bancos");
            HorizontalLayoutGroup layout = deck.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            int before = (_offer + offers.Count - 1) % offers.Count;
            int after = (_offer + 1) % offers.Count;
            if (offers.Count > 1)
            {
                Pieces.BankPeek(deck, Theme.Bank(offers[before].BankId), () => PickOffer(before));
            }

            RectTransform card = Pieces.AppCard(deck, brand, 32, 20);
            card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform top = Row(card, "Quién", 24);
            Badge(top, offer.BankId, offer.Kind, offer.Initials, 130);
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(names, offer.Name, TextSize.Title, brand.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(names, offer.KindLabel, TextSize.Note, brand.MutedInk);
            UiFactory.Label(card, offer.AccountLabel, TextSize.Body, brand.Ink, FontStyles.Italic);
            Pieces.BankFacts(card, brand, new[]
            {
                (presenter.Text("ui.banco.cobra"), offer.FeeLabel, offer.IsFree),
                (presenter.Text("ui.banco.presta"), offer.LendsLabel.Length > 0 ? offer.LendsLabel : presenter.Text("ui.banco.no_presta"), false),
            });
            Pieces.AppKicker(card, brand, presenter.Text("ui.banco.pide.titulo"));
            foreach (BankRequirementView need in offer.Requirements)
            {
                Pieces.BankNeed(card, brand, need.Text, need.Met, presenter.Text(need.Met ? "ui.banco.pide.si" : "ui.banco.pide.no"));
            }

            foreach (string line in offer.Lines)
            {
                UiFactory.Label(card, "· " + line, TextSize.Body, brand.Ink);
            }

            if (offer.CardsLabel.Length > 0)
            {
                UiFactory.Label(card, "· " + presenter.Text("ui.banco.da_tarjetas", offer.CardsLabel), TextSize.Body, brand.Ink);
            }

            if (offer.CanOpen)
            {
                Pieces.AppButton(card, brand, presenter.Text("ui.banco.abrir_aqui"), true, () => Open(offer));
            }
            else
            {
                UiFactory.Label(card, "▲ " + offer.Reason, TextSize.Body, brand.Bad, FontStyles.Bold);
            }

            if (offers.Count > 1)
            {
                Pieces.BankPeek(deck, Theme.Bank(offers[after].BankId), () => PickOffer(after));
            }

            TextMeshProUGUI count = UiFactory.Label(_body, (_offer + 1) + " / " + offers.Count, TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            count.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Pone otro banco al centro.</summary>
        private void PickOffer(int index)
        {
            Sounds.Play(Sound.PencilTap);
            _offer = index;
            Redraw();
        }

        /// <summary>Pide la cuenta y muestra lo que contesta el banco, ya con sus colores.</summary>
        private void Open(BankOfferView offer)
        {
            LifePresenter presenter = _presenter!;
            BankAnswerView answer = presenter.OpenAccount(offer.BankId);
            _brand = Theme.Bank(offer.BankId);
            ShowAnswer(presenter.Text("ui.banco.abrir_titulo"), presenter.Bank(), answer);
        }

        /// <summary>
        /// El logo del banco (<see cref="AppLogos"/>, elegido por Isaias el 07-12-2026); si un banco todavía
        /// no tiene, un cuadrado redondeado del color de su tipo con sus iniciales.
        /// </summary>
        private static void Badge(Transform parent, string bankId, string kind, string initials, int size)
        {
            if (AppLogos.Has(bankId))
            {
                Pieces.AppLogo(parent, bankId, size);
                return;
            }

            RectTransform badge = UiFactory.Child(parent, "Logo");
            UiFactory.RoundedImage(badge.gameObject, Theme.BankKind(kind));
            LayoutElement layout = badge.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;
            TextMeshProUGUI text = UiFactory.Label(badge, initials, size * 2 / 5, Color.white, FontStyles.Bold);
            text.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(text.rectTransform);
        }

        /// <summary>Un movimiento: el nombre a la izquierda, el monto a la derecha y, debajo, la nota chica (la fecha).</summary>
        private void Line(MoneyLineView line, Color amountColor, bool bold = false)
        {
            RectTransform block = UiFactory.Column(_body, "Movimiento", 0, 2);
            RectTransform row = Row(block, "Fila", 16);
            TextMeshProUGUI name = UiFactory.Label(row, line.Label, TextSize.Body, _brand.Ink, bold ? FontStyles.Bold : FontStyles.Normal);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI amount = UiFactory.Label(row, line.AmountLabel, TextSize.Body, amountColor, FontStyles.Bold, Face.Mono);
            amount.alignment = TextAlignmentOptions.TopRight;
            // El monto nunca se corta en dos líneas: el nombre es el que se acomoda.
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement amountSize = amount.gameObject.AddComponent<LayoutElement>();
            amountSize.minWidth = amount.GetPreferredValues(line.AmountLabel).x;
            if (line.Note.Length > 0)
            {
                UiFactory.Label(block, line.Note, TextSize.Note, _brand.MutedInk, FontStyles.Italic);
            }
        }

        private void Caption(string text) =>
            UiFactory.Label(_body, text.ToUpperInvariant(), TextSize.Note, _brand.MutedInk, FontStyles.Bold, Face.Mono);

        /// <summary>Una raya fina entre una parte y otra.</summary>
        private void Rule()
        {
            RectTransform rule = UiFactory.Child(_body, "Raya");
            rule.gameObject.AddComponent<Image>().color = _brand.Card;
            LayoutElement size = rule.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 3;
        }

        /// <summary>Una fila horizontal que reparte a sus hijos de izquierda a derecha.</summary>
        private static RectTransform Row(Transform parent, string name, int spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }
    }
}
