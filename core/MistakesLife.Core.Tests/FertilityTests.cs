using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D8-5a: un hijo nunca aparece de la nada; el embarazo dura nueve meses y la edad pesa.</summary>
    public class FertilityTests
    {
        private static readonly ContentDatabase Content = RepoPacks.Content;

        /// <summary>Una vida de 28 años con pareja del otro sexo que vive con ella.</summary>
        private static LifeSession Couple(string country = "pais.chile", int age = 28)
        {
            var session = new LifeSession(Content, 5, country);
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            World world = session.World;
            Character player = world.Player;
            if (FertilityRules.Partner(world, player) == null || FertilityRules.Partner(world, player)!.Sex == player.Sex)
            {
                if (player.PartnerId.HasValue)
                {
                    Run(world, "jugador.terminar_pareja()");
                }

                Run(world, player.Sex == Sex.Female ? "jugador.formar_pareja('masculino')" : "jugador.formar_pareja('femenino')");
            }

            CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static Character Carrier(World world) => FertilityRules.Carrier(world, world.Player)!;

        private static void Conceive(World world, bool trying = true)
        {
            if (trying)
            {
                FertilityRules.StartTrying(world, Content, world.Player);
            }

            FertilityRules.Conceive(world, Content, world.Player, Carrier(world), new GameRandom(1));
        }

        [Fact]
        public void SinPareja_NuncaHayEmbarazo()
        {
            var session = new LifeSession(Content, 5);
            new WeekCycle().AdvanceWeeks(session.World, (16 * GameDate.WeeksPerYear) + 2);
            Assert.Null(FertilityRules.Carrier(session.World, session.World.Player));
            Assert.False(FertilityRules.Month(session.World, Content, session.World.Player));
        }

        [Fact]
        public void LaEdadPesa_A25MasQueA41()
        {
            FertilityDefinition rules = Content.Fertility!;
            Assert.True(FertilityDefinition.ForAge(rules.MonthlyChance, 25) > FertilityDefinition.ForAge(rules.MonthlyChance, 41) * 3);
            Assert.Equal(0, FertilityDefinition.ForAge(rules.MonthlyChance, 46));
            Assert.True(FertilityDefinition.ForAge(rules.LossChance, 42) > FertilityDefinition.ForAge(rules.LossChance, 28) * 2);
        }

        [Fact]
        public void ParejaQueSeCuida_FallaPocasVeces_YQueBusca_MuchoMas()
        {
            FertilityDefinition rules = Content.Fertility!;
            Assert.InRange(FertilityRules.MethodFailurePerMonth(rules), 0.002, 0.005);
            LifeSession session = Couple();
            World world = session.World;
            Assert.True(FertilityRules.MonthlyChance(world, rules, world.Player, Carrier(world)) > 0.1);
        }

        [Fact]
        public void Embarazo_PasaPorLaNoticiaYElParto_YNaceConSusDosPapas()
        {
            LifeSession session = Couple();
            World world = session.World;
            Character partner = FertilityRules.Partner(world, world.Player)!;
            Conceive(world);
            int carrier = world.Player.Pregnancy!.CarrierId;
            int? other = world.Player.Pregnancy.OtherParentId;
            world.Player.Pregnancy = new Pregnancy(carrier, other, world.Date.AddWeeks(-4), true, null);
            Assert.Null(FertilityRules.Step(world, Content, world.Player));

            world.Player.Pregnancy = new Pregnancy(carrier, other, world.Date.AddWeeks(-5), true, null);
            Assert.Equal(FertilityRules.NewsStep, FertilityRules.Step(world, Content, world.Player));
            FertilityRules.Tell(world, world.Player);
            Assert.Null(FertilityRules.Step(world, Content, world.Player));

            world.Player.Pregnancy = new Pregnancy(carrier, other, world.Date.AddWeeks(-39), true, null) { Told = true };
            Assert.Equal(FertilityRules.BirthStep, FertilityRules.Step(world, Content, world.Player));

            Character child = FertilityRules.GiveBirth(world, Content, world.Player)!;
            Assert.Null(world.Player.Pregnancy);
            Assert.Contains(world.Player.Id, new[] { child.MotherId, child.FatherId });
            Assert.Contains(partner.Id, new[] { child.MotherId, child.FatherId });
            Assert.False(world.Player.HasFlag(FertilityRules.TryingFlag));
        }

        [Fact]
        public void Perdida_TerminaElEmbarazo_YSubeLaDepresion()
        {
            LifeSession session = Couple();
            World world = session.World;
            Conceive(world);
            world.Player.Pregnancy = new Pregnancy(world.Player.Pregnancy!.CarrierId, null, world.Date.AddWeeks(-10), true, world.Date) { Told = true };
            Assert.Equal(FertilityRules.LossStep, FertilityRules.Step(world, Content, world.Player));

            double before = Expression.Parse("jugador.riesgo_enfermedad('diagnostico.depresion')").Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsNumber("x");
            FertilityRules.Lose(world, world.Player);
            double after = Expression.Parse("jugador.riesgo_enfermedad('diagnostico.depresion')").Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsNumber("x");

            Assert.Null(world.Player.Pregnancy);
            Assert.Equal(before * 2, after, 6);
            Assert.True(world.Player.HasFlag(FertilityRules.TryingFlag));
        }

        [Fact]
        public void NoBuscado_EnChile_NoSePuedeInterrumpir_EnArgentinaSi()
        {
            LifeSession chile = Couple();
            Conceive(chile.World, trying: false);
            Run(chile.World, "jugador.noticia_embarazo()");
            Assert.ThrowsAny<System.Exception>(() => Run(chile.World, "jugador.decidir_embarazo('interrumpir')"));

            LifeSession argentina = Couple("pais.argentina");
            Conceive(argentina.World, trying: false);
            Run(argentina.World, "jugador.decidir_embarazo('interrumpir')");
            Assert.Null(argentina.World.Player.Pregnancy);
        }

        [Fact]
        public void DarloEnAdopcion_NaceSinEntrarATuFamilia()
        {
            LifeSession session = Couple();
            World world = session.World;
            Conceive(world, trying: false);
            Run(world, "jugador.decidir_embarazo('adopcion')");
            int before = world.ChildrenOf(world.Player.Id).Count();

            Assert.Null(FertilityRules.GiveBirth(world, Content, world.Player));
            Assert.Equal(before, world.ChildrenOf(world.Player.Id).Count());
        }

        [Fact]
        public void HablarDeHijos_SiLosDosQuieren_EmpiezanABuscar_YSiNoQuieres_QuedaLaMarca()
        {
            LifeSession session = Couple();
            World world = session.World;
            string answer = FertilityRules.Talk(world, Content, world.Player, FertilityRules.WantNow);
            Assert.Equal(answer == FertilityRules.WantNow, world.Player.HasFlag(FertilityRules.TryingFlag));
            Assert.Contains(world.Journal, e => e.TextKey == "diario.hijos.pareja." + answer);

            FertilityRules.Talk(world, Content, world.Player, FertilityRules.WantNever);
            Assert.True(world.Player.HasFlag(FertilityRules.NoChildrenFlag));
            Assert.False(world.Player.HasFlag(FertilityRules.TryingFlag));
        }

        [Fact]
        public void ElEmbarazo_SeGuardaYSeLee()
        {
            LifeSession session = Couple();
            World world = session.World;
            Conceive(world);
            world.Player.Pregnancy!.Told = true;
            world.Player.Pregnancy.Decision = FertilityRules.KeepDecision;

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            Pregnancy copy = loaded.World.Player.Pregnancy!;

            Assert.Equal(world.Player.Pregnancy.CarrierId, copy.CarrierId);
            Assert.Equal(world.Player.Pregnancy.Conceived.TotalWeeks, copy.Conceived.TotalWeeks);
            Assert.True(copy.Told);
            Assert.Equal(FertilityRules.KeepDecision, copy.Decision);
            Assert.Equal(world.Player.TryingSince!.Value.TotalWeeks, loaded.World.Player.TryingSince!.Value.TotalWeeks);
        }

        [Fact]
        public void CadaPasoDelEmbarazo_EsUnMomentoConFechaYLugar()
        {
            foreach (string id in new[] { "evento.embarazo.positivo", "evento.embarazo_no_planificado", "evento.embarazo.perdida", "evento.nace_hijo", "evento.embarazo.parto_adopcion" })
            {
                EventDefinition ev = Content.GetEvent(id);
                Assert.True(ev.OnPregnancyStep, id);
                Assert.Equal("lugar.casa", ev.Place);
            }
        }
    }
}
