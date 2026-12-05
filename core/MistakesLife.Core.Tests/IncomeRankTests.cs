using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-3h4 (idea 10): tu liquidación dice dónde queda tu sueldo frente al país, con los tramos
    /// de la encuesta oficial (ESI 2025 del INE en Chile; EPH del INDEC en Argentina).
    /// </summary>
    public class IncomeRankTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static IncomeDistributionDefinition Chile => Content.GetCountry("pais.chile").Economy!.IncomeDistribution!;

        [Fact]
        public void LaMedianaDeLaEsi_DejaAMedioPaisDebajo()
        {
            // El INE: la mitad de los ocupados ganó $680.000 o menos en 2025.
            Assert.InRange(IncomeRankRules.ShareBelow(Chile, 680000m), 0.49, 0.51);
        }

        [Fact]
        public void ElSueldoMinimoNeto_QuedaEnElCuartoMasBajo()
        {
            // 430.077 líquido (mínimo de 2025): bajo él está cerca del 20 % de los ocupados.
            Assert.InRange(IncomeRankRules.ShareBelow(Chile, 430077m), 0.18, 0.22);
        }

        [Fact]
        public void SinIngreso_NadieGanaMenos_YEnElUltimoTramo_NoSeInventaLoDeArriba()
        {
            Assert.Equal(0, IncomeRankRules.ShareBelow(Chile, 0m));
            double top = IncomeRankRules.ShareBelow(Chile, 3000000m);
            Assert.Equal(top, IncomeRankRules.ShareBelow(Chile, 9000000m));
            Assert.InRange(top, 0.95, 0.96);
        }

        [Fact]
        public void ArgentinaUsaLosDecilesDelIndec()
        {
            IncomeDistributionDefinition argentina = Content.GetCountry("pais.argentina").Economy!.IncomeDistribution!;

            Assert.Equal(10, argentina.Brackets.Count);
            Assert.Equal(0.5, IncomeRankRules.ShareBelow(argentina, 580000m), 3);
        }

        [Fact]
        public void LaLiquidacion_DiceCuantosDeCada10GananMenos_YLaFuente()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            decimal net = PayrollCalculator.ToToday(1000000m, index);
            player.Job = new Job(JobKind.Employee, net, 1);
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);

            PayslipView payslip = new LifePresenter(session).Payslip()!;

            // Un millón líquido de hoy: sobre él queda cerca del 30 % de los ocupados de la ESI 2025.
            Assert.Equal("Tu sueldo en Chile", payslip.CountryTitle);
            Assert.InRange(payslip.CountryShare, 0.70, 0.72);
            Assert.Equal("Ganas más que 7 de cada 10 trabajadores", payslip.CountryLabel);
            Assert.Equal("Fuente: Encuesta Suplementaria de Ingresos 2025, INE", payslip.CountrySource);
        }

        [Fact]
        public void DentroDeUnTramo_SeRepartePorIgual()
        {
            var distribution = new IncomeDistributionDefinition
            {
                Source = "x",
                Brackets = new List<IncomeBracketDefinition>
                {
                    new IncomeBracketDefinition { UpTo = 100, Percent = 50 },
                    new IncomeBracketDefinition { Percent = 50 },
                },
            };

            Assert.Equal(0.25, IncomeRankRules.ShareBelow(distribution, 50m), 6);
            Assert.Equal(0.5, IncomeRankRules.ShareBelow(distribution, 100m), 6);
        }
    }
}
