#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El ahorro en la app de tu banco (D15-3h5, bocetos aprobados el 26-12-2026): lo que tienes guardado, cada
    /// meta con su objeto en 3D y lo que lleva, las que puedes empezar, dónde guardarlas (con lo que gana cada
    /// una en un año) y cuánto se aparta del sueldo. Solo dibuja lo que da el núcleo.
    /// </summary>
    public sealed partial class BankScreen
    {
        // Al abrir una meta: dónde la guardas y por cuánto tiempo (null y 0 = lo que conviene).
        private string? _pickedProduct;
        private int _pickedTerm;

        private void DrawSavings(LifePresenter presenter, SavingsView savings)
        {
            SavingsGoalKindView? opening = _openingGoal == null ? null : savings.NewGoals.FirstOrDefault(g => g.Id == _openingGoal);
            if (opening != null)
            {
                DrawSavingsChooser(presenter, savings, opening);
                return;
            }

            if (savings.SavedLabel.Length > 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.ahorro.tienes_guardado"), TextSize.Body, _brand.MutedInk);
                UiFactory.Label(_body, savings.SavedLabel, TextSize.ScreenTitle, _brand.Ink, FontStyles.Bold, Face.Mono);
            }
            else
            {
                UiFactory.Label(_body, savings.TotalLabel, TextSize.Emphasis, _brand.Ink, FontStyles.Bold);
            }

            if (_savingsNote.Length > 0)
            {
                RectTransform note = Pieces.MomentBox(_body, _brand.Card, _savingsNoteGood ? _brand.Good : _brand.Bad);
                UiFactory.Label(note, (_savingsNoteGood ? "✓ " : "▲ ") + _savingsNote, TextSize.Body, _savingsNoteGood ? _brand.Good : _brand.Bad, FontStyles.Bold);
            }

            foreach (SavingsGoalView goal in savings.Goals)
            {
                DrawSavingsGoal(presenter, goal);
            }

            if (savings.NewGoals.Count > 0)
            {
                Caption(presenter.Text("ui.ahorro.nueva"));
                foreach (SavingsGoalKindView kind in savings.NewGoals)
                {
                    string id = kind.Id;
                    string detail = string.Join(" ", new[] { kind.Note, kind.ReachLabel }.Where(t => t.Length > 0));
                    Pieces.SavingsNewGoal(_body, _brand, kind.Id, kind.Name, kind.TargetLabel, detail, () =>
                    {
                        Sounds.Play(Sound.PageTurn);
                        _openingGoal = id;
                        _pickedProduct = null;
                        _savingsNote = string.Empty;
                        Redraw();
                    });
                }
            }

            // Apartar del sueldo apenas llega.
            Caption(presenter.Text("ui.ahorro.apartar"));
            RectTransform apart = Pieces.AppCard(_body, _brand);
            RectTransform rates = Row(apart, "Apartar", 10);
            foreach (SavingsAsideView aside in savings.AsideOptions)
            {
                double rate = aside.Rate;
                PickChip(rates, aside.Label, aside.Selected, () =>
                {
                    presenter.SetSavingsAside(rate);
                    _savingsNote = string.Empty;
                });
            }

            if (savings.AsideLabel.Length > 0)
            {
                UiFactory.Label(apart, savings.AsideLabel, TextSize.Note, _brand.Ink);
            }

            Pieces.MomentChips(apart, savings.AsideGains, savings.AsideLosses);
        }

        /// <summary>Una meta tuya: su objeto, lo que lleva, para cuánto te alcanza, y poner, sacar o cerrarla.</summary>
        private void DrawSavingsGoal(LifePresenter presenter, SavingsGoalView goal)
        {
            int id = goal.Id;
            RectTransform card = Pieces.SavingsGoal(_body, _brand, goal.KindId, goal.Name, goal.BalanceLabel, goal.TargetLabel, goal.Percent);
            foreach (string line in new[] { goal.MonthsLabel, goal.Status }.Where(t => t.Length > 0))
            {
                UiFactory.Label(card, line, TextSize.Body, _brand.Ink, FontStyles.Bold);
            }

            UiFactory.Label(card, goal.Detail, TextSize.Note, _brand.MutedInk);
            if (goal.Deposits.Count > 0)
            {
                Pieces.AppButton(card, _brand, presenter.Text("ui.ahorro.poner_mas"), true, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _cardChoice = 0;
                    DrawDepositCard(presenter, goal);
                });
            }

            if (goal.WithdrawLabel.Length > 0)
            {
                Pieces.AppButton(card, _brand, goal.WithdrawLabel, false, () => SavingsAnswer(presenter.WithdrawFromGoal(id)));
            }

            if (goal.CanClose)
            {
                Pieces.AppButton(card, _brand, presenter.Text("ui.ahorro.cerrar"), false, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    presenter.CloseSavingsGoal(id);
                    _savingsNote = string.Empty;
                    Redraw();
                });
            }
        }

        /// <summary>¿Cuánto guardas? Una carta al centro con los montos que alcanzan.</summary>
        private void DrawDepositCard(LifePresenter presenter, SavingsGoalView goal)
        {
            _cardChoice = Mathf.Min(_cardChoice, goal.Deposits.Count - 1);
            RectTransform card = OpenCard(goal.Name);
            UiFactory.Label(card, presenter.Text("ui.ahorro.cuanto_pones"), TextSize.Title, _brand.Ink, FontStyles.Normal, Face.Title);
            for (int i = 0; i < goal.Deposits.Count; i++)
            {
                SavingsAmountView deposit = goal.Deposits[i];
                CardOption(card, i, deposit.Label, deposit.GainLabel, deposit.LossLabel, () => DrawDepositCard(presenter, goal));
            }

            SavingsAmountView chosen = goal.Deposits[_cardChoice];
            Pieces.AppButton(card, _brand, chosen.Label, true, () =>
            {
                CloseCard();
                Haptics.Light();
                SavingsAnswer(presenter.SaveInGoal(goal.Id, chosen.Amount));
            });
            Pieces.AppButton(card, _brand, presenter.Text("ui.boton.volver"), false, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseCard();
            });
            PlaceCard();
        }

        /// <summary>¿Dónde la guardas?: los productos con su barra, lo que ganan en un año y ✓/▲. Se marca uno y se confirma abajo.</summary>
        private void DrawSavingsChooser(LifePresenter presenter, SavingsView savings, SavingsGoalKindView kind)
        {
            SavingsProductView picked = savings.Products.FirstOrDefault(p => p.Id == (_pickedProduct ?? kind.ProductId)) ?? savings.Products[0];
            if (picked.TermsDays.Count > 0 && !picked.TermsDays.Contains(_pickedTerm))
            {
                _pickedTerm = picked.TermsDays[picked.TermsDays.Count - 1];
            }

            Pieces.SavingsHead(_body, _brand, kind.Id, presenter.Text("ui.ahorro.donde", kind.Name), savings.ExampleLabel);
            foreach (SavingsProductView product in savings.Products)
            {
                string id = product.Id;
                RectTransform box = Pieces.SavingsProduct(_body, _brand, product, product == picked, product.Id == kind.ProductId, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    _pickedProduct = id;
                    Redraw(keepScroll: true);
                });
                if (product == picked && product.TermsDays.Count > 0)
                {
                    UiFactory.Label(box, presenter.Text("ui.ahorro.cuanto_tiempo"), TextSize.Note, _brand.MutedInk);
                    RectTransform terms = Row(box, "Plazos", 10);
                    foreach (int days in product.TermsDays)
                    {
                        int term = days;
                        PickChip(terms, presenter.TermLabel(term), term == _pickedTerm, () => _pickedTerm = term);
                    }
                }
            }

            if (savings.DifferenceLabel.Length > 0)
            {
                RectTransform note = Pieces.MomentBox(_body, _brand.Card, _brand.Accent);
                UiFactory.Label(note, savings.DifferenceLabel, TextSize.Body, _brand.Ink);
            }

            Pieces.AppButton(_body, _brand, picked.SaveLabel, true, () =>
            {
                int term = picked.TermsDays.Count > 0 ? _pickedTerm : 0;
                _openingGoal = null;
                _pickedProduct = null;
                SavingsAnswer(presenter.OpenSavingsGoal(kind.Id, picked.Id, term));
            });
            Pieces.AppButton(_body, _brand, presenter.Text("ui.boton.volver"), false, () =>
            {
                Sounds.Play(Sound.PageTurn);
                _openingGoal = null;
                Redraw();
            });
        }

        /// <summary>Un botón chico para elegir dentro de una caja: el elegido lleva ✓ y va lleno; no te saca de donde estabas.</summary>
        private void PickChip(Transform parent, string text, bool selected, System.Action select)
        {
            Button chip = UiFactory.MakeButton(parent, selected ? "✓ " + text : text, selected ? _brand.Accent : _brand.Screen, selected ? _brand.AccentInk : _brand.Ink, () =>
            {
                Sounds.Play(Sound.PencilTap);
                select();
                Redraw(keepScroll: true);
            }, TextSize.Note, 0, 18);
            chip.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
        }
    }
}
