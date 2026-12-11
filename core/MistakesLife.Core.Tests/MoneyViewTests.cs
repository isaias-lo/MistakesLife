using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Tu dinero (docs/diseno-app.md): la cartola muestra solo lo que de verdad se movió.</summary>
    public class MoneyViewTests
    {
        private static LifePresenter NewGame() => new LifePresenter(new LifeSession(RepoPacks.Content, 7));

        [Fact]
        public void TuDinero_AlNacer_NoTieneMovimientosNiDeudas()
        {
            MoneyView money = NewGame().Money();

            Assert.Empty(money.Lines);
            Assert.Empty(money.Debts);
            Assert.Equal(string.Empty, money.SpentLabel);
            Assert.Equal(string.Empty, money.DaysLabel);
            Assert.StartsWith("$", money.BalanceLabel);
        }

        [Fact]
        public void TuDinero_ConGastosDelMes_MuestraCadaGastoConElNombreDeSuDecision()
        {
            LifePresenter presenter = NewGame();
            Character player = presenter.Session.World.Player;
            player.LastExpenses = new[] { new PayslipLine("vivienda.pieza", 150000m), new PayslipLine("servicio.transporte.bus", 34980m) };

            MoneyView money = presenter.Money();

            Assert.Equal(new[] { "Arriendo de la pieza", "Transporte: micro o colectivo" }, money.Lines.Select(l => l.Label));
            Assert.All(money.Lines, l => Assert.False(l.IsIncome));
            Assert.Equal("-$150.000", money.Lines[0].AmountLabel);
            Assert.Equal("-$184.980", money.SpentLabel);

            // Sin sueldo no hay días de sueldo que contar.
            Assert.All(money.Lines, l => Assert.Equal(string.Empty, l.Note));
            Assert.Equal(string.Empty, money.DaysLabel);
        }

        [Fact]
        public void TuDinero_ConSueldo_PrimeroElSueldoYCadaGastoEnDiasDeSueldo()
        {
            LifePresenter presenter = NewGame();
            Character player = presenter.Session.World.Player;
            player.Job = new Job(JobKind.Employee, 600000m, 1);
            player.LastPayslip = new Payslip(GameDate.Start, JobKind.Employee, 600000m, Array.Empty<PayslipLine>(), 600000m);
            player.LastExpenses = new[] { new PayslipLine("vivienda.pieza", 120000m), new PayslipLine("servicio.celular.plan", 5000m) };
            player.LastDebtPayment = 40000m;

            MoneyView money = presenter.Money();

            MoneyLineView salary = money.Lines[0];
            Assert.True(salary.IsIncome);
            Assert.Equal("+$600.000", salary.AmountLabel);

            // 600.000 al mes son 20.000 por día: el arriendo es 6 días y el celular menos de uno.
            Assert.Equal("6 días de sueldo", money.Lines[1].Note);
            Assert.Equal("menos de un día de sueldo", money.Lines[2].Note);
            Assert.Equal("Cuotas de tus deudas", money.Lines[3].Label);
            Assert.Equal("2 días de sueldo", money.Lines[3].Note);
            Assert.Equal("El mes te costó 8 días de sueldo", money.DaysLabel);
        }

        [Fact]
        public void TuDinero_ConUnSueldoDeCasiNada_NoSeCae_YTopaLosDias()
        {
            // Un mes casi todo con licencia puede dejar una liquidación de unos pocos pesos.
            LifePresenter presenter = NewGame();
            Character player = presenter.Session.World.Player;
            player.Job = new Job(JobKind.Employee, 600000m, 1);
            player.LastPayslip = new Payslip(GameDate.Start, JobKind.Employee, 0.0001m, Array.Empty<PayslipLine>(), 0.0001m);
            player.LastExpenses = new[] { new PayslipLine("vivienda.pieza", 120000m) };

            MoneyView money = presenter.Money();

            Assert.Contains("9999", money.DaysLabel.Replace(".", string.Empty));
        }

        [Fact]
        public void TuDinero_ConDeudaAtrasada_LaMuestraConSuSaldoYSuAtraso()
        {
            LifePresenter presenter = NewGame();
            var debt = new Debt("deuda.chile.linea_credito", 250000m, 12, 1) { MonthsLate = 2 };
            presenter.Session.World.Player.AddDebt(debt);

            MoneyLineView line = Assert.Single(presenter.Money().Debts);

            Assert.Equal("Línea de crédito", line.Label);
            Assert.Equal("$250.000", line.AmountLabel);
            Assert.Equal("cuotas atrasadas: 2", line.Note);
        }

        // ---- D15-3h: Dinero con vida ----

        private static LifePresenter Paid(decimal gross = 600000m)
        {
            LifePresenter presenter = NewGame();
            Character player = presenter.Session.World.Player;
            player.Job = new Job(JobKind.Employee, gross, 1);
            player.LastPayslip = new Payslip(presenter.Session.World.Date, JobKind.Employee, gross,
                new[] { new PayslipLine("descuento.chile.afp", 66000m), new PayslipLine("descuento.chile.salud", 42000m) }, gross);
            player.LastExpenses = new[] { new PayslipLine("servicio.celular.plan", 5000m) };
            return presenter;
        }

        [Fact]
        public void Boleta_ConTodoPagado_LlevaElTimbrePagadaYLoUltimoQueEntro()
        {
            MoneyView money = Paid().Money();

            Assert.Equal(MoneyView.StampPaid, money.Stamp);
            Assert.Equal("Pagada", money.StampLabel);
            Assert.StartsWith("Boleta de ", money.MonthLabel);
            Assert.Equal(492000m, money.LastIncome);
            Assert.Equal("+$492.000 · Sueldo líquido", money.LastIncomeLabel);
            Assert.True(money.HasPayslip);
        }

        [Fact]
        public void Boleta_ConCuentasAtrasadas_LlevaElTimbreAtrasada()
        {
            LifePresenter presenter = Paid();
            presenter.Session.World.Player.UnpaidBills = 30000m;

            MoneyView money = presenter.Money();

            Assert.Equal(MoneyView.StampLate, money.Stamp);
            Assert.Equal("Atrasada", money.StampLabel);
        }

        [Fact]
        public void Boleta_SinGastos_NoLlevaTimbre()
        {
            MoneyView money = NewGame().Money();

            Assert.Equal(string.Empty, money.Stamp);
            Assert.Equal(string.Empty, money.LastIncomeLabel);
            Assert.False(money.HasPayslip);
            Assert.Empty(money.History);
        }

        [Fact]
        public void LineaDeTuPlata_SaleDeLosMovimientosDeTuCuenta_YMarcaElMesSinSueldo()
        {
            LifePresenter presenter = NewGame();
            Character player = presenter.Session.World.Player;
            GameDate today = presenter.Session.World.Date;
            player.Account = new BankAccount("banco.prueba", today.AddWeeks(-30));
            GameDate Back(int months) => today.AddWeeks(-(months * 52 / 12));

            // Cuatro meses con sueldo y gastos, salvo hace dos meses: sin sueldo.
            player.Move(Back(4), PayrollSystem.SalaryMovement, 500000m);
            player.Move(Back(4), "vivienda.pieza", -200000m);
            player.Move(Back(3), PayrollSystem.SalaryMovement, 500000m);
            player.Move(Back(3), "vivienda.pieza", -200000m);
            player.Move(Back(2), "vivienda.pieza", -200000m);
            player.Move(Back(1), PayrollSystem.SalaryMovement, 500000m);
            player.Move(Back(1), "vivienda.pieza", -200000m);

            MoneyView money = presenter.Money();

            Assert.True(money.History.Count >= LifePresenter.MoneyHistoryMinimum);
            Assert.Equal(1, money.History.Count(p => p.Low));
            Assert.All(money.History, p => Assert.InRange(p.Height, 0, 1));
            Assert.EndsWith(money.BalanceLabel, money.History[money.History.Count - 1].AmountLabel);
            Assert.EndsWith(": no te entró sueldo", money.HistoryNote);
        }

        [Fact]
        public void Liquidacion_MuestraElBrutoCadaDescuentoYElLiquido()
        {
            PayslipView payslip = Paid().Payslip()!;

            Assert.Equal("Liquidación de sueldo", payslip.Title);
            Assert.Equal("$600.000", payslip.GrossLabel);
            Assert.Equal(new[] { "-$66.000", "-$42.000" }, payslip.Lines.Select(l => l.AmountLabel));
            Assert.Equal("Cotización AFP (10 % + comisión)", payslip.Lines[0].Label);
            Assert.Equal("$492.000", payslip.NetLabel);
            Assert.Equal("Los descuentos son 5 días de sueldo", payslip.DaysNote);
        }

        [Fact]
        public void Liquidacion_SinTrabajo_NoHay()
        {
            Assert.Null(NewGame().Payslip());
        }

        [Fact]
        public void UnSueldoDeCentavos_NoRevientaLosDiasDeSueldo()
        {
            Assert.Equal(99999, LifePresenter.DaysOf(500000m, 0.01m));
            Assert.Equal(6, LifePresenter.DaysOf(60000m, 10000m));
        }
    }
}
