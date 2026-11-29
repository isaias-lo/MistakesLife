using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Newtonsoft.Json.Linq;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D7a-2: vivir con roomies que conoces (hasta tres, una pieza para cada uno), que aceptan según
    /// el cariño y su plata, y la corredora que suma sus sueldos (acuerdo con Isaias del 28-11-2026).
    /// </summary>
    public class RoommateTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, con sueldo líquido (en dinero de hoy) y plata a mano.</summary>
        private static LifeSession Adult(decimal net, decimal money = 3000000m)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            world.Player.Delinquent = false;
            Pay(world, world.Player, net, money);
            return session;
        }

        private static void Pay(World world, Character person, decimal net, decimal money)
        {
            if (net > 0)
            {
                person.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
                person.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
                person.WorkStatus = WorkStatus.Working;
            }
            else
            {
                person.Job = null;
                person.WorkStatus = WorkStatus.Unemployed;
            }

            person.Money = money;
        }

        /// <summary>Un amigo de la misma edad, en la misma comuna, con ese cariño hacia el jugador.</summary>
        private static Character Friend(World world, int affection, decimal net, string name = "Pedro", RelationshipBond bond = RelationshipBond.Friend)
        {
            Character player = world.Player;
            var friend = new Character(world.NextCharacterId(), name, "Prueba", Sex.Male, player.BirthDate, new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50))
            {
                Residence = new Residence("pais.chile", player.Residence!.CityId, "comuna.la_pintana"),
            };
            world.AddCharacter(friend);
            friend.SetRelationship(new Relationship(player.Id, affection, 60, 60, 0, bond));
            player.SetRelationship(new Relationship(friend.Id, affection, 60, 60, 0, bond));
            Pay(world, friend, net, 2000000m);
            return friend;
        }

        private static RentalListing Listing(LifeSession session, string communeId, string typeId, bool byAgency)
        {
            for (int month = 0; month < 13; month++)
            {
                RentalListing? found = ListingRules.Listings(session.World, Content, session.World.Player, communeId)
                    .Where(l => l.TypeId == typeId && l.ByAgency == byAgency)
                    .OrderBy(l => l.BaseRent)
                    .FirstOrDefault();
                if (found != null)
                {
                    return found;
                }

                new WeekCycle().AdvanceWeeks(session.World, 4, out _);
            }

            throw new Xunit.Sdk.XunitException($"No salió un aviso de {typeId} en {communeId} en un año.");
        }

        /// <summary>Arrienda directo con el dueño, solo, y deja listo el contrato.</summary>
        private static void RentAlone(LifeSession session, string communeId, string typeId)
        {
            Character player = session.World.Player;
            RentalListing listing = Listing(session, communeId, typeId, byAgency: false);
            Pay(session.World, player, 5000000m, 10000000m);
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(session.World, Content, player, listing.Id, null));
        }

        [Fact]
        public void CuantosCaben_UnoPorCadaDormitorioQueSobra_HastaTres_YEnUnaPiezaNadie()
        {
            Character player = Adult(800000m).World.Player;

            Assert.Equal(0, RoommateRules.MaxRoommates(Content, player, "vivienda.pieza_en_casa"));
            Assert.Equal(1, RoommateRules.MaxRoommates(Content, player, "vivienda.depto_dos_dormitorios"));
            Assert.Equal(2, RoommateRules.MaxRoommates(Content, player, "vivienda.casa_pareada"));
            Assert.Equal(3, RoommateRules.MaxRoommates(Content, player, "vivienda.casa_piscina"));
            Assert.Equal(0, RoommateRules.MaxRoommates(Content, player, "vivienda.pieza"));
        }

        [Fact]
        public void UnAmigo_AceptaSiTeQuiereYLeAlcanza_YSeVieneAVivirContigo()
        {
            LifeSession session = Adult(800000m);
            World world = session.World;
            Character player = world.Player;
            RentAlone(session, "comuna.maipu", "vivienda.casa_pareada");
            Character cold = Friend(world, 20, 2000000m, "Tomás");
            Character broke = Friend(world, 90, 0m, "Luis");
            Character friend = Friend(world, 90, 2000000m);

            Assert.Equal(RoommateRules.Refusal.Affection, RoommateRules.Why(world, Content, player, cold));
            Assert.Equal(RoommateRules.Refusal.Money, RoommateRules.Why(world, Content, player, broke));
            Assert.Equal(RoommateRules.Refusal.None, RoommateRules.Invite(world, Content, player, friend));

            Assert.Equal(new[] { friend.Id }, player.Lease!.RoommateIds);
            Assert.Equal("comuna.maipu", friend.Residence!.CommuneId);
            Assert.Contains(world.Journal, j => j.TextKey == RoommateRules.MovedInJournal);
            Assert.Equal(RoommateRules.Refusal.AlreadyThere, RoommateRules.Why(world, Content, player, friend));
        }

        [Fact]
        public void ConRoomies_ElArriendoSeDivideEntreTodos()
        {
            LifeSession session = Adult(800000m);
            World world = session.World;
            Character player = world.Player;
            RentAlone(session, "comuna.maipu", "vivienda.casa_pareada");
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            decimal alone = ExpenseSystem.RentShare(world, Content, player, index);

            RoommateRules.Add(world, Content, player, Friend(world, 90, 2000000m));
            RoommateRules.Add(world, Content, player, Friend(world, 90, 2000000m, "Juan"));

            Assert.Equal(System.Math.Round(alone / 3, System.MidpointRounding.AwayFromZero), ExpenseSystem.RentShare(world, Content, player, index));
        }

        [Fact]
        public void SinPiezaLibre_NoCabeOtroRoomie()
        {
            LifeSession session = Adult(800000m);
            World world = session.World;
            Character player = world.Player;
            RentAlone(session, "comuna.maipu", "vivienda.depto_dos_dormitorios");
            Assert.Equal(RoommateRules.Refusal.None, RoommateRules.Invite(world, Content, player, Friend(world, 90, 2000000m)));

            Assert.False(RoommateRules.HasRoom(world, Content, player));
            Assert.Equal(RoommateRules.Refusal.Full, RoommateRules.Why(world, Content, player, Friend(world, 90, 2000000m, "Juan")));
        }

        [Fact]
        public void LaGenteQueConoces_PrimeroQuienMasTeQuiere_SinTuPareja_TusPapasNiTusRivales()
        {
            LifeSession session = Adult(800000m);
            World world = session.World;
            Character player = world.Player;
            Character less = Friend(world, 55, 1000000m, "Juan");
            Character more = Friend(world, 95, 1000000m);
            Character rival = Friend(world, 90, 1000000m, "Rival", RelationshipBond.Rival);

            IReadOnlyList<Character> candidates = RoommateRules.Candidates(world, player);

            Assert.True(candidates.ToList().IndexOf(more) < candidates.ToList().IndexOf(less));
            Assert.DoesNotContain(rival, candidates);
            Assert.DoesNotContain(candidates, c => c.Id == player.MotherId || c.Id == player.FatherId || c.Id == player.PartnerId);
        }

        [Fact]
        public void LaCorredora_SumaElSueldoDeTuRoomie_YCadaUnoPoneSuParteDeLaEntrada()
        {
            LifeSession session = Adult(800000m);
            World world = session.World;
            Character player = world.Player;
            RentalListing listing = Listing(session, "comuna.maipu", "vivienda.casa_pareada", byAgency: true);
            decimal needed = ListingRules.IncomeNeeded(world, Content, player, listing);
            Pay(world, player, needed * 0.6m, 5000000m);
            Character friend = Friend(world, 90, needed * 0.6m);
            Character broke = Friend(world, 90, 0m, "Luis");

            Assert.Equal(ListingRules.Refusal.Income, ListingRules.Why(world, Content, player, listing, null));
            Assert.Equal(ListingRules.Refusal.RoommateRefuses, ListingRules.Why(world, Content, player, listing, null, new[] { broke }));
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Why(world, Content, player, listing, null, new[] { friend }));

            decimal part = ListingRules.EntryPart(world, Content, player, listing, 1);
            decimal friendMoney = friend.Money;
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, listing.Id, null, new[] { friend }));

            Assert.Equal(new[] { friend.Id }, player.Lease!.RoommateIds);
            Assert.Equal("comuna.maipu", friend.Residence!.CommuneId);
            Assert.InRange(friendMoney - friend.Money, part - 2, part + 2);
            Assert.InRange(5000000m - player.Money, part - 2, part + 2);
        }

        [Fact]
        public void MasRoomiesQuePiezas_LaCorredoraNoArrienda()
        {
            LifeSession session = Adult(5000000m, 10000000m);
            World world = session.World;
            RentalListing listing = Listing(session, "comuna.maipu", "vivienda.depto_dos_dormitorios", byAgency: false);
            Character[] two = { Friend(world, 90, 2000000m), Friend(world, 90, 2000000m, "Juan") };

            Assert.Equal(ListingRules.Refusal.TooMany, ListingRules.Why(world, Content, world.Player, listing, null, two));
        }

        [Fact]
        public void LosRoomies_SeGuardan_YUnGuardadoViejoConUnoSoloSeLeeComoLista()
        {
            LifeSession session = Adult(800000m);
            World world = session.World;
            Character player = world.Player;
            RentAlone(session, "comuna.maipu", "vivienda.casa_pareada");
            Character a = Friend(world, 90, 2000000m);
            Character b = Friend(world, 90, 2000000m, "Juan");
            RoommateRules.Add(world, Content, player, a);
            RoommateRules.Add(world, Content, player, b);

            Assert.Equal(new[] { a.Id, b.Id }, LifeSession.Load(Content, session.SaveToText()).World.Player.Lease!.RoommateIds);

            JObject save = JObject.Parse(session.SaveToText());
            save["version"] = 58;
            JObject lease = save.SelectTokens("world.characters[*].lease").OfType<JObject>().Single();
            lease.Remove("roommateIds");
            lease["roommateId"] = b.Id;

            Assert.Equal(new[] { b.Id }, LifeSession.Load(Content, save.ToString()).World.Player.Lease!.RoommateIds);
        }
    }
}
