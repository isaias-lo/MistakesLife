using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D6-2d: la línea de crédito la trae la cuenta corriente (Banco Pacífico), con un cupo que sale
    /// del sueldo, y se usa sola cuando un mes no alcanza la plata. Sin línea, lo que falta queda
    /// como cuentas atrasadas que se pagan el mes siguiente con recargo.
    /// </summary>
    public class CreditLineTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, con cuenta en ese banco y un trabajo con contrato, sin deudas.</summary>
        private static LifeSession Worker(string bank, decimal net = 1000000m)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            foreach (Debt debt in player.Debts.ToList())
            {
                player.RemoveDebt(debt);
            }

            player.Delinquent = false;
            player.UnpaidBills = 0;
            player.Money = 100000;
            net = PayrollCalculator.ToToday(net, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            Effect.Parse($"jugador.abrir_cuenta('{bank}')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            Assert.Equal(bank, player.Account!.BankId);
            return session;
        }

        /// <summary>Deja la plata en negativo y vive hasta pasar los gastos del mes que viene.</summary>
        private static void ShortThisMonth(LifeSession session, decimal missing)
        {
            Character player = session.World.Player;
            // Sin sueldo este mes, para que lo que falta no lo tape la liquidación.
            player.Job = null;
            player.Money = -missing;
            AdvanceToNextMonth(session);
        }

        private static void AdvanceToNextMonth(LifeSession session)
        {
            int month = session.World.Date.Month;
            int guard = 0;
            while ((session.World.Date.Month == month || session.World.Date.IsFirstWeekOfMonth) && guard++ < 12)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(1);
            }
        }

        [Fact]
        public void SoloLaCuentaCorriente_TraeLinea_ConCupoDeUnSueldo()
        {
            LifeSession pacifico = Worker("banco.chile.pacifico");
            Character player = pacifico.World.Player;
            Assert.True(CreditLineRules.Has(Content, player));
            decimal net = player.LastPayslip!.Net;
            Assert.Equal(System.Math.Floor(net / CreditLineRules.LimitStep) * CreditLineRules.LimitStep, CreditLineRules.Limit(Content, player, 1));
            CreditLineView view = new LifePresenter(pacifico).CreditLine()!;
            Assert.True(view.HasLine);
            Assert.StartsWith("Cupo de $", view.LimitLabel);

            LifeSession nacional = Worker("banco.chile.nacional");
            Assert.False(CreditLineRules.Has(Content, nacional.World.Player));
            CreditLineView without = new LifePresenter(nacional).CreditLine()!;
            Assert.False(without.HasLine);
            Assert.Contains("cuenta corriente", without.LimitLabel);
            Assert.Contains("3 % de recargo", without.Note);
        }

        [Fact]
        public void ConLinea_LoQueFalta_LoCubreLaLinea()
        {
            LifeSession session = Worker("banco.chile.pacifico");
            Character player = session.World.Player;

            ShortThisMonth(session, 200000m);

            Assert.Equal(0m, player.UnpaidBills);
            Assert.True(CreditLineRules.Used(Content, player) >= 200000m);
            Assert.Contains(session.World.Journal, j => j.TextKey == ExpenseSystem.DeficitJournal);
        }

        [Fact]
        public void SinLinea_QuedanCuentasAtrasadas_QueSePaganConRecargo()
        {
            LifeSession session = Worker("banco.chile.nacional");
            Character player = session.World.Player;

            ShortThisMonth(session, 200000m);

            Assert.Equal(0m, player.Money);
            Assert.DoesNotContain(player.Debts, d => d.TypeId == "deuda.chile.linea_credito");
            decimal unpaid = player.UnpaidBills;
            Assert.True(unpaid >= 200000m);
            Assert.Contains(session.World.Journal, j => j.TextKey == ExpenseSystem.LateBillsJournal);
            Assert.StartsWith("Cuentas atrasadas: $", new LifePresenter(session).CreditLine()!.LateLabel);
            // Las boletas sin pagar aparecen sobre la mesa.
            Assert.True(Expression.Parse("jugador.cuentas_atrasadas > 0").Evaluate(new EventScope(session.World, Content, player, null, readOnly: true)).AsBool("x"));

            player.Money = 50000000m;
            AdvanceToNextMonth(session);

            decimal late = unpaid + System.Math.Round(unpaid * 0.03m, System.MidpointRounding.AwayFromZero);
            Assert.Contains(player.LastExpenses, l => l.Id == ExpenseSystem.LateBillsLine && l.Amount == late);
            Assert.Contains(player.Account!.Movements, m => m.Id == ExpenseSystem.LateBillsLine && m.Amount == -late);
            Assert.Equal(0m, player.UnpaidBills);
        }

        [Fact]
        public void LasCuentasAtrasadas_SeGuardan()
        {
            LifeSession session = Worker("banco.chile.tapp");
            session.World.Player.UnpaidBills = 123000m;

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Assert.Equal(123000m, loaded.World.Player.UnpaidBills);
        }
    }
}
