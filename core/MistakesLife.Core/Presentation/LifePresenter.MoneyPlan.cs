using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que viene con tu plata (ideas 21 a 24 de Dinero, aprobadas por Isaias el 06-12-2026): tu
    /// colchón en meses, tu mes contra el anterior, tus deudas con cuenta regresiva y lo que se cobra
    /// el mes que viene. Solo meses y años, nunca días (regla de tiempo). Nada se calcula aparte: sale
    /// de los movimientos de tu cuenta, de tus deudas y de los mismos cobros que hace el núcleo.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Los meses de gastos que recomiendan tener guardados para una emergencia: de tres a seis
        /// (CMF Educa, "fondo de emergencia"). Con seis la barra del colchón queda llena.
        /// </summary>
        public const int CushionRecommendedMonths = 6;

        /// <summary>Desde cuántos meses tu colchón está bien (lo mínimo que recomiendan).</summary>
        public const int CushionFineMonths = 3;

        /// <summary>Lo que sale de la cuenta pero no es gasto: plata que guardas, inviertes o te devuelven.</summary>
        private static readonly string[] NotSpending =
        {
            SavingsRules.DepositMovement, SavingsRules.AsideMovement, StockMarketRules.BuyMovement,
            SigningRules.DownPaymentMovement, PaperworkRules.DepositMovement, "movimiento.garantia",
        };

        /// <summary>Le pone a Tu dinero las ideas 21 a 24.</summary>
        private void PlanMoney(MoneyView view, Character player, decimal spent)
        {
            GameDate today = Session.World.Date;
            FillCushion(view, player, spent);
            FillTrend(view, player, today);

            // El mes que viene se cobra lo de siempre; si hoy es la primera semana, se cobra esta.
            int dueKey = MonthKey(today) + (today.IsFirstWeekOfMonth ? 0 : 1);
            FillDebtPlans(view, player, dueKey);
            FillDue(view, player, dueKey);
        }

        private static int MonthKey(GameDate date) => (date.Year * 12) + date.Month - 1;

        /// <summary>Idea 21: cuántos meses vives con lo que tienes si te quedas sin sueldo.</summary>
        private void FillCushion(MoneyView view, Character player, decimal spent)
        {
            if (spent <= 0)
            {
                return;
            }

            decimal months = Math.Max(0, player.Money) / spent;
            int whole = (int)Math.Floor(months);
            view.CushionLabel = whole == 0 ? T("ui.dinero.colchon.menos") : MonthsSpan(whole);
            view.CushionLevel = whole < 1 ? MoneyView.CushionShort : whole < CushionFineMonths ? MoneyView.CushionTight : MoneyView.CushionFine;
            view.CushionWord = T("ui.dinero.colchon." + view.CushionLevel);
            view.CushionShare = (double)Math.Min(1m, months / CushionRecommendedMonths);
        }

        /// <summary>"1 mes", "5 meses", "1 año y 3 meses", "2 años".</summary>
        private string MonthsSpan(int months)
        {
            if (months < 12)
            {
                return months == 1 ? T("ui.dinero.un_mes") : Text("ui.dinero.meses", months);
            }

            int years = months / 12;
            string head = years == 1 ? T("ui.dinero.un_ano") : Text("ui.dinero.anos", years);
            int rest = months % 12;
            return rest == 0 ? head : Text("ui.dinero.y", head, rest == 1 ? T("ui.dinero.un_mes") : Text("ui.dinero.meses", rest));
        }

        /// <summary>
        /// Idea 22: lo que gastaste el último mes completo contra el anterior, con lo que más cambió.
        /// Solo si tu cuenta ya existía los dos meses enteros.
        /// </summary>
        private void FillTrend(MoneyView view, Character player, GameDate today)
        {
            BankAccount? account = player.Account;
            int last = MonthKey(today) - 1;
            int before = last - 1;
            if (account == null || MonthKey(account.Opened) >= before)
            {
                return;
            }

            Dictionary<string, decimal> SpentIn(int key) => account.Movements
                .Where(m => m.Amount < 0 && MonthKey(m.Date) == key && !NotSpending.Contains(m.Id))
                .GroupBy(m => m.Id)
                .ToDictionary(g => g.Key, g => -g.Sum(m => m.Amount));

            Dictionary<string, decimal> now = SpentIn(last);
            Dictionary<string, decimal> then = SpentIn(before);
            decimal total = now.Values.Sum();
            decimal previous = then.Values.Sum();
            if (previous <= 0 || total <= 0)
            {
                return;
            }

            int percent = (int)Math.Round((total - previous) * 100 / previous, MidpointRounding.AwayFromZero);
            string month = T("ui.mes." + ((last % 12) + 1));
            string other = T("ui.mes." + ((before % 12) + 1));
            view.TrendDirection = Math.Sign(percent);
            view.TrendLabel = percent == 0 ? Text("ui.dinero.mes_contra.igual", Capitalized(month), other)
                : Text(percent > 0 ? "ui.dinero.mes_contra.mas" : "ui.dinero.mes_contra.menos", Capitalized(month), Math.Abs(percent), other);

            // Lo que más cambió, en la misma dirección que el total.
            string? moved = now.Keys.Union(then.Keys)
                .Select(id => (Id: id, Change: (now.TryGetValue(id, out decimal a) ? a : 0) - (then.TryGetValue(id, out decimal b) ? b : 0)))
                .Where(c => percent >= 0 ? c.Change > 0 : c.Change < 0)
                .OrderByDescending(c => Math.Abs(c.Change))
                .Select(c => c.Id)
                .FirstOrDefault();
            if (percent != 0 && moved != null)
            {
                BankMovement sample = account.Movements.Last(m => m.Id == moved && m.Amount < 0);
                view.TrendNote = Text(percent > 0 ? "ui.dinero.mes_contra.subio" : "ui.dinero.mes_contra.bajo", MovementLine(sample).Label);
            }
        }

        /// <summary>Idea 23: cada deuda con cuántas cuotas llevas, cuántas faltan y cuándo terminas.</summary>
        private void FillDebtPlans(MoneyView view, Character player, int dueKey)
        {
            DebtsDefinition? rules = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Debts;
            double index = player.Residence == null ? 1 : Session.World.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            var plans = new List<DebtPlanView>();
            foreach (Debt debt in player.Debts.Where(d => d.Balance > 0))
            {
                DebtTypeDefinition? type = rules?.Type(debt.TypeId);
                string plan;
                string left = string.Empty;
                double share = -1;
                if (type?.MinimumPaymentRate != null)
                {
                    // La tarjeta y la línea no terminan solas: se paga lo que se usó.
                    plan = Text("ui.dinero.deuda.minimo", MoneyLabel(DebtSystem.PaymentOf(debt, type, index)));
                }
                else
                {
                    int remaining = Math.Max(1, debt.RemainingInstallments);
                    string end = MonthLabel(DateOfMonth(dueKey + remaining - 1));
                    bool known = debt.TotalInstallments >= remaining;
                    int paid = known ? debt.TotalInstallments - remaining : 0;
                    share = known ? (double)paid / debt.TotalInstallments : -1;
                    if (remaining == 1)
                    {
                        plan = Text("ui.dinero.deuda.ultima", end);
                    }
                    else if (known)
                    {
                        plan = Text("ui.dinero.deuda.llevas", paid, debt.TotalInstallments, end);
                    }
                    else
                    {
                        plan = Text("ui.dinero.deuda.quedan", remaining, end);
                    }

                    left = remaining == 1 ? T("ui.dinero.deuda.falta_una") : Text("ui.dinero.deuda.faltan", remaining);
                }

                if (debt.MonthsLate > 0)
                {
                    plan = Text("ui.dinero.atrasada", debt.MonthsLate) + " · " + plan;
                }

                plans.Add(new DebtPlanView(debt.TypeId, T(debt.TypeId), MoneyLabel(debt.Balance), plan, left, share, debt.MonthsLate > 0));
            }

            view.DebtPlans = plans;
        }

        /// <summary>
        /// Idea 24: lo que se cobra el mes que viene y te deja atrasado si no está la plata: las
        /// cuentas atrasadas con su recargo, el arriendo, los gastos comunes y las cuotas.
        /// </summary>
        private void FillDue(MoneyView view, Character player, int dueKey)
        {
            World world = Session.World;
            if (player.Residence == null || world.EconomyOf(player.Residence.CountryId) is not { } economy)
            {
                return;
            }

            double index = economy.PriceIndex;
            EconomyDefinition? country = Session.Content.GetCountry(player.Residence.CountryId).Economy;
            var due = new List<(string Id, string Label, decimal Amount, string Note)>();
            if (player.UnpaidBills > 0)
            {
                decimal surcharge = Math.Round(player.UnpaidBills * (decimal)(country?.Expenses?.LateSurcharge ?? 0), MidpointRounding.AwayFromZero);
                due.Add((ExpenseSystem.LateBillsLine, T(ExpenseSystem.LateBillsLine), player.UnpaidBills + surcharge,
                    surcharge > 0 ? Text("ui.dinero.vence.recargo", MoneyLabel(surcharge)) : string.Empty));
            }

            if (player.Lease != null && player.Lease.PrepaidMonths == 0)
            {
                decimal rent = ExpenseSystem.RentShare(world, Session.Content, player, index);
                if (rent > 0)
                {
                    due.Add((player.Lease.TypeId, T(player.Lease.TypeId), rent, string.Empty));
                }
            }

            decimal fees = HousingRules.RulesFor(Session.Content, player) == null ? 0 : ExpenseSystem.CommonFeesShare(world, player, index);
            if (fees > 0)
            {
                due.Add((ExpenseSystem.CommonFeesLine, T(ExpenseSystem.CommonFeesLine), fees, string.Empty));
            }

            Debt? mortgage = HomeKeysRules.Mortgage(Session.Content, player);
            foreach (Debt debt in player.Debts.Where(d => d.Balance > 0))
            {
                DebtTypeDefinition? type = country?.Debts?.Type(debt.TypeId);
                if (type == null)
                {
                    continue;
                }

                decimal payment = debt == mortgage ? HomeKeysRules.Dividend(world, Session.Content, player) : DebtSystem.PaymentOf(debt, type, index);
                if (payment > 0)
                {
                    due.Add((debt.TypeId, T(debt.TypeId), payment, debt.MonthsLate > 0 ? Text("ui.dinero.atrasada", debt.MonthsLate) : string.Empty));
                }
            }

            if (due.Count == 0)
            {
                return;
            }

            decimal total = due.Sum(d => d.Amount);
            view.DueTitle = Text("ui.dinero.vence.titulo", T("ui.mes." + ((dueKey % 12) + 1)));
            view.Due = due.Select(d => new MoneyLineView(d.Id, d.Label, "-" + MoneyLabel(d.Amount), false, d.Note)).ToList();
            view.DueShort = player.Money < total;
            if (!view.DueShort)
            {
                view.DueNote = Text("ui.dinero.vence.alcanza", MoneyLabel(total));
                return;
            }

            // Si tu sueldo llega antes del cobro, alcanza con él: se dice, sin esconder lo que falta.
            decimal missing = total - Math.Max(0, player.Money);
            bool salary = player.Job != null && player.LastPayslip != null && player.LastPayslip.Net >= missing;
            view.DueNote = missing == total
                ? Text(salary ? "ui.dinero.vence.falta_todo_sueldo" : "ui.dinero.vence.falta_todo", MoneyLabel(total))
                : Text(salary ? "ui.dinero.vence.falta_sueldo" : "ui.dinero.vence.falta", MoneyLabel(missing), MoneyLabel(total));
        }

        /// <summary>Una semana de ese mes (por su número de mes desde el año 1), para escribirlo como en todo el juego.</summary>
        private GameDate DateOfMonth(int key)
        {
            GameDate today = Session.World.Date;
            GameDate date = today.AddWeeks((int)Math.Round((key - MonthKey(today)) * GameDate.WeeksPerYear / 12.0));
            while (MonthKey(date) < key)
            {
                date = date.AddWeeks(1);
            }

            while (MonthKey(date) > key)
            {
                date = date.AddWeeks(-1);
            }

            return date;
        }
    }
}
