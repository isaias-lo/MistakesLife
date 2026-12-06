using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Lo que viene con tu plata (ideas 21 a 24 de Dinero): el colchón en meses, el mes contra el
    /// anterior, las deudas con cuenta regresiva y lo que se cobra el mes que viene. Nunca días.
    /// </summary>
    public class MoneyPlanTests
    {
        /// <summary>Una partida a mitad de un mes del segundo año, para tener meses hacia atrás.</summary>
        private static LifePresenter MidMonth()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 7));
            World world = presenter.Session.World;
            for (int i = 0; i < 60; i++)
            {
                world.AdvanceWeek();
            }

            while (world.Date.IsFirstWeekOfMonth)
            {
                world.AdvanceWeek();
            }

            return presenter;
        }

        private static int Key(GameDate date) => (date.Year * 12) + date.Month - 1;

        /// <summary>Una semana del mes que está <paramref name="back"/> meses antes del de hoy.</summary>
        private static GameDate MonthsBack(World world, int back)
        {
            GameDate date = world.Date;
            while (Key(date) > Key(world.Date) - back)
            {
                date = date.AddWeeks(-1);
            }

            return date;
        }

        [Fact]
        public void Colchon_ConTresMesesDeGastos_DiceTresMesesYQueEstaBien()
        {
            LifePresenter presenter = MidMonth();
            Character player = presenter.Session.World.Player;
            player.Money = 700000m;
            player.LastExpenses = new[] { new PayslipLine("vivienda.pieza", 200000m) };

            MoneyView money = presenter.Money();

            Assert.Equal("3 meses", money.CushionLabel);
            Assert.Equal(MoneyView.CushionFine, money.CushionLevel);
            Assert.Equal("bien", money.CushionWord);
            Assert.InRange(money.CushionShare, 0.58, 0.59);
        }

        [Fact]
        public void Colchon_SinPlata_EsMenosDeUnMesYCorto_YSinGastosNoHay()
        {
            LifePresenter presenter = MidMonth();
            Character player = presenter.Session.World.Player;
            Assert.Equal(string.Empty, presenter.Money().CushionLabel);

            player.Money = 50000m;
            player.LastExpenses = new[] { new PayslipLine("vivienda.pieza", 200000m) };
            MoneyView money = presenter.Money();

            Assert.Equal("Menos de un mes", money.CushionLabel);
            Assert.Equal(MoneyView.CushionShort, money.CushionLevel);

            player.Money = 3200000m;
            Assert.Equal("1 año y 4 meses", presenter.Money().CushionLabel);
        }

        [Fact]
        public void MesContraElAnterior_ComparaLosDosUltimosMesesCompletos_YDiceQueSubioMas()
        {
            LifePresenter presenter = MidMonth();
            World world = presenter.Session.World;
            Character player = world.Player;
            player.Account = new BankAccount("banco.prueba", MonthsBack(world, 4));
            player.Move(MonthsBack(world, 2), "vivienda.pieza", -200000m);
            player.Move(MonthsBack(world, 2), "servicio.transporte.bus", -50000m);
            player.Move(MonthsBack(world, 1), "vivienda.pieza", -200000m);
            player.Move(MonthsBack(world, 1), "servicio.transporte.bus", -80000m);
            // Lo que guardas no es un gasto: no cuenta.
            player.Move(MonthsBack(world, 1), SavingsRules.DepositMovement, -500000m);
            // Lo de este mes, que todavía no termina, tampoco.
            player.Move(world.Date, "vivienda.pieza", -900000m);

            MoneyView money = presenter.Money();

            Assert.Equal(1, money.TrendDirection);
            Assert.Matches("^En [A-Z][a-z]+ gastaste 12 % más que en [a-z]+$", money.TrendLabel);
            Assert.Equal("Lo que más subió: Transporte: micro o colectivo", money.TrendNote);
        }

        [Fact]
        public void MesContraElAnterior_SinDosMesesCompletosDeCuenta_NoSeMuestra()
        {
            LifePresenter presenter = MidMonth();
            World world = presenter.Session.World;
            Character player = world.Player;
            player.Account = new BankAccount("banco.prueba", MonthsBack(world, 1));
            player.Move(MonthsBack(world, 1), "vivienda.pieza", -200000m);

            Assert.Equal(string.Empty, presenter.Money().TrendLabel);
        }

        [Fact]
        public void DeudaConCuotas_DiceCuantasLlevasDeCuantas_YCuandoTerminas()
        {
            LifePresenter presenter = MidMonth();
            var debt = new Debt("deuda.chile.consumo", 900000m, 24, 1);
            debt.RemainingInstallments = 15;
            presenter.Session.World.Player.AddDebt(debt);

            DebtPlanView plan = Assert.Single(presenter.Money().DebtPlans);

            Assert.StartsWith("Llevas 9 de 24 cuotas · terminas en ", plan.Plan);
            Assert.Equal("15 por pagar", plan.Left);
            Assert.Equal(9.0 / 24, plan.PaidShare, 3);
            Assert.False(plan.Late);
            Assert.DoesNotContain("día", plan.Plan);
        }

        [Fact]
        public void DeudaDeGuardadoViejo_SinElTotal_DiceSoloLasQueQuedan_YLaTarjetaSuPagoMinimo()
        {
            LifePresenter presenter = MidMonth();
            Character player = presenter.Session.World.Player;
            player.AddDebt(new Debt("deuda.chile.consumo", 500000m, 10, 1) { TotalInstallments = 0, MonthsLate = 1 });
            player.AddDebt(new Debt("deuda.chile.tarjeta", 400000m, 1, 1));

            var plans = presenter.Money().DebtPlans;

            DebtPlanView loan = plans.Single(p => p.Id == "deuda.chile.consumo");
            Assert.StartsWith("cuotas atrasadas: 1 · Te quedan 10 cuotas · terminas en ", loan.Plan);
            Assert.Equal(-1, loan.PaidShare);
            Assert.True(loan.Late);
            DebtPlanView card = plans.Single(p => p.Id == "deuda.chile.tarjeta");
            Assert.StartsWith("Pago mínimo $", card.Plan);
            Assert.Equal(string.Empty, card.Left);
        }

        [Fact]
        public void PlanNuevo_AlPedirMasPlata_EmpiezaConTodasSusCuotas()
        {
            var debt = new Debt("deuda.chile.consumo", 900000m, 24, 1) { RemainingInstallments = 3 };

            debt.StartPlan(36);

            Assert.Equal(36, debt.RemainingInstallments);
            Assert.Equal(36, debt.TotalInstallments);
        }

        [Fact]
        public void Guardar_UnaDeudaConservaConCuantasCuotasEmpezo()
        {
            var session = new LifeSession(RepoPacks.Content, 7);
            var debt = new Debt("deuda.chile.consumo", 900000m, 24, 1) { RemainingInstallments = 20 };
            session.World.Player.AddDebt(debt);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            Debt after = Assert.Single(loaded.World.Player.Debts);
            Assert.Equal(24, after.TotalInstallments);
            Assert.Equal(20, after.RemainingInstallments);
        }

        [Fact]
        public void LoQueSeCobra_JuntaCuentasAtrasadasYCuotas_YDiceSiTeFalta()
        {
            LifePresenter presenter = MidMonth();
            World world = presenter.Session.World;
            Character player = world.Player;
            player.Money = 10000m;
            player.UnpaidBills = 30000m;
            player.AddDebt(new Debt("deuda.chile.consumo", 900000m, 24, 1));

            MoneyView money = presenter.Money();

            int next = (world.Date.Month % 12) + 1;
            Assert.Equal("Lo que se cobra en " + presenter.Text("ui.mes." + next), money.DueTitle);
            Assert.Equal(new[] { "gasto.cuentas_atrasadas", "deuda.chile.consumo" }, money.Due.Select(d => d.Id));
            Assert.Contains("de recargo por atraso", money.Due[0].Note);
            Assert.True(money.DueShort);
            Assert.Contains("te faltan", money.DueNote);

            player.Money = 10000000m;
            MoneyView rich = presenter.Money();
            Assert.False(rich.DueShort);
            Assert.EndsWith("te alcanza", rich.DueNote);
        }

        [Fact]
        public void LoQueSeCobra_SinNadaQuePagar_NoSeMuestra()
        {
            MoneyView money = MidMonth().Money();

            Assert.Empty(money.Due);
            Assert.Equal(string.Empty, money.DueTitle);
        }
    }
}
