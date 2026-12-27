using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D16b, la casa se mueve sola (ideas 1 a 3 aprobadas por Isaias el 27-12-2026): cada persona de la
    /// casa hace algo que sale de su vida, y la luz sigue la estación.
    /// </summary>
    public class HomeActivityTests
    {
        private static LifeSession Play(ulong seed, int years)
        {
            var session = new LifeSession(RepoPacks.Content, seed);
            session.TimeMachine.Enabled = false;
            var decider = new AutoDecider(RepoPacks.Content);
            GameRandom random = new GameRandom(seed).Fork("decisiones");
            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < years * GameDate.WeeksPerYear)
            {
                PendingEvent? pending = session.Pending;
                if (pending == null)
                {
                    session.Advance(4);
                    continue;
                }

                session.Choose(decider.Choose(session.World, pending, random));
            }

            return session;
        }

        private static IReadOnlyList<HomeActivity> Everything(World world, params Character[] people) =>
            HomeActivityRules.For(world, people, hasTv: true, hasSofa: true, hasKitchen: true);

        private static List<Character> Parents(World world) =>
            new[] { world.Player.MotherId, world.Player.FatherId }.Where(id => id.HasValue).Select(id => world.GetCharacter(id!.Value)).ToList();

        [Fact]
        public void Guagua_Juega_YAlgunAdultoCocina()
        {
            World world = new LifeSession(RepoPacks.Content, 7).World;
            List<Character> parents = Parents(world);
            Assert.NotEmpty(parents);

            IReadOnlyList<HomeActivity> doing = Everything(world, new[] { world.Player }.Concat(parents).ToArray());

            Assert.Equal(HomeActivity.Play, doing[0]);
            Assert.Single(doing, a => a == HomeActivity.Cook);
        }

        [Fact]
        public void QuienBuscaPega_MiraElCelular()
        {
            World world = new LifeSession(RepoPacks.Content, 7).World;
            Character parent = Parents(world)[0];
            parent.Job = null;
            parent.WorkStatus = WorkStatus.Unemployed;

            HomeActivity doing = HomeActivityRules.For(world, new[] { world.Player, parent }, true, true, hasKitchen: false)[1];

            Assert.Equal(HomeActivity.Phone, doing);
        }

        [Fact]
        public void ElJugador_HaceLoQuePusoEnSuHorario()
        {
            LifeSession session = Play(1, 12);
            Character player = session.World.Player;
            var routine = new Routine("prueba");
            routine.Set(0, RoutineBlock.Afternoon, "actividad.leer");
            player.Routine = routine;

            Assert.Equal(HomeActivity.Read, Everything(session.World, player)[0]);
        }

        [Fact]
        public void SinTeleNiCocina_NadieVeTeleNiCocina()
        {
            World world = new LifeSession(RepoPacks.Content, 7).World;
            Character[] people = new[] { world.Player }.Concat(Parents(world)).ToArray();

            IReadOnlyList<HomeActivity> doing = HomeActivityRules.For(world, people, hasTv: false, hasSofa: false, hasKitchen: false);

            Assert.DoesNotContain(HomeActivity.WatchTv, doing);
            Assert.DoesNotContain(HomeActivity.Cook, doing);
        }

        [Fact]
        public void EnUnaVida_LaCasaCambiaConLosMeses_YNoGastaAzar()
        {
            LifeSession session = Play(3, 8);
            var presenter = new LifePresenter(session);
            string first = presenter.Snapshot().Home.Signature;
            Assert.Equal(first, presenter.Snapshot().Home.Signature);

            var seen = new HashSet<HomeActivity>();
            LifeSession other = session;
            for (int years = 8; years < 11; years++)
            {
                other = Play(3, years);
                foreach (HomeMemberView member in new LifePresenter(other).Snapshot().Home.Members)
                {
                    seen.Add(member.Activity);
                }
            }

            Assert.True(seen.Count >= 2, "La casa se ve siempre igual: " + string.Join(", ", seen));
        }

        [Fact]
        public void TocarAAlguienDeLaCasa_DiceQueHaceYComoEsta_SinClaves()
        {
            LifeSession session = Play(1, 15);
            var presenter = new LifePresenter(session);

            foreach (HomeMemberView member in presenter.Snapshot().Home.Members)
            {
                HomePersonView? view = presenter.HomePerson(member.Id);
                Assert.NotNull(view);
                Assert.DoesNotContain("ui.", view!.Doing);
                Assert.True(view.Actions.Count <= LifePresenter.HomePersonActions);
                Assert.Equal(member.IsPlayer, view.Mood == null);
            }

            Assert.Null(presenter.HomePerson(-1));
        }

        [Fact]
        public void TodaActividad_TieneSuFrase()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 7));
            foreach (string doing in new[] { "conversar", "celular", "cocinar", "tele", "leer", "estudiar", "jugar", "nada" })
            {
                Assert.NotEqual("ui.casa.haciendo." + doing, presenter.Text("ui.casa.haciendo." + doing));
                Assert.NotEqual("ui.casa.haciendo." + doing + ".tu", presenter.Text("ui.casa.haciendo." + doing + ".tu"));
            }
        }

        [Theory]
        [InlineData(1, false, Season.Summer)]
        [InlineData(12, false, Season.Summer)]
        [InlineData(3, false, Season.Autumn)]
        [InlineData(6, false, Season.Winter)]
        [InlineData(9, false, Season.Spring)]
        [InlineData(7, true, Season.Summer)]
        [InlineData(1, true, Season.Winter)]
        public void LaEstacion_SaleDelMesYDelHemisferio(int month, bool northern, Season season)
        {
            Assert.Equal(season, SeasonRules.Of(month, northern));
        }
    }
}
