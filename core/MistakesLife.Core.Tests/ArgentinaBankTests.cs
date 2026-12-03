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
    /// D7b-1d-1: los bancos de Argentina. Caja de ahorro gratis, cuenta corriente con descubierto,
    /// el Veraz en vez de DICOM y una caja de ahorro en pesos que no paga nada.
    /// </summary>
    public class ArgentinaBankTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Argentina que llega a los 24 años, sin laburo.</summary>
        private static LifeSession At24(ulong seed = 5)
        {
            var session = new LifeSession(Content, seed, "pais.argentina");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (24 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Run(world, "jugador.dejar_trabajo()");
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static void Employ(World world, decimal net)
        {
            Character player = world.Player;
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new System.Collections.Generic.List<PayslipLine>(), net);
        }

        [Fact]
        public void Argentina_TieneTresBancos_LosDelEstadoNoCobranMantenimiento()
        {
            BanksDefinition banks = Content.GetCountry("pais.argentina").Economy!.Banks!;

            Assert.Equal(new[] { "banco.argentina.patria", "banco.argentina.porteno", "banco.argentina.plata" }, banks.Banks.Select(b => b.Id));
            Assert.Equal(0, banks.Bank("banco.argentina.patria")!.MonthlyFee);
            Assert.Equal(0, banks.Bank("banco.argentina.porteno")!.MonthlyFee);
            Assert.Equal("cuenta.caja_ahorro", banks.Bank("banco.argentina.patria")!.AccountKind);
            Assert.Equal("cuenta.corriente", banks.Bank("banco.argentina.plata")!.AccountKind);
            Assert.Equal("Veraz", Content.Text(banks.Score!.Registry));
        }

        [Fact]
        public void CajaDeAhorro_SeAbreConElDni_YNoTraeDescubierto()
        {
            LifeSession session = At24();
            World world = session.World;

            Run(world, "jugador.abrir_cuenta('banco.argentina.patria')");

            Assert.Equal("banco.argentina.patria", world.Player.Account!.BankId);
            Assert.False(CreditLineRules.Has(Content, world.Player));
        }

        [Fact]
        public void BancoDelPlata_PideReciboDeSueldo_YUnSueldoAlto()
        {
            LifeSession session = At24();
            World world = session.World;
            BanksDefinition banks = Content.GetCountry("pais.argentina").Economy!.Banks!;
            BankDefinition plata = banks.Bank("banco.argentina.plata")!;

            Assert.Equal(BankRules.Refusal.Contract, BankRules.Check(world, banks, plata, world.Player));

            Employ(world, 1000);
            Assert.Equal(BankRules.Refusal.Income, BankRules.Check(world, banks, plata, world.Player));

            Employ(world, 100000000m);
            Assert.Equal(BankRules.Refusal.None, BankRules.Check(world, banks, plata, world.Player));
        }

        [Fact]
        public void CuentaCorriente_TraeDescubierto_DeUnSueldo()
        {
            LifeSession session = At24();
            World world = session.World;
            Employ(world, 100000000m);
            Run(world, "jugador.abrir_cuenta('banco.argentina.plata')");

            Assert.True(CreditLineRules.Has(Content, world.Player));
            Assert.Equal(100000000m, CreditLineRules.Limit(Content, world.Player, 1));
            Assert.Equal("deuda.argentina.descubierto", CreditLineRules.Type(Content, world.Player)!.Id);
        }

        [Fact]
        public void LaCajaDeAhorro_NoPagaNada_YElPlazoFijoUva_SigueALaInflacion()
        {
            LifeSession session = At24();
            World world = session.World;
            SavingsDefinition savings = Content.GetCountry("pais.argentina").Economy!.Banks!.Savings!;
            double inflation = world.EconomyOf("pais.argentina")!.AnnualInflation;

            Assert.Equal(0, SavingsRules.AnnualRate(world, world.Player, savings.Product("ahorro.argentina.caja")!));
            Assert.Equal(inflation + 0.015, SavingsRules.AnnualRate(world, world.Player, savings.Product("ahorro.argentina.plazo_fijo_uva")!), 9);
            Assert.True(SavingsRules.AnnualRate(world, world.Player, savings.Product("ahorro.argentina.plazo_fijo")!) < inflation);
        }

        [Fact]
        public void SinCuenta_EnTuDinero_EstaElBotonParaAbrirla()
        {
            LifeSession session = At24();

            Assert.Contains(new LifePresenter(session).MoneyActions(), a => a.EventId == "evento.argentina.banco.abrir_cuenta" && a.OpensBank);
        }

        [Fact]
        public void EnArgentina_LaLineaSeLlamaDescubierto_YLaCartolaMovimientos()
        {
            LifeSession session = At24();

            Assert.Equal("Descubierto", session.Text("ui.linea.titulo"));
            Assert.Equal("Movimientos", session.Text("ui.banco.cartola"));
        }

        [Fact]
        public void VidasEnArgentina_AbrenSuCuenta_YElJefePideElCbu()
        {
            var seen = CareerAreaLives.ArgentinaBankEvents(Content, lives: 4);

            Assert.Contains("evento.argentina.banco.abrir_cuenta", seen);
            Assert.Contains("evento.argentina.banco.cuenta_sueldo", seen);
        }
    }
}
