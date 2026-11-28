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
    /// Tu banco (D6-1c, bocetos D6-1 aprobados por Isaias el 22-11-2026): se abre desde Tu dinero.
    /// Sin cuenta, muestra los bancos de tu país en tarjetas de papel para elegir dónde abrirla, y el
    /// banco contesta al tiro. Con cuenta, dos pestañas: "Cuenta" (el saldo, lo que te entra en el
    /// mes o el año, lo que sale y tu Seguro de Cesantía) y "Cartola" (cada movimiento con su fecha,
    /// mes por mes). Solo dibuja lo que da el núcleo (LifePresenter.Bank(), BankOffers(), Income() y
    /// Money()): nada se inventa aquí.
    /// </summary>
    public sealed class BankScreen
    {
        /// <summary>Verde oscuro para lo que entra (sobre papel se lee mejor que el verde claro).</summary>
        private static readonly Color IncomeInk = UiFactory.Hex(0x1D6B4F);

        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _frame = null!;
        private RectTransform _body = null!;
        private RectTransform _tabs = null!;
        private TextMeshProUGUI _closeLabel = null!;
        private LifePresenter? _presenter;

        // Lo que está mirando: la pestaña, el mes de la cartola (0 = el más nuevo), si ve el año y el detalle de lo que sale.
        private bool _statement;
        private bool _score;
        private bool _loan;
        private bool _cards;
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

        /// <summary>Se llama cuando abriste tu cuenta, para que la cabecera deje de mostrar efectivo.</summary>
        public System.Action? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>El color del logo de cada tipo de banco.</summary>
        public static Color KindColor(string kind) => kind switch
        {
            "estatal" => UiFactory.Hex(0x2E6B4F),
            "grande" => UiFactory.Hex(0x1F3A68),
            "digital" => UiFactory.Hex(0x6B3FA0),
            _ => UiFactory.Hex(0x5A6178),
        };

        /// <summary>Abre tu cuenta (si tienes) o los bancos para elegir (si no).</summary>
        public void Show(LifePresenter presenter, bool statement = false)
        {
            Ensure();
            _presenter = presenter;
            _statement = statement;
            _score = false;
            _loan = false;
            _cards = false;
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

        /// <summary>Para las capturas: abre la pestaña del puntaje.</summary>
        public void ShowScoreForCapture()
        {
            _statement = false;
            _score = true;
            Redraw();
        }

        /// <summary>Para las capturas: abre la pestaña del crédito con un monto y plazo ya elegidos.</summary>
        public void ShowLoanForCapture(decimal amount, int term)
        {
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

        /// <summary>Arma una sola vez: fondo oscuro, el marco del color del banco, el papel con scroll y los botones de abajo.</summary>
        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Tu banco", UiFactory.Shade);
            _frame = UiFactory.Column(_layer, "Marco del banco", 28, 20, KindColor(string.Empty));
            _frame.anchorMin = new Vector2(0.05f, 0.05f);
            _frame.anchorMax = new Vector2(0.95f, 0.95f);
            _frame.offsetMin = Vector2.zero;
            _frame.offsetMax = Vector2.zero;

            _body = UiFactory.ScrollColumn(_frame, "Papel del banco", 40, 16);
            ((RectTransform)_body.parent!.parent!).GetComponent<Image>().color = UiFactory.Paper;
            _tabs = Row(_frame, "Pestañas", 16);
            Button close = UiFactory.MakeButton(_frame, string.Empty, UiFactory.Paper, UiFactory.PaperInk, Close);
            _closeLabel = close.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void Redraw()
        {
            LifePresenter presenter = _presenter!;
            _closeLabel.text = presenter.Text("ui.boton.cerrar");
            UiFactory.Clear(_body);
            UiFactory.Clear(_tabs);
            _body.anchoredPosition = Vector2.zero;

            BankView? bank = presenter.Bank();
            _frame.GetComponent<Image>().color = KindColor(bank?.Kind ?? string.Empty);
            _tabs.gameObject.SetActive(bank != null);
            if (bank == null)
            {
                DrawOffers(presenter);
                return;
            }

            CreditScoreView? score = presenter.CreditScore();
            LoanView? loan = presenter.Loan();
            CardsView? cards = presenter.Cards();
            Tab(presenter.Text("ui.banco.cuenta"), !_statement && !_score && !_loan, () => { _statement = false; _score = false; _loan = false; });
            Tab(presenter.Text("ui.banco.cartola"), _statement && !_score && !_loan, () => { _statement = true; _score = false; _loan = false; });
            if (score != null)
            {
                Tab(presenter.Text("ui.banco.puntaje"), _score, () => { _statement = false; _score = true; _loan = false; });
            }

            if (loan != null || cards != null)
            {
                Tab(presenter.Text("ui.banco.credito"), _loan, () => { _statement = false; _score = false; _loan = true; });
            }

            if (_loan && (loan != null || cards != null))
            {
                // Arriba se elige entre el crédito de consumo y la tarjeta de crédito.
                BankTitle(bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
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
                DrawScore(presenter, bank, score);
            }
            else if (_statement)
            {
                DrawStatement(presenter, bank);
            }
            else
            {
                DrawAccount(presenter, bank);
            }
        }

        /// <summary>La pestaña "Cuenta": el banco, el saldo, lo que te entra, lo que sale y el Seguro de Cesantía.</summary>
        private void DrawAccount(LifePresenter presenter, BankView bank)
        {
            BankTitle(bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
            Caption(presenter.Text("ui.banco.saldo"));
            bool belowZero = bank.BalanceLabel.StartsWith("-");
            UiFactory.Label(_body, bank.BalanceLabel, 76, belowZero ? UiFactory.KeyInk : UiFactory.PaperInk, FontStyles.Bold, Face.Mono);
            Rule();

            // La línea de crédito (D6-2d): la trae la cuenta corriente y se usa sola si no te alcanza.
            CreditLineView? creditLine = presenter.CreditLine();
            if (creditLine != null)
            {
                Caption(presenter.Text("ui.linea.titulo"));
                RectTransform box = UiFactory.Column(_body, "Línea de crédito", 24, 4, UiFactory.PaperOption);
                UiFactory.Label(box, creditLine.LimitLabel, creditLine.HasLine ? 40 : 34, UiFactory.PaperInk, creditLine.HasLine ? FontStyles.Bold : FontStyles.Normal, creditLine.HasLine ? Face.Mono : Face.Body);
                if (creditLine.UsedLabel.Length > 0)
                {
                    UiFactory.Label(box, creditLine.UsedLabel, 34, creditLine.Used ? UiFactory.KeyInk : UiFactory.PaperInk, creditLine.Used ? FontStyles.Bold : FontStyles.Normal);
                }

                if (creditLine.AvailableLabel.Length > 0)
                {
                    UiFactory.Label(box, creditLine.AvailableLabel, 34, UiFactory.PaperInk);
                }

                if (creditLine.LateLabel.Length > 0)
                {
                    UiFactory.Label(box, creditLine.LateLabel, 34, UiFactory.KeyInk, FontStyles.Bold);
                }

                if (creditLine.Note.Length > 0)
                {
                    UiFactory.Label(box, creditLine.Note, UiFactory.MinFontSize, UiFactory.PaperMutedInk);
                }

                Rule();
            }

            // Lo que te entra: en el mes (lo que de verdad llegó el último mes) o en el año (la cartola).
            RectTransform head = Row(_body, "Lo que te entra", 12);
            TextMeshProUGUI title = UiFactory.Label(head, presenter.Text("ui.banco.entra").ToUpperInvariant(), UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Bold, Face.Mono);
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
                UiFactory.Label(_body, presenter.Text(_year ? "ui.banco.sin_ingresos_ano" : "ui.banco.sin_ingresos"), 36, UiFactory.PaperInk);
            }

            foreach (MoneyLineView line in income)
            {
                Line(line, IncomeInk);
            }

            if (total.Length > 0)
            {
                Line(new MoneyLineView(string.Empty, presenter.Text("ui.banco.total"), total, true, string.Empty), IncomeInk, bold: true);
            }

            Rule();

            // Lo que sale: el total del último mes en una línea que se abre.
            MoneyView money = presenter.Money();
            Caption(presenter.Text("ui.banco.sale"));
            if (money.SpentLabel.Length == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.banco.nada_sale"), 36, UiFactory.PaperInk);
            }
            else
            {
                UiFactory.Label(_body, money.SpentLabel, 56, UiFactory.KeyInk, FontStyles.Bold, Face.Mono);
                UiFactory.MakeButton(_body, presenter.Text(_details ? "ui.banco.ocultar_detalle" : "ui.banco.ver_detalle"), UiFactory.PaperOption, UiFactory.PaperInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _details = !_details;
                    Redraw();
                }, 34, 0, 20);
                if (_details)
                {
                    foreach (MoneyLineView line in money.Lines.Where(l => !l.IsIncome))
                    {
                        Line(line, UiFactory.KeyInk);
                    }
                }
            }

            // El Seguro de Cesantía como un plan con lo que llevas ahorrado.
            if (bank.UnemploymentFundLabel.Length > 0)
            {
                Rule();
                RectTransform plan = UiFactory.Column(_body, "Seguro de Cesantía", 28, 6, UiFactory.PaperOption);
                RectTransform row = Row(plan, "Plan", 16);
                RectTransform words = UiFactory.Column(row, "Qué es", 0, 4);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(words, presenter.Text("ui.dinero.seguro_cesantia"), 40, UiFactory.PaperInk, FontStyles.Bold);
                UiFactory.Label(words, presenter.Text("ui.banco.seguro_nota"), UiFactory.MinFontSize, UiFactory.PaperMutedInk);
                TextMeshProUGUI amount = UiFactory.Label(row, bank.UnemploymentFundLabel, 40, UiFactory.PaperInk, FontStyles.Bold, Face.Mono);
                amount.alignment = TextAlignmentOptions.MidlineRight;
            }

            UiFactory.Label(_body, bank.OpenedLabel, UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Italic);
        }

        /// <summary>El color de cada tramo del puntaje, del más bajo al más alto.</summary>
        private static Color BandColor(int band) => band switch
        {
            0 => UiFactory.Hex(0xC0392B),
            1 => UiFactory.Hex(0xD68910),
            2 => UiFactory.Hex(0x2E8B57),
            _ => UiFactory.Hex(0x1D6B4F),
        };

        private static Sprite? _halfRing;

        /// <summary>Medio anillo blanco (se pinta con el color de la imagen), para el semicírculo del puntaje.</summary>
        private static Sprite HalfRing
        {
            get
            {
                if (_halfRing != null)
                {
                    return _halfRing;
                }

                const int width = 512;
                const int height = 256;
                const float outer = 250f;
                const float inner = 196f;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float dx = x + 0.5f - (width / 2f);
                        float dy = y + 0.5f;
                        float d = Mathf.Sqrt((dx * dx) + (dy * dy));
                        float alpha = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner);
                        pixels[(y * width) + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                _halfRing = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 100f);
                return _halfRing;
            }
        }

        /// <summary>
        /// La pestaña "Puntaje" (D6-2a): el número grande en su semicírculo con su frase, cuánto
        /// cambió en el año, el aviso si estás en el registro de morosos y lo que lo mueve.
        /// </summary>
        private void DrawScore(LifePresenter presenter, BankView bank, CreditScoreView score)
        {
            BankTitle(bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
            Caption(presenter.Text("ui.puntaje.titulo"));

            RectTransform gauge = UiFactory.Child(_body, "Semicírculo");
            LayoutElement gaugeSize = gauge.gameObject.AddComponent<LayoutElement>();
            gaugeSize.minHeight = gaugeSize.preferredHeight = 300;
            Arc(gauge, UiFactory.PaperOption, 1f);
            Arc(gauge, BandColor(score.Band), Mathf.Clamp01(score.Score / (float)score.Max));
            TextMeshProUGUI number = UiFactory.Label(gauge, score.Score.ToString(), 110, UiFactory.PaperInk, FontStyles.Bold, Face.Mono);
            number.alignment = TextAlignmentOptions.Bottom;
            number.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            number.rectTransform.anchorMin = new Vector2(0f, 0f);
            number.rectTransform.anchorMax = new Vector2(1f, 0f);
            number.rectTransform.pivot = new Vector2(0.5f, 0f);
            number.rectTransform.sizeDelta = new Vector2(0f, 140f);
            number.rectTransform.anchoredPosition = new Vector2(0f, 6f);

            TextMeshProUGUI phrase = UiFactory.Label(_body, score.Phrase, 48, BandColor(score.Band), FontStyles.Bold);
            phrase.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI year = UiFactory.Label(_body, score.YearLabel, UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Italic);
            year.alignment = TextAlignmentOptions.Center;

            if (score.RegistryMessage.Length > 0)
            {
                RectTransform box = UiFactory.Column(_body, "En el registro", 28, 6, UiFactory.PaperOption);
                UiFactory.Label(box, score.RegistryMessage, 36, UiFactory.KeyInk, FontStyles.Bold);
            }

            Rule();
            Caption(presenter.Text("ui.puntaje.lo_mueve"));
            foreach (CreditFactorView factor in score.Factors)
            {
                RectTransform row = Row(_body, "Lo que lo mueve", 16);
                RectTransform words = UiFactory.Column(row, "Qué es", 0, 2);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(words, factor.Title, 40, UiFactory.PaperInk, FontStyles.Bold);
                UiFactory.Label(words, factor.Detail, 34, UiFactory.PaperMutedInk);
                Color color = factor.Trend == CreditFactorView.Down ? UiFactory.KeyInk
                    : factor.Trend == CreditFactorView.Even ? UiFactory.PaperMutedInk
                    : IncomeInk;
                TextMeshProUGUI trend = UiFactory.Label(row, presenter.Text("ui.puntaje.tendencia." + factor.Trend), 32, color, FontStyles.Bold);
                trend.alignment = TextAlignmentOptions.MidlineRight;
                trend.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        /// <summary>
        /// La pestaña "Crédito" (D6-2b): eliges cuánto y en cuántas cuotas, y al tiro ves la cuota,
        /// cuántos días de tu sueldo son, lo que pagas en total y si el banco te lo presta. Si no,
        /// el motivo y lo más que sí te presta.
        /// </summary>
        private void DrawLoan(LifePresenter presenter, LoanView loan)
        {
            UiFactory.Label(_body, presenter.Text("ui.credito.titulo"), 46, UiFactory.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, loan.RateLabel, UiFactory.MinFontSize, UiFactory.PaperMutedInk);
            if (loan.CurrentLabel.Length > 0)
            {
                RectTransform current = UiFactory.Column(_body, "Tu crédito", 24, 4, UiFactory.PaperOption);
                UiFactory.Label(current, loan.CurrentLabel, 34, UiFactory.PaperInk);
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
            RectTransform sheet = UiFactory.Column(_body, "Simulación", 28, 6, UiFactory.PaperOption);
            UiFactory.Label(sheet, presenter.Text("ui.credito.tu_cuota").ToUpperInvariant(), UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, quote.InstallmentLabel, 64, UiFactory.PaperInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, quote.TermLabel, 34, UiFactory.PaperInk);
            if (quote.DaysLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.DaysLabel, 34, UiFactory.KeyInk, FontStyles.Bold);
            }

            RectTransform total = Row(sheet, "Total", 12);
            TextMeshProUGUI totalTitle = UiFactory.Label(total, presenter.Text("ui.credito.total"), 36, UiFactory.PaperInk);
            totalTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI totalAmount = UiFactory.Label(total, quote.TotalLabel, 36, UiFactory.PaperInk, FontStyles.Bold, Face.Mono);
            totalAmount.textWrappingMode = TextWrappingModes.NoWrap;
            if (quote.TaxLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.TaxLabel, UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Italic);
            }

            if (quote.PreviousLabel.Length > 0)
            {
                UiFactory.Label(sheet, quote.PreviousLabel, UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Italic);
            }

            if (quote.Approved)
            {
                decimal amount = _loanAmount;
                int term = _loanTerm;
                UiFactory.MakeButton(_body, presenter.Text("ui.credito.pedir"), UiFactory.Accent, UiFactory.AccentText, () => TakeLoan(amount, term));
                return;
            }

            UiFactory.Label(_body, quote.Reason, 36, UiFactory.KeyInk, FontStyles.Bold);
            if (quote.Offer > 0)
            {
                decimal offer = quote.Offer;
                UiFactory.Label(_body, presenter.Text("ui.credito.oferta_nota"), UiFactory.MinFontSize, UiFactory.PaperMutedInk);
                UiFactory.MakeButton(_body, quote.OfferLabel, UiFactory.PaperOption, UiFactory.PaperInk, () =>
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
            UiFactory.Label(_body, presenter.Text("ui.tarjeta.titulo"), 46, UiFactory.PaperInk, FontStyles.Normal, Face.Title);
            RectTransform current = UiFactory.Column(_body, "Tu tarjeta", 24, 4, UiFactory.PaperOption);
            UiFactory.Label(current, cards.CurrentLabel, 34, UiFactory.PaperInk);
            if (cards.Use != null)
            {
                DrawCardUse(presenter, cards.Use);
            }

            UiFactory.Label(_body, presenter.Text("ui.tarjeta.nota"), UiFactory.MinFontSize, UiFactory.PaperMutedInk);
            foreach (CardOfferView card in cards.Cards)
            {
                RectTransform sheet = UiFactory.Column(_body, card.Name, 28, 6, card.IsYours ? UiFactory.Paper : UiFactory.PaperOption);
                RectTransform top = Row(sheet, "Nombre y cupo", 12);
                TextMeshProUGUI name = UiFactory.Label(top, card.Name, 48, UiFactory.PaperInk, FontStyles.Bold, Face.Title);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI limit = UiFactory.Label(top, card.LimitLabel, 34, UiFactory.PaperInk, FontStyles.Bold, Face.Mono);
                limit.textWrappingMode = TextWrappingModes.NoWrap;
                UiFactory.Label(sheet, card.RequirementLabel, UiFactory.MinFontSize, UiFactory.PaperMutedInk);
                if (card.IsYours)
                {
                    UiFactory.Label(sheet, card.RequestLabel, 34, IncomeInk, FontStyles.Bold);
                }
                else if (card.Approved)
                {
                    string id = card.Id;
                    UiFactory.MakeButton(sheet, card.RequestLabel, UiFactory.Accent, UiFactory.AccentText, () => RequestCard(id));
                }
                else
                {
                    UiFactory.Label(sheet, card.Reason, 34, UiFactory.KeyInk, FontStyles.Bold);
                }
            }
        }

        /// <summary>
        /// Tu tarjeta en uso: el cupo que te queda, lo del mes, lo que debes y el último estado de
        /// cuenta; si pagas el total o el mínimo; qué gastos del mes le cargas y lo último que cargaste.
        /// </summary>
        private void DrawCardUse(LifePresenter presenter, CardUseView use)
        {
            RectTransform sheet = UiFactory.Column(_body, "Tu tarjeta en uso", 28, 6, UiFactory.PaperOption);
            UiFactory.Label(sheet, use.AvailableLabel, 44, UiFactory.PaperInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(sheet, use.UnbilledLabel, 32, UiFactory.PaperInk);
            if (use.DebtLabel.Length > 0)
            {
                UiFactory.Label(sheet, use.DebtLabel, 32, UiFactory.KeyInk, FontStyles.Bold);
            }

            if (use.StatementLabel.Length > 0)
            {
                UiFactory.Label(sheet, use.StatementLabel, UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Italic);
            }

            Caption(presenter.Text("ui.tarjeta.como_pagas"));
            RectTransform pay = Row(_body, "Total o mínimo", 12);
            Chip(pay, use.FullLabel, use.PaysFull, () => presenter.SetCardPaysFull(true));
            Chip(pay, use.MinimumLabel, !use.PaysFull, () => presenter.SetCardPaysFull(false));
            if (use.MinimumNote.Length > 0)
            {
                UiFactory.Label(_body, use.MinimumNote, UiFactory.MinFontSize, UiFactory.PaperMutedInk);
            }

            Caption(presenter.Text("ui.tarjeta.gastos"));
            if (use.Expenses.Count == 0)
            {
                UiFactory.Label(_body, use.ExpensesNote, UiFactory.MinFontSize, UiFactory.PaperMutedInk);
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

                UiFactory.Label(_body, presenter.Text("ui.tarjeta.gastos_nota"), UiFactory.MinFontSize, UiFactory.PaperMutedInk);
            }

            if (use.Movements.Count > 0)
            {
                Caption(presenter.Text("ui.tarjeta.compras"));
                foreach (MoneyLineView movement in use.Movements)
                {
                    Line(movement, UiFactory.PaperInk);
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

            UiFactory.Clear(_body);
            _tabs.gameObject.SetActive(false);
            _body.anchoredPosition = Vector2.zero;
            UiFactory.Label(_body, title, 52, UiFactory.PaperInk, FontStyles.Normal, Face.Title);
            RectTransform card = UiFactory.Column(_body, "Respuesta del banco", 32, 14, UiFactory.PaperOption);
            if (bank != null)
            {
                RectTransform top = Row(card, "Quién", 20);
                Badge(top, bank.Kind, bank.Initials, 72);
                TextMeshProUGUI from = UiFactory.Label(top, presenter.Text("ui.banco.respuesta", bank.BankName), 36, UiFactory.PaperMutedInk);
                from.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            UiFactory.Label(card, answer.Title, 52, answer.Opened ? IncomeInk : UiFactory.KeyInk, FontStyles.Bold);
            UiFactory.Label(card, answer.Message, 38, UiFactory.PaperInk);
            UiFactory.MakeButton(_body, presenter.Text(answer.Opened ? "ui.banco.ver_cuenta" : "ui.boton.volver"), answer.Opened ? UiFactory.Accent : UiFactory.PaperOption, answer.Opened ? UiFactory.AccentText : UiFactory.PaperInk, () =>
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
            Button chip = UiFactory.MakeButton(parent, text, selected ? UiFactory.PaperInk : UiFactory.PaperOption, selected ? UiFactory.Paper : UiFactory.PaperInk, () =>
            {
                Sounds.Play(Sound.PencilTap);
                select();
                Redraw();
            }, 32, 0, 18);
            chip.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>Medio anillo pintado hasta esa parte (1 = entero), de izquierda a derecha.</summary>
        private static void Arc(RectTransform parent, Color color, float amount)
        {
            RectTransform arc = UiFactory.Child(parent, "Arco");
            arc.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            arc.anchorMin = arc.anchorMax = new Vector2(0.5f, 0f);
            arc.pivot = new Vector2(0.5f, 0f);
            arc.sizeDelta = new Vector2(560f, 280f);
            arc.anchoredPosition = Vector2.zero;
            Image image = arc.gameObject.AddComponent<Image>();
            image.sprite = HalfRing;
            image.color = color;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial180;
            image.fillOrigin = (int)Image.Origin180.Bottom;
            image.fillClockwise = true;
            image.fillAmount = amount;
            image.raycastTarget = false;
        }

        /// <summary>La pestaña "Cartola": un mes con cada movimiento y su fecha, y flechas para cambiar de mes.</summary>
        private void DrawStatement(LifePresenter presenter, BankView bank)
        {
            BankTitle(bank.Kind, bank.Initials, bank.BankName, bank.AccountLabel);
            if (bank.Months.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.banco.sin_cartola"), 36, UiFactory.PaperInk);
                return;
            }

            _month = Mathf.Clamp(_month, 0, bank.Months.Count - 1);
            BankMonthView month = bank.Months[_month];
            UiFactory.Label(_body, presenter.Text("ui.banco.cartola_de", month.Title), 46, UiFactory.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(_body, presenter.Text("ui.banco.cada_movimiento"), UiFactory.MinFontSize, UiFactory.PaperMutedInk);
            Rule();
            foreach (MoneyLineView line in month.Lines)
            {
                Line(line, line.IsIncome ? IncomeInk : UiFactory.KeyInk);
            }

            Rule();
            if (month.InLabel.Length > 0)
            {
                Line(new MoneyLineView(string.Empty, presenter.Text("ui.banco.entra"), month.InLabel, true, string.Empty), IncomeInk, bold: true);
            }

            if (month.OutLabel.Length > 0)
            {
                Line(new MoneyLineView(string.Empty, presenter.Text("ui.banco.sale"), month.OutLabel, false, string.Empty), UiFactory.KeyInk, bold: true);
            }

            // ‹ el mes de antes · el mes siguiente ›
            RectTransform arrows = Row(_body, "Meses", 16);
            Arrow(arrows, presenter.Text("ui.banco.mes_anterior"), _month < bank.Months.Count - 1, () => _month++);
            Arrow(arrows, presenter.Text("ui.banco.mes_siguiente"), _month > 0, () => _month--);
        }

        /// <summary>Sin cuenta: los bancos de tu país en tarjetas, con lo bueno, lo malo y por qué uno no te abre.</summary>
        private void DrawOffers(LifePresenter presenter)
        {
            UiFactory.Label(_body, presenter.Text("ui.banco.abrir_titulo"), 52, UiFactory.PaperInk, FontStyles.Normal, Face.Title);
            IReadOnlyList<BankOfferView> offers = presenter.BankOffers();
            BankOfferView? chosen = offers.FirstOrDefault(o => o.BankId == _chosenBank && o.CanOpen);
            foreach (BankOfferView offer in offers)
            {
                OfferCard(offer, chosen == offer);
            }

            if (chosen != null)
            {
                BankOfferView pick = chosen;
                UiFactory.MakeButton(_body, presenter.Text("ui.banco.abrir_en", pick.Name), UiFactory.Accent, UiFactory.AccentText, () => Open(pick));
            }
        }

        /// <summary>La tarjeta de un banco: su logo, su nombre, tres líneas y, si no te abre, el motivo en rojo.</summary>
        private void OfferCard(BankOfferView offer, bool chosen)
        {
            Color paper = chosen ? UiFactory.Hex(0xF7E3A1) : offer.CanOpen ? UiFactory.PaperOption : UiFactory.Hex(0xDCD6CB);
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
            Badge(top, offer.Kind, offer.Initials, 84);
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(names, offer.KindLabel.ToUpperInvariant(), UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(names, offer.Name, 44, UiFactory.PaperInk, FontStyles.Bold);
            UiFactory.Label(card, offer.AccountLabel, 36, UiFactory.PaperInk, FontStyles.Italic);
            foreach (string line in offer.Lines)
            {
                UiFactory.Label(card, "· " + line, 36, offer.CanOpen ? UiFactory.PaperInk : UiFactory.PaperMutedInk);
            }

            if (!offer.CanOpen && offer.Reason.Length > 0)
            {
                UiFactory.Label(card, offer.Reason, 36, UiFactory.KeyInk, FontStyles.Bold);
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

            UiFactory.Clear(_body);
            _tabs.gameObject.SetActive(false);
            _body.anchoredPosition = Vector2.zero;
            UiFactory.Label(_body, presenter.Text("ui.banco.abrir_titulo"), 52, UiFactory.PaperInk, FontStyles.Normal, Face.Title);
            RectTransform card = UiFactory.Column(_body, "Respuesta del banco", 32, 14, UiFactory.PaperOption);
            RectTransform top = Row(card, "Quién", 20);
            Badge(top, offer.Kind, offer.Initials, 72);
            TextMeshProUGUI from = UiFactory.Label(top, presenter.Text("ui.banco.respuesta", offer.Name), 36, UiFactory.PaperMutedInk);
            from.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(card, answer.Title, 52, answer.Opened ? IncomeInk : UiFactory.KeyInk, FontStyles.Bold);
            UiFactory.Label(card, answer.Message, 38, UiFactory.PaperInk);

            if (answer.Opened)
            {
                UiFactory.MakeButton(_body, presenter.Text("ui.banco.ver_cuenta"), UiFactory.Accent, UiFactory.AccentText, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _statement = false;
                    Redraw();
                });
            }
            else
            {
                _chosenBank = null;
                UiFactory.MakeButton(_body, presenter.Text("ui.boton.volver"), UiFactory.PaperOption, UiFactory.PaperInk, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    Redraw();
                });
            }
        }

        /// <summary>El logo del banco, su nombre y el tipo de cuenta, arriba del papel.</summary>
        private void BankTitle(string kind, string initials, string name, string account)
        {
            RectTransform top = Row(_body, "Tu banco", 24);
            Badge(top, kind, initials, 96);
            RectTransform names = UiFactory.Column(top, "Nombre", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(names, name, 52, UiFactory.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(names, account, 36, UiFactory.PaperMutedInk);
        }

        /// <summary>El logo: un cuadrado redondeado del color del banco con sus iniciales.</summary>
        private static void Badge(Transform parent, string kind, string initials, int size)
        {
            RectTransform badge = UiFactory.Child(parent, "Logo");
            UiFactory.RoundedImage(badge.gameObject, KindColor(kind));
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
            TextMeshProUGUI name = UiFactory.Label(row, line.Label, 36, UiFactory.PaperInk, bold ? FontStyles.Bold : FontStyles.Normal);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI amount = UiFactory.Label(row, line.AmountLabel, 36, amountColor, FontStyles.Bold, Face.Mono);
            amount.alignment = TextAlignmentOptions.TopRight;
            // El monto nunca se corta en dos líneas: el nombre es el que se acomoda.
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement amountSize = amount.gameObject.AddComponent<LayoutElement>();
            amountSize.minWidth = amount.GetPreferredValues(line.AmountLabel).x;
            if (line.Note.Length > 0)
            {
                UiFactory.Label(block, line.Note, UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Italic);
            }
        }

        private void Caption(string text) =>
            UiFactory.Label(_body, text.ToUpperInvariant(), UiFactory.MinFontSize, UiFactory.PaperMutedInk, FontStyles.Bold, Face.Mono);

        /// <summary>Una raya fina entre una parte y otra.</summary>
        private void Rule()
        {
            RectTransform rule = UiFactory.Child(_body, "Raya");
            rule.gameObject.AddComponent<Image>().color = UiFactory.PaperOption;
            LayoutElement size = rule.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 3;
        }

        /// <summary>Una pestaña de abajo (Cuenta, Cartola): la que estás mirando va en amarillo.</summary>
        private void Tab(string text, bool selected, System.Action select)
        {
            // Con cuatro pestañas (Cuenta, Cartola, Puntaje, Crédito) el borde es más angosto para que quepan.
            Button tab = UiFactory.MakeButton(_tabs, text, selected ? UiFactory.Accent : UiFactory.Paper, selected ? UiFactory.AccentText : UiFactory.PaperInk, () =>
            {
                Sounds.Play(Sound.PageTurn);
                select();
                _month = 0;
                Redraw();
            }, 38, UiFactory.MinButtonHeight, 12);
            tab.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>Un botón chico para elegir entre mes y año.</summary>
        private void Toggle(Transform parent, string text, bool selected, System.Action select)
        {
            UiFactory.MakeButton(parent, text, selected ? UiFactory.PaperInk : UiFactory.PaperOption, selected ? UiFactory.Paper : UiFactory.PaperInk, () =>
            {
                Sounds.Play(Sound.PencilTap);
                select();
                Redraw();
            }, 34, 0, 18);
        }

        /// <summary>Una flecha para cambiar de mes; si no hay más meses para ese lado, queda apagada.</summary>
        private void Arrow(Transform parent, string text, bool enabled, System.Action move)
        {
            Button arrow = UiFactory.MakeButton(parent, text, UiFactory.PaperOption, enabled ? UiFactory.PaperInk : UiFactory.PaperMutedInk, () =>
            {
                Sounds.Play(Sound.PageTurn);
                move();
                Redraw();
            }, 34, 0, 20);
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
