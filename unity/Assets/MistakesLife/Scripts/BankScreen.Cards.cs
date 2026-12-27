#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las tarjetas de crédito en la app de tu banco (D15-3h5, bocetos aprobados el 26-12-2026): apiladas por
    /// nivel con la tuya abierta (lo que puedes gastar y lo que usaste), qué gastos le cargas, cuánto pagas del
    /// estado de cuenta (una carta al centro) y cambiarte a otra. Solo dibuja lo que da el núcleo.
    /// </summary>
    public sealed partial class BankScreen
    {
        private void DrawCards(LifePresenter presenter, CardsView cards)
        {
            // La pila: las demás asoman por arriba, de la más alta a la más simple; la tuya va abierta abajo.
            RectTransform pile = UiFactory.Column(_body, "Pila de tarjetas", 0, 6);
            foreach (CardOfferView card in cards.Cards.Where(c => !c.IsYours).OrderByDescending(c => c.Tier))
            {
                Pieces.CardEdge(pile, card.Tier, _brand.Id, card.Name, card.Approved ? card.LimitLabel : card.RequirementLabel, card.StateLabel);
            }

            CardUseView? use = cards.Use;
            CardOfferView? yours = cards.Cards.FirstOrDefault(c => c.IsYours);
            if (use != null && yours != null)
            {
                Pieces.CardOpen(pile, yours.Tier, _brand.Id, yours.Name, yours.StateLabel, presenter.Text("ui.tarjeta.puedes_gastar"), use.SpendableLabel, use.UsedShare, use.UsedLabel);
                DrawCardUse(presenter, use);
            }
            else
            {
                UiFactory.Label(_body, cards.CurrentLabel, TextSize.Body, _brand.Ink, FontStyles.Bold);
                UiFactory.Label(_body, presenter.Text("ui.tarjeta.nota"), TextSize.Note, _brand.MutedInk);
            }

            DrawCardChange(presenter, cards, use != null);
        }

        /// <summary>Cambiarte a la siguiente tarjeta que te darían o, si ninguna, lo que te falta para la próxima.</summary>
        private void DrawCardChange(LifePresenter presenter, CardsView cards, bool hasOne)
        {
            CardOfferView? next = cards.Cards.LastOrDefault(c => c.Approved);
            if (next != null)
            {
                string id = next.Id;
                RectTransform box = Pieces.AppCard(_body, _brand);
                UiFactory.Label(box, presenter.Text(hasOne ? "ui.tarjeta.cambiarte" : "ui.tarjeta.pedirla", next.Name), TextSize.Emphasis, _brand.Ink, FontStyles.Bold);
                Pieces.MomentChips(box, new[] { next.GainLabel }, new[] { next.LossLabel });
                Pieces.AppButton(box, _brand, next.RequestLabel, !hasOne, () => RequestCard(id));
                return;
            }

            int level = cards.Cards.FirstOrDefault(c => c.IsYours)?.Tier ?? -1;
            CardOfferView? wanted = cards.Cards.FirstOrDefault(c => c.Tier > level && c.Reason.Length > 0);
            if (wanted != null)
            {
                RectTransform box = Pieces.AppCard(_body, _brand);
                UiFactory.Label(box, presenter.Text(hasOne ? "ui.tarjeta.cambiarte" : "ui.tarjeta.pedirla", wanted.Name), TextSize.Emphasis, _brand.MutedInk, FontStyles.Bold);
                Pieces.BankNeed(box, _brand, wanted.Reason, false, wanted.StateLabel);
            }
        }

        /// <summary>Tu tarjeta en uso: lo que llevas y cuánto pagas, qué gastos le cargas y lo último que cargaste.</summary>
        private void DrawCardUse(LifePresenter presenter, CardUseView use)
        {
            if (use.Pay != null)
            {
                CardPayView pay = use.Pay;
                RectTransform bill = Pieces.AppCard(_body, _brand);
                if (pay.DueLabel.Length > 0)
                {
                    UiFactory.Label(bill, presenter.Text("ui.tarjeta.llevas"), TextSize.Note, _brand.MutedInk);
                    UiFactory.Label(bill, pay.DueLabel, TextSize.Amount, _brand.Ink, FontStyles.Bold, Face.Mono);
                }

                if (use.DebtLabel.Length > 0)
                {
                    UiFactory.Label(bill, "▲ " + use.DebtLabel, TextSize.Note, _brand.Bad, FontStyles.Bold);
                }

                UiFactory.Label(bill, presenter.Text(use.PaysFull ? "ui.tarjeta.hoy_pagas_todo" : "ui.tarjeta.hoy_pagas_minimo"), TextSize.Body, _brand.Ink, FontStyles.Bold);
                if (use.StatementLabel.Length > 0)
                {
                    UiFactory.Label(bill, use.StatementLabel, TextSize.Note, _brand.MutedInk);
                }

                Pieces.AppButton(bill, _brand, presenter.Text("ui.tarjeta.cambiar_pago"), !use.PaysFull, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    OpenPayCard(presenter, pay);
                });
            }

            Caption(presenter.Text("ui.tarjeta.que_cargas"));
            if (use.Expenses.Count == 0)
            {
                UiFactory.Label(_body, use.ExpensesNote, TextSize.Note, _brand.MutedInk);
            }
            else
            {
                Pieces.CardExpenses(_body, _brand, use.Expenses, expense =>
                {
                    Sounds.Play(Sound.PencilTap);
                    presenter.SetCardExpense(expense.Key, !expense.OnCard);
                    Redraw(keepScroll: true);
                });
                UiFactory.Label(_body, presenter.Text("ui.tarjeta.gastos_nota"), TextSize.Note, _brand.MutedInk);
            }

            if (use.Movements.Count > 0)
            {
                RectTransform last = Pieces.AppCard(_body, _brand);
                Pieces.AppKicker(last, _brand, presenter.Text("ui.tarjeta.compras"));
                foreach (MoneyLineView movement in use.Movements)
                {
                    Pieces.BankMovement(last, _brand, movement, false);
                }
            }
        }

        /// <summary>El estado de cuenta en una carta al centro: ¿cuánto pagas?, todo o el mínimo.</summary>
        private void OpenPayCard(LifePresenter presenter, CardPayView pay)
        {
            _cardChoice = presenter.Cards()?.Use?.PaysFull ?? true ? 0 : 1;
            DrawPayCard(presenter, pay);
        }

        private void DrawPayCard(LifePresenter presenter, CardPayView pay)
        {
            RectTransform card = OpenCard(presenter.Text("ui.tarjeta.titulo"));
            if (pay.DueLabel.Length > 0)
            {
                Pieces.Receipt(card, presenter.Text("ui.tarjeta.llevas"), null, new (string, string, bool, UnityEngine.Events.UnityAction?)[0],
                    (presenter.Text("ui.tarjeta.todo"), pay.DueLabel, false), null);
            }

            UiFactory.Label(card, presenter.Text("ui.tarjeta.cuanto_pagas"), TextSize.Title, _brand.Ink, FontStyles.Normal, Face.Title);
            CardOption(card, 0, Priced(presenter.Text("ui.tarjeta.todo"), pay.DueLabel), pay.FullGain, pay.FullLoss, () => DrawPayCard(presenter, pay));
            CardOption(card, 1, Priced(presenter.Text("ui.tarjeta.minimo"), pay.MinimumLabel), pay.MinimumGain, pay.MinimumLoss, () => DrawPayCard(presenter, pay));
            if (pay.Projection.Length > 0)
            {
                RectTransform note = Pieces.MomentBox(card, _brand.Card, _brand.Bad);
                UiFactory.Label(note, pay.Projection, TextSize.Body, _brand.Ink);
            }

            Pieces.AppButton(card, _brand, presenter.Text(_cardChoice == 0 ? "ui.tarjeta.pagar_todo_boton" : "ui.tarjeta.pagar_minimo_boton"), true, () =>
            {
                Sounds.Play(Sound.Register);
                presenter.SetCardPaysFull(_cardChoice == 0);
                CloseCard();
                Redraw(keepScroll: true);
            });
            PlaceCard();
        }

        private static string Priced(string title, string amount) => amount.Length > 0 ? title + ": " + amount : title;
    }
}
