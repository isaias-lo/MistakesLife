#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>La primera pantalla de Tu dinero: la mesa, tu mes, la propuesta del mes y tus verbos.</summary>
    public sealed partial class MoneyScreen
    {
        private const float PhotoHeight = 880f;

        // El último pago que ya cayó a la mesa: el sobre cae una sola vez por cada uno.
        private string _paymentSeen = string.Empty;

        private void DrawTable(LifePresenter presenter, bool moving)
        {
            MoneyTableView table = presenter.MoneyTable();
            MoneyView money = presenter.Money();

            // La mesa en 3D, de lado a lado; cada cosa lleva su etiqueta y se toca entera.
            RectTransform frame = UiFactory.Child(_top, "Mesa");
            LayoutElement size = frame.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = PhotoHeight;
            size.flexibleWidth = 1f;
            _table ??= new MoneyTablePhoto(_scene);
            RawImage photo = frame.gameObject.AddComponent<RawImage>();
            photo.texture = _table.Build(table, (int)UiWidth, (int)PhotoHeight);
            photo.raycastTarget = false;
            foreach (MoneyThingView thing in table.Things)
            {
                if (_table.Area(thing.Id) is Rect area)
                {
                    string id = thing.Id;
                    Pieces.TableTag(frame, area, thing, () => OpenThing(id));
                }
            }

            RectTransform bar = Pieces.SoftTop(frame, presenter.Text("ui.dinero.titulo"), () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            }, overScene: true);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = Vector2.one;
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, 170f);
            bar.anchoredPosition = Vector2.zero;
            TextMeshProUGUI amount = Pieces.AmountPill(bar, table.BalanceLabel, money.Balance < 0, () => OpenBalance(table, money));

            // El sueldo cae a la mesa (idea 2): una vez por pago, y al llegar el monto sube contando.
            if (moving && table.PaymentKey.Length > 0 && table.PaymentKey != _paymentSeen)
            {
                _paymentSeen = table.PaymentKey;
                DropSalary(photo, amount, presenter, money);
            }

            RectTransform? gone = Pieces.MonthCard(_body, table.Month);
            if (moving && gone != null)
            {
                float share = Mathf.Clamp01((float)table.Month.GoneShare);
                Moves.Run(gone.gameObject, 0.6f, t => gone.anchorMax = new Vector2(share * t, 1f), 0.2f);
            }

            if (table.Proposal is MoneyProposalView proposal)
            {
                Pieces.ProposalCard(_body, presenter.Text("ui.mesa.para_este_mes"), Drawing(proposal.Door.Target), proposal, () => Go(proposal.Door.Target, proposal.BudgetItemId));
            }

            DrawVerbs(table);

            // Lo que no es de todos los meses queda junto, en una sola fila.
            if (presenter.MoneyActions().Count > 0 || presenter.Shields() != null)
            {
                Pieces.MoneyRow(_body, "\U0001F6E1", presenter.Text("ui.mesa.mas"), presenter.Text("ui.mesa.mas.nota"), false, false, () => OpenMore());
            }
        }

        private const float UiWidth = 1080f;

        /// <summary>Tres verbos en una fila; si no hay propuesta o algo está cerrado, van en filas con lo que encuentras ahí.</summary>
        private void DrawVerbs(MoneyTableView table)
        {
            bool rows = table.Proposal == null || table.Doors.Count < 3 || table.Doors.Any(d => d.Locked.Length > 0);
            if (!rows)
            {
                RectTransform line = Pieces.TileRow(_body);
                foreach (MoneyDoorView door in table.Doors)
                {
                    string target = door.Target;
                    Pieces.VerbTile(line, Drawing(target), door.Label, () => Go(target));
                }

                return;
            }

            for (int i = 0; i < table.Doors.Count; i++)
            {
                MoneyDoorView door = table.Doors[i];
                bool locked = door.Locked.Length > 0;
                Pieces.MoneyRow(_body, Drawing(door.Target), door.Label, locked ? door.Locked : door.Note, i == 0 && table.Proposal == null && !locked, locked, () => Go(door.Target));
            }
        }

        private static string Drawing(string target) => target switch
        {
            MoneyDoorView.Spend => "\u2702",
            MoneyDoorView.Bank => "\U0001F3E6",
            MoneyDoorView.Salary => "\U0001F4B5",
            MoneyDoorView.Savings => "\U0001F437",
            MoneyDoorView.Jobs => "\U0001F4BC",
            MoneyDoorView.Cards => "\U0001F4B3",
            _ => "\U0001F4B8",
        };

        private void DropSalary(RawImage photo, TextMeshProUGUI amount, LifePresenter presenter, MoneyView money)
        {
            decimal before = money.Balance - money.LastIncome;
            bool landed = false;
            Moves.Run(photo.gameObject, 0.75f, eased =>
            {
                if (landed)
                {
                    return;
                }

                // El avance llega frenando; una cosa que cae acelera: se da vuelta la curva.
                float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(eased), 1f / 3f);
                _table?.DropEnvelope(t);
                if (eased < 1f)
                {
                    amount.text = presenter.MoneyText(before);
                    return;
                }

                landed = true;
                Sounds.Play(Sound.Clipping);
                Moves.Count(amount, before, money.Balance, presenter.MoneyText);
            }, 0.25f);
        }

        /// <summary>Adónde lleva cada verbo: una ventanita, tu banco en esa parte, o la app de empleo.</summary>
        private void Go(string target, string budgetItem = "")
        {
            LifePresenter presenter = _presenter!;
            switch (target)
            {
                case MoneyDoorView.Spend:
                    Sounds.Play(Sound.PencilTap);
                    OpenSpend(budgetItem);
                    break;
                case MoneyDoorView.Salary:
                    OpenThing(MoneyThingView.Salary);
                    break;
                case MoneyDoorView.Jobs:
                    Sounds.Play(Sound.PageTurn);
                    Close();
                    OpenJobs?.Invoke(presenter);
                    break;
                case MoneyDoorView.Bank:
                    Sounds.Play(Sound.PageTurn);
                    CloseSheet();
                    OpenBank?.Invoke(presenter);
                    break;
                default:
                    Sounds.Play(Sound.PageTurn);
                    CloseSheet();
                    OpenBankAt?.Invoke(presenter, target);
                    break;
            }
        }
    }
}
