using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu mesa": la pantalla que resume Tu dinero. Todo sale de lo que el núcleo ya sabe (tu última liquidación,
    /// tu presupuesto, tus deudas y tu ahorro); aquí solo se elige qué mostrar y cuál es la propuesta de hoy.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos meses de gastos se dejan en la cuenta antes de decir que lo demás está quieto.</summary>
        public const int IdleMonths = 3;

        /// <summary>Con cuántas cuotas o cuentas atrasadas las boletas tapan la mesa.</summary>
        private const int ManyMonthsLate = 2;

        /// <summary>Hasta esta edad, no tener sueldo es "todavía"; después es "hoy".</summary>
        private const int FirstJobAge = 25;

        /// <summary>Un recorte más chico que esta parte de lo que se va no arregla un mes malo: no se propone como salida.</summary>
        private const decimal UsefulCut = 0.05m;

        public MoneyTableView MoneyTable()
        {
            Character player = Session.World.Player;
            MoneyView money = Money();
            BudgetView? budget = Budget();
            SavingsView? savings = Savings();
            IncomeView income = Income();
            decimal saved = player.Account?.Saved ?? 0;
            decimal gone = (budget?.Spent ?? 0) + MonthlyInstallments(player);

            var debts = player.Debts.Where(d => d.Balance > 0).ToList();
            int monthsLate = debts.Count == 0 ? 0 : debts.Max(d => d.MonthsLate);
            int overdue = monthsLate >= ManyMonthsLate || (player.UnpaidBills > 0 && monthsLate > 0) ? 2 : player.UnpaidBills > 0 || monthsLate > 0 ? 1 : 0;
            int bills = player.LastExpenses.Count(l => l.Amount > 0);

            // Lo que ya ofrece la propuesta no se repite abajo.
            MoneyProposalView? proposal = MoneyProposal(player, money, budget, savings, income, gone);
            var doors = MoneyDoors(player, budget, income, gone).Where(d => d.Target != proposal?.Door.Target).ToList();
            var view = new MoneyTableView(
                T(Header().Cash ? "ui.dinero.tienes_efectivo" : "ui.dinero.tienes"),
                MoneyText(player.Money),
                MoneyThings(player, income, savings, saved, bills, overdue),
                money.Stamp == MoneyView.StampLate && money.DueNote.Length > 0
                    ? new MoneyMonthView(T("ui.mesa.propuesta.atrasadas"), money.DueNote, -1, true)
                    : MoneyMonth(player, income.Total, gone),
                proposal,
                doors)
            {
                PiggyLevel = saved <= 0 ? 0 : gone <= 0 ? 0.25 : (double)Math.Min(1m, saved / (gone * CushionRecommendedMonths)),
                Bills = overdue > 0 ? MoneyTableView.MaxBills : Math.Min(MoneyTableView.MaxBills, bills),
                Overdue = overdue,
                CardId = player.Account?.Card ?? string.Empty,
                Loan = debts.Any(d => !IsRevolving(player, d) && !IsMortgage(player, d)),
                Goals = savings?.Goals ?? Array.Empty<SavingsGoalView>(),
            };
            if (player.Job != null && player.LastPayslip != null && player.LastPayslip.Net > 0)
            {
                view.PaymentKey = player.LastPayslip.Date.Year + "-" + player.LastPayslip.Date.Month;
            }

            return view;
        }

        /// <summary>Las cuotas de este mes de lo que debes; el dividendo no, porque ya está en tu presupuesto.</summary>
        private decimal MonthlyInstallments(Character player)
        {
            if (player.Residence == null)
            {
                return 0;
            }

            DebtsDefinition? rules = Session.Content.GetCountry(player.Residence.CountryId).Economy?.Debts;
            double index = Session.World.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            return player.Debts.Where(d => d.Balance > 0 && !IsMortgage(player, d))
                .Sum(d => rules?.Type(d.TypeId) is DebtTypeDefinition type ? DebtSystem.PaymentOf(d, type, index) : 0);
        }

        private bool IsMortgage(Character player, Debt debt) => debt == HomeKeysRules.Mortgage(Session.Content, player);

        /// <summary>Si es una deuda sin cuotas fijas (la tarjeta o la línea).</summary>
        private bool IsRevolving(Character player, Debt debt) =>
            player.Residence != null && Session.Content.GetCountry(player.Residence.CountryId).Economy?.Debts?.Type(debt.TypeId)?.MinimumPaymentRate != null;

        private IReadOnlyList<MoneyThingView> MoneyThings(Character player, IncomeView income, SavingsView? savings, decimal saved, int bills, int overdue)
        {
            var things = new List<MoneyThingView>();
            // Atrasado, la mesa es de las cuentas: el sueldo ya se fue y el chanchito vacío no ayuda.
            if (income.Total > 0 && overdue == 0)
            {
                bool salary = income.Lines[0].Id == "ui.dinero.sueldo";
                things.Add(new MoneyThingView(MoneyThingView.Salary, T(salary ? "ui.mesa.sueldo" : income.Lines[0].Id == "ui.dinero.pension" ? "ui.mesa.pension" : "ui.mesa.entra"), MoneyLabel(income.Total)));
            }
            else if (player.Account == null && player.Money > 0 && overdue == 0)
            {
                things.Add(new MoneyThingView(MoneyThingView.Cash, T("ui.mesa.efectivo"), MoneyLabel(player.Money)));
            }

            if (bills > 0 || overdue > 0)
            {
                things.Add(new MoneyThingView(MoneyThingView.Bills, T("ui.mesa.cuentas"), T(overdue > 0 ? "ui.mesa.atrasadas" : "ui.mesa.pagadas"), overdue > 0));
            }

            SavingsGoalView? goal = savings?.Goals.Where(g => g.Percent >= 0).OrderByDescending(g => g.Percent).FirstOrDefault();
            if (overdue == 0 || saved > 0)
            {
                things.Add(new MoneyThingView(MoneyThingView.Piggy, T("ui.mesa.chanchito"),
                    goal != null ? Text("ui.mesa.chanchito.meta", goal.Name, goal.Percent) : saved > 0 ? MoneyLabel(saved) : T("ui.mesa.vacio")));
            }

            // Con una sola etiqueta: si debes algo más que la tarjeta, dice "Lo que debes" y suma todo.
            decimal owed = player.Debts.Sum(d => IsMortgage(player, d) ? 0 : d.Balance);
            bool card = player.Account?.Card != null;
            if (card || owed > 0)
            {
                bool onlyCard = card && owed <= CreditCardRules.Debt(Session.Content, player);
                things.Add(new MoneyThingView(MoneyThingView.Card, T(onlyCard ? "ui.mesa.tarjeta" : "ui.mesa.deudas"),
                    owed > 0 ? Text("ui.mesa.debes", MoneyLabel(owed)) : T("ui.mesa.sin_deuda")));
            }

            return things;
        }

        private MoneyMonthView MoneyMonth(Character player, decimal income, decimal gone)
        {
            if (income <= 0)
            {
                if (gone > 0)
                {
                    return new MoneyMonthView(Text("ui.mesa.mes.sin_ingreso", MoneyLabel(gone)), T("ui.presupuesto.sin_sueldo"), -1, true);
                }

                string title = T(StartsOut(player) ? "ui.mesa.mes.nada" : "ui.mesa.mes.nada.hoy");
                return player.UnpaidBills > 0
                    ? new MoneyMonthView(title, Text("ui.mesa.mes.nada.atrasadas", MoneyLabel(player.UnpaidBills)), -1, true)
                    : new MoneyMonthView(title, T(StartsOut(player) ? "ui.mesa.mes.nada.nota" : "ui.mesa.mes.nada.hoy.nota"), -1, false);
            }

            decimal left = income - gone;
            return new MoneyMonthView(
                Text(left < 0 ? "ui.mesa.mes.falta" : "ui.mesa.mes.queda", MoneyLabel(Math.Abs(left))),
                Text("ui.mesa.mes.nota", MoneyLabel(gone), MoneyLabel(income)),
                (double)Math.Min(1m, gone / income),
                left < 0)
            {
                Label = T(left < 0 ? "ui.mesa.mes.falta.corto" : "ui.mesa.mes.queda.corto"),
                Amount = MoneyLabel(Math.Abs(left)),
                GoneLabel = Text("ui.mesa.mes.se_van", MoneyLabel(gone)),
                IncomeLabel = Text("ui.mesa.mes.de", MoneyLabel(income)),
            };
        }

        /// <summary>Lo que puedes hacer hoy: gastar menos, ir al banco y ver lo que te entra (o buscarlo).</summary>
        private IReadOnlyList<MoneyDoorView> MoneyDoors(Character player, BudgetView? budget, IncomeView income, decimal gone)
        {
            var doors = new List<MoneyDoorView>();
            bool canLowerSpending = budget != null && budget.Groups.SelectMany(g => g.Items).Any(i => i.Options.Any(o => o.Selected && AmountOf(o.PriceLabel) > 0));
            bool jobs = CanLookForWork(player);
            if (canLowerSpending)
            {
                doors.Add(new MoneyDoorView(MoneyDoorView.Spend, T("ui.mesa.gastar_menos"), T("ui.mesa.gastar_menos.nota")));
            }

            // Sin sueldo, lo primero es buscarlo; si el mes no alcanza, antes va lo que el banco puede prestar.
            bool tight = income.Total > 0 && (income.Total < gone || player.UnpaidBills > 0);
            if (jobs && income.Total <= 0)
            {
                doors.Add(JobsDoor(player));
            }

            if (player.Account != null && tight)
            {
                doors.Add(new MoneyDoorView(MoneyDoorView.Loan, T("ui.mesa.pedir_prestado"), T("ui.mesa.pedir_prestado.nota")));
            }
            else if (player.Account != null)
            {
                doors.Add(new MoneyDoorView(MoneyDoorView.Bank, T("ui.mesa.ir_banco"), T("ui.mesa.ir_banco.nota")));
            }
            else if (CanOpenAccount())
            {
                doors.Add(new MoneyDoorView(MoneyDoorView.Bank, T(StartsOut(player) ? "ui.mesa.primera_cuenta" : "ui.mesa.abrir_cuenta"), T("ui.mesa.abrir_cuenta.nota")));
            }

            if (jobs && tight)
            {
                doors.Add(JobsDoor(player));
            }

            if (doors.Count < 3 && income.Total > 0)
            {
                doors.Add(new MoneyDoorView(MoneyDoorView.Salary, T(Payslip() != null ? "ui.mesa.ver_sueldo" : "ui.mesa.ver_entra")));
            }

            if (doors.Count < 3 && player.Account == null && IsAdult(player))
            {
                doors.Add(new MoneyDoorView(MoneyDoorView.Cards, T("ui.mesa.tarjeta_credito"), string.Empty, T("ui.mesa.tarjeta_credito.falta")));
            }

            return doors;
        }

        /// <summary>Si todavía no ha tenido ningún sueldo y recién empieza.</summary>
        private bool StartsOut(Character player) => player.LastPayslip == null && player.AgeInYears(Session.World.Date) < FirstJobAge;

        private bool CanOpenAccount() => MoneyActions().Any(a => a.OpensBank);

        /// <summary>Con celular se busca en la app de empleo; sin él, en Trabajo.</summary>
        private bool CanLookForWork(Character player) => IsAdult(player) && !IsRetired(player) && (player.Job != null || Phone().HasPhone || JobSearchPage() != null);

        /// <summary>"Buscar tu primera pega", "Buscar pega" o "Buscar otra pega", con dónde se busca.</summary>
        private MoneyDoorView JobsDoor(Character player)
        {
            string label = player.Job != null ? "ui.mesa.otra_pega"
                : StartsOut(player) ? "ui.mesa.primera_pega"
                : "ui.mesa.buscar_pega";
            JobPortalView? portal = Phone().HasPhone ? JobPortal() : null;
            return new MoneyDoorView(MoneyDoorView.Jobs, T(label), portal != null ? Text("ui.mesa.pega.avisos", portal.Name) : T("ui.mesa.pega.sin_celular"));
        }

        /// <summary>
        /// La propuesta de hoy, de lo más urgente a lo menos: ponerte al día, que te alcance el mes, tener de qué
        /// vivir, tener una cuenta y darle un destino a la plata quieta. Si nada de eso toca, no hay propuesta.
        /// </summary>
        private MoneyProposalView? MoneyProposal(Character player, MoneyView money, BudgetView? budget, SavingsView? savings, IncomeView income, decimal gone)
        {
            (BudgetItemView Item, BudgetOptionView Option, decimal Amount)? cut = BestCut(budget);
            var spend = new MoneyDoorView(MoneyDoorView.Spend, T("ui.mesa.gastar_menos"), T("ui.mesa.gastar_menos.nota"));
            bool late = money.Stamp == MoneyView.StampLate;
            if (late || money.DueShort || (income.Total > 0 && income.Total < gone))
            {
                string title = late ? T("ui.mesa.propuesta.atrasadas") : money.DueShort ? money.DueTitle : T("ui.mesa.propuesta.falta");
                string id = late ? "atrasadas" : "falta";
                bool lookForWork = CanLookForWork(player);
                if (cut is (BudgetItemView, BudgetOptionView, decimal) found && found.Amount >= gone * UsefulCut && (income.Total > 0 || !lookForWork))
                {
                    return new MoneyProposalView(id, title, CutLine(found.Item, found.Option, found.Amount), spend) { BudgetItemId = found.Item.Id, Short = Text("ui.mesa.recorte.corto", found.Item.Label, MoneyLabel(found.Amount)) };
                }

                if (lookForWork)
                {
                    return new MoneyProposalView(id, title, money.DueShort ? money.DueNote : T("ui.mesa.propuesta.pega.nota"),
                        JobsDoor(player));
                }

                if (player.Account != null)
                {
                    return new MoneyProposalView(id, title, money.DueShort ? money.DueNote : T("ui.mesa.propuesta.banco.nota"), new MoneyDoorView(MoneyDoorView.Bank, T("ui.mesa.ir_banco"), T("ui.mesa.ir_banco.nota")));
                }

                return null;
            }

            if (income.Total <= 0 && CanLookForWork(player))
            {
                return new MoneyProposalView("pega", T("ui.mesa.propuesta.pega"), T("ui.mesa.propuesta.pega.nota"), JobsDoor(player));
            }

            if (player.Account == null)
            {
                return CanOpenAccount()
                    ? new MoneyProposalView("cuenta", T("ui.mesa.propuesta.cuenta"), T("ui.mesa.propuesta.cuenta.nota"), new MoneyDoorView(MoneyDoorView.Bank, T("ui.mesa.abrir_cuenta"), T("ui.mesa.abrir_cuenta.nota")))
                    : null;
            }

            if (savings == null)
            {
                return null;
            }

            decimal idle = FloorAmount(player.Money - (gone * IdleMonths));
            SavingsGoalView? goal = savings.Goals.FirstOrDefault(g => g.Percent >= 0 && g.Percent < 100 && g.Deposits.Count > 0);
            if (idle > 0 && gone > 0 && idle >= gone)
            {
                return new MoneyProposalView("quieta", Text("ui.mesa.propuesta.quieta", MoneyLabel(idle)),
                    goal != null ? Text("ui.mesa.propuesta.quieta.meta", goal.Name) : Text("ui.mesa.propuesta.quieta.nota", IdleMonths),
                    new MoneyDoorView(MoneyDoorView.Savings, T("ui.mesa.guardar")));
            }

            if (goal != null)
            {
                return new MoneyProposalView("meta", Text("ui.mesa.propuesta.meta", goal.Name, goal.Percent), T("ui.mesa.propuesta.meta.nota"),
                    new MoneyDoorView(MoneyDoorView.Savings, T("ui.mesa.guardar")));
            }

            return cut is (BudgetItemView, BudgetOptionView, decimal) best
                ? new MoneyProposalView("ahorro", T("ui.mesa.propuesta.ahorro"), CutLine(best.Item, best.Option, best.Amount), spend) { BudgetItemId = best.Item.Id, Short = Text("ui.mesa.recorte.corto", best.Item.Label, MoneyLabel(best.Amount)) }
                : null;
        }

        /// <summary>Un monto con dos cifras, siempre hacia abajo: nunca se ofrece más plata de la que hay.</summary>
        private static decimal FloorAmount(decimal amount)
        {
            decimal step = 1;
            while (amount / step >= 100)
            {
                step *= 10;
            }

            return amount <= 0 ? 0 : Math.Floor(amount / step) * step;
        }

        /// <summary>"Transporte en Micro: ahorras $18.000 al mes. A cambio: llegas más tarde.": lo que da y lo que cuesta.</summary>
        private string CutLine(BudgetItemView item, BudgetOptionView option, decimal amount)
        {
            string line = Text("ui.mesa.recorte", item.Label, option.Label, MoneyLabel(amount));
            return option.Losses.Count == 0 ? line : line + " " + Text("ui.mesa.recorte.a_cambio", InSentence(option.Losses[0]));
        }

        /// <summary>El cambio de tu presupuesto que más plata deja hoy, entre los que se pueden hacer este mes.</summary>
        private static (BudgetItemView Item, BudgetOptionView Option, decimal Amount)? BestCut(BudgetView? budget)
        {
            if (budget == null)
            {
                return null;
            }

            (BudgetItemView, BudgetOptionView, decimal)? best = null;
            decimal most = 1;
            foreach (BudgetItemView item in budget.Groups.SelectMany(g => g.Items).Where(i => i.CanChange))
            {
                BudgetOptionView? now = item.Options.FirstOrDefault(o => o.Selected);
                if (now == null)
                {
                    continue;
                }

                foreach (BudgetOptionView option in item.Options.Where(o => !o.Selected))
                {
                    decimal amount = AmountOf(now.PriceLabel) - AmountOf(option.PriceLabel);
                    if (amount > most)
                    {
                        most = amount;
                        best = (item, option, amount);
                    }
                }
            }

            return best;
        }
    }
}
