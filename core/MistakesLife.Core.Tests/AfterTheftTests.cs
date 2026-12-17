using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Night;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Después del robo, parte 1 (D8-E2d-3, ideas 45 y 43 aprobadas por Isaias el 14-12-2026): desde tu
    /// número viejo le piden plata a tu gente y decides si avisas; semanas después tu celular aparece a
    /// la venta en Instante y decides si lo buscas con Carabineros, tú o lo dejas pasar.
    /// </summary>
    public class AfterTheftTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static FraudDefinition Chile => Content.GetCountry("pais.chile").Night!.Fraud!;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        /// <summary>Una persona de 30 años en Chile con cuenta, celular sin cuidados y su mamá con plata.</summary>
        private static LifeSession Robbed(out Character? mother)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            Settle(session);
            World world = session.World;
            Character player = world.Player;
            player.Routine = new Routine("libre");
            if (player.Account == null)
            {
                Run(world, "jugador.abrir_cuenta('banco.chile.nacional')");
            }

            Run(world, "jugador.dar_celular()");
            player.Move(world.Date, "movimiento.prueba", 600000 - player.Money);
            player.ClearFlag(FraudRules.LockFlag);
            player.ClearFlag(FraudRules.KeysFlag);
            player.ClearFlag(FraudRules.BlockedInTimeFlag);
            mother = player.MotherId is int id && world.TryGetCharacter(id, out Character? found) && found.IsAlive ? found : null;
            if (mother != null)
            {
                mother.Money = 1000000;
            }

            FraudRules.Commit(world, Content, player, Chile);
            return session;
        }

        private static void Settle(LifeSession session)
        {
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }
        }

        [Fact]
        public void Chile_TieneLasCifrasDeLaVenta_YLosMomentosDeCadaPaso()
        {
            Assert.InRange(Chile.SaleRecoveryPolice, 0.01, 0.99);
            Assert.InRange(Chile.SaleRecoverySelf, 0.01, 0.99);
            Assert.InRange(Chile.SaleRobberySelf, 0.01, 0.99);
            foreach (string step in new[] { FraudRules.WarnStep, FraudRules.RecoveredStep, FraudRules.NotRecoveredStep })
            {
                Assert.Contains(Content.Events, e => e.Conditions != null && e.Conditions.Contains("jugador.noche_paso == '" + step + "'"));
            }

            Assert.Equal("app.mensajito", Content.GetEvent("evento.chile.noche.aviso").App);
            Assert.Equal("app.instante", Content.GetEvent("evento.chile.noche.celular_venta").App);
        }

        [Fact]
        public void EntranATusApps_TuMamaNoPierdeNadaHastaElAviso()
        {
            LifeSession session = Robbed(out Character? mother);
            if (mother == null)
            {
                return;
            }

            Assert.True(FraudRules.FamilyAtRisk(session.World, session.World.Player));
            Assert.Equal(1000000m, mother.Money);
            Assert.Equal(0m, session.World.Player.Fraud!.Family);
        }

        [Fact]
        public void AvisarEnTodosTusGrupos_NadieLeTransfiereAlLadron()
        {
            LifeSession session = Robbed(out Character? mother);
            World world = session.World;
            Character? friend = FraudRules.ClosestFriend(world, world.Player);
            decimal friendMoney = friend?.Money ?? 0;

            Run(world, "jugador.avisar_robo('todos')");

            Assert.Equal(0m, world.Player.Fraud!.Family);
            if (mother != null)
            {
                Assert.Equal(1000000m, mother.Money);
            }

            Assert.Equal(friendMoney, friend?.Money ?? 0);
            Assert.Equal(FraudRules.FraudStep, world.Player.NightStep);
        }

        [Fact]
        public void AvisarSoloATuMama_LaSalva_PeroElLadronLeEscribeATuAmigo()
        {
            LifeSession session = Robbed(out Character? mother);
            World world = session.World;
            Character? friend = FraudRules.ClosestFriend(world, world.Player);
            if (friend != null)
            {
                friend.Money = 500000;
            }

            Run(world, "jugador.avisar_robo('mama')");

            Assert.Equal(0m, world.Player.Fraud!.Family);
            if (mother != null)
            {
                Assert.Equal(1000000m, mother.Money);
            }

            if (friend != null)
            {
                Assert.True(friend.Money < 500000);
            }
        }

        [Fact]
        public void NoAvisar_TuMamaLeTransfiereAlLadron()
        {
            LifeSession session = Robbed(out Character? mother);
            if (mother == null)
            {
                return;
            }

            World world = session.World;
            Run(world, "jugador.avisar_robo('despues')");

            Assert.True(world.Player.Fraud!.Family > 0);
            Assert.Equal(1000000m - world.Player.Fraud.Family, mother.Money);
            Assert.Equal(FraudRules.FraudStep, world.Player.NightStep);
        }

        [Fact]
        public void ElAviso_SaleComoCarta_ConElLogoDeMensajito()
        {
            LifeSession session = Robbed(out Character? mother);
            if (mother == null)
            {
                return;
            }

            session.World.Player.NightStep = FraudRules.WarnStep;
            PendingEvent? warn = null;
            for (int week = 0; week < 3 && warn == null; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending && warn == null)
                {
                    if (pending.EventId == "evento.chile.noche.aviso")
                    {
                        warn = pending;
                    }
                    else
                    {
                        session.Choose(pending.AvailableOptions[0]);
                    }
                }
            }

            Assert.NotNull(warn);
            Assert.Equal(3, warn!.AvailableOptions.Count);
            MomentCardView card = new LifePresenter(session).MomentCard()!;
            Assert.Equal("app.mensajito", card.AppId);
        }

        [Fact]
        public void TuCelularALaVenta_ConCarabineros_LoRecuperasONo_PeroNoTeAsaltan()
        {
            LifeSession session = Robbed(out _);
            World world = session.World;
            int freeBefore = FreeTimeRules.Left(world, Content, world.Player);

            Run(world, "jugador.gastar_tiempo_libre(1)");
            Run(world, "jugador.buscar_celular('carabineros')");

            Assert.Contains(world.Player.NightStep, new[] { FraudRules.RecoveredStep, FraudRules.NotRecoveredStep });
            Assert.Equal(System.Math.Max(0, freeBefore - 1), FreeTimeRules.Left(world, Content, world.Player));
        }

        [Fact]
        public void TuCelularALaVenta_JuntarteTu_PuedeTerminarEnAsalto()
        {
            LifeSession session = Robbed(out _);
            World world = session.World;

            Run(world, "jugador.buscar_celular('solo')");

            Assert.Contains(world.Player.NightStep, new[] { FraudRules.RecoveredStep, FraudRules.NotRecoveredStep, NightRules.Robbery });
        }

        [Fact]
        public void ElRobo_PlantaLaSemillaDeLaVenta()
        {
            EventDefinition theft = Content.GetEvent("evento.chile.noche.hurto");
            Assert.All(theft.Options.Where(o => o.Effects.Contains("jugador.despues_del_robo()")),
                o => Assert.Contains("plantar('semilla.chile.noche.celular_venta')", o.Effects));
        }
        [Fact]
        public void LaSemillaDeLaVenta_Despierta_ConElCelularEnInstante()
        {
            LifeSession session = Robbed(out _);
            World world = session.World;
            world.Player.Fraud = null;
            Run(world, "plantar('semilla.chile.noche.celular_venta')");
            Run(world, "semilla('semilla.chile.noche.celular_venta').fuerza = 100");
            bool seen = false;
            for (int week = 0; week < 30 && !seen; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending && !seen)
                {
                    seen = pending.EventId == "evento.chile.noche.celular_venta";
                    if (!seen)
                    {
                        session.Choose(pending.AvailableOptions[0]);
                    }
                }
            }

            Assert.True(seen);
        }
    }
}
