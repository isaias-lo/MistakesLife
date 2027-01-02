using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Dinero con vida (D15-3h, bocetos aprobados por Isaias el 03-12-2026): lo que la pantalla
    /// de Tu dinero necesita para moverse (la plata que sube contando, la línea de tus últimos
    /// meses, el timbre de la boleta) y tu liquidación de sueldo como papel. Nada se calcula
    /// aparte: todo sale de los movimientos de tu cuenta y de la liquidación que el núcleo ya hizo.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Meses que muestra la línea de tu plata.</summary>
        public const int MoneyHistoryMonths = 12;

        /// <summary>Con menos meses que estos no hay línea: no alcanza a contar nada.</summary>
        public const int MoneyHistoryMinimum = 3;

        /// <summary>Le pone a Tu dinero la boleta, el timbre, lo último que entró, la línea y las puertas.</summary>
        private void DressMoney(MoneyView view, Character player, decimal net, decimal spent)
        {
            GameDate today = Session.World.Date;
            view.Balance = player.Money;
            // La boleta es del mes que se pagó: el de tu última liquidación si tienes sueldo.
            int paidMonth = player.Job != null && player.LastPayslip != null ? player.LastPayslip.Date.Month : today.Month;
            view.MonthLabel = Text("ui.dinero.boleta", T("ui.mes." + paidMonth));
            bool late = player.UnpaidBills > 0 || player.Debts.Any(d => d.Balance > 0 && d.MonthsLate > 0);
            view.Stamp = late ? MoneyView.StampLate : spent > 0 ? MoneyView.StampPaid : string.Empty;
            view.StampLabel = view.Stamp.Length == 0 ? string.Empty : T("ui.dinero.timbre." + view.Stamp);
            if (net > 0)
            {
                view.LastIncome = net;
                view.LastIncomeLabel = "+" + MoneyLabel(net) + " · " + T("ui.dinero.sueldo");
            }

            view.HasPayslip = Payslip() != null;
            FillHistory(view, player, today);

            if (player.Account != null)
            {
                CreditScoreView? score = CreditScore();
                view.BankNote = score == null ? T(player.Account.BankId) : Text("ui.dinero.puerta_banco", T(player.Account.BankId), score.Score);
            }

            BudgetView? budget = Budget();
            if (budget != null)
            {
                view.BudgetNote = budget.SpentPercent < 0 ? T("ui.presupuesto.sin_sueldo") : Text("ui.dinero.puerta_presupuesto", budget.SpentPercent);
            }
        }

        /// <summary>
        /// La línea de tu plata: lo que tenías al cerrar cada mes, hacia atrás desde hoy restando
        /// los movimientos de tu cuenta. El mes en que más bajó queda marcado con su causa: que no
        /// te entró sueldo o, si te entró, el gasto más grande de ese mes.
        /// </summary>
        private void FillHistory(MoneyView view, Character player, GameDate today)
        {
            BankAccount? account = player.Account;
            if (account == null)
            {
                return;
            }

            int Key(GameDate date) => (date.Year * 12) + date.Month - 1;
            int now = Key(today);
            int first = account.Movements.Count == 0 ? now : Key(account.Movements[0].Date);
            first = Math.Max(Math.Max(first, Key(account.Opened)), now - MoneyHistoryMonths + 1);
            int count = now - first + 1;
            if (count < MoneyHistoryMinimum)
            {
                return;
            }

            // Del mes de hoy hacia atrás: el cierre de un mes es el del siguiente menos lo que se movió en el siguiente.
            var closing = new decimal[count];
            closing[count - 1] = player.Money;
            for (int i = count - 2; i >= 0; i--)
            {
                int next = first + i + 1;
                closing[i] = closing[i + 1] - account.Movements.Where(m => Key(m.Date) == next).Sum(m => m.Amount);
            }

            int low = -1;
            decimal drop = 0;
            for (int i = 1; i < count; i++)
            {
                if (closing[i] - closing[i - 1] < drop)
                {
                    drop = closing[i] - closing[i - 1];
                    low = i;
                }
            }

            decimal min = closing.Min();
            decimal range = closing.Max() - min;
            var points = new List<MoneyPointView>();
            for (int i = 0; i < count; i++)
            {
                int month = ((first + i) % 12) + 1;
                points.Add(new MoneyPointView(
                    ShortMonth(month),
                    closing[i] < 0 ? "-" + MoneyLabel(-closing[i]) : MoneyLabel(closing[i]),
                    range == 0 ? 0.5 : (double)((closing[i] - min) / range),
                    i == low));
            }

            view.History = points;
            if (low >= 0)
            {
                int key = first + low;
                var month = account.Movements.Where(m => Key(m.Date) == key).ToList();
                bool paid = month.Any(m => m.Amount > 0 && m.Id == PayrollSystem.SalaryMovement);
                bool paidBefore = account.Movements.Any(m => Key(m.Date) == key - 1 && m.Amount > 0 && m.Id == PayrollSystem.SalaryMovement);
                BankMovement? biggest = month.Where(m => m.Amount < 0).OrderBy(m => m.Amount).FirstOrDefault();
                string cause = !paid && paidBefore ? T("ui.dinero.linea.sin_sueldo")
                    : biggest != null ? MovementLine(biggest).Label
                    : string.Empty;
                view.HistoryNote = cause.Length == 0 ? string.Empty : Text("ui.dinero.linea.nota", ShortMonth((key % 12) + 1), cause);
            }
        }

        /// <summary>Un monto escrito como en todo el juego ("$4.553.778", "-$120.000"), para la plata que sube contando.</summary>
        public string MoneyText(decimal amount) => amount < 0 ? "-" + MoneyLabel(-amount) : MoneyLabel(amount);

        /// <summary>El mes en tres letras: "ene", "sep".</summary>
        private string ShortMonth(int month)
        {
            string name = T("ui.mes." + month);
            return name.Length <= 3 ? name : name.Substring(0, 3);
        }

        /// <summary>
        /// Tu liquidación de sueldo del último mes: el bruto, cada descuento que te hicieron y el
        /// líquido. Null si no tienes trabajo con sueldo o todavía no te pagan.
        /// </summary>
        public PayslipView? Payslip()
        {
            World world = Session.World;
            Character player = world.Player;
            Payslip? payslip = player.LastPayslip;
            if (player.Job == null || payslip == null || payslip.Net <= 0)
            {
                return null;
            }

            Company? company = world.CompanyById(player.Job.CompanyId);
            var heading = new List<string>();
            if (company?.NameId != null)
            {
                heading.Add(T(company.NameId));
            }

            heading.Add(Text("ui.liquidacion.mes", T("ui.mes." + payslip.Date.Month), payslip.Date.Year));
            heading.Add(player.FirstName + " " + player.LastName);
            if (player.Job.Position != null)
            {
                heading.Add(T(player.Job.Position.PositionId));
            }

            var lines = payslip.Lines
                .Where(l => l.Amount != 0)
                .Select(l => new MoneyLineView(l.Id, T(l.Id), l.Amount > 0 ? "-" + MoneyLabel(l.Amount) : "+" + MoneyLabel(-l.Amount), l.Amount < 0, string.Empty))
                .ToList();
            decimal discounts = payslip.Gross - payslip.Net;
            string note = discounts > 0 && payslip.Gross > 0 ? Text("ui.liquidacion.descuentos", PercentOf(discounts, payslip.Gross)) : string.Empty;
            var view = new PayslipView(T("ui.liquidacion.titulo"), string.Join(" · ", heading), MoneyLabel(payslip.Gross), lines, MoneyLabel(payslip.Net), note);
            CompareWithCountry(view, payslip.Net);
            CompareWithPast(view, payslip.Net);
            return view;
        }

        /// <summary>
        /// Tu sueldo frente al país (D15-3h4, idea 10): con los tramos de la encuesta oficial, cuántos
        /// de cada 10 que trabajan ganan menos que tú. El líquido se lleva a dinero de los paquetes
        /// (los precios de la encuesta) con el índice de precios, para que la inflación no lo engañe.
        /// </summary>
        private void CompareWithCountry(PayslipView view, decimal net)
        {
            Character player = Session.World.Player;
            string? countryId = player.Residence?.CountryId;
            IncomeDistributionDefinition? incomes = countryId == null ? null : Session.Content.GetCountry(countryId).Economy?.IncomeDistribution;
            double index = countryId == null ? 1 : Session.World.EconomyOf(countryId)?.PriceIndex ?? 1;
            if (incomes == null || index <= 0)
            {
                return;
            }

            double share = IncomeRankRules.ShareBelow(incomes, net / (decimal)index);
            int tenths = Math.Min(9, (int)Math.Floor(share * 10));
            view.CountryTitle = Text("ui.liquidacion.pais.titulo", T(countryId!));
            view.CountryShare = share;
            view.CountryLabel = tenths == 0 ? T("ui.liquidacion.pais.menos") : Text("ui.liquidacion.pais.mas", tenths);
            view.CountrySource = Text("ui.liquidacion.pais.fuente", T(incomes.Source));
        }

        /// <summary>
        /// La liquidación adjunta a un correo (su <see cref="MailView.Index"/>): solo la del mes de
        /// tu última liquidación, que es la que el juego guarda; null en correos más viejos.
        /// </summary>
        public PayslipView? MailPayslip(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || index < 0 || index >= player.Mail.Messages.Count || player.LastPayslip == null)
            {
                return null;
            }

            MailMessage message = player.Mail.Messages[index];
            bool sameMonth = message.Date.Year == player.LastPayslip.Date.Year && message.Date.Month == player.LastPayslip.Date.Month;
            return sameMonth && Session.Content.Mail(message.MailId)?.Attachment == MailDefinition.PayslipAttachment ? Payslip() : null;
        }
    }
}
