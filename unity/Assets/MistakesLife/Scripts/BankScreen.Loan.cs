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
    /// El crédito de consumo en la app de tu banco (D15-3h5, bocetos aprobados el 26-12-2026): eliges cuánto
    /// y en cuántas cuotas, miras antes de firmar qué te queda al mes, y el banco contesta en una carta al
    /// centro (el papel APROBADO para firmar o pensarlo, o lo que te falta). Si ya tienes uno, lo puedes
    /// pagar antes. Solo dibuja: las cuentas las hace el núcleo.
    /// </summary>
    public sealed partial class BankScreen
    {
        // La carta abierta (fondo oscurecido y bloqueado) y lo que está marcado en ella.
        private RectTransform? _card;
        private int _cardChoice;

        /// <summary>El largo de la carta que se desliza, y dónde estaba al rearmarla por elegir otra opción.</summary>
        private ScrollRect? _cardScroll;
        private float _cardKept;

        private void DrawLoan(LifePresenter presenter, LoanView loan)
        {
            IReadOnlyList<LoanPrepaymentView> prepayments = presenter.LoanPrepayments();
            if (loan.CurrentLabel.Length > 0)
            {
                RectTransform current = Pieces.AppCard(_body, _brand);
                Pieces.AppKicker(current, _brand, presenter.Text("ui.credito.tuyo"));
                UiFactory.Label(current, loan.CurrentLabel, TextSize.Body, _brand.Ink);
                if (prepayments.Count > 0)
                {
                    UiFactory.Label(current, presenter.Text("ui.credito.pagar_antes_nota"), TextSize.Note, _brand.MutedInk);
                    Pieces.AppButton(current, _brand, presenter.Text("ui.credito.pagar_antes"), true, () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        _cardChoice = 0;
                        DrawPrepayCard(presenter);
                    });
                }

                Caption(presenter.Text("ui.credito.otro"));
            }

            if (loan.Amounts.Count == 0)
            {
                return;
            }

            if (_loanAmount <= 0)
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

            // Lo que pagarías cada mes, con la parte de tu sueldo que se lleva.
            RectTransform monthly = Pieces.AppCard(_body, _brand);
            UiFactory.Label(monthly, presenter.Text("ui.credito.pagarias"), TextSize.Body, _brand.MutedInk);
            UiFactory.Label(monthly, quote.InstallmentLabel, TextSize.ScreenTitle, _brand.Ink, FontStyles.Bold, Face.Mono);
            if (quote.ShareLabel.Length > 0)
            {
                Pieces.BankShare(monthly, _brand, quote.SharePercent / 100f, _brand.Bad);
                UiFactory.Label(monthly, quote.ShareLabel, TextSize.Note, _brand.MutedInk);
            }

            Pieces.InAndOut(_body, _brand, (presenter.Text("ui.credito.te_llegan"), quote.AmountLabel, quote.PaidShare),
                (presenter.Text("ui.credito.devuelves"), quote.TotalLabel, 1f), string.Empty, string.Empty, true);

            // Lo que cuesta, y cuánto menos costaría en el plazo más corto.
            RectTransform cost = Pieces.AppCard(_body, _brand);
            UiFactory.Label(cost, quote.CostLabel, TextSize.Body, _brand.Ink, FontStyles.Bold);
            foreach (string note in new[] { quote.CheaperLabel, quote.TaxLabel, quote.PreviousLabel }.Where(n => n.Length > 0))
            {
                UiFactory.Label(cost, note, TextSize.Note, _brand.MutedInk);
            }

            // Mirar antes de firmar (idea 5): tu último mes, con esta cuota.
            if (quote.LeftLabel.Length > 0)
            {
                RectTransform left = Pieces.MomentBox(_body, _brand.Card, quote.LeftGood ? _brand.Good : _brand.Bad);
                Pieces.AppKicker(left, _brand, presenter.Text("ui.credito.antes_de_firmar"));
                UiFactory.Label(left, quote.LeftLabel, TextSize.Emphasis, quote.LeftGood ? _brand.Ink : _brand.Bad, FontStyles.Bold);
                UiFactory.Label(left, quote.LeftNowLabel, TextSize.Note, _brand.MutedInk);
            }

            Pieces.AppButton(_body, _brand, presenter.Text("ui.credito.pedir"), prepayments.Count == 0, AskLoan);
        }

        /// <summary>Le pides el crédito al banco: contesta en una carta al centro.</summary>
        private void AskLoan()
        {
            LifePresenter? presenter = _presenter;
            LoanQuoteView? quote = presenter?.Loan() == null ? null : presenter!.LoanQuote(_loanAmount, _loanTerm);
            if (presenter == null || quote == null)
            {
                return;
            }

            _cardChoice = 0;
            Sounds.Play(quote.Approved ? Sound.Register : Sound.RedMark);
            if (quote.Approved)
            {
                DrawSignCard(presenter, quote);
            }
            else
            {
                DrawRefusedCard(presenter, quote);
            }
        }

        /// <summary>El banco dijo que sí: el papel con lo que firmas y las dos salidas, cada una con lo que gana y lo que pierde.</summary>
        private void DrawSignCard(LifePresenter presenter, LoanQuoteView quote)
        {
            RectTransform card = OpenCard(presenter.Text("ui.credito.titulo"));
            RectTransform paper = Pieces.Receipt(card, presenter.Text("ui.credito.titulo"), null, new (string, string, bool, UnityEngine.Events.UnityAction?)[]
            {
                (presenter.Text("ui.credito.te_llegan"), quote.AmountLabel, true, null),
                (presenter.Text("ui.credito.pagarias"), quote.InstallmentLabel, false, null),
                (presenter.Text("ui.credito.cuotas_titulo"), quote.Months.ToString(), false, null),
                (presenter.Text("ui.credito.interes_ano"), quote.RateLabel, false, null),
            }, (presenter.Text("ui.credito.devuelves"), quote.TotalLabel, false), null);
            Pieces.ReceiptStamp(paper, presenter.Text("ui.credito.aprobado"), false, true);
            paper.GetComponent<VerticalLayoutGroup>().padding.top = 46; // El timbre no toca el primer monto.

            UiFactory.Label(card, presenter.Text("ui.credito.firmas"), TextSize.Title, _brand.Ink, FontStyles.Normal, Face.Title);
            CardOption(card, 0, presenter.Text("ui.credito.firmar"), presenter.Text("ui.credito.gana_plata", quote.AmountLabel),
                presenter.Text("ui.credito.pierde_cuota", quote.InstallmentLabel, quote.Months), () => DrawSignCard(presenter, quote));
            CardOption(card, 1, presenter.Text("ui.credito.pensarlo"), presenter.Text("ui.credito.gana_nada"),
                presenter.Text("ui.credito.pierde_nada"), () => DrawSignCard(presenter, quote));

            Pieces.AppButton(card, _brand, presenter.Text(_cardChoice == 0 ? "ui.credito.firmar" : "ui.credito.pensarlo"), true, () =>
            {
                bool sign = _cardChoice == 0;
                CloseCard();
                if (sign)
                {
                    TakeLoan(_loanAmount, _loanTerm);
                }
                else
                {
                    Sounds.Play(Sound.PageTurn);
                }
            });
            PlaceCard();
        }

        /// <summary>El banco todavía no te presta: cada cosa que mira con su timbre, lo que falta y, si hay, un monto que sí.</summary>
        private void DrawRefusedCard(LifePresenter presenter, LoanQuoteView quote)
        {
            RectTransform card = OpenCard(presenter.Text("ui.credito.todavia_no"));
            UiFactory.Label(card, quote.Reason, TextSize.Body, _brand.Ink);
            Pieces.BankPaper(card, quote.Checks, presenter.Text("ui.credito.cumple"), presenter.Text("ui.credito.falta"));
            if (quote.WaitLabel.Length > 0)
            {
                RectTransform wait = Pieces.MomentBox(card, _brand.Card, _brand.Good);
                UiFactory.Label(wait, quote.WaitLabel, TextSize.Body, _brand.Ink, FontStyles.Bold);
            }

            if (quote.Offer > 0)
            {
                decimal offer = quote.Offer;
                UiFactory.Label(card, presenter.Text("ui.credito.oferta_nota"), TextSize.Note, _brand.MutedInk);
                Pieces.AppButton(card, _brand, quote.OfferLabel, true, () =>
                {
                    CloseCard();
                    _loanAmount = offer;
                    Redraw();
                    AskLoan();
                });
            }

            Pieces.AppButton(card, _brand, presenter.Text("ui.credito.entiendo"), quote.Offer <= 0, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseCard();
            });
            PlaceCard();
        }

        /// <summary>Pagarlo antes (idea 9): cuánto adelantas, lo que te ahorras y lo que te cuesta hoy.</summary>
        private void DrawPrepayCard(LifePresenter presenter)
        {
            IReadOnlyList<LoanPrepaymentView> options = presenter.LoanPrepayments();
            if (options.Count == 0)
            {
                return;
            }

            _cardChoice = Mathf.Min(_cardChoice, options.Count - 1);
            RectTransform card = OpenCard(presenter.Text("ui.credito.pagar_antes"));
            UiFactory.Label(card, presenter.Text("ui.credito.cuanto_adelantas"), TextSize.Title, _brand.Ink, FontStyles.Normal, Face.Title);
            for (int i = 0; i < options.Count; i++)
            {
                LoanPrepaymentView option = options[i];
                CardOption(card, i, option.Title, option.InstallmentLabel, option.CostLabel, () => DrawPrepayCard(presenter), option.SavedLabel, option.Saves);
            }

            LoanPrepaymentView chosen = options[_cardChoice];
            Pieces.AppButton(card, _brand, chosen.Title, true, () =>
            {
                CloseCard();
                ShowAnswer(presenter.Text("ui.credito.tuyo"), presenter.Bank(), presenter.PrepayLoan(chosen.Amount));
            });
            Pieces.AppButton(card, _brand, presenter.Text("ui.credito.pensarlo"), false, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseCard();
            });
            PlaceCard();
        }

        /// <summary>La carta al centro: fondo oscurecido y bloqueado, el logo de tu banco y de qué se trata.</summary>
        private RectTransform OpenCard(string title)
        {
            _cardKept = _card != null && _cardScroll != null ? _cardScroll.content.anchoredPosition.y : 0f;
            CloseCard();
            _card = UiFactory.Overlay(_layer!, "Carta del banco", Theme.MomentShade);
            VerticalLayoutGroup shade = _card.gameObject.AddComponent<VerticalLayoutGroup>();
            shade.childControlWidth = true;
            shade.childControlHeight = true;
            shade.childForceExpandWidth = true;
            shade.childForceExpandHeight = true;
            RectTransform scroll = UiFactory.ScrollColumn(_card, "Carta", 48, 22);
            ((RectTransform)scroll.parent!.parent!).GetComponent<Image>().color = Color.clear;
            scroll.GetComponent<VerticalLayoutGroup>().padding.top = 160;
            _cardScroll = scroll.GetComponentInParent<ScrollRect>();

            RectTransform card = Pieces.MomentBox(scroll, _brand.Screen, _brand.Accent);
            card.GetComponent<VerticalLayoutGroup>().spacing = 22;
            RectTransform top = Row(card, "Arriba", 18);
            Pieces.AppLogo(top, _brand.Id, 72f);
            UiFactory.Label(top, title, TextSize.Subtitle, _brand.Ink, FontStyles.Normal, Face.Title).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return card;
        }

        private void CloseCard()
        {
            if (_card != null)
            {
                _card.gameObject.SetActive(false);
                Object.Destroy(_card.gameObject);
                _card = null;
            }
        }

        /// <summary>
        /// Una carta más larga que la pantalla se abre arriba, con su título; si solo elegiste otra opción,
        /// se queda donde estaba.
        /// </summary>
        private void PlaceCard()
        {
            if (_card == null || _cardScroll == null)
            {
                return;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_card);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_cardScroll.content);
            _cardScroll.StopMovement();
            float longest = Mathf.Max(0f, _cardScroll.content.rect.height - _cardScroll.viewport.rect.height);
            _cardScroll.content.anchoredPosition = new Vector2(0f, Mathf.Min(_cardKept, longest));
        }

        /// <summary>Una opción de la carta: su nombre, ✓ lo que ganas y ▲ lo que pierdes. Al tocarla queda marcada; confirma el botón.</summary>
        private void CardOption(RectTransform card, int index, string title, string gain, string loss, System.Action again, string saving = "", bool saves = true)
        {
            bool chosen = index == _cardChoice;
            RectTransform box = Pieces.MomentBox(card, _brand.Card, chosen ? _brand.Accent : _brand.Border);
            UiFactory.Label(box, title, TextSize.Emphasis, _brand.Ink, FontStyles.Bold);
            var gains = new List<string> { gain };
            var losses = new List<string> { loss };
            if (saving.Length > 0)
            {
                (saves ? gains : losses).Insert(0, saving);
            }

            Pieces.MomentChips(box, gains, losses);
            Image image = box.GetComponent<Image>();
            image.raycastTarget = true;
            Button button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                _cardChoice = index;
                again();
            });
        }
    }
}
