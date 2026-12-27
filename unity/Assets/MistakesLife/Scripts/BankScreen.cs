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
    /// Tu banco (D6-1c; con vida desde D15-3h3, bocetos aprobados por Isaias el 03-12-2026): se abre
    /// desde Tu dinero, a pantalla completa. Sin cuenta, muestra los bancos de tu país en tarjetas de
    /// papel para elegir dónde abrirla, y el banco contesta al tiro. Con cuenta, arriba va la tarjeta
    /// de tu banco (tu nombre, el nivel de tu tarjeta de crédito y el saldo; bloqueada si caes en
    /// mora) y debajo las puertas, cada una con un dato de hoy: lo que entra y sale, la cartola, tu
    /// puntaje (un dial con sus tramos), créditos y tarjetas, y tu ahorro. Detrás de cada puerta, su
    /// hoja. Solo dibuja lo que da el núcleo (LifePresenter.Bank(), CreditScore(), BankOffers(),
    /// Income() y Money()): nada se inventa aquí.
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
        private bool _details;
        private string? _chosenBank;

        public BankScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Abre la página para vender tu casa ("Venderla antes", en Tu cuota).</summary>
        public System.Action<LifePresenter>? OpenSellHome { get; set; }

        /// <summary>Se llama cuando abriste tu cuenta, para que la cabecera deje de mostrar efectivo.</summary>
        public System.Action? Changed { get; set; }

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
            _details = false;
            _chosenBank = null;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Redraw();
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
            _details = false;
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
            _loan = id == BankDoorView.Credit;
            _savings = id == BankDoorView.Savings;
            _dividend = id == BankDoorView.Dividend;
            Redraw();
        }

        /// <summary>Abre tu reclamo por fraude.</summary>
        private void OpenClaim()
        {
            Sounds.Play(Sound.PageTurn);
            Home();
            _claim = true;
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
            AppBrand brand = Theme.OwnHome;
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
            UiFactory.Label(_body, claim.Law, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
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
                UiFactory.Label(_body, claim.Next, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            }

            UiFactory.Label(_body, presenter.Text("ui.noche.reclamo.lo_que_usa"), TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            Pieces.AbilityChips(_body, claim.Cares.Select(c => (c.Text, c.Done ? 0 : 1)).ToList(), true);
        }

        /// <summary>Una hoja de papel nueva en la pantalla: ahí dibujan las puertas que son papeles del banco.</summary>
        private void Sheet()
        {
            _body = UiFactory.Column(_scroll, "Papel del banco", 40, 16, Theme.Paper);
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

        /// <summary>Borra la pantalla y pone la franja de arriba con ese título.</summary>
        private void Begin(string title)
        {
            _title = title;
            UiFactory.Clear(_top);
            UiFactory.Clear(_scroll);
            _body = _scroll;
            Pieces.TopBar(_top, title, Back);
        }

        private void Redraw()
        {
            LifePresenter presenter = _presenter!;
            BankView? bank = presenter.Bank();
            if (bank == null)
            {
                Begin(presenter.Text("ui.banco.inicio"));
                Sheet();
                DrawOffers(presenter);
                ToTop();
                return;
            }

            CreditScoreView? score = presenter.CreditScore();
            LoanView? loan = presenter.Loan();
            CardsView? cards = presenter.Cards();
            SavingsView? savings = presenter.Savings();
            FraudClaimView? claim = presenter.FraudClaim();
            if (_dividend)
            {
                Begin(presenter.Text("ui.banco.puerta.dividendo"));
                Sheet();
                BankTitle(bank.BankId, bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
                DrawDividend(presenter);
            }
            else if (_claim && claim != null)
            {
                Begin(presenter.Text("ui.noche.reclamo.titulo"));
                Sheet();
                BankTitle(bank.BankId, bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
                DrawClaim(presenter, claim);
            }
            else if (_savings && savings != null)
            {
                Begin(presenter.Text("ui.banco.ahorro"));
                Sheet();
                BankTitle(bank.BankId, bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
                DrawSavings(presenter, savings);
            }
            else if (_loan && (loan != null || cards != null))
            {
                // Arriba se elige entre el crédito de consumo y la tarjeta de crédito.
                Begin(presenter.Text("ui.banco.puerta.credito"));
                Sheet();
                BankTitle(bank.BankId, bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
                bool showCards = cards != null && (_cards || loan == null);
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
                Begin(presenter.Text("ui.puntaje.titulo"));
                DrawScore(presenter, score);
            }
            else if (_statement)
            {
                Begin(presenter.Text("ui.banco.cartola"));
                Sheet();
                DrawStatement(presenter, bank);
            }
            else if (_movements)
            {
                Begin(presenter.Text("ui.banco.puerta.movimientos"));
                Sheet();
                DrawMovements(presenter, bank);
            }
            else
            {
                Home();
                Begin(presenter.Text("ui.banco.inicio"));
                DrawHome(presenter, bank);
            }

            ToTop();
        }

        /// <summary>
        /// La entrada del banco (D15-3h3): la tarjeta de tu banco, las puertas con su dato, la línea
        /// de crédito si tu cuenta la trae, lo que llevas en el Seguro de Cesantía y desde cuándo
        /// tienes la cuenta.
        /// </summary>
        private void DrawHome(LifePresenter presenter, BankView bank)
        {
            RectTransform card = Pieces.BankCard(_scroll, bank.CardTier, bank.Kind, bank.BankName, bank.AccountLabel,
                bank.CardName.Length > 0 ? bank.CardName : presenter.Text("ui.banco.tarjeta.debito"),
                presenter.Text("ui.banco.saldo"), bank.BalanceLabel,
                presenter.Text("ui.banco.tarjeta.titular"), bank.HolderName,
                bank.CardBlocked ? presenter.Text("ui.banco.tarjeta.bloqueada") : null);
            Moves.FadeIn(card.gameObject);

            RectTransform doors = UiFactory.Column(_scroll, "Puertas", 0, 0);
            foreach (BankDoorView door in bank.Doors)
            {
                string id = door.Id;
                Pieces.Door(doors, door.Title, door.Fact, door.Bad, () => OpenDoor(id));
            }

            // D8-E2c: si te vaciaron la cuenta y reclamaste, tu reclamo tiene su puerta.
            if (presenter.FraudClaim() is FraudClaimView claim)
            {
                string fact = claim.Rest != null ? claim.RestStamp : claim.RefundedStamp;
                bool bad = claim.Rest != null ? !claim.RestGood : claim.Unclaimed;
                Pieces.Door(doors, presenter.Text("ui.noche.reclamo.titulo"), fact, bad, OpenClaim);
            }

            // La línea de crédito (D6-2d): la trae la cuenta corriente y se usa sola si no te alcanza.
            CreditLineView? creditLine = presenter.CreditLine();
            if (creditLine != null)
            {
                var notes = new List<string>();
                foreach (string note in new[] { creditLine.HasLine ? string.Empty : creditLine.LimitLabel, creditLine.UsedLabel, creditLine.AvailableLabel, creditLine.LateLabel, creditLine.Note })
                {
                    if (note.Length > 0)
                    {
                        notes.Add(note);
                    }
                }

                Pieces.Row(doors, presenter.Text("ui.linea.titulo"), creditLine.HasLine ? creditLine.LimitLabel : null, string.Join("\n", notes),
                    creditLine.LateLabel.Length > 0 ? RowTone.Bad : RowTone.Normal);
            }

            // El Seguro de Cesantía, con lo que llevas ahorrado.
            if (bank.UnemploymentFundLabel.Length > 0)
            {
                Pieces.Row(doors, presenter.Text("ui.dinero.seguro_cesantia"), bank.UnemploymentFundLabel, presenter.Text("ui.banco.seguro_nota"));
            }

            Pieces.Rule(doors);
            UiFactory.Label(_scroll, bank.OpenedLabel, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
        }

        /// <summary>La puerta "Lo que entra y sale": lo que te entra en el mes o el año y lo que sale, con su detalle.</summary>
        private void DrawMovements(LifePresenter presenter, BankView bank)
        {
            BankTitle(bank.BankId, bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);

            // Lo que te entra: en el mes (lo que de verdad llegó el último mes) o en el año (la cartola).
            RectTransform head = Row(_body, "Lo que te entra", 12);
            TextMeshProUGUI title = UiFactory.Label(head, presenter.Text("ui.banco.entra").ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Toggle(head, presenter.Text("ui.banco.mes"), !_year, () => _year = false);
            Toggle(head, presenter.Text("ui.banco.ano"), _year, () => _year = true);

            IReadOnlyList<MoneyLineView> income;
            string total;
            if (_year)
            {
                income = bank.YearIncome;
                total = bank.YearIncomeLabel;
            }
            else
            {
                IncomeView month = presenter.Income();
                income = month.Lines;
                total = month.TotalLabel;
            }

            if (income.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text(_year ? "ui.banco.sin_ingresos_ano" : "ui.banco.sin_ingresos"), TextSize.Body, Theme.PaperInk);
            }

            foreach (MoneyLineView line in income)
            {
                Line(line, Theme.GoodPaperInk);
            }

            if (total.Length > 0)
            {
                Line(new MoneyLineView(string.Empty, presenter.Text("ui.banco.total"), total, true, string.Empty), Theme.GoodPaperInk, bold: true);
            }

            Rule();

            // Lo que sale: el total del último mes en una línea que se abre.
            MoneyView money = presenter.Money();
            Caption(presenter.Text("ui.banco.sale"));
            if (money.SpentLabel.Length == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.banco.nada_sale"), TextSize.Body, Theme.PaperInk);
            }
            else
            {
                UiFactory.Label(_body, money.SpentLabel, TextSize.BigTitle, Theme.KeyInk, FontStyles.Bold, Face.Mono);
                UiFactory.MakeButton(_body, presenter.Text(_details ? "ui.banco.ocultar_detalle" : "ui.banco.ver_detalle"), Theme.PaperOption, Theme.PaperInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _details = !_details;
                    Redraw();
                }, TextSize.Note, 0, 20);
                if (_details)
                {
                    foreach (MoneyLineView line in money.Lines.Where(l => !l.IsIncome))
                    {
                        Line(line, Theme.KeyInk);
                    }
                }
            }
        }

        /// <summary>
        /// La puerta "Tu puntaje" (D15-3h3): el dial con los tramos del país y la aguja en tu número,
        /// cuánto cambió en el año, el aviso si estás en el registro de morosos y lo que lo mueve.
        /// </summary>
        private void DrawScore(LifePresenter presenter, CreditScoreView score)
        {
            DialGraph dial = Pieces.Dial(_scroll, score.Score, score.Max, score.BandStarts, score.BandPhrases, score.Band, presenter.Text("ui.puntaje.estas_aqui"));
            Moves.Run(dial.gameObject, 0.9f, t => dial.Shown = t, 0.15f);
            TextMeshProUGUI year = UiFactory.Label(_scroll, score.YearLabel, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            year.alignment = TextAlignmentOptions.Center;

            if (score.RegistryMessage.Length > 0)
            {
                UiFactory.Label(_scroll, score.RegistryMessage, TextSize.Body, Theme.Bad, FontStyles.Bold);
            }

            Pieces.Section(_scroll, presenter.Text("ui.puntaje.lo_mueve"));
            RectTransform factors = UiFactory.Column(_scroll, "Lo que lo mueve", 0, 0);
            foreach (CreditFactorView factor in score.Factors)
            {
                RowTone tone = factor.Trend == CreditFactorView.Down ? RowTone.Bad
                    : factor.Trend == CreditFactorView.Even ? RowTone.Normal
                    : RowTone.Good;
                Pieces.Row(factors, factor.Title, presenter.Text("ui.puntaje.tendencia." + factor.Trend), factor.Detail, tone);
            }

            Pieces.Rule(factors);
        }

        /// <summary>
        /// La pestaña "Crédito" (D6-2b): eliges cuánto y en cuántas cuotas, y al tiro ves la cuota,
        /// cuántos días de tu sueldo son, lo que pagas en total y si el banco te lo presta. Si no,
        /// el motivo y lo más que sí te presta.
        /// </summary>
        private void DrawLoan(LifePresenter presenter, LoanView loan)
        {
            UiFactory.Label(_body, presenter.Text("ui.credito.titulo"), TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, loan.RateLabel, TextSize.Note, Theme.PaperMutedInk);
            if (loan.CurrentLabel.Length > 0)
            {
                RectTransform current = UiFactory.Column(_body, "Tu crédito", 24, 4, Theme.PaperOption);
                UiFactory.Label(current, loan.CurrentLabel, TextSize.Note, Theme.PaperInk);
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
            RectTransform sheet = UiFactory.Column(_body, "Simulación", 28, 6, Theme.PaperOption);
            UiFactory.Label(sheet, presenter.Text("ui.credito.tu_cuota").ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, quote.InstallmentLabel, TextSize.ScreenTitle, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, quote.TermLabel, TextSize.Note, Theme.PaperInk);
            if (quote.DaysLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.DaysLabel, TextSize.Note, Theme.KeyInk, FontStyles.Bold);
            }

            RectTransform total = Row(sheet, "Total", 12);
            TextMeshProUGUI totalTitle = UiFactory.Label(total, presenter.Text("ui.credito.total"), TextSize.Body, Theme.PaperInk);
            totalTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI totalAmount = UiFactory.Label(total, quote.TotalLabel, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            totalAmount.textWrappingMode = TextWrappingModes.NoWrap;
            if (quote.TaxLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.TaxLabel, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            if (quote.PreviousLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.PreviousLabel, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            if (quote.Approved)
            {
                decimal amount = _loanAmount;
                int term = _loanTerm;
                UiFactory.MakeButton(_body, presenter.Text("ui.credito.pedir"), Theme.Accent, Theme.AccentText, () => TakeLoan(amount, term));
                return;
            }

            UiFactory.Label(_body, quote.Reason, TextSize.Body, Theme.KeyInk, FontStyles.Bold);
            if (quote.Offer > 0)
            {
                decimal offer = quote.Offer;
                UiFactory.Label(_body, presenter.Text("ui.credito.oferta_nota"), TextSize.Note, Theme.PaperMutedInk);
                UiFactory.MakeButton(_body, quote.OfferLabel, Theme.PaperOption, Theme.PaperInk, () =>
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
            UiFactory.Label(_body, presenter.Text("ui.tarjeta.titulo"), TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            RectTransform current = UiFactory.Column(_body, "Tu tarjeta", 24, 4, Theme.PaperOption);
            UiFactory.Label(current, cards.CurrentLabel, TextSize.Note, Theme.PaperInk);
            if (cards.Use != null)
            {
                DrawCardUse(presenter, cards.Use);
            }

            UiFactory.Label(_body, presenter.Text("ui.tarjeta.nota"), TextSize.Note, Theme.PaperMutedInk);
            foreach (CardOfferView card in cards.Cards)
            {
                RectTransform sheet = UiFactory.Column(_body, card.Name, 28, 6, card.IsYours ? Theme.Paper : Theme.PaperOption);
                RectTransform top = Row(sheet, "Nombre y cupo", 12);
                TextMeshProUGUI name = UiFactory.Label(top, card.Name, TextSize.Subtitle, Theme.PaperInk, FontStyles.Bold, Face.Title);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI limit = UiFactory.Label(top, card.LimitLabel, TextSize.Note, Theme.PaperInk, FontStyles.Bold, Face.Mono);
                limit.textWrappingMode = TextWrappingModes.NoWrap;
                UiFactory.Label(sheet, card.RequirementLabel, TextSize.Note, Theme.PaperMutedInk);
                if (card.IsYours)
                {
                    UiFactory.Label(sheet, card.RequestLabel, TextSize.Note, Theme.GoodPaperInk, FontStyles.Bold);
                }
                else if (card.Approved)
                {
                    string id = card.Id;
                    UiFactory.MakeButton(sheet, card.RequestLabel, Theme.Accent, Theme.AccentText, () => RequestCard(id));
                }
                else
                {
                    UiFactory.Label(sheet, card.Reason, TextSize.Note, Theme.KeyInk, FontStyles.Bold);
                }
            }
        }

        /// <summary>
        /// Tu tarjeta en uso: el cupo que te queda, lo del mes, lo que debes y el último estado de
        /// cuenta; si pagas el total o el mínimo; qué gastos del mes le cargas y lo último que cargaste.
        /// </summary>
        private void DrawCardUse(LifePresenter presenter, CardUseView use)
        {
            RectTransform sheet = UiFactory.Column(_body, "Tu tarjeta en uso", 28, 6, Theme.PaperOption);
            UiFactory.Label(sheet, use.AvailableLabel, TextSize.Subtitle, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, use.UnbilledLabel, TextSize.Note, Theme.PaperInk);
            if (use.DebtLabel.Length > 0)
            {
                UiFactory.Label(sheet, use.DebtLabel, TextSize.Note, Theme.KeyInk, FontStyles.Bold);
            }

            if (use.StatementLabel.Length > 0)
            {
                UiFactory.Label(sheet, use.StatementLabel, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            Caption(presenter.Text("ui.tarjeta.como_pagas"));
            RectTransform pay = Row(_body, "Total o mínimo", 12);
            Chip(pay, use.FullLabel, use.PaysFull, () => presenter.SetCardPaysFull(true));
            Chip(pay, use.MinimumLabel, !use.PaysFull, () => presenter.SetCardPaysFull(false));
            if (use.MinimumNote.Length > 0)
            {
                UiFactory.Label(_body, use.MinimumNote, TextSize.Note, Theme.PaperMutedInk);
            }

            Caption(presenter.Text("ui.tarjeta.gastos"));
            if (use.Expenses.Count == 0)
            {
                UiFactory.Label(_body, use.ExpensesNote, TextSize.Note, Theme.PaperMutedInk);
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

                UiFactory.Label(_body, presenter.Text("ui.tarjeta.gastos_nota"), TextSize.Note, Theme.PaperMutedInk);
            }

            if (use.Movements.Count > 0)
            {
                Caption(presenter.Text("ui.tarjeta.compras"));
                foreach (MoneyLineView movement in use.Movements)
                {
                    Line(movement, Theme.PaperInk);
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

            Begin(_title);
            Sheet();
            ToTop();
            UiFactory.Label(_body, title, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            RectTransform card = UiFactory.Column(_body, "Respuesta del banco", 32, 14, Theme.PaperOption);
            if (bank != null)
            {
                RectTransform top = Row(card, "Quién", 20);
                Badge(top, bank.BankId, bank.Kind, bank.Initials, 72);
                TextMeshProUGUI from = UiFactory.Label(top, presenter.Text("ui.banco.respuesta", bank.BankName), TextSize.Body, Theme.PaperMutedInk);
                from.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            UiFactory.Label(card, answer.Title, TextSize.Title, answer.Opened ? Theme.GoodPaperInk : Theme.KeyInk, FontStyles.Bold);
            UiFactory.Label(card, answer.Message, TextSize.Body, Theme.PaperInk);
            UiFactory.MakeButton(_body, presenter.Text(answer.Opened ? "ui.banco.ver_cuenta" : "ui.boton.volver"), answer.Opened ? Theme.Accent : Theme.PaperOption, answer.Opened ? Theme.AccentText : Theme.PaperInk, () =>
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
            Button chip = UiFactory.MakeButton(parent, text, selected ? Theme.ChipOn : Theme.PaperOption, selected ? Theme.ChipOnInk : Theme.PaperInk, () =>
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

            UiFactory.Label(_body, presenter.Text("ui.ahorro.titulo"), TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, savings.TotalLabel, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            if (_savingsNote.Length > 0)
            {
                UiFactory.Label(_body, _savingsNote, TextSize.Note, _savingsNoteGood ? Theme.GoodPaperInk : Theme.KeyInk, FontStyles.Bold);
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
                UiFactory.Label(_body, presenter.Text("ui.ahorro.nueva_nota"), TextSize.Note, Theme.PaperMutedInk);
                foreach (SavingsGoalKindView kind in savings.NewGoals)
                {
                    RectTransform card = UiFactory.Column(_body, "Meta nueva", 24, 4, Theme.PaperOption);
                    RectTransform top = Row(card, "Nombre y monto", 12);
                    TextMeshProUGUI name = UiFactory.Label(top, kind.Name, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
                    name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    if (kind.TargetLabel.Length > 0)
                    {
                        TextMeshProUGUI target = UiFactory.Label(top, kind.TargetLabel, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
                        target.textWrappingMode = TextWrappingModes.NoWrap;
                    }

                    if (kind.Note.Length > 0)
                    {
                        UiFactory.Label(card, kind.Note, TextSize.Note, Theme.PaperMutedInk);
                    }

                    string id = kind.Id;
                    UiFactory.MakeButton(card, presenter.Text("ui.ahorro.empezar"), Theme.Paper, Theme.PaperInk, () =>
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
                UiFactory.Label(_body, savings.AsideLabel, TextSize.Note, Theme.PaperInk);
            }

            GainsAndLosses(_body, savings.AsideGains, savings.AsideLosses);

            // Los productos lado a lado, para comparar.
            Rule();
            Caption(presenter.Text("ui.ahorro.productos"));
            UiFactory.Label(_body, savings.ExampleLabel, TextSize.Note, Theme.PaperMutedInk);
            foreach (SavingsProductView product in savings.Products)
            {
                SavingsProductCard(product, false);
            }
        }

        /// <summary>Una meta tuya: lo que lleva de cuánto, dónde está, y guardar, sacar o cerrarla.</summary>
        private void DrawSavingsGoal(LifePresenter presenter, SavingsGoalView goal)
        {
            RectTransform card = UiFactory.Column(_body, "Meta", 24, 6, Theme.PaperOption);
            RectTransform top = Row(card, "Nombre y saldo", 12);
            TextMeshProUGUI name = UiFactory.Label(top, goal.Name, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI balance = UiFactory.Label(top, goal.BalanceLabel, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            balance.textWrappingMode = TextWrappingModes.NoWrap;
            if (goal.Percent >= 0)
            {
                RectTransform progress = Row(card, "Avance", 12);
                RectTransform back = UiFactory.Child(progress, "Barra");
                back.gameObject.AddComponent<Image>().color = Theme.PaperBarBack;
                LayoutElement size = back.gameObject.AddComponent<LayoutElement>();
                size.flexibleWidth = 1;
                size.preferredHeight = 18;
                RectTransform fill = UiFactory.Child(back, "Relleno");
                fill.gameObject.AddComponent<Image>().color = goal.Percent >= 100 ? Theme.GoodPaperInk : Theme.Accent;
                UiFactory.Stretch(fill);
                UiFactory.SetBar(fill, goal.Percent);
                TextMeshProUGUI target = UiFactory.Label(progress, goal.TargetLabel, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
                target.textWrappingMode = TextWrappingModes.NoWrap;
            }

            UiFactory.Label(card, goal.Detail, TextSize.Note, Theme.PaperMutedInk);
            if (goal.Status.Length > 0)
            {
                UiFactory.Label(card, goal.Status, TextSize.Note, Theme.PaperInk, FontStyles.Bold);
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
                Button button = UiFactory.MakeButton(row!, deposit.Label, Theme.Accent, Theme.AccentText, () =>
                {
                    Haptics.Light();
                    SavingsAnswer(presenter.SaveInGoal(id, deposit.Amount));
                }, TextSize.Note, 0, 14);
                button.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (goal.WithdrawLabel.Length > 0)
            {
                int id = goal.Id;
                UiFactory.MakeButton(card, goal.WithdrawLabel, Theme.Paper, Theme.PaperInk, () => SavingsAnswer(presenter.WithdrawFromGoal(id)), TextSize.Note, 0, 14);
            }

            if (goal.CanClose)
            {
                int id = goal.Id;
                UiFactory.MakeButton(card, presenter.Text("ui.ahorro.cerrar"), Theme.Paper, Theme.PaperMutedInk, () =>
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
            UiFactory.Label(_body, kind.Name, TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            if (kind.Note.Length > 0)
            {
                UiFactory.Label(_body, kind.Note, TextSize.Note, Theme.PaperMutedInk);
            }

            Caption(presenter.Text("ui.ahorro.elegir_donde"));
            UiFactory.Label(_body, savings.ExampleLabel, TextSize.Note, Theme.PaperMutedInk);
            foreach (SavingsProductView product in savings.Products)
            {
                RectTransform inner = SavingsProductCard(product, product.Id == kind.ProductId);
                string goalId = kind.Id;
                string productId = product.Id;
                if (product.TermsDays.Count == 0)
                {
                    UiFactory.MakeButton(inner, presenter.Text("ui.ahorro.guardar_aqui"), Theme.Accent, Theme.AccentText, () => OpenGoal(presenter, goalId, productId, 0), TextSize.Body, 0, 18);
                    continue;
                }

                RectTransform terms = Row(inner, "Plazos", 10);
                foreach (int days in product.TermsDays)
                {
                    int term = days;
                    Button button = UiFactory.MakeButton(terms, presenter.TermLabel(term), Theme.Accent, Theme.AccentText, () => OpenGoal(presenter, goalId, productId, term), TextSize.Note, 0, 14);
                    button.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
                }
            }

            UiFactory.MakeButton(_body, presenter.Text("ui.boton.volver"), Theme.PaperOption, Theme.PaperInk, () =>
            {
                Sounds.Play(Sound.PageTurn);
                _openingGoal = null;
                Redraw();
            });
        }

        /// <summary>Un producto de ahorro en su papel (con borde amarillo si es el que conviene): nombre, cuánto tendrías en un año, cuándo se saca y lo que ganas y pierdes.</summary>
        private RectTransform SavingsProductCard(SavingsProductView product, bool suggested)
        {
            RectTransform card = UiFactory.Column(_body, "Producto", 20, 6, suggested ? Theme.Accent : Theme.PaperOption);
            RectTransform inner = UiFactory.Column(card, "Papel", 20, 6, Theme.Paper);
            RectTransform top = Row(inner, "Nombre y año", 12);
            TextMeshProUGUI name = UiFactory.Label(top, product.Name, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI year = UiFactory.Label(top, product.YearLabel, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            year.textWrappingMode = TextWrappingModes.NoWrap;
            if (product.Note.Length > 0)
            {
                UiFactory.Label(inner, product.Note.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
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
        private static void GainsAndLosses(Transform parent, IReadOnlyList<string> gains, IReadOnlyList<string> losses)
        {
            foreach (string gain in gains)
            {
                UiFactory.Label(parent, "+ " + gain, TextSize.Note, Theme.GoodPaperInk);
            }

            foreach (string loss in losses)
            {
                UiFactory.Label(parent, "− " + loss, TextSize.Note, Theme.BadPaperInk);
            }
        }

        /// <summary>La pestaña "Cartola": un mes con cada movimiento y su fecha, y flechas para cambiar de mes.</summary>
        private void DrawStatement(LifePresenter presenter, BankView bank)
        {
            BankTitle(bank.BankId, bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
            if (bank.Months.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.banco.sin_cartola"), TextSize.Body, Theme.PaperInk);
                return;
            }

            _month = Mathf.Clamp(_month, 0, bank.Months.Count - 1);
            BankMonthView month = bank.Months[_month];
            UiFactory.Label(_body, presenter.Text("ui.banco.cartola_de", month.Title), TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, presenter.Text("ui.banco.cada_movimiento"), TextSize.Note, Theme.PaperMutedInk);
            Rule();
            foreach (MoneyLineView line in month.Lines)
            {
                Line(line, line.IsIncome ? Theme.GoodPaperInk : Theme.KeyInk);
            }

            Rule();
            if (month.InLabel.Length > 0)
            {
                Line(new MoneyLineView(string.Empty, presenter.Text("ui.banco.entra"), month.InLabel, true, string.Empty), Theme.GoodPaperInk, bold: true);
            }

            if (month.OutLabel.Length > 0)
            {
                Line(new MoneyLineView(string.Empty, presenter.Text("ui.banco.sale"), month.OutLabel, false, string.Empty), Theme.KeyInk, bold: true);
            }

            // ‹ el mes de antes · el mes siguiente ›
            RectTransform arrows = Row(_body, "Meses", 16);
            Arrow(arrows, presenter.Text("ui.banco.mes_anterior"), _month < bank.Months.Count - 1, () => _month++);
            Arrow(arrows, presenter.Text("ui.banco.mes_siguiente"), _month > 0, () => _month--);
        }

        /// <summary>Sin cuenta: los bancos de tu país en tarjetas, con lo bueno, lo malo y por qué uno no te abre.</summary>
        private void DrawOffers(LifePresenter presenter)
        {
            UiFactory.Label(_body, presenter.Text("ui.banco.abrir_titulo"), TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            IReadOnlyList<BankOfferView> offers = presenter.BankOffers();
            BankOfferView? chosen = offers.FirstOrDefault(o => o.BankId == _chosenBank && o.CanOpen);
            foreach (BankOfferView offer in offers)
            {
                OfferCard(offer, chosen == offer);
            }

            if (chosen != null)
            {
                BankOfferView pick = chosen;
                UiFactory.MakeButton(_body, presenter.Text("ui.banco.abrir_en", pick.Name), Theme.Accent, Theme.AccentText, () => Open(pick));
            }
        }

        /// <summary>La tarjeta de un banco: su logo, su nombre, tres líneas y, si no te abre, el motivo en rojo.</summary>
        private void OfferCard(BankOfferView offer, bool chosen)
        {
            Color paper = chosen ? Theme.OfferChosen : offer.CanOpen ? Theme.PaperOption : Theme.OfferClosed;
            RectTransform card = UiFactory.Column(_body, "Banco " + offer.BankId, 28, 8, paper);
            Image image = card.GetComponent<Image>();
            image.raycastTarget = true;
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = offer.CanOpen;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                _chosenBank = offer.BankId;
                Redraw();
            });

            RectTransform top = Row(card, "Quién", 20);
            Badge(top, offer.BankId, offer.Kind, offer.Initials, 84);
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(names, offer.KindLabel.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(names, offer.Name, TextSize.Subtitle, Theme.PaperInk, FontStyles.Bold);
            UiFactory.Label(card, offer.AccountLabel, TextSize.Body, Theme.PaperInk, FontStyles.Italic);
            foreach (string line in offer.Lines)
            {
                UiFactory.Label(card, "· " + line, TextSize.Body, offer.CanOpen ? Theme.PaperInk : Theme.PaperMutedInk);
            }

            if (!offer.CanOpen && offer.Reason.Length > 0)
            {
                UiFactory.Label(card, offer.Reason, TextSize.Body, Theme.KeyInk, FontStyles.Bold);
            }
        }

        /// <summary>Pide la cuenta y muestra lo que contesta el banco.</summary>
        private void Open(BankOfferView offer)
        {
            LifePresenter presenter = _presenter!;
            BankAnswerView answer = presenter.OpenAccount(offer.BankId);
            Sounds.Play(answer.Opened ? Sound.Register : Sound.RedMark);
            if (answer.Opened)
            {
                Changed?.Invoke();
            }

            Begin(_title);
            Sheet();
            ToTop();
            UiFactory.Label(_body, presenter.Text("ui.banco.abrir_titulo"), TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            RectTransform card = UiFactory.Column(_body, "Respuesta del banco", 32, 14, Theme.PaperOption);
            RectTransform top = Row(card, "Quién", 20);
            Badge(top, offer.BankId, offer.Kind, offer.Initials, 72);
            TextMeshProUGUI from = UiFactory.Label(top, presenter.Text("ui.banco.respuesta", offer.Name), TextSize.Body, Theme.PaperMutedInk);
            from.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(card, answer.Title, TextSize.Title, answer.Opened ? Theme.GoodPaperInk : Theme.KeyInk, FontStyles.Bold);
            UiFactory.Label(card, answer.Message, TextSize.Body, Theme.PaperInk);

            if (answer.Opened)
            {
                UiFactory.MakeButton(_body, presenter.Text("ui.banco.ver_cuenta"), Theme.Accent, Theme.AccentText, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _statement = false;
                    Redraw();
                });
            }
            else
            {
                _chosenBank = null;
                UiFactory.MakeButton(_body, presenter.Text("ui.boton.volver"), Theme.PaperOption, Theme.PaperInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Redraw();
                });
            }
        }

        /// <summary>El logo del banco, su nombre y el tipo de cuenta, arriba del papel.</summary>
        private void BankTitle(string bankId, string kind, string initials, string name, string account)
        {
            RectTransform top = Row(_body, "Tu banco", 24);
            Badge(top, bankId, kind, initials, 96);
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(names, name, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(names, account, TextSize.Body, Theme.PaperMutedInk);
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
            TextMeshProUGUI name = UiFactory.Label(row, line.Label, TextSize.Body, Theme.PaperInk, bold ? FontStyles.Bold : FontStyles.Normal);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI amount = UiFactory.Label(row, line.AmountLabel, TextSize.Body, amountColor, FontStyles.Bold, Face.Mono);
            amount.alignment = TextAlignmentOptions.TopRight;
            // El monto nunca se corta en dos líneas: el nombre es el que se acomoda.
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement amountSize = amount.gameObject.AddComponent<LayoutElement>();
            amountSize.minWidth = amount.GetPreferredValues(line.AmountLabel).x;
            if (line.Note.Length > 0)
            {
                UiFactory.Label(block, line.Note, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }
        }

        private void Caption(string text) =>
            UiFactory.Label(_body, text.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);

        /// <summary>Una raya fina entre una parte y otra.</summary>
        private void Rule()
        {
            RectTransform rule = UiFactory.Child(_body, "Raya");
            rule.gameObject.AddComponent<Image>().color = Theme.PaperOption;
            LayoutElement size = rule.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 3;
        }

        /// <summary>Un botón chico para elegir entre mes y año.</summary>
        private void Toggle(Transform parent, string text, bool selected, System.Action select)
        {
            UiFactory.MakeButton(parent, text, selected ? Theme.ChipOn : Theme.PaperOption, selected ? Theme.ChipOnInk : Theme.PaperInk, () =>
            {
                Sounds.Play(Sound.PencilTap);
                select();
                Redraw();
            }, TextSize.Note, 0, 18);
        }

        /// <summary>Una flecha para cambiar de mes; si no hay más meses para ese lado, queda apagada.</summary>
        private void Arrow(Transform parent, string text, bool enabled, System.Action move)
        {
            Button arrow = UiFactory.MakeButton(parent, text, Theme.PaperOption, enabled ? Theme.PaperInk : Theme.PaperMutedInk, () =>
            {
                Sounds.Play(Sound.PageTurn);
                move();
                Redraw();
            }, TextSize.Note, 0, 20);
            arrow.interactable = enabled;
            arrow.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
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
