using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Events;
using MistakesLife.Core.Education;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D4b: las amistades ya no nacen solas. Solo la de la infancia llega sola; las demás nacen
    /// de una invitación (estudiar juntos, un café después de la pega, un cumpleaños) que el
    /// jugador acepta.
    /// </summary>
    public class InvitationTests
    {
        /// <summary>Una vida en Chile hasta esa edad, eligiendo siempre la primera opción.</summary>
        private static LifeSession Life(ulong seed, int age)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            while (session.World.Player.IsAlive && (session.PlayerAgeInYears < age || session.Pending != null))
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                }
                else
                {
                    session.Advance(1);
                }
            }

            return session;
        }

        /// <summary>Juega semana a semana hasta que ese momento llegue (contestando los otros con la primera opción).</summary>
        private static bool UntilEvent(LifeSession session, string eventId, int maxWeeks)
        {
            for (int week = 0; week < maxWeeks && session.World.Player.IsAlive; week++)
            {
                while (session.Pending != null)
                {
                    if (session.Pending.EventId == eventId)
                    {
                        return true;
                    }

                    session.Choose(session.Pending.AvailableOptions[0]);
                }

                if (Waiting(session, eventId) != null)
                {
                    return true;
                }

                session.Advance(1);
            }

            return Waiting(session, eventId) != null;
        }

        /// <summary>
        /// El momento que espera respuesta: el pendiente o, si es una decisión chica, su carta del mes
        /// (no detiene el tiempo: espera junto a las demás hasta que la contestes).
        /// </summary>
        private static PendingEvent? Waiting(LifeSession session, string eventId) =>
            session.Pending?.EventId == eventId ? session.Pending : session.Cards.FirstOrDefault(c => c.EventId == eventId);

        /// <summary>Contesta la invitación que espera, sea momento o carta.</summary>
        private static void Answer(LifeSession session, int option)
        {
            if (session.Pending?.EventId == "evento.invitacion.colegio")
            {
                session.Choose(option);
                return;
            }

            int card = session.Cards.ToList().FindIndex(c => c.EventId == "evento.invitacion.colegio");
            session.ChooseCard(card, option);
        }

        /// <summary>
        /// Una vida de 13 años con química con alguien de su curso que todavía no es su amistad,
        /// hasta que esa persona la invita. Se busca con la química puesta cada semana, por si otro
        /// momento la movió. Como la invitación tiene un tope por persona y depende del azar de la
        /// vida, se prueba con algunas partidas hasta la primera en que llega en un año.
        /// </summary>
        private static (LifeSession Session, Character Mate) Invited()
        {
            for (ulong seed = 4; seed < 20; seed++)
            {
                LifeSession session = Life(seed, 13);
                World world = session.World;
                Character? mate = SchoolRules.Classmates(world, world.Player)
                    .FirstOrDefault(m => RelationshipRules.Feelings(world, world.Player, m).Bond == RelationshipBond.None
                        && world.TimesHappened("evento.invitacion.colegio", world.Player.Id, m.Id) == 0);
                if (mate == null)
                {
                    continue;
                }

                for (int i = 0; i < 52; i++)
                {
                    Chemistry(world, mate);
                    // La carta pide estar en clases: si mientras espera llegan las vacaciones de invierno, se cae
                    // al responderla. Se busca una que se pueda responder todavía.
                    if (UntilEvent(session, "evento.invitacion.colegio", 1) && Waiting(session, "evento.invitacion.colegio")!.PersonId == mate.Id
                        && SchoolRules.InClasses(world, RepoPacks.Content, world.Player))
                    {
                        return (session, mate);
                    }
                }
            }

            Assert.Fail("No llegó ninguna invitación en un año en ninguna partida.");
            return default;
        }

        /// <summary>Hace que el jugador y alguien de su curso se quieran de verdad (química de ida y vuelta).</summary>
        private static Character Chemistry(World world, Character person)
        {
            RelationshipRules.Edit(world, world.Player, person).Affection = 75;
            RelationshipRules.Edit(world, person, world.Player).Affection = 75;
            return person;
        }

        [Fact]
        public void LaAmistadDeLaInfancia_LlegaSolaUnaSolaVez()
        {
            LifeSession session = Life(3, 7);
            World world = session.World;
            Character player = world.Player;
            player.ClearFlag(SchoolRules.ChildhoodFriendFlag);
            var free = SchoolRules.Classmates(world, player).Where(m => RelationshipRules.Feelings(world, player, m).Bond == RelationshipBond.None).ToList();

            Chemistry(world, free[0]);
            Assert.Equal(free[0], SchoolRules.ChildhoodFriendship(world, player));
            Assert.Equal(RelationshipBond.Friend, RelationshipRules.Feelings(world, player, free[0]).Bond);

            Chemistry(world, free[1]);
            Assert.Null(SchoolRules.ChildhoodFriendship(world, player));
            Assert.Equal(RelationshipBond.None, RelationshipRules.Feelings(world, player, free[1]).Bond);
        }

        [Fact]
        public void ConQuimicaEnElCurso_TeInvitan_YSiVasNaceLaAmistad()
        {
            (LifeSession session, Character mate) = Invited();
            World world = session.World;
            Answer(session, 0);
            Assert.Equal(RelationshipBond.Friend, RelationshipRules.Feelings(world, world.Player, mate).Bond);
        }

        [Fact]
        public void SiNoVas_NoNaceLaAmistad()
        {
            (LifeSession session, Character mate) = Invited();
            World world = session.World;
            Answer(session, 1);
            Assert.NotEqual(RelationshipBond.Friend, RelationshipRules.Feelings(world, world.Player, mate).Bond);
        }

        [Fact]
        public void SinQuimica_NadieTeInvita()
        {
            LifeSession session = Life(4, 13);
            World world = session.World;
            foreach (Character mate in SchoolRules.Classmates(world, world.Player))
            {
                RelationshipRules.Edit(world, mate, world.Player).Affection = 10;
            }

            var scope = new Events.EventScope(world, session.Content, world.Player, null, readOnly: true, SchoolRules.Classmates(world, world.Player)[0]);
            Assert.False(Scripting.Expression.Parse("persona.quiere_amistad").IsTrue(scope));
        }

        [Fact]
        public void EnUnaVidaEntera_CadaAmistadDelCursoOLaPega_NaceDeUnaInvitacionAceptada_SalvoLaDeLaInfancia()
        {
            // La primera vida (desde la partida 5) en que alguien te invitó y aceptaste: en
            // algunas vidas nadie llega a invitarte, y esas no sirven para revisar la regla.
            LifeSession session = Life(5, 35);
            for (ulong seed = 6; seed < 12 && !session.World.EventHistory.Any(r => r.EventId.StartsWith("evento.invitacion.") && r.ChosenOption == 0); seed++)
            {
                session = Life(seed, 35);
            }

            World world = session.World;
            int accepted = world.EventHistory.Count(r => r.EventId.StartsWith("evento.invitacion.") && r.ChosenOption == 0);
            int lines = world.Journal.Count(e => e.CharacterId == world.PlayerId && (e.TextKey == "diario.curso.amistad" || e.TextKey == "diario.pega.amistad"));
            int childhood = world.Player.HasFlag(SchoolRules.ChildhoodFriendFlag) ? 1 : 0;

            Assert.True(accepted > 0);
            Assert.Equal(accepted + childhood, lines);
        }
    }
}
