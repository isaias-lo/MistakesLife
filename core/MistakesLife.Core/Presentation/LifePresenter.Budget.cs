using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu presupuesto con vida (D15-3h2, bocetos aprobados por Isaias el 04-12-2026): el anillo
    /// de tu sueldo, cada gasto como una fila que solo muestra lo que elegiste, la hoja de
    /// decisión con sus fichas y el comprobante con timbre. Elegir pesa: cada cambio rige desde
    /// el mes siguiente y cada gasto se cambia una vez al mes (ver <see cref="BudgetRules"/>).
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Eliges esa opción en tu presupuesto: una compra del súper o una opción de un servicio
        /// que se cambia aquí. Si cambias lo que tenías, rige desde el mes siguiente, queda en tu
        /// diario y ese gasto no se puede volver a cambiar este mes. Devuelve el comprobante, o
        /// null si ya tenías esa opción. Es un error si no está en tu presupuesto o si ese gasto
        /// ya se cambió este mes.
        /// </summary>
        public BudgetReceiptView? SetBudgetOption(string optionId)
        {
            BudgetReceiptView? receipt = PreviewBudgetOption(optionId);
            if (receipt != null)
            {
                BudgetRules.Request(Session.World, Session.Content, Session.World.Player, optionId);
            }

            return receipt;
        }

        /// <summary>
        /// El comprobante que dejaría elegir esa opción, sin elegirla todavía: para que el jugador
        /// lo lea y confirme antes de timbrar (el cambio no se deshace en el mes). Null si ya la
        /// tiene. Los mismos errores que <see cref="SetBudgetOption"/>.
        /// </summary>
        public BudgetReceiptView? PreviewBudgetOption(string optionId)
        {
            World world = Session.World;
            Character player = world.Player;
            BudgetView? budget = Budget();
            BudgetItemView? item = budget?.Groups.SelectMany(g => g.Items).FirstOrDefault(i => i.Options.Any(o => o.Id == optionId));
            if (budget == null || item == null)
            {
                throw new ArgumentException($"'{optionId}' no se puede elegir en tu presupuesto ahora.", nameof(optionId));
            }

            BudgetOptionView take = item.Options.First(o => o.Id == optionId);
            BudgetOptionView? leave = item.Options.FirstOrDefault(o => o.Selected);
            if (take.Selected)
            {
                return null;
            }

            if (!item.CanChange)
            {
                throw new InvalidOperationException($"'{item.Id}' ya se cambió este mes: el cambio pedido rige desde el mes siguiente.");
            }

            decimal difference = (leave == null ? 0 : AmountOf(leave.PriceLabel)) - AmountOf(take.PriceLabel);
            decimal left = (AmountOf(budget.LeftLabel) * (budget.Short ? -1 : 1)) + difference;
            string journal = BudgetRules.JournalOf(item.Id);
            return new BudgetReceiptView(
                item.Label,
                leave == null ? string.Empty : leave.Label + " · " + leave.PriceLabel,
                take.Label + " · " + take.PriceLabel,
                difference == 0 ? string.Empty : (difference > 0 ? "+" : "-") + MoneyLabel(Math.Abs(difference)),
                difference > 0,
                budget.LeftPercent < 0 ? string.Empty : left < 0 ? "-" + MoneyLabel(-left) : MoneyLabel(left),
                HasText(optionId + ".ganas") ? T(optionId + ".ganas") : string.Empty,
                T(Session.Content.MailsForJournal(journal).Count > 0 ? "ui.presupuesto.timbre.contratado" : "ui.presupuesto.timbre.decidido"),
                leave != null ? Text("ui.presupuesto.rige_desde", T("ui.mes." + NextMonth(world.Date)), leave.Label) : T("ui.presupuesto.rige_ya"),
                leave != null ? T(journal) : string.Empty);
        }

        /// <summary>Un gasto con sus opciones: cada una con su precio, lo que ganas y lo que pierdes.</summary>
        private BudgetItemView BudgetItem(string id, string label, IReadOnlyList<string> optionIds, IReadOnlyDictionary<string, decimal> prices, string? chosen, decimal income, string? icon)
        {
            World world = Session.World;
            Character player = world.Player;
            string? pending = player.PendingBudget.TryGetValue(id, out string? asked) && prices.ContainsKey(asked) ? asked : null;
            var options = new List<BudgetOptionView>();
            foreach (string optionId in optionIds)
            {
                var gains = new List<string>();
                var losses = new List<string>();
                string year = string.Empty;
                if (chosen != null && optionId != chosen)
                {
                    // Comparada con lo que pagas hoy: cuánto ahorras o cuánto más pagas al mes y al año.
                    decimal diff = prices[optionId] - prices[chosen];
                    if (diff < 0)
                    {
                        gains.Add(Text("ui.presupuesto.ahorras", MoneyLabel(-diff)));
                    }
                    else if (diff > 0)
                    {
                        losses.Add(Text("ui.presupuesto.pagas_mas", MoneyLabel(diff)));
                    }

                    year = diff == 0 ? string.Empty : Text("ui.presupuesto.al_ano", MoneyLabel(Math.Abs(diff) * 12));
                }

                // Lo que de verdad pasa en el juego con ella (Economy.HouseholdChoiceRules y sus momentos).
                // Cada opción dice lo que gana, lo que pierde o las dos cosas (en lang/, ".ganas" y ".pierdes").
                if (HasText(optionId + ".ganas"))
                {
                    gains.Add(T(optionId + ".ganas"));
                }

                if (HasText(optionId + ".pierdes"))
                {
                    losses.Add(T(optionId + ".pierdes"));
                }

                options.Add(new BudgetOptionView(optionId, T(optionId + ".corto"), MoneyLabel(prices[optionId]), gains, losses, optionId == chosen)
                {
                    YearLabel = year,
                    Pending = optionId == pending,
                });
            }

            var item = new BudgetItemView(id, label, chosen == null ? T("ui.presupuesto.sin_elegir") : MoneyLabel(prices[chosen]), string.Empty, options)
            {
                CanChange = BudgetRules.CanChange(player, id),
                Question = HasText("ui.mesa.pregunta." + id) ? T("ui.mesa.pregunta." + id) : label,
                Icon = icon ?? string.Empty,
            };
            if (chosen != null)
            {
                item.CurrentLabel = T(chosen + ".corto");
                item.Gains = HasText(chosen + ".ganas") ? new[] { T(chosen + ".ganas") } : Array.Empty<string>();
                item.Losses = HasText(chosen + ".pierdes") ? new[] { T(chosen + ".pierdes") } : Array.Empty<string>();
                item.ShareLabel = prices[chosen] > 0 ? ShareLabel(prices[chosen], income) : string.Empty;
                item.SinceLabel = player.BudgetSince.TryGetValue(id, out int since) ? SinceLabel(world.Date.TotalWeeks - since) : string.Empty;
            }

            if (pending != null)
            {
                string month = T("ui.mes." + NextMonth(world.Date));
                item.PendingLabel = Text("ui.presupuesto.pendiente", month, T(pending + ".corto"), MoneyLabel(prices[pending]));
                item.LockNote = Text("ui.presupuesto.ya_cambiaste", month);
            }

            return item;
        }

        /// <summary>El anillo de tu sueldo: un tramo por grupo con gasto, lo apartado y lo que te queda.</summary>
        private void DressBudget(BudgetView view, IReadOnlyDictionary<string, decimal> spentBy, decimal income, decimal left)
        {
            if (income <= 0)
            {
                return;
            }

            // Si gastas más que tu sueldo, el anillo se reparte entre lo que gastas y no queda tramo libre.
            decimal whole = Math.Max(income, income - left);
            var slices = new List<BudgetSliceView>();
            foreach (string group in BudgetGroups)
            {
                if (spentBy[group] > 0)
                {
                    slices.Add(new BudgetSliceView(group, Text("ui.presupuesto.tramo", T("ui.presupuesto.grupo." + group), PercentOf(spentBy[group], income)), (double)(spentBy[group] / whole)));
                }
            }

            view.LeftPercent = left > 0 ? PercentOf(left, income) : 0;
            if (left > 0)
            {
                slices.Add(new BudgetSliceView(BudgetSliceView.LeftId, Text("ui.presupuesto.tramo", T("ui.presupuesto.tramo.queda"), view.LeftPercent), (double)(left / whole)));
            }

            view.Slices = slices;
        }

        private static int PercentOf(decimal part, decimal whole) => (int)Math.Round(part * 100 / whole, MidpointRounding.AwayFromZero);

        /// <summary>El mes que viene, de 1 a 12.</summary>
        private static int NextMonth(GameDate date) => (date.Month % 12) + 1;

        /// <summary>"Elegido este mes", "Elegido hace 8 meses", "Elegido hace 3 años".</summary>
        private string SinceLabel(int weeks)
        {
            int months = weeks * 12 / GameDate.WeeksPerYear;
            return months <= 0 ? T("ui.presupuesto.desde.este_mes")
                : months == 1 ? T("ui.presupuesto.desde.un_mes")
                : months < 24 ? Text("ui.presupuesto.desde.meses", months)
                : Text("ui.presupuesto.desde.anos", months / 12);
        }

        /// <summary>"$143.276" a 143276 (los montos del presupuesto no llevan decimales).</summary>
        private static decimal AmountOf(string label)
        {
            string digits = new string(label.Where(char.IsDigit).ToArray());
            return digits.Length == 0 ? 0 : decimal.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
