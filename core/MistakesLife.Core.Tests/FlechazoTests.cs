using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    public class FlechazoTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida en Chile a los 25 años, con celular, Mensajito y Flechazo.</summary>
        private static LifeSession Session(ulong seed = 5, int age = 25)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, age * GameDate.WeeksPerYear);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.mensajito')");
            Run(session, "jugador.instalar_app('app.flechazo')");
            Player(session).Chats ??= new ChatInbox(session.World.Journal.Count);
            return session;
        }

        /// <summary>Corre solo Flechazo (y Mensajito) durante <paramref name="weeks"/> semanas.</summary>
        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new FlechazoSystem(session.Content)).Register(new ChatSystem(session.Content)).AdvanceWeeks(session.World, weeks);

        private static Character Player(LifeSession session) => session.World.Player;

        /// <summary>Da me gusta a los perfiles de cada semana hasta que hay un match.</summary>
        private static FlechazoMatch FirstMatch(LifeSession session)
        {
            for (int week = 0; week < 10; week++)
            {
                Weeks(session, 1);
                FlechazoAccount account = Player(session).Flechazo!;
                for (int i = 0; i < account.Profiles.Count; i++)
                {
                    if (session.LikeFlechazo(i))
                    {
                        return account.Matches.Last();
                    }
                }
            }

            throw new Xunit.Sdk.XunitException("No hubo ningún match en 10 semanas.");
        }

        /// <summary>
        /// Hace match y conversa hasta que alguien le pregunta algo: si el jugador escribe primero y lo
        /// dejan en visto, prueba con el match siguiente. Devuelve el match y su número.
        /// </summary>
        private static (FlechazoMatch Match, int Index) Conversation(LifeSession session)
        {
            for (int tries = 0; tries < 10; tries++)
            {
                FlechazoMatch match = FirstMatch(session);
                int index = Player(session).Flechazo!.Matches.ToList().IndexOf(match);
                if (match.Stage == FlechazoMatchStage.New)
                {
                    session.WriteFlechazo(index);
                }

                if (match.PendingInterest != null)
                {
                    return (match, index);
                }
            }

            throw new Xunit.Sdk.XunitException("Nadie contestó en 10 matches.");
        }

        private static int Affection(LifeSession session, FlechazoMatch match) =>
            RelationshipRules.Feelings(session.World, session.World.GetCharacter(match.PersonId), Player(session)).Affection;

        [Fact]
        public void MenorDe18_NoTieneCuentaNiPerfiles()
        {
            LifeSession session = Session(age: 16);
            Weeks(session, 1);

            Assert.Null(Player(session).Flechazo);
            Assert.Null(new LifePresenter(session).Flechazo());
        }

        [Fact]
        public void CadaSemana_LleganSietePerfiles_DelGeneroYLasEdadesQueQuieresVer_DeTuCiudad()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            session.SetFlechazoSearch(FlechazoShow.Women, 24, 30);
            Weeks(session, 1);

            FlechazoAccount account = Player(session).Flechazo!;
            Assert.Equal(FlechazoRules.ProfilesPerWeek, account.Profiles.Count);
            Assert.All(account.Profiles, p =>
            {
                Assert.Equal(Gender.Female, p.Gender);
                Assert.InRange(p.Age, 24, 30);
                Assert.Equal(FlechazoRules.InterestsPerProfile, p.Interests.Count);
                Assert.Contains(p.CommuneId, Content.GetCountry("pais.chile").Cities.First(c => c.Id == Player(session).Residence!.CityId).Communes.Select(c => c.Id));
            });

            string first = account.Profiles[0].Key;
            Weeks(session, 1);
            Assert.NotEqual(first, Player(session).Flechazo!.Profiles[0].Key);
        }

        [Fact]
        public void UnPerfil_NoEsPersonaDelMundo_HastaQueHayMatch_YNaceConSusMismosDatos()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            int people = session.World.Characters.Count;
            Assert.Equal(people, session.World.Characters.Count);

            FlechazoMatch match = FirstMatch(session);
            FlechazoProfile profile = Player(session).Flechazo!.Profiles.First(p => p.PersonId == match.PersonId);
            Character person = session.World.GetCharacter(match.PersonId);

            Assert.Equal(profile.FirstName, person.FirstName);
            Assert.Equal(profile.Age, person.AgeInYears(session.World.Date));
            Assert.Equal(profile.CommuneId, person.Residence!.CommuneId);
            Assert.Equal(profile.Looks, person.Stats.Looks);
            Assert.Equal(profile.Work, person.WorkStatus);
            Assert.True(CoupleRules.AttractedTo(person, Player(session)));
            Assert.Equal(RelationshipBond.None, RelationshipRules.Feelings(session.World, Player(session), person).Bond);
            Assert.Equal(FlechazoRules.MatchAffection, Affection(session, match));
            Assert.Equal("Match de Flechazo", new LifePresenter(session).PersonCard(person.Id)!.Subtitle.Split(" · ")[0]);
        }

        [Fact]
        public void LaApariencia_YLosGustosEnComun_SubenLaProbabilidadDeMatch()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            FlechazoProfile profile = Player(session).Flechazo!.Profiles[0];
            GameDate today = session.World.Date;

            Player(session).Stats.Looks = profile.Looks;
            Player(session).Routine = new Routine("libre");
            double same = FlechazoRules.MatchChance(Content, Player(session), profile, today);
            Player(session).Stats.Looks = profile.Looks + 20;
            double better = FlechazoRules.MatchChance(Content, Player(session), profile, today);
            Assert.True(better > same);

            FlechazoInterestDefinition withActivity = Content.FlechazoInterests.First(i => profile.Interests.Contains(i.Id) && i.Activity != null);
            Player(session).Stats.Looks = profile.Looks;
            Player(session).Routine!.Set(0, RoutineBlock.Afternoon, withActivity.Activity!);
            int shared = FlechazoRules.SharedInterests(Content, Player(session), profile).Count;
            Assert.Equal(same * (1 + (FlechazoRules.SharedInterestBonus * shared)), FlechazoRules.MatchChance(Content, Player(session), profile, today), 6);
        }

        [Fact]
        public void LosHombresDanMasMeGusta_QueLasMujeres_ComoEnLosDatosDeLasApps()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            FlechazoProfile profile = Player(session).Flechazo!.Profiles[0];
            Player(session).Stats.Looks = profile.Looks;
            Player(session).Routine = new Routine("libre");
            GameDate today = session.World.Date;

            double chance = FlechazoRules.MatchChance(Content, Player(session), profile, today);
            double rate = profile.Sex == Sex.Male ? FlechazoRules.MenLikeRate : FlechazoRules.WomenLikeRate;
            double rest = FlechazoRules.AgeAppeal(Player(session).Sex, Player(session).AgeInYears(today));
            Assert.InRange(chance / rest, rate * 0.85, rate * 1.25);
            Assert.True(FlechazoRules.MenLikeRate > FlechazoRules.WomenLikeRate * 3);
        }

        [Fact]
        public void LaEdad_PesaDistintoEnMujeresYHombres()
        {
            Assert.Equal(1.0, FlechazoRules.AgeAppeal(Sex.Female, 30), 6);
            Assert.Equal(1.0, FlechazoRules.AgeAppeal(Sex.Male, 30), 6);
            Assert.True(FlechazoRules.AgeAppeal(Sex.Female, 20) > FlechazoRules.AgeAppeal(Sex.Female, 40));
            Assert.True(FlechazoRules.AgeAppeal(Sex.Male, 45) > FlechazoRules.AgeAppeal(Sex.Male, 22));
            Assert.True(FlechazoRules.AgeAppeal(Sex.Male, 65) < FlechazoRules.AgeAppeal(Sex.Male, 50));
        }

        [Fact]
        public void TenerPega_Sube_YBuscarPega_BajaLaProbabilidadDeMatch()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            FlechazoProfile profile = Player(session).Flechazo!.Profiles[0];
            Character player = Player(session);
            GameDate today = session.World.Date;
            if (player.Job != null)
            {
                Run(session, "jugador.dejar_trabajo()");
            }

            player.ClearFlag(MistakesLife.Core.Economy.JobSearchRules.SearchingFlag);
            double idle = FlechazoRules.MatchChance(Content, player, profile, today);
            player.SetFlag(MistakesLife.Core.Economy.JobSearchRules.SearchingFlag);
            double searching = FlechazoRules.MatchChance(Content, player, profile, today);

            Assert.True(searching < idle);
        }

        [Fact]
        public void QuienEscribePrimero_YSiTeContestan_SalenDeLosDatosDeLasApps()
        {
            Assert.Equal(0.79, FlechazoRules.WritesFirstChance(Sex.Male, Sex.Female), 6);
            Assert.Equal(0.21, FlechazoRules.WritesFirstChance(Sex.Female, Sex.Male), 6);
            Assert.Equal(0.5, FlechazoRules.WritesFirstChance(Sex.Female, Sex.Female), 6);
            Assert.Equal(0.53, FlechazoRules.AnswersChance(Sex.Female, Sex.Male), 6);
            Assert.Equal(0.42, FlechazoRules.AnswersChance(Sex.Male, Sex.Female), 6);
        }

        [Fact]
        public void Conversar_LoQueContestasCambiaElCarino_YDespuesPuedesInvitarAUnaCita()
        {
            LifeSession session = Session();
            (FlechazoMatch match, int index) = Conversation(session);

            Assert.NotNull(match.PendingInterest);
            Assert.False(FlechazoRules.CanInvite(Player(session), match));
            int before = Affection(session, match);
            FlechazoReplyDefinition best = Content.FlechazoInterest(match.PendingInterest!)!.Answers[0];
            session.ReplyFlechazo(index, 0);

            Assert.Equal(before + best.Affection, Affection(session, match));
            Assert.Contains(match.Lines, l => !l.Mine && l.TextKey == "flechazo.reaccion.buena");
            session.ReplyFlechazo(index, 0);
            Assert.True(FlechazoRules.CanInvite(Player(session), match));
        }

        [Fact]
        public void LaCitaAceptada_PasaComoMomentoEnSuLugar_YDespuesTeEscribePorMensajito()
        {
            LifeSession session = Session();
            FlechazoMatch match = null!;
            for (int tries = 0; tries < 5; tries++)
            {
                // Con mucho cariño dice que sí el 95 % de las veces: si justo dice que no, otro match.
                int index;
                (match, index) = Conversation(session);
                session.ReplyFlechazo(index, 0);
                session.ReplyFlechazo(index, 0);
                RelationshipRules.Edit(session.World, session.World.GetCharacter(match.PersonId), Player(session)).Affection = 90;
                session.InviteFlechazo(index, 0);
                Assert.Equal(FlechazoMatchStage.Invited, match.Stage);
                Weeks(session, 1);
                if (match.Stage == FlechazoMatchStage.DateSet)
                {
                    break;
                }
            }

            Assert.Equal(FlechazoMatchStage.DateSet, match.Stage);
            Assert.Equal("lugar.barrio.cafe", match.PlaceId);
            Assert.True(FlechazoRules.IsDue(session.World, Player(session)));
            EventDefinition date = Content.GetEvent("evento.flechazo.cita.cafe");
            Assert.Equal("lugar.barrio.cafe", date.Place);
            Assert.Equal(match.PersonId, Assert.Single(ChatSystem.PeopleAs(session.World, Player(session), "flechazo", 0)).Id);

            Run(session, "jugador.terminar_cita_flechazo()");
            Assert.Equal(FlechazoMatchStage.Met, match.Stage);
            Assert.Contains(session.World.Journal, j => j.CharacterId == Player(session).Id && j.TextKey == FlechazoRules.MetJournal);

            Weeks(session, 1);
            Chat chat = Player(session).Chats!.With(match.PersonId)!;
            Assert.Contains(chat.Messages, m => m.TextKey == "chat.flechazo.repetimos");
        }

        [Fact]
        public void SiNadieEscribe_ElMatchSeEnfria()
        {
            LifeSession session = Session();
            FlechazoMatch match = FirstMatch(session);
            Weeks(session, FlechazoRules.CoolWeeks + 3);

            Assert.Equal(FlechazoMatchStage.Cooled, match.Stage);
        }

        [Fact]
        public void ConPocoCarino_DiceQueNoALaCita()
        {
            LifeSession session = Session();
            (FlechazoMatch match, int index) = Conversation(session);

            session.ReplyFlechazo(index, 2);
            session.ReplyFlechazo(index, 2);
            RelationshipRules.Edit(session.World, session.World.GetCharacter(match.PersonId), Player(session)).Affection = 0;
            session.InviteFlechazo(index, 2);
            Weeks(session, 1);

            Assert.Equal(FlechazoMatchStage.Declined, match.Stage);
            Assert.Equal("flechazo.cita.no", match.Lines.Last().TextKey);
        }

        [Fact]
        public void LaCuentaDeFlechazo_SeGuardaYSeLee()
        {
            LifeSession session = Session();
            (FlechazoMatch match, int index) = Conversation(session);

            session.ReplyFlechazo(index, 1);
            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            FlechazoAccount before = Player(session).Flechazo!;
            FlechazoAccount after = loaded.World.Player.Flechazo!;

            Assert.Equal(before.Show, after.Show);
            Assert.Equal(before.MinAge, after.MinAge);
            Assert.Equal(before.ProfilesWeek, after.ProfilesWeek);
            Assert.Equal(before.Profiles.Select(p => p.Key + p.State + p.PersonId), after.Profiles.Select(p => p.Key + p.State + p.PersonId));
            FlechazoMatch saved = after.Matches[index];
            Assert.Equal(match.Stage, saved.Stage);
            Assert.Equal(match.PendingInterest, saved.PendingInterest);
            Assert.Equal(match.Lines.Select(l => l.Mine + l.TextKey), saved.Lines.Select(l => l.Mine + l.TextKey));
            Assert.Equal(match.TalkedAbout, saved.TalkedAbout);
        }

        [Fact]
        public void LaPantalla_MuestraElPerfilConSusGustos_YElGloboDeLosMatchesNuevos()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            var presenter = new LifePresenter(session);
            FlechazoView view = presenter.Flechazo()!;

            Assert.Equal(FlechazoRules.ProfilesPerWeek, view.Profiles.Count);
            FlechazoProfileView first = view.Profiles[0];
            Assert.Contains(", ", first.Name);
            Assert.Equal(FlechazoRules.InterestsPerProfile, first.Interests.Count);
            Assert.All(first.Interests, i => Assert.False(string.IsNullOrEmpty(i.Icon)));
            Assert.Equal(3, view.Places.Count);

            FlechazoMatch match = FirstMatch(session);
            Assert.Equal(1, presenter.Phone().Apps.First(a => a.AppId == FlechazoRules.AppId).Unread);
            session.SeeFlechazo(Player(session).Flechazo!.Matches.ToList().IndexOf(match));
            Assert.Equal(0, presenter.Phone().Apps.First(a => a.AppId == FlechazoRules.AppId).Unread);
        }
    }
}
