using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>La familia cambia mientras creces (familias distintas, parte 2): la separación de tus papás.</summary>
    public class FamilyChangeTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida chilena que nace con mamá y papá juntos.</summary>
        private static LifeSession WithBothParents(bool withGrandparents = false)
        {
            for (ulong seed = 1; ; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                if (BirthFamilyRules.ParentsTogether(session.World, session.World.Player)
                    && (!withGrandparents || BirthFamilyRules.LivingGrandparents(session.World, session.World.Player) > 0))
                {
                    return session;
                }
            }
        }

        private static bool Check(World world, string condition) =>
            Expression.Parse(condition).IsTrue(new EventScope(world, Content, world.Player, null, readOnly: true));

        /// <summary>Aplica los efectos de una opción del momento de la separación, con el papá como "persona".</summary>
        private static void Separate(World world, int option) =>
            Apply(world, "evento.chile.familia.separacion_papas", option, world.GetCharacter(world.Player.FatherId!.Value));

        /// <summary>Aplica los efectos de una opción de un momento, con esa persona.</summary>
        private static void Apply(World world, string eventId, int option, Character? person)
        {
            EventDefinition ev = Content.GetEvent(eventId);
            var scope = new EventScope(world, Content, world.Player, null, readOnly: false, person);
            foreach (string effect in ev.Options[option].Effects)
            {
                Effect.Parse(effect).Apply(scope);
            }
        }

        private static Character Mother(World world) => world.GetCharacter(world.Player.MotherId!.Value);

        private static Character Father(World world) => world.GetCharacter(world.Player.FatherId!.Value);

        [Fact]
        public void PapasJuntos_ViveConLosDos()
        {
            World world = WithBothParents().World;
            Assert.True(Check(world, "jugador.padres_juntos && jugador.vive_con_mama && jugador.vive_con_papa"));
        }

        [Fact]
        public void SeSeparan_YTeQuedasConTuMama_YaNoVivesConTuPapa()
        {
            World world = WithBothParents().World;
            Separate(world, 0);
            Assert.True(Check(world, "!jugador.padres_juntos && jugador.vive_con_mama && !jugador.vive_con_papa"));
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Assert.Null(mother.PartnerId);
            Assert.Contains(world.Journal, e => e.TextKey == "diario.familia.separacion_papas");
        }

        [Fact]
        public void SeSeparan_YTeQuedasConTuPapa_YaNoVivesConTuMama()
        {
            World world = WithBothParents().World;
            Separate(world, 1);
            Assert.True(Check(world, "jugador.vive_con_papa && !jugador.vive_con_mama"));
        }

        [Fact]
        public void SeSeparan_ConCuidadoCompartido_VivesConLosDos()
        {
            World world = WithBothParents().World;
            Separate(world, 2);
            Assert.True(Check(world, "!jugador.padres_juntos && jugador.vive_con_papa && jugador.vive_con_mama"));
        }

        [Fact]
        public void SeSeparan_TusHermanosQuedanContigo()
        {
            for (ulong seed = 1; seed < 400; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                World world = session.World;
                Character? sibling = world.Characters.FirstOrDefault(c => c.Id != world.Player.Id && c.MotherId == world.Player.MotherId && c.FatherId == world.Player.FatherId);
                if (sibling == null || !BirthFamilyRules.ParentsTogether(world, world.Player))
                {
                    continue;
                }

                Separate(world, 0);
                Assert.Equal(world.Player.MotherId, sibling.LivesWithId);
                return;
            }

            Assert.Fail("No hubo una vida con hermanos y papás juntos.");
        }

        [Fact]
        public void SinPapaReconocido_NoHaySeparacion()
        {
            for (ulong seed = 1; ; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                if (!session.World.Player.FatherId.HasValue)
                {
                    Assert.False(Check(session.World, "jugador.padres_juntos"));
                    Assert.True(Check(session.World, "jugador.vive_con_mama && !jugador.vive_con_papa"));
                    return;
                }
            }
        }

        [Fact]
        public void ConSuAbuela_NoViveConSusPapas()
        {
            for (ulong seed = 1; ; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                if (session.World.Player.Upbringing == Upbringing.Relatives)
                {
                    Assert.True(Check(session.World, "!jugador.vive_con_mama && !jugador.vive_con_papa && jugador.crianza == 'familia'"));
                    return;
                }
            }
        }

        /// <summary>
        /// Meta real (Mapa de la Niñez, Casen 2022): a los 17, cerca del 69 % vive con sus dos papás.
        /// Al nacer son el 81 %; las separaciones (y alguna muerte) bajan esa parte con los años.
        /// </summary>
        [Fact]
        [Trait(TestKinds.Name, TestKinds.ManyLives)]
        public void ALos17_CercaDelSetentaPorCiento_SigueConSusDosPapas()
        {
            const int lives = 300;
            int together = 0;
            int alive = 0;
            for (ulong seed = 1; seed <= lives; seed++)
            {
                var session = new LifeSession(Content, seed * 31, "pais.chile");
                int target = 17 * GameDate.WeeksPerYear;
                while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < target)
                {
                    if (session.Pending != null)
                    {
                        session.Choose(session.Pending.AvailableOptions[0]);
                        continue;
                    }

                    session.Advance(target - session.World.Player.AgeInWeeks(session.World.Date));
                }

                if (!session.World.Player.IsAlive)
                {
                    continue;
                }

                alive++;
                if (BirthFamilyRules.ParentsTogether(session.World, session.World.Player))
                {
                    together++;
                }
            }

            double share = together / (double)alive;
            Assert.InRange(share, 0.62, 0.77);
        }

        [Fact]
        public void TuMamaTieneParejaNueva_EnTuGenteSaleComoPadrastroOMadrastra()
        {
            LifeSession session = WithBothParents();
            World world = session.World;
            Separate(world, 0);
            Assert.True(Check(world, "jugador.madre.pareja == nada"));

            Apply(world, "evento.chile.familia.pareja_mama", 0, Mother(world));

            Character partner = world.GetCharacter(Mother(world).PartnerId!.Value);
            Assert.NotEqual(Father(world).Id, partner.Id);
            Assert.Contains(world.Journal, e => e.TextKey == "diario.familia.pareja_mama");
            // Sigues separado de tu papá y viviendo con tu mamá.
            Assert.True(Check(world, "!jugador.padres_juntos && jugador.vive_con_mama"));
            var people = new Presentation.LifePresenter(session).People();
            string[] stepKeys = { "Padrastro", "Madrastra", "Pareja de tu mamá" };
            Assert.Contains(people.Close, row => row.Id == partner.Id && stepKeys.Contains(row.Relation));
        }

        [Fact]
        public void NuevaPareja_NoSirveParaElJugador()
        {
            World world = WithBothParents().World;
            var scope = new EventScope(world, Content, world.Player, null, readOnly: false);
            Assert.Throws<ScriptException>(() => Effect.Parse("jugador.nueva_pareja()").Apply(scope));
        }

        [Fact]
        public void LlegaUnHermanoMenor_TienesUnHermanoMasEnLaCasa()
        {
            World world = WithBothParents().World;
            int before = world.ChildrenOf(Mother(world).Id).Count();

            Apply(world, "evento.chile.familia.nuevo_hermano", 0, Mother(world));

            Character baby = world.ChildrenOf(Mother(world).Id).OrderBy(c => c.BirthDate.TotalWeeks).Last();
            Assert.Equal(before + 1, world.ChildrenOf(Mother(world).Id).Count());
            Assert.Equal(world.Player.FatherId, baby.FatherId);
            Assert.Contains(world.Journal, e => e.TextKey == "diario.familia.nuevo_hermano");
        }

        [Fact]
        public void MuerenTusPapas_ConAbuelos_TeVasConTuFamilia()
        {
            World world = WithBothParents(withGrandparents: true).World;
            Mother(world).Die(world.Date);
            Father(world).Die(world.Date);
            Assert.True(Check(world, "!jugador.vive_con_mama && !jugador.vive_con_papa && jugador.abuelos_vivos > 0"));

            Apply(world, "evento.chile.familia.sin_papas", 0, Mother(world));

            Assert.Equal(Upbringing.Relatives, world.Player.Upbringing);
            Assert.True(Check(world, "jugador.crianza == 'familia'"));
        }

        [Fact]
        public void MuerenTusPapas_SinFamilia_VasAUnaResidencia()
        {
            World world = WithBothParents().World;
            Mother(world).Die(world.Date);
            Father(world).Die(world.Date);

            Apply(world, "evento.chile.familia.sin_papas", 1, Mother(world));

            Assert.Equal(Upbringing.Residence, world.Player.Upbringing);
        }

        [Fact]
        public void MuereSoloUnoDeTusPapas_SigueElOtro_YNoHayJuez()
        {
            World world = WithBothParents().World;
            Mother(world).Die(world.Date);
            Assert.True(Check(world, "jugador.vive_con_papa"));
            Assert.False(Check(world, Content.GetEvent("evento.chile.familia.sin_papas").Conditions!));
        }

        [Fact]
        public void TeQuedasConTuMama_SeFijaLaPension_YDespuesPuedeNoLlegar()
        {
            LifeSession session = WithBothParents();
            World world = session.World;
            // La pensión se fija desde que el niño tiene 2 años (antes no vive el momento).
            new Simulation.WeekCycle().AdvanceWeeks(world, 3 * GameDate.WeeksPerYear, out _);
            if (!BirthFamilyRules.ParentsTogether(world, world.Player))
            {
                return;
            }

            Separate(world, 0);
            Assert.True(Check(world, Content.GetEvent("evento.chile.familia.pension_fijada").Conditions!));
            Assert.False(Check(world, Content.GetEvent("evento.chile.familia.pension_no_llego").Conditions!));

            Apply(world, "evento.chile.familia.pension_fijada", 0, Mother(world));

            Assert.True(Check(world, Content.GetEvent("evento.chile.familia.pension_no_llego").Conditions!));
            Apply(world, "evento.chile.familia.pension_no_llego", 1, Mother(world));
            Assert.Contains(world.Journal, e => e.TextKey == "diario.familia.pension_no_llego");
        }

        [Fact]
        public void ConCuidadoCompartido_NoHayPensionQueFijar()
        {
            World world = WithBothParents().World;
            Separate(world, 2);
            Assert.False(Check(world, Content.GetEvent("evento.chile.familia.pension_fijada").Conditions!));
        }

        [Fact]
        public void LaParejaNuevaTraeHijos_SonTusHermanastros_YNoTusHermanos()
        {
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                World world = session.World;
                if (!BirthFamilyRules.ParentsTogether(world, world.Player))
                {
                    continue;
                }

                Separate(world, 0);
                Apply(world, "evento.chile.familia.pareja_mama", 0, Mother(world));
                var steps = BirthFamilyRules.StepSiblings(world, world.Player);
                if (steps.Count == 0)
                {
                    continue;
                }

                Character partner = world.GetCharacter(Mother(world).PartnerId!.Value);
                Assert.All(steps, c => Assert.True(c.MotherId == partner.Id || c.FatherId == partner.Id));
                Assert.All(steps, c => Assert.True(c.MotherId != Mother(world).Id && c.FatherId != Father(world).Id));
                Assert.True(Check(world, "jugador.hermanastro != nada"));
                var people = new Presentation.LifePresenter(session).People();
                Assert.Contains(people.Close, row => row.Id == steps[0].Id && row.Relation.StartsWith("Hermanastr", System.StringComparison.Ordinal));

                // Una guagua de tu mamá con su pareja es tu medio hermano, no tu hermanastro.
                Apply(world, "evento.chile.familia.nuevo_hermano", 0, Mother(world));
                Assert.Equal(steps.Count, BirthFamilyRules.StepSiblings(world, world.Player).Count);
                return;
            }

            Assert.Fail("En 40 vidas ninguna pareja nueva trajo hijos.");
        }
    }
}
