using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Saving;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Pedir matrimonio con un botón y hacerlo oficial en Chile (JD2a, aprobado por Isaias el 27-12-2026):
    /// lo empieza el jugador, la pareja contesta por lo que siente y el día llega con fecha.
    /// </summary>
    public class ProposalTests
    {
        private const string Propose = "evento.pareja.pedir_matrimonio";
        private const string Official = "evento.chile.casarse";
        private const string WeddingDay = "evento.chile.dia_matrimonio";

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida adulta que vive con su pareja, que la quiere y confía tanto como se pida.</summary>
        private static (LifeSession Session, Character Partner) Couple(int affection = 90, int trust = 90, int resentment = 0, bool sameSex = false)
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, 30 * GameDate.WeeksPerYear);
            Character player = session.World.Player;
            player.Orientation = sameSex ? Orientation.Homosexual : Orientation.Heterosexual;
            player.GenderIdentity = player.Gender;
            player.Money = 1_000_000_000;
            Character partner = FamilyFactory.CreateStranger(session.World, session.Content, player);
            for (int tries = 0; sameSex && partner.Sex != player.Sex && tries < 200; tries++)
            {
                partner = FamilyFactory.CreateStranger(session.World, session.Content, player);
            }

            Assert.Equal(sameSex, partner.Sex == player.Sex);

            CoupleRules.StartDating(session.World, player, partner);
            CoupleRules.SetStage(session.World, player, CoupleStage.LivingTogether);
            Relationship feels = RelationshipRules.Feelings(session.World, partner, player);
            feels.Affection = affection;
            feels.Trust = trust;
            feels.Resentment = resentment;
            return (session, partner);
        }

        private static void Pick(LifeSession session, string option)
        {
            PendingEvent pending = session.Pending!;
            EventDefinition definition = session.Content.GetEvent(pending.EventId);
            int index = pending.AvailableOptions.First(i => definition.Options[i].TextKey == option);
            session.Choose(index);
        }

        private static bool Offers(LifeSession session, string option)
        {
            PendingEvent pending = session.Pending!;
            return pending.AvailableOptions.Any(i => session.Content.GetEvent(pending.EventId).Options[i].TextKey == option);
        }

        /// <summary>Hace la pedida completa y deja a la vista la respuesta.</summary>
        private static void Ask(LifeSession session, Character partner, string place = "parque", string ring = "plata", string how = "solos")
        {
            Assert.True(session.Request(Propose, partner.Id));
            Pick(session, "opcion.pareja.pedida." + place);
            Assert.Equal("evento.pareja.pedida_anillo", session.Pending!.EventId);
            Pick(session, "opcion.pareja.anillo." + ring);
            Assert.Equal("evento.pareja.pedida_como", session.Pending!.EventId);
            Pick(session, "opcion.pareja.como." + how);
        }

        private static void Engage(LifeSession session) => session.World.Player.SetFlag(ProposalRules.EngagedFlag);

        /// <summary>Avanza hasta el día del Registro Civil.</summary>
        private static void PlayToTheDay(LifeSession session)
        {
            for (int week = 0; week < 20; week++)
            {
                while (session.Pending != null)
                {
                    if (session.Pending.EventId == WeddingDay)
                    {
                        return;
                    }

                    session.Choose(session.Pending.AvailableOptions[0]);
                }

                session.Advance(1);
            }
        }

        [Fact]
        public void Pedida_AQuienTeQuiere_SiguePasoAPaso_YDiceQueSi()
        {
            (LifeSession session, Character partner) = Couple();
            session.World.Player.SetFlag(ProposalRules.TalkedFlag);
            decimal before = session.World.Player.Money;

            Ask(session, partner);

            Assert.Equal("evento.pareja.pedida_si.parque", session.Pending!.EventId);
            Assert.True(session.World.Player.Money < before);
            Pick(session, "opcion.pareja.pedida_si.contar");
            Assert.True(session.World.Player.HasFlag(ProposalRules.EngagedFlag));
            Assert.DoesNotContain(session.World.Player.Flags, f => f.StartsWith("pareja.pedida.") || f.StartsWith(ProposalRules.AnswerFlagPrefix));
            Assert.DoesNotContain(session.RequestableWith(partner.Id), e => e.Id == Propose);
            Assert.Contains(session.RequestableWith(partner.Id), e => e.Id == Official);
        }

        [Theory]
        [InlineData(75, 60, 0, "todavia_no", "futuro")]
        [InlineData(30, 30, 0, "no", "carino")]
        [InlineData(80, 70, 50, "no", "rencor")]
        public void Pedida_LaRespuesta_NaceDeLoQueSiente(int affection, int trust, int resentment, string answer, string reason)
        {
            (LifeSession session, Character partner) = Couple(affection, trust, resentment);

            Ask(session, partner, "casa", "sin");

            Assert.Equal($"evento.pareja.pedida_{answer}.casa", session.Pending!.EventId);
            Assert.Equal(reason, ProposalRules.LastReason(session.World.Player));
        }

        [Fact]
        public void CadaRespuesta_TieneSuMomento_EnCadaLugar()
        {
            var seen = CareerAreaLives.ProposalEvents(RepoPacks.Content);

            string[] never = RepoPacks.Content.Events.Select(e => e.Id)
                .Where(id => id.StartsWith("evento.pareja.pedida_") && !seen.Contains(id)).ToArray();
            Assert.Empty(never);
        }

        [Fact]
        public void Pedida_OtroDia_NoCuestaNada_YNoQuedaNadaAMedias()
        {
            (LifeSession session, Character partner) = Couple();
            decimal before = session.World.Player.Money;

            Ask(session, partner, "restaurante", "oro", "otro_dia");

            Assert.Null(session.Pending);
            Assert.Equal(before, session.World.Player.Money);
            Assert.DoesNotContain(session.World.Player.Flags, f => f.StartsWith("pareja."));
        }

        [Fact]
        public void Terminar_BorraLoQueEraSoloDeEsaPareja()
        {
            (LifeSession session, _) = Couple();
            Engage(session);
            Run(session, "jugador.pedir_hora_matrimonio(8)");

            Run(session, "jugador.terminar_pareja()");

            Assert.Null(session.World.Player.WeddingDate);
            Assert.DoesNotContain(session.World.Player.Flags, f => f.StartsWith(ProposalRules.CoupleFlagPrefix));
        }

        [Fact]
        public void HacerloOficial_LlegaElDia_YSeCasan_ConElRegimenElegido()
        {
            (LifeSession session, Character partner) = Couple();
            Engage(session);

            Assert.True(session.Request(Official, partner.Id));
            Pick(session, "opcion.chile.casarse.matrimonio");
            Pick(session, "opcion.chile.bienes.sociedad_conyugal");
            Pick(session, "opcion.chile.fiesta.once");
            Assert.NotNull(session.World.Player.WeddingDate);
            Assert.Null(session.World.Player.SpouseId);

            PlayToTheDay(session);
            Assert.Equal(WeddingDay, session.Pending?.EventId);
            Assert.False(Offers(session, "opcion.chile.dia_matrimonio.auc"));
            Pick(session, "opcion.chile.dia_matrimonio.si");

            Character player = session.World.Player;
            Assert.Equal(partner.Id, player.SpouseId);
            Assert.Equal("union.chile.matrimonio", player.UnionTypeId);
            Assert.Equal(PropertyRegimeRules.Joint, player.PropertyRegime);
            Assert.Null(player.WeddingDate);
            Assert.DoesNotContain(player.Flags, f => f.StartsWith("pareja.fiesta.") || f.StartsWith("pareja.union.") || f.StartsWith("pareja.bienes."));
        }

        [Fact]
        public void Arrepentirse_ElMismoDia_SuspendeTodo_YDejaRencor()
        {
            (LifeSession session, Character partner) = Couple();
            Engage(session);
            session.Request(Official, partner.Id);
            Pick(session, "opcion.chile.casarse.auc");
            Assert.False(Offers(session, "opcion.chile.bienes.sociedad_conyugal"));
            Pick(session, "opcion.chile.bienes.comunidad");
            Pick(session, "opcion.chile.fiesta.once");
            PlayToTheDay(session);
            Assert.Equal(WeddingDay, session.Pending?.EventId);

            Pick(session, "opcion.chile.dia_matrimonio.arrepentirse");

            Assert.Null(session.World.Player.SpouseId);
            Assert.Null(session.World.Player.WeddingDate);
            Assert.False(session.World.Player.HasFlag(ProposalRules.EngagedFlag));
            Assert.True(RelationshipRules.Feelings(session.World, partner, session.World.Player).Resentment >= 25);
        }

        [Fact]
        public void Matrimonio_EntrePersonasDelMismoSexo_NoOfreceSociedadConyugal()
        {
            // Ley 21.400: pueden elegir separación o participación en los gananciales.
            (LifeSession session, Character partner) = Couple(sameSex: true);
            Engage(session);
            Assert.True(session.Request(Official, partner.Id));
            Pick(session, "opcion.chile.casarse.matrimonio");

            Assert.False(Offers(session, "opcion.chile.bienes.sociedad_conyugal"));
            Assert.True(Offers(session, "opcion.chile.bienes.separacion"));
            Assert.True(Offers(session, "opcion.chile.bienes.gananciales"));
        }

        [Theory]
        [InlineData(PropertyRegimeRules.Joint, 500_000)]
        [InlineData(PropertyRegimeRules.Separate, 0)]
        public void AlDivorciarse_SeReparteSegunElRegimen(string regime, int paid)
        {
            (LifeSession session, Character partner) = Couple();
            Character player = session.World.Player;
            player.Job = null;
            partner.Job = null;
            Run(session, "jugador.unirse('union.chile.matrimonio')");
            Run(session, $"jugador.elegir_bienes('{regime}')");
            player.Money += 1_000_000;
            decimal before = player.Money;

            Run(session, "jugador.repartir_bienes()");
            Run(session, "jugador.terminar_union()");

            Assert.Equal(before - paid, player.Money);
            Assert.Null(player.PropertyRegime);
        }

        [Fact]
        public void LaHoraYElRegimen_SeGuardanYSeCargan()
        {
            (LifeSession session, _) = Couple();
            Run(session, "jugador.pedir_hora_matrimonio(8)");
            Run(session, "jugador.elegir_bienes('gananciales')");
            Character before = session.World.Player;

            Character after = LifeSession.LoadFromBytes(session.Content, session.SaveToBytes()).World.Player;

            Assert.Equal(before.WeddingDate, after.WeddingDate);
            Assert.Equal(before.PropertyRegime, after.PropertyRegime);
            Assert.Equal(before.MoneyAtUnion, after.MoneyAtUnion);
        }

        [Fact]
        public void LoQueSigueAOtroMomento_NuncaLlegaSolo()
        {
            Assert.True(RepoPacks.Content.GetEvent("evento.pareja.pedida_anillo").FollowsAnother);
            Assert.True(RepoPacks.Content.GetEvent("evento.chile.fiesta").FollowsAnother);
            Assert.False(RepoPacks.Content.GetEvent(Propose).FollowsAnother);
        }
    }
}
