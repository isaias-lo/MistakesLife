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
    /// D6-2a: el banco le pone nota a cómo pagas, de 1 a 999. Sale de tu vida real: pagar a
    /// tiempo, lo que debes, el tiempo con cuenta y el registro de morosos (DICOM).
    /// </summary>
    public class CreditScoreTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static CreditScoreDefinition Rules => Content.GetCountry("pais.chile").Economy!.Banks!.Score!;

        /// <summary>Una vida en Chile a los 24 años, sin pega, con su cuenta en el Banco Nacional.</summary>
        private static LifeSession WithAccount(ulong seed = 5)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (24 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Run(world, "jugador.dejar_trabajo()");
            world.Player.Money = 200000;
            Run(world, "jugador.abrir_cuenta('banco.chile.nacional')");
            return session;
        }

        private static void Play(LifeSession session, int weeks)
        {
            int target = session.World.Date.TotalWeeks + weeks;
            while (session.World.Player.IsAlive && session.World.Date.TotalWeeks < target)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(target - session.World.Date.TotalWeeks);
            }
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        [Fact]
        public void AbrirCuenta_PartesEnElMedio_ComoPagadorRegular()
        {
            LifeSession session = WithAccount();

            CreditScoreView score = new LifePresenter(session).CreditScore()!;

            Assert.Equal(Rules.Initial, score.Score);
            Assert.Equal(999, score.Max);
            Assert.Equal("Pagador regular", score.Phrase);
            Assert.Equal(4, score.Factors.Count);
            Assert.Equal("DICOM", score.Factors[3].Title);
            Assert.Equal("no estás", score.Factors[3].Detail);
            Assert.Empty(score.RegistryMessage);
        }

        [Fact]
        public void SinCuenta_NoHayPuntaje()
        {
            var session = new LifeSession(Content, 5, "pais.chile");

            Assert.Null(new LifePresenter(session).CreditScore());
        }

        [Fact]
        public void PagandoATiempo_ElPuntajeSubeDeAPoco_YDiceCuantoSubioEnElAno()
        {
            LifeSession session = WithAccount();
            Run(session.World, "jugador.trabajar(900000)");

            Play(session, 60);

            BankAccount account = session.World.Player.Account!;
            Assert.Equal(BankAccount.ScoreMonthsKept, account.ScoreHistory.Count);
            Assert.True(account.CreditScore > Rules.Initial);
            for (int i = 1; i < account.ScoreHistory.Count; i++)
            {
                Assert.InRange(account.ScoreHistory[i] - account.ScoreHistory[i - 1], 0, Rules.MaxRisePerMonth);
            }

            CreditScoreView score = new LifePresenter(session).CreditScore()!;
            Assert.StartsWith("El año pasado tenías ", score.YearLabel);
            Assert.Contains("subió", score.YearLabel);
            Assert.Equal(CreditFactorView.Up, score.Factors[0].Trend);
            Assert.Contains("meses seguidos sin atraso", score.Factors[0].Detail);
            Assert.Equal("1 año", score.Factors[2].Detail);
        }

        [Fact]
        public void SinPagarLaCuota_CaesEnDicom_YElPuntajeSeHunde()
        {
            LifeSession session = WithAccount();
            World world = session.World;
            Run(world, "jugador.endeudarse('deuda.chile.consumo', 3000000)");

            // Sin un peso durante 40 semanas, pase lo que pase en su vida (no depende de la semilla).
            for (int week = 0; week < 40 && world.Player.IsAlive; week++)
            {
                world.Player.Money = 0;
                Play(session, 1);
            }

            Assert.True(world.Player.Delinquent);
            CreditScoreView score = new LifePresenter(session).CreditScore()!;
            Assert.True(score.Score <= Rules.MaxWhileDelinquent);
            Assert.Equal("Riesgo alto", score.Phrase);
            Assert.Equal(CreditFactorView.Down, score.Factors[0].Trend);
            Assert.Equal("estás", score.Factors[3].Detail);
            Assert.StartsWith("Estás en DICOM porque tu crédito de consumo lleva ", score.RegistryMessage);
        }

        [Fact]
        public void Objetivo_CuotasSobreElMaximo_RestanPorCadaPunto()
        {
            // Tres años pagando a tiempo y diez con cuenta: un excelente pagador.
            var account = new BankAccount("banco.chile.nacional", GameDate.Start) { MonthsOnTime = 36 };
            var character = new Character(1, "Ana", "Prueba", Sex.Female, GameDate.Start, new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50));
            GameDate today = GameDate.Start.AddWeeks(10 * GameDate.WeeksPerYear);
            int clean = CreditScoreRules.Target(Rules, character, account, today);
            Assert.True(clean >= 800);

            character.LastDebtPayment = 100000;

            // Sin sueldo y con cuotas: todo el sueldo se va en cuotas (100 %), 75 puntos sobre el 25 %.
            Assert.Equal(clean - (75 * Rules.PerPointOverMax), CreditScoreRules.Target(Rules, character, account, today));
        }

        [Fact]
        public void Paso_SubeDeAPoco_YBajaRapido()
        {
            Assert.Equal(500 + Rules.MaxRisePerMonth, CreditScoreRules.Step(Rules, 500, 900));
            Assert.Equal(500 - Rules.MaxDropPerMonth, CreditScoreRules.Step(Rules, 500, 100));
            Assert.Equal(510, CreditScoreRules.Step(Rules, 500, 510));
        }

        [Fact]
        public void GuardarYCargar_ConservaElPuntajeYSuHistoria()
        {
            LifeSession session = WithAccount();
            Run(session.World, "jugador.trabajar(900000)");
            Play(session, 20);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            BankAccount before = session.World.Player.Account!;
            BankAccount after = loaded.World.Player.Account!;
            Assert.Equal(before.CreditScore, after.CreditScore);
            Assert.Equal(before.MonthsOnTime, after.MonthsOnTime);
            Assert.Equal(before.ScoreHistory, after.ScoreHistory);
        }
    }
}
