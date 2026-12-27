using System;
using System.Collections.Generic;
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
    /// <summary>El grupo "Familia" de Mensajito (idea 34, con las ideas 36, 37, 38 y 40).</summary>
    public class FamilyGroupTests
    {
        private const string Once = "grupo.madre.once";

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida de Chile con sus dos papás vivos, de <paramref name="age"/> años y con Mensajito.</summary>
        private static LifeSession Session(int age = 14)
        {
            for (ulong seed = 1; seed < 40; seed++)
            {
                var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
                session.TimeMachine.Enabled = false;
                if (!BirthFamilyRules.ParentsTogether(session.World, session.World.Player))
                {
                    continue;
                }

                new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 10);
                Run(session, "jugador.dar_celular()");
                Run(session, "jugador.instalar_app('app.mensajito')");
                Player(session).Chats = new ChatInbox(session.World.Journal.Count);
                return session;
            }

            throw new InvalidOperationException("Ninguna vida nació con sus dos papás.");
        }

        private static Character Player(LifeSession session) => session.World.Player;

        private static Character Mother(LifeSession session) => session.World.GetCharacter(Player(session).MotherId!.Value);

        private static Character Father(LifeSession session) => session.World.GetCharacter(Player(session).FatherId!.Value);

        private static FamilyGroup Group(LifeSession session) => Player(session).Chats!.Family!;

        private static Relationship Feelings(LifeSession session, Character who) => RelationshipRules.Feelings(session.World, who, Player(session));

        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new FamilyGroupSystem(session.Content)).AdvanceWeeks(session.World, weeks);

        /// <summary>Los papás se separan y el jugador se queda con su mamá.</summary>
        private static void Split(LifeSession session)
        {
            Mother(session).PartnerId = null;
            Father(session).PartnerId = null;
            Player(session).LivesWithId = Mother(session).Id;
        }

        /// <summary>La mamá manda la encuesta de la once hoy.</summary>
        private static void Poll(LifeSession session)
        {
            Weeks(session, 1);
            var poll = new GroupMessage(session.World.Date, Once, Mother(session).Id) { PhotoDue = true };
            FamilyGroupRules.Vote(session.World, Player(session), Mother(session), poll);
            Group(session).Add(poll);
            Group(session).Awaiting = Once;
            Group(session).AwaitingFrom = Mother(session).Id;
            Group(session).AwaitingSince = session.World.Date;
            Group(session).AwaitingSeen = false;
            Group(session).Unread = 1;
        }

        private static int Reply(LifeSession session, string id) =>
            session.Content.GroupMessage(Once)!.Replies.FindIndex(r => r.Id == id);

        [Fact]
        public void Grupo_TieneASuMamaYASuPapa_AunqueVivanSeparados()
        {
            LifeSession session = Session();
            Split(session);
            Weeks(session, 1);

            IReadOnlyList<Character> members = FamilyGroupRules.Members(session.World, Player(session));

            Assert.Contains(Mother(session), members);
            Assert.Contains(Father(session), members);
            Assert.DoesNotContain(Player(session), members);
            Assert.NotNull(new LifePresenter(session).FamilyGroupSummary());
        }

        [Fact]
        public void Grupo_SinLaApp_NoExiste()
        {
            LifeSession session = Session();
            Player(session).Phone = null;
            Weeks(session, 1);

            Assert.Null(Player(session).Chats!.Family);
            Assert.Null(new LifePresenter(session).FamilyGroup());
        }

        [Fact]
        public void Mensajes_ComoMuchoUnoCadaCincoSemanas_YNingunoSiAlguienEspera()
        {
            LifeSession session = Session();
            var asked = new List<int>();
            for (int week = 0; week < 6 * GameDate.WeeksPerYear; week++)
            {
                Weeks(session, 1);
                FamilyGroup group = Group(session);
                if (group.Awaiting != null)
                {
                    asked.Add(group.LastAsked!.Value.TotalWeeks);
                    FamilyGroupRules.Reply(session.World, session.Content, Player(session), 0);
                }
            }

            Assert.True(asked.Count >= 6, $"en 6 años el grupo pidió respuesta {asked.Count} veces");
            Assert.All(asked.Zip(asked.Skip(1), (a, b) => b - a), gap => Assert.True(gap >= FamilyGroupSystem.WeeksBetween));
        }

        [Fact]
        public void Encuesta_ElExNoVa_YQuienVotaQueSiSaleEnLaFoto()
        {
            LifeSession session = Session();
            Split(session);
            Poll(session);
            int affection = Feelings(session, Mother(session)).Affection;

            session.ReplyFamilyGroup(Reply(session, "grupo.madre.once.resp.voy"));

            GroupMessage poll = Group(session).Messages.Last(m => m.TextKey == Once);
            Assert.Contains(Father(session).Id, poll.No);
            Assert.Contains(Player(session).Id, poll.Yes);
            Assert.True(Feelings(session, Mother(session)).Affection > affection);
            Assert.Equal("grupo.madre.once.resp.voy.contesta", Group(session).Messages.Last().TextKey);

            Weeks(session, 2);
            GroupMessage photo = Group(session).Messages.Last(m => m.TextKey == Once + ".foto");
            Assert.Contains(Player(session).Id, photo.PhotoIds);
            Assert.Contains(Mother(session).Id, photo.PhotoIds);
            Assert.DoesNotContain(Father(session).Id, photo.PhotoIds);
            FamilyPhotoView view = new LifePresenter(session).FamilyGroup()!.Messages.Last(m => m.Photo != null).Photo!;
            Assert.Equal(photo.PhotoIds.Count, view.Figures.Count);
        }

        [Fact]
        public void Encuesta_SiVotasQueNo_LaFotoSaleSinTi()
        {
            LifeSession session = Session();
            Poll(session);

            session.ReplyFamilyGroup(Reply(session, "grupo.madre.once.resp.no_puedo"));
            Weeks(session, 2);

            GroupMessage photo = Group(session).Messages.Last(m => m.TextKey == Once + ".foto");
            Assert.DoesNotContain(Player(session).Id, photo.PhotoIds);
        }

        [Fact]
        public void DejarEnVisto_TuMamaLoNota()
        {
            LifeSession session = Session();
            Poll(session);
            int affection = Feelings(session, Mother(session)).Affection;

            session.LeaveFamilyGroupOnRead();

            Assert.True(Feelings(session, Mother(session)).Affection < affection);
            Assert.Null(Group(session).Awaiting);
        }

        [Fact]
        public void SinAbrirElGrupo_NadieSeEnoja_PeroLeerloYCallarSeNota()
        {
            LifeSession unseen = Session();
            Poll(unseen);
            int before = Feelings(unseen, Mother(unseen)).Affection;
            Weeks(unseen, ChatSystem.UnseenWeeks + 1);
            Assert.Equal(before, Feelings(unseen, Mother(unseen)).Affection);

            LifeSession seen = Session();
            Poll(seen);
            seen.ReadFamilyGroup();
            // Aunque después llegue otro mensaje sin leer, el que ya leyó sigue contando.
            Group(seen).Unread = 1;
            Weeks(seen, ChatSystem.ReplyWeeks + 1);
            Assert.True(Feelings(seen, Mother(seen)).Affection < before);
        }

        [Fact]
        public void LeidoPor_NoCuentaAQuienLeGuardaRencor()
        {
            LifeSession session = Session();
            Split(session);
            Weeks(session, 1);
            Assert.Contains(Father(session), FamilyGroupRules.ReadBy(session.World, Player(session), Mother(session).Id));

            RelationshipRules.Edit(session.World, Father(session), Mother(session)).Resentment = 60;

            Assert.DoesNotContain(Father(session), FamilyGroupRules.ReadBy(session.World, Player(session), Mother(session).Id));
        }

        [Fact]
        public void Fijado_SoloConPapasSeparados_YSeSacaALos18()
        {
            LifeSession session = Session(17);
            Weeks(session, 1);
            Assert.Null(Group(session).Pinned);

            Split(session);
            Weeks(session, 1);
            Assert.Equal("grupo.padre.fin_de_semana", Group(session).Pinned);
            Assert.Equal(Father(session).Id, Group(session).PinnedBy);

            Weeks(session, GameDate.WeeksPerYear);
            Assert.Null(Group(session).Pinned);
        }

        [Fact]
        public void CambioDeFinDeSemana_SiTeQuiereAcepta_YElFijadoMuestraElCambio()
        {
            LifeSession session = Session(16);
            Split(session);
            RelationshipRules.Edit(session.World, Father(session), Player(session)).Affection = 85;
            Weeks(session, 1);

            Assert.True(session.AskWeekendSwap("grupo.pedir.carrete"));

            GroupPinView pin = new LifePresenter(session).FamilyGroup()!.Pinned!;
            Assert.NotNull(pin.OldText);
            Assert.NotEqual(pin.OldText, pin.Text);
            Assert.Empty(FamilyGroupRules.Requests(session.World, session.Content, Player(session)));

            Weeks(session, FamilyGroupRules.SwapWeeks);
            Assert.Null(new LifePresenter(session).FamilyGroup()!.Pinned!.OldText);

            // Volver a pedirlo tan pronto: esta vez dice que no.
            if (Group(session).Awaiting != null)
            {
                session.ReplyFamilyGroup(0);
            }

            Assert.False(session.AskWeekendSwap("grupo.pedir.carrete"));
        }

        [Fact]
        public void CambioDeFinDeSemana_ConRencor_DiceQueNo()
        {
            LifeSession session = Session(16);
            Split(session);
            RelationshipRules.Edit(session.World, Father(session), Player(session)).Resentment = 60;
            Weeks(session, 1);
            int mood = Player(session).Stats.Happiness;

            Assert.False(session.AskWeekendSwap("grupo.pedir.en_casa"));

            Assert.True(Player(session).Stats.Happiness < mood);
            Assert.Null(new LifePresenter(session).FamilyGroup()!.Pinned!.OldText);
        }

        [Fact]
        public void CambioPorCumpleanos_SoloSiUnAmigoCumplePronto_YLoNombra()
        {
            LifeSession session = Session(14);
            Split(session);
            Weeks(session, 1);
            Assert.DoesNotContain(FamilyGroupRules.Requests(session.World, session.Content, Player(session)), r => r.FriendBirthday);

            Run(session, "jugador.conocer('amistad')");
            for (int week = 0; week < GameDate.WeeksPerYear && FamilyGroupRules.BirthdayFriend(session.World, Player(session)) == null; week++)
            {
                Weeks(session, 1);
            }

            Character friend = FamilyGroupRules.BirthdayFriend(session.World, Player(session))!;
            if (Group(session).Awaiting != null)
            {
                session.ReplyFamilyGroup(0);
            }

            var life = new LifePresenter(session);
            Assert.Contains(life.FamilyGroup()!.Requests, r => r.Text.Contains(friend.FirstName, StringComparison.Ordinal));
            Assert.DoesNotContain(life.FamilyGroup()!.Requests, r => r.Text.Contains("¿Podemos", StringComparison.Ordinal));
            life.AskWeekendSwap("grupo.pedir.cumpleanos");
            Assert.Contains(life.FamilyGroup()!.Messages, m => m.FromPlayer && m.Text.Contains(friend.FirstName, StringComparison.Ordinal));
        }

        [Fact]
        public void Respuestas_DicenQueSubeYQueBaja_YNingunaEsSoloBuena()
        {
            foreach (GroupReplyDefinition reply in RepoPacks.Content.GroupMessages.SelectMany(m => m.Replies))
            {
                int[] changes = { reply.Affection, reply.Trust, reply.Respect, -reply.Resentment, reply.Mood, reply.Energy };
                Assert.True(changes.Any(c => c > 0) && changes.Any(c => c < 0), $"{reply.Id} debe tener algo bueno y algo malo");
            }

            LifeSession session = Session();
            Poll(session);
            FamilyGroupView view = new LifePresenter(session).FamilyGroup()!;
            Assert.True(view.IsPoll);
            Assert.All(view.Replies, r => Assert.Contains(r.Effects, e => e.Up));
            Assert.All(view.Replies, r => Assert.Contains(r.Effects, e => !e.Up));
            Assert.Contains(view.LeaveOnRead!.Effects, e => !e.Up);
            Assert.NotEmpty(view.Messages.Last().ReadLabel);
        }

        [Fact]
        public void Guardar_YCargar_MantieneElGrupo()
        {
            LifeSession session = Session(16);
            Split(session);
            Poll(session);
            FamilyGroup before = Group(session);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            FamilyGroup after = Group(loaded);
            Assert.Equal(before.Messages.Select(m => (m.TextKey, m.AuthorId, m.Date, m.PhotoDue)), after.Messages.Select(m => (m.TextKey, m.AuthorId, m.Date, m.PhotoDue)));
            Assert.Equal(before.Messages.Last().No, after.Messages.Last().No);
            Assert.Equal((before.Awaiting, before.AwaitingFrom, before.Pinned, before.PinnedBy, before.Unread), (after.Awaiting, after.AwaitingFrom, after.Pinned, after.PinnedBy, after.Unread));
            Assert.Equal(before.Sent.Keys, after.Sent.Keys);
        }
    }
}
