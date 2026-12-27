using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D8-5c-2: el nombre de la guagua se elige entre los dos, y quién cedió se recuerda (boceto K e idea 85).</summary>
    public class ChildNameTests
    {
        private static readonly ContentDatabase Content = RepoPacks.Content;

        [Fact]
        public void SinGuaguaRecienNacida_NoHayHojaDelRegistroCivil()
        {
            LifeSession session = Couple();
            Assert.Null(new LifePresenter(session).ChildName());
        }

        [Fact]
        public void RecienNacida_TieneSusApellidosYNombresSinRepetirLosDeSusHermanos()
        {
            LifeSession session = Couple();
            Character older = Birth(session);
            older.SetFlag(ChildNameRules.RegisteredFlag);
            Character child = Birth(session);
            ChildNameView view = new LifePresenter(session).ChildName()!;

            Assert.Equal(child.Id, view.ChildId);
            Assert.Equal(child.LastName, view.Surnames);
            Assert.NotNull(view.PartnerId);
            Assert.True(view.Suggestions.Count >= 4);
            Assert.DoesNotContain(older.FirstName, view.Suggestions);
            Assert.DoesNotContain(view.PartnerProposal, view.Suggestions);
            Assert.Equal(view.Suggestions.Count, view.Suggestions.Distinct().Count());
        }

        [Fact]
        public void MirarLosNombresYPreguntar_NoCambiaLaVida()
        {
            LifeSession session = Couple();
            Birth(session);
            string before = session.SaveToText();
            var presenter = new LifePresenter(session);
            ChildNameView view = presenter.ChildName()!;
            foreach (string name in view.Suggestions)
            {
                Assert.Equal(presenter.ChildNameVote(name).Likes, presenter.ChildNameVote(" " + name + " ").Likes);
            }

            Assert.Equal(view.Suggestions, presenter.ChildName()!.Suggestions);
            Assert.Equal(before, session.SaveToText());
        }

        [Fact]
        public void SuPareja_AlgunosNombresLeGustanYOtrosNo()
        {
            LifeSession session = Couple();
            Birth(session);
            var presenter = new LifePresenter(session);
            ChildNameView view = presenter.ChildName()!;
            Assert.Contains(view.Suggestions, n => presenter.ChildNameVote(n).Likes);
            Assert.Contains(view.Suggestions, n => !presenter.ChildNameVote(n).Likes);
            Assert.True(presenter.ChildNameVote(view.PartnerProposal).Likes);
        }

        [Fact]
        public void PonerleElNombreDeSuPareja_LosUneMasQueAcordar_YInsistirDejaRencor()
        {
            (int agreed, int agreedRancor) = Result(ChildNameRules.AgreedJournal, (view, vote) => view.Suggestions.First(n => vote(n)));
            (int yielded, int yieldedRancor) = Result(ChildNameRules.YieldedJournal, (view, vote) => view.PartnerProposal);
            (int insisted, int insistedRancor) = Result(ChildNameRules.InsistedJournal, (view, vote) => view.Suggestions.First(n => !vote(n)));

            Assert.True(yielded > agreed && agreed > 0 && insisted < 0);
            Assert.Equal(0, agreedRancor);
            Assert.Equal(0, yieldedRancor);
            Assert.True(insistedRancor > 0);
        }

        [Fact]
        public void Inscrita_YaNoSePuedeInscribirDeNuevo()
        {
            LifeSession session = Couple();
            Character child = Birth(session);
            session.RegisterChildName(child.Id, "  María   Paz ");
            Assert.Equal("María Paz", child.FirstName);
            Assert.Null(new LifePresenter(session).ChildName());
            Assert.Throws<InvalidOperationException>(() => session.RegisterChildName(child.Id, "Emilia"));
        }

        [Fact]
        public void PasadoElPrimerMes_SeQuedaConElNombreQueTenia()
        {
            LifeSession session = Couple();
            Character child = Birth(session);
            string name = child.FirstName;
            new WeekCycle().AdvanceWeeks(session.World, FertilityRules.NamingWeeks + 1);
            Assert.Null(new LifePresenter(session).ChildName());
            Assert.Equal(name, child.FirstName);
        }

        [Fact]
        public void SinPareja_EligeSolo_YQuedaEnElDiario()
        {
            LifeSession session = Couple();
            Character child = Birth(session);
            Run(session.World, "jugador.terminar_pareja()");
            var presenter = new LifePresenter(session);
            ChildNameView view = presenter.ChildName()!;
            Assert.Null(view.PartnerId);
            Assert.Empty(presenter.ChildNameVote("Emilia").Quote);
            presenter.RegisterChildName(child.Id, "Emilia");
            Assert.Contains(session.World.Journal, e => e.TextKey == ChildNameRules.AloneJournal);
        }

        [Fact]
        public void LaOtraMama_TambienLePoneNombre()
        {
            LifeSession session = Couple();
            World world = session.World;
            Character partner = FertilityRules.Partner(world, world.Player)!;
            Character child = Birth(session);
            child.MotherId = partner.Id;
            child.FatherId = null;
            child.SecondParentId = world.Player.Id;
            session.RegisterChildName(child.Id, "Emilia");
            Assert.Equal("Emilia", child.FirstName);
        }

        [Theory]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("R2D2", false)]
        [InlineData("<b>Ana</b>", false)]
        [InlineData("Una guagua con un nombre demasiado largo", false)]
        [InlineData("Ana-María", true)]
        [InlineData("Ñusta", true)]
        public void SoloNombresQueSePuedenInscribir(string name, bool valid) =>
            Assert.Equal(valid, new LifePresenter(Couple()).CanRegisterName(name));

        /// <summary>Lo que cambia (cariño, rencor) de su pareja al inscribirla con el nombre elegido.</summary>
        private static (int Affection, int Resentment) Result(string journal, Func<ChildNameView, Func<string, bool>, string> choose)
        {
            LifeSession session = Couple();
            World world = session.World;
            Character child = Birth(session);
            var presenter = new LifePresenter(session);
            Relationship theirs = RelationshipRules.Edit(world, FertilityRules.Partner(world, world.Player)!, world.Player);
            theirs.Affection = 60;
            theirs.Resentment = 10;
            presenter.RegisterChildName(child.Id, choose(presenter.ChildName()!, n => presenter.ChildNameVote(n).Likes));
            Assert.Contains(world.Journal, e => e.TextKey == journal);
            return (theirs.Affection - 60, theirs.Resentment - 10);
        }

        private static LifeSession Couple()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (33 * GameDate.WeeksPerYear) + 2);
            Character player = world.Player;
            if (player.PartnerId.HasValue)
            {
                Run(world, "jugador.terminar_pareja()");
            }

            Run(world, player.Sex == Sex.Female ? "jugador.formar_pareja('masculino')" : "jugador.formar_pareja('femenino')");
            CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
            return session;
        }

        private static Character Birth(LifeSession session)
        {
            World world = session.World;
            Character player = world.Player;
            Character partner = FertilityRules.Partner(world, player)!;
            bool carries = player.Sex == Sex.Female;
            player.Pregnancy = new Pregnancy(carries ? player.Id : partner.Id, carries ? partner.Id : player.Id, world.Date.AddWeeks(-38), true, null) { Told = true };
            return FertilityRules.GiveBirth(world, Content, player)!;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));
    }
}
