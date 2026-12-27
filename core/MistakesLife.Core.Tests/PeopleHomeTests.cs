using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Tu gente en una sola pantalla (D16c, bocetos del 27-12-2026): caras, quién te necesita, salidas y la ventanita.</summary>
    public class PeopleHomeTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a esa edad (la primera opción de cada momento), con tiempo libre este mes.</summary>
        private static LifeSession Life(int age, ulong seed = 3)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            int target = (age * GameDate.WeeksPerYear) + 10;
            while (session.World.Player.AgeInWeeks(session.World.Date) < target)
            {
                Settle(session);
                session.Advance(target - session.World.Player.AgeInWeeks(session.World.Date));
            }

            Settle(session);
            Player(session).Routine = new Routine("libre");
            Player(session).Money = 500000m;
            return session;
        }

        private static void Settle(LifeSession session)
        {
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }
        }

        private static Character Player(LifeSession session) => session.World.Player;

        private static Character NewFriend(LifeSession session)
        {
            Effect.Parse("jugador.conocer('amistad')").Apply(new EventScope(session.World, Content, Player(session), null, readOnly: false));
            Character friend = RelationshipRules.WithBond(session.World, Player(session), RelationshipBond.Friend).OrderBy(c => c.Id).Last();
            Theirs(session, friend).Affection = 60;
            return friend;
        }

        private static Relationship Theirs(LifeSession session, Character person) =>
            RelationshipRules.Edit(session.World, person, Player(session));

        /// <summary>Con esa persona no hace nada hace tantas semanas; con todos los demás se vio recién.</summary>
        private static void OnlyFar(LifeSession session, Character person, int weeksAgo)
        {
            foreach (PersonRowView row in Presenter(session).People().Close.Where(p => p.IsAlive))
            {
                RelationshipRules.Edit(session.World, Player(session), session.World.GetCharacter(row.Id)).LastTogetherWeek =
                    session.World.Date.TotalWeeks - (row.Id == person.Id ? weeksAgo : 0);
            }
        }

        private static LifePresenter Presenter(LifeSession session) => new LifePresenter(session);

        [Fact]
        public void LasCaras_SonHastaCinco_SinRepetirYSoloDeGenteViva()
        {
            PeopleHomeView home = Presenter(Life(16)).PeopleHome();

            Assert.InRange(home.Faces.Count, 1, LifePresenter.MaxFaces);
            Assert.Equal(home.Faces.Count, home.Faces.Select(f => f.Id).Distinct().Count());
            Assert.All(home.Faces, f => Assert.NotEqual(string.Empty, f.Note));
        }

        [Fact]
        public void UnaAmistadQueNoVesHaceMeses_SaleConAroDeAlejada_YTeNecesita()
        {
            LifeSession session = Life(16);
            Character friend = NewFriend(session);
            OnlyFar(session, friend, 40);

            PeopleHomeView home = Presenter(session).PeopleHome();

            PeopleFaceView face = home.Faces.Single(f => f.Id == friend.Id);
            Assert.Equal(PeopleFaceView.Far, face.Kind);
            Assert.Equal("9 meses", face.Note);
            Assert.Equal(friend.Id, home.Need!.PersonId);
            Assert.Equal(friend.FirstName + " no sabe de ti hace 9 meses", home.Need.Title);
        }

        [Fact]
        public void QuienTeNecesita_TraeHastaDosCosasParaHacerYa_YAlHacerUnaDejaDeEstarLejos()
        {
            LifeSession session = Life(16);
            Character friend = NewFriend(session);
            OnlyFar(session, friend, 40);
            LifePresenter presenter = Presenter(session);
            PersonNeedView need = presenter.PeopleHome().Need!;

            Assert.InRange(need.Actions.Count, 1, 2);
            Assert.All(need.Actions, a => Assert.Equal(friend.Id, a.PersonId));
            Assert.All(need.Actions, a => Assert.True(a.CanAfford && a.FreeTimeCost > 0));
            presenter.DoAction(need.Actions[0].Id, friend.Id);

            Assert.DoesNotContain(presenter.PeopleHome().Faces, f => f.Id == friend.Id && f.Kind == PeopleFaceView.Far);
        }

        [Fact]
        public void QuienTeEscribio_VaPrimero_ConAroDeNovedad()
        {
            LifeSession session = Life(20);
            Character friend = NewFriend(session);
            Player(session).Chats = new Devices.ChatInbox(session.World.Journal.Count);
            Player(session).Chats!.Receive(friend.Id, session.World.Date, Content.Chats.First().Id, expectsReply: false);

            PeopleFaceView first = Presenter(session).PeopleHome().Faces[0];

            Assert.Equal(friend.Id, first.Id);
            Assert.Equal(PeopleFaceView.News, first.Kind);
            Assert.Equal("Te escribió", first.Note);
        }

        [Fact]
        public void LasSalidas_SonTresLugaresDistintos_ConSuCostoYSuFoto()
        {
            LifePresenter presenter = Presenter(Life(16));

            IReadOnlyList<OutingOfferView> outings = presenter.PeopleHome().Outings;

            Assert.Equal(LifePresenter.MaxOutings, outings.Count);
            Assert.Equal(outings.Count, outings.Select(o => o.PlaceId).Distinct().Count());
            Assert.All(outings, o => Assert.True(o.FreeTimeCost > 0));
            Assert.All(outings, o => Assert.NotEqual(string.Empty, o.Price));
            Assert.All(outings, o => Assert.NotNull(o.Photo.Scene));
            Assert.All(outings, o => Assert.True(presenter.Companions(o.ActivityId).Total > 0));
        }

        [Fact]
        public void LasSalidas_CambianDeLugarConElMes()
        {
            LifeSession session = Life(16);
            var seen = new HashSet<string>();
            for (int month = 0; month < 6; month++)
            {
                foreach (OutingOfferView outing in Presenter(session).PeopleHome().Outings)
                {
                    seen.Add(outing.PlaceId);
                }

                session.Advance(4);
                Settle(session);
            }

            Assert.True(seen.Count > LifePresenter.MaxOutings);
        }

        [Fact]
        public void LaVentanita_JuntaLoDeSuFichaYLasSalidasConEsaPersona()
        {
            LifeSession session = Life(16);
            Character friend = NewFriend(session);
            LifePresenter presenter = Presenter(session);

            PersonSheetView sheet = presenter.PersonSheet(friend.Id)!;

            Assert.Contains(sheet.Actions, a => a.Id == "accion.juntarse_amigo");
            DoableActionView cinema = sheet.Actions.Single(a => a.Id == "accion.barrio.mall.cine");
            Assert.Equal(friend.Id, cinema.PersonId);
            Assert.NotNull(cinema.Price);
            Assert.Contains(cinema.Gives, g => g.IsGood);
            Assert.NotNull(presenter.OutingPhoto(cinema.Id, friend.Id));
            Assert.Null(presenter.OutingPhoto("accion.juntarse_amigo.no_existe", friend.Id));
        }

        [Fact]
        public void LaVentanitaDeTuMama_TieneAlMenosSeisCosasParaHacer()
        {
            LifeSession session = Life(16);

            PersonSheetView sheet = Presenter(session).PersonSheet(Player(session).MotherId!.Value)!;

            Assert.True(sheet.Actions.Count >= 6, string.Join(", ", sheet.Actions.Select(a => a.Id)));
            Assert.Contains(sheet.Actions, a => a.Id == "accion.persona.conversar");
        }

        [Fact]
        public void LoQueNoAlcanza_VaAlFinalDeLaVentanita_ConSuMotivo()
        {
            LifeSession session = Life(20);
            Character friend = NewFriend(session);
            Player(session).Money = 0m;

            IReadOnlyList<DoableActionView> actions = Presenter(session).PersonSheet(friend.Id)!.Actions;

            Assert.Contains(actions, a => !a.CanAfford);
            Assert.Equal(actions.OrderByDescending(a => a.CanAfford).Select(a => a.Id), actions.Select(a => a.Id));
            Assert.All(actions.Where(a => !a.CanAfford), a => Assert.Equal("No te alcanza la plata", a.Blocked));
        }

        [Fact]
        public void QuienMurio_TieneVentanitaSinCosasParaHacer()
        {
            LifeSession session = Life(16);
            Character mother = session.World.GetCharacter(Player(session).MotherId!.Value);
            mother.Die(session.World.Date);

            PersonSheetView sheet = Presenter(session).PersonSheet(mother.Id)!;

            Assert.Empty(sheet.Actions);
            Assert.Null(sheet.Mood);
        }

        [Fact]
        public void TuFamilia_SonSolosFamiliaresVivos_YNoEstanLosAmigos()
        {
            LifeSession session = Life(16);
            Character friend = NewFriend(session);

            PeopleHomeView home = Presenter(session).PeopleHome();

            Assert.Contains(home.Family, f => f.Id == Player(session).MotherId);
            Assert.DoesNotContain(home.Family, f => f.Id == friend.Id);
            Assert.All(home.Family, f => Assert.True(f.IsAlive));
        }

        [Fact]
        public void PedirPerdon_SaleSoloSiHayRencor_YLoBaja()
        {
            LifeSession session = Life(16);
            Character friend = NewFriend(session);
            LifePresenter presenter = Presenter(session);
            Assert.DoesNotContain(presenter.PersonSheet(friend.Id)!.Actions, a => a.Id == "accion.persona.pedir_perdon");

            Theirs(session, friend).Resentment = 40;
            Assert.Contains(presenter.PersonSheet(friend.Id)!.Actions, a => a.Id == "accion.persona.pedir_perdon");
            presenter.DoAction("accion.persona.pedir_perdon", friend.Id);

            Assert.Equal(20, Theirs(session, friend).Resentment);
        }
    }
}
