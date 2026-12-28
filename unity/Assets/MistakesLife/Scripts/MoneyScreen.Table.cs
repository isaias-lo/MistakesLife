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
        // Lo que ocupan los cuadros de abajo; la mesa se queda con el resto, como en el boceto.
        private const float BelowTable = 770f;
        private const float BelowTableTall = 940f;
        private const float BelowTableRows = 980f;
        private const float TallScreen = 1900f;
        private const float SmallestTable = 880f;
        private const float BiggestTable = 1290f;

        private float TableHeight(bool rows)
        {
            float screen = ((RectTransform)_parent).rect.height - _layer!.offsetMin.y;
            return Mathf.Clamp(screen - (screen < TallScreen ? BelowTable : rows ? BelowTableRows : BelowTableTall), SmallestTable, BiggestTable);
        }

        // El último pago que ya cayó a la mesa: el sobre cae una sola vez por cada uno.
        private string _paymentSeen = string.Empty;

        private void DrawTable(LifePresenter presenter, bool moving)
        {
            MoneyTableView table = presenter.MoneyTable();
            MoneyView money = presenter.Money();

            // La mesa en 3D, de lado a lado; cada cosa lleva su etiqueta y se toca entera.
            RectTransform frame = UiFactory.Child(_top, "Mesa");
            LayoutElement size = frame.gameObject.AddComponent<LayoutElement>();
            float height = TableHeight(table.Month.Short || table.Month.GoneShare < 0);
            size.minHeight = size.preferredHeight = height;
            size.flexibleWidth = 1f;
            _table ??= new MoneyTablePhoto(_scene);
            RawImage photo = frame.gameObject.AddComponent<RawImage>();
            photo.texture = _table.Build(table, (int)UiWidth, (int)height);
            photo.raycastTarget = false;
            foreach (MoneyThingView thing in table.Things)
            {
                if (_table.Area(thing.Id) is Rect area)
                {
                    string id = thing.Id;
                    Pieces.TableTag(frame, area, thing, () => OpenThing(id));
                }
            }

            RectTransform bar = Pieces.Line(frame, "Arriba");
            HorizontalLayoutGroup sides = bar.GetComponent<HorizontalLayoutGroup>();
            sides.padding = new RectOffset(38, 38, 0, 0);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = Vector2.one;
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, 140f);
            bar.anchoredPosition = new Vector2(0f, -36f);
            Pieces.TablePill(bar, presenter.Text("ui.dinero.titulo"), TextSize.Subtitle, Theme.Ink, true, () =>
            {
                Sounds.Play(Sound.WoodKnock);
                Close();
            });
            UiFactory.Child(bar, "Espacio").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            TextMeshProUGUI amount = Pieces.TablePill(bar, table.BalanceLabel, TextSize.Title, money.Balance < 0 || table.Overdue > 0 ? Theme.Bad : Theme.Ink, false, () => OpenBalance(table, money));

            // El sueldo cae a la mesa (idea 2): una vez por pago, y al llegar el monto sube contando.
            if (moving && table.PaymentKey.Length > 0 && table.PaymentKey != _paymentSeen)
            {
                _paymentSeen = table.PaymentKey;
                DropSalary(photo, amount, presenter, money);
            }

            if (table.Month.Short || table.Month.GoneShare < 0)
            {
                // Un mes difícil o sin sueldo: la frase y las salidas, la que más conviene primero.
                Pieces.TableHeadline(_body, table.Month);
                DrawExits(table);
            }
            else
            {
                RectTransform gone = Pieces.MonthCard(_body, table.Month);
                if (moving)
                {
                    float share = Mathf.Clamp01((float)table.Month.GoneShare);
                    Moves.Run(gone.gameObject, 0.6f, t => gone.anchorMax = new Vector2(share * t, 1f), 0.2f);
                }

                if (table.Proposal is MoneyProposalView proposal)
                {
                    Pieces.ProposalCard(_body, Drawing(proposal.Door.Target), proposal.Short.Length > 0 ? proposal.Short : proposal.Title, proposal.Door.Label,
                        () => Go(proposal.Door.Target, proposal.BudgetItemId));
                }

                RectTransform line = Pieces.TileRow(_body);
                foreach (MoneyDoorView door in table.Doors)
                {
                    string target = door.Target;
                    Pieces.VerbTile(line, Drawing(target), door.Label, () => Go(target));
                }
            }

            // Lo que no es de todos los meses queda junto, en una sola fila.
            if (presenter.MoneyActions().Count > 0 || presenter.Shields() != null)
            {
                Pieces.MoneyRow(_body, "banco.reclamo", presenter.Text("ui.mesa.mas"), presenter.Text("ui.mesa.mas.nota"), false, () => OpenMore());
            }
        }

        private const float UiWidth = 1080f;

        /// <summary>Hasta tres salidas en filas: primero la de la propuesta, con lo que logras; después las demás.</summary>
        private void DrawExits(MoneyTableView table)
        {
            int left = 3;
            if (table.Proposal is MoneyProposalView proposal)
            {
                string note = proposal.Short.Length > 0 ? proposal.Short : proposal.Door.Note.Length > 0 ? proposal.Door.Note : proposal.Title;
                Pieces.MoneyRow(_body, Drawing(proposal.Door.Target), proposal.Door.Label, note, false, () => Go(proposal.Door.Target, proposal.BudgetItemId));
                left--;
            }

            foreach (MoneyDoorView door in table.Doors.Take(left))
            {
                bool locked = door.Locked.Length > 0;
                Pieces.MoneyRow(_body, Drawing(door.Target), door.Label, locked ? door.Locked : door.Note, locked, () => Go(door.Target));
            }
        }

        private static string Drawing(string target) => target switch
        {
            MoneyDoorView.Spend => "mesa.gastar",
            MoneyDoorView.Bank or MoneyDoorView.Loan => "mesa.banco",
            MoneyDoorView.Salary => "banco.gastos",
            MoneyDoorView.Savings => "banco.guardar",
            MoneyDoorView.Jobs => Icons.Work,
            MoneyDoorView.Cards => "banco.tarjeta",
            _ => "banco.pedir",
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
