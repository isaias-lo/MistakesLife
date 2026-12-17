using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Night;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// El robo que te puede dejar sin nada (la noche, parte E2b, aprobada por Isaias el 06-12-2026):
    /// si te roban el celular y te faltaban cuidados, entran a tus apps; el reclamo sigue la Ley
    /// 20.009 (con la reforma de la Ley 21.673) y, si el banco alega culpa grave, el juzgado decide.
    /// Los tres escudos: el seguro del celular, el seguro del banco y tus cuidados.
    /// </summary>
    public class FraudTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static FraudDefinition Chile => Content.GetCountry("pais.chile").Night!.Fraud!;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static bool Check(World world, string condition) =>
            Expression.Parse(condition).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsBool(condition);

        /// <summary>Una persona de 30 años en Chile con contrato, cuenta en el banco y celular.</summary>
        private static LifeSession Worker(decimal money = 600000)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            World world = session.World;
            Character player = world.Player;
            player.Routine = new Routine("libre");
            player.Job = new Job(JobKind.Employee, 1200000, 1) { MonthsInJob = 36 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 1200000, new System.Collections.Generic.List<PayslipLine>(), 1200000);
            if (player.Account == null)
            {
                Run(world, "jugador.abrir_cuenta('banco.chile.nacional')");
            }

            Run(world, "jugador.dar_celular()");
            player.Move(world.Date, "movimiento.prueba", money - player.Money);
            player.ClearFlag(FraudRules.LockFlag);
            player.ClearFlag(FraudRules.KeysFlag);
            player.ClearFlag(FraudRules.SecondKeyFlag);
            player.ClearFlag(FraudRules.BlockedInTimeFlag);
            return session;
        }

        [Fact]
        public void Chile_TieneElFraude_ConLaLeyDeFraudes()
        {
            Assert.Equal(35m, Chile.Threshold);
            Assert.True(Chile.CarefulChance < Chile.CarelessChance);
            Assert.True(Content.TryGetCourtCase(Chile.CourtCase, out _));
            Assert.Equal("servicio.seguro_celular", Chile.PhoneInsurance);
            Assert.Equal("servicio.seguro_banco", Chile.BankInsurance);
        }

        [Fact]
        public void SinCuidados_EntranATusApps_TransfierenYPidenUnCreditoATuNombre()
        {
            World world = Worker().World;
            Character player = world.Player;
            int debtsBefore = player.Debts.Count;

            FraudCase record = FraudRules.Commit(world, Content, player, Chile);

            Assert.True(record.Transfer > 0);
            Assert.True(record.Loan > 0, "con contrato, el banco le da el crédito preaprobado a quien entra a su app");
            Assert.True(player.Debts.Count >= debtsBefore && player.Debts.Any(d => d.Balance >= record.Loan));
            Assert.Equal(600000 - record.Transfer, player.Money);
            Assert.Same(record, player.Fraud);
            Assert.True(Check(world, "jugador.fraude_pendiente"));
        }

        [Fact]
        public void SiBloqueasteATiempo_SoloAlcanzanLaPrimeraTransferencia()
        {
            World world = Worker().World;
            Character player = world.Player;
            player.SetFlag(FraudRules.BlockedInTimeFlag);

            FraudCase record = FraudRules.Commit(world, Content, player, Chile);

            Assert.True(record.Transfer > 0);
            Assert.Equal(0m, record.Loan);
            Assert.Equal(0m, record.Stocks);
            Assert.Equal(0m, record.Family);
        }

        [Fact]
        public void ConTusCuidados_ElBancoTeDevuelveTodo_YAnulaElCredito()
        {
            World world = Worker().World;
            Character player = world.Player;
            player.SetFlag(FraudRules.LockFlag);
            player.SetFlag(FraudRules.KeysFlag);
            decimal debtBefore = player.Debts.Sum(d => d.Balance);
            FraudCase record = FraudRules.Commit(world, Content, player, Chile);
            Assert.True(record.Loan > 0);

            FraudRules.Claim(world, Content, player);

            Assert.False(record.GraveFault);
            Assert.Equal("devuelto", record.Outcome);
            Assert.Equal(record.Bank, record.Refunded);
            Assert.Equal(600000m, player.Money);
            Assert.Equal(debtBefore, player.Debts.Sum(d => d.Balance));
        }

        [Fact]
        public void SinCuidados_TeDevuelvenHasta35UF_YElRestoLoDecideElJuzgado()
        {
            World world = Worker().World;
            Character player = world.Player;
            FraudCase record = FraudRules.Commit(world, Content, player, Chile);
            decimal threshold = FraudRules.ThresholdToday(world, Content, player);
            Assert.True(record.Bank > threshold);
            Assert.True(Check(world, "jugador.fraude_culpa_grave"));

            FraudRules.Claim(world, Content, player);

            Assert.True(record.GraveFault);
            Assert.Equal(threshold, record.Refunded);
            Assert.Equal(string.Empty, record.Outcome);
        }

        [Fact]
        public void SiPierdesElJuicio_DevuelvesLoQueTeHabianDevuelto()
        {
            World world = Worker().World;
            Character player = world.Player;
            FraudCase record = FraudRules.Commit(world, Content, player, Chile);
            FraudRules.Claim(world, Content, player);
            decimal before = player.Money;
            decimal refunded = record.Refunded;

            FraudRules.Lose(world, player);

            Assert.Equal("perdido", record.Outcome);
            Assert.Equal(before - refunded, player.Money);
        }

        [Fact]
        public void SiGanasElJuicio_TeDevuelvenElResto()
        {
            World world = Worker().World;
            Character player = world.Player;
            FraudCase record = FraudRules.Commit(world, Content, player, Chile);
            FraudRules.Claim(world, Content, player);

            FraudRules.Win(world, Content, player);

            Assert.Equal("ganado", record.Outcome);
            Assert.Equal(record.Bank, record.Refunded);
        }

        [Fact]
        public void TusAcciones_SinSegundaClave_LasVenden_YConSegundaClave_No()
        {
            foreach (bool secondKey in new[] { false, true })
            {
                World world = Worker(3000000).World;
                Character player = world.Player;
                StockMarketRules.Ensure(world, Content, "pais.chile");
                string share = Content.GetCountry("pais.chile").Economy!.StockMarket!.Instruments.First(i => i.IsShare).Id;
                Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, share, 100));
                if (secondKey)
                {
                    player.SetFlag(FraudRules.SecondKeyFlag);
                }

                FraudCase record = FraudRules.Commit(world, Content, player, Chile);

                Assert.Equal(secondKey, record.Stocks == 0);
                Assert.Equal(secondKey, player.Portfolio!.Holdings.Any());
            }
        }

        [Fact]
        public void LePidenPlataATuMama_YElChatTePregunta()
        {
            World world = Worker().World;
            Character player = world.Player;
            Assert.True(player.MotherId.HasValue);
            Character mother = world.GetCharacter(player.MotherId!.Value);
            if (!mother.IsAlive)
            {
                return;
            }

            mother.Money = 1000000;
            FraudCase record = FraudRules.Commit(world, Content, player, Chile);
            // Desde D8-E2d-3 la plata de tu mamá se va en el paso del aviso, si no avisas a tiempo.
            Assert.Equal(1000000m, mother.Money);
            FraudRules.Warn(world, Content, player, "despues");

            Assert.True(record.Family > 0);
            Assert.Equal(1000000 - record.Family, mother.Money);
            Assert.True(Check(world, "jugador.fraude_familia > 0"));
        }

        [Fact]
        public void SeguroDelCelular_SinDenuncia_NoPaga()
        {
            World world = Worker().World;
            Character player = world.Player;
            Run(world, "jugador.contratar('servicio.seguro_celular.robo')");
            Run(world, "jugador.perder_celular()");
            Assert.True(Check(world, "jugador.seguro_celular"));

            Run(world, "jugador.no_denunciar('denuncia.robo_celular')");
            Assert.False(Check(world, "jugador.seguro_celular_cubre"));

            Run(world, "jugador.denunciar('denuncia.robo_celular')");
            Assert.True(Check(world, "jugador.seguro_celular_cubre"));
            decimal before = player.Money;
            Run(world, "jugador.cobrar_seguro_celular()");
            Assert.NotNull(player.Phone);
            Assert.True(player.Money < before);
        }

        [Fact]
        public void ConSeguro_DespuesDelRobo_PrimeroVieneElSeguro()
        {
            World world = Worker().World;
            Character player = world.Player;
            Run(world, "jugador.contratar('servicio.seguro_celular.robo')");

            FraudRules.AfterTheft(world, Content, player);
            if (player.NightStep == FraudRules.WarnStep)
            {
                // Entraron y tu mamá tenía plata: primero el aviso (D8-E2d-3), después el seguro.
                FraudRules.Warn(world, Content, player, "todos");
            }

            Assert.Equal(FraudRules.InsuranceStep, player.NightStep);
            FraudRules.AfterInsurance(player);
            Assert.Equal(FraudRules.IsPending(player) ? FraudRules.FraudStep : string.Empty, player.NightStep);
        }

        [Fact]
        public void SeguroDelBanco_TeDevuelveLoDelAsalto()
        {
            World world = Worker().World;
            Character player = world.Player;
            decimal before = player.Money;
            Run(world, "jugador.cobrar_seguro_banco(20000)");
            Assert.Equal(before, player.Money);

            Run(world, "jugador.contratar('servicio.seguro_banco.apoyo')");
            Run(world, "jugador.cobrar_seguro_banco(20000)");
            Assert.Equal(before + 20000, player.Money);
        }

        [Fact]
        public void ElFraude_SeGuardaYSeCarga()
        {
            LifeSession session = Worker();
            FraudCase record = FraudRules.Commit(session.World, Content, session.World.Player, Chile);
            FraudRules.Claim(session.World, Content, session.World.Player);

            LifeSession loaded = LifeSession.LoadFromBytes(Content, session.SaveToBytes());

            FraudCase? copy = loaded.World.Player.Fraud;
            Assert.NotNull(copy);
            Assert.Equal(record.Transfer, copy!.Transfer);
            Assert.Equal(record.Loan, copy.Loan);
            Assert.Equal(record.Refunded, copy.Refunded);
            Assert.Equal(record.GraveFault, copy.GraveFault);
            Assert.Equal(record.HadSomeCare, copy.HadSomeCare);
            Assert.Equal(record.Date.TotalWeeks, copy.Date.TotalWeeks);
        }

        /// <summary>Avanza hasta que aparece ese momento (eligiendo lo primero en los demás), o null.</summary>
        private static PendingEvent? WaitFor(LifeSession session, string eventId, int weeks)
        {
            for (int i = 0; i < weeks; i++)
            {
                if (session.Pending == null)
                {
                    session.Advance(1);
                }

                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == eventId)
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            return null;
        }

        private static void ChooseText(LifeSession session, string eventId, string optionKey)
        {
            Content.TryGetEvent(eventId, out EventDefinition? ev);
            int index = ev!.Options.FindIndex(o => o.TextKey == optionKey);
            Assert.True(index >= 0, optionKey);
            session.Choose(index);
        }

        [Fact]
        public void SinCuidados_ReclamasYElBancoTeLlevaAlJuzgado_SinAbogadoPierdes()
        {
            LifeSession session = Worker();
            World world = session.World;
            Character player = world.Player;
            FraudRules.Commit(world, Content, player, Chile);
            player.NightStep = FraudRules.FraudStep;

            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude", 4));
            ChooseText(session, "evento.chile.noche.fraude", "opcion.chile.noche.fraude.reclamar_culpa");
            Assert.Contains(world.CourtCases, c => c.TypeId == Chile.CourtCase && c.OwnerId == player.Id && c.IsOpen);

            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude_audiencia", 20));
            ChooseText(session, "evento.chile.noche.fraude_audiencia", "opcion.chile.noche.fraude_audiencia.solo");

            Assert.NotNull(WaitFor(session, "evento.chile.noche.fraude_sentencia", 20));
            ChooseText(session, "evento.chile.noche.fraude_sentencia", "opcion.chile.noche.fraude_sentencia.perdida");
            Assert.Equal("perdido", player.Fraud!.Outcome);
            Assert.DoesNotContain(world.CourtCases, c => c.TypeId == Chile.CourtCase && c.IsOpen);
        }
    }
}
