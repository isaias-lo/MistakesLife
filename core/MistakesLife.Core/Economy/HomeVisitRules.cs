using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Ir a ver una casa para comprar (D7b-1b, camino aprobado por Isaias el 29-11-2026): desde un
    /// aviso de Mi Techo se pide una visita (gasta una tarde libre); el corredor, una persona con
    /// nombre de esa comuna, te escribe por Mensajito y la semana de la visita te muestra la casa por
    /// dentro (un momento en 3D). Ahí decides: te la quedas, ofreces menos (el dueño contesta días
    /// después por el corredor), lo piensas o sigues buscando. Una casa a la vez, como en la vida real.
    /// </summary>
    public static class HomeVisitRules
    {
        /// <summary>Lo que se anota en las tardes del mes al pedir una visita.</summary>
        public const string VisitKey = "accion.casa.visitar";

        /// <summary>El lugar del momento de la visita: la escena es la casa del aviso por dentro.</summary>
        public const string VisitPlace = "lugar.visita_casa";

        /// <summary>Lo que anota el diario al pedir la visita (el corredor te escribe para confirmarla).</summary>
        public const string ScheduledJournal = "diario.casa.visita_agendada";

        /// <summary>Lo que anota el diario cuando el dueño acepta tu oferta (el corredor te avisa).</summary>
        public const string OfferAcceptedJournal = "diario.casa.oferta_aceptada";

        /// <summary>Lo que anota el diario cuando el dueño no acepta tu oferta (el corredor te avisa).</summary>
        public const string OfferRejectedJournal = "diario.casa.oferta_rechazada";

        /// <summary>Cuántas semanas después del día de la visita se pierde si no alcanzó a pasar.</summary>
        public const int MissedWeeks = 3;

        /// <summary>Edad del corredor más joven y del mayor.</summary>
        public const int MinAgentAge = 25;

        public const int MaxAgentAge = 65;

        /// <summary>La marca de un corredor de esa comuna para esa persona que se juega.</summary>
        public static string AgentFlag(Character player, string communeId) =>
            AgentFlagPrefix(player) + communeId;

        /// <summary>Lo que tienen al principio las marcas de los corredores de esa persona.</summary>
        public static string AgentFlagPrefix(Character player) =>
            "corredor_de." + player.Id.ToString(CultureInfo.InvariantCulture) + ".";

        /// <summary>Si esa persona es corredor de casas de alguien (no busca otra pega).</summary>
        public static bool IsAgent(Character person) => person.Flags.Any(f => f.StartsWith("corredor_de.", StringComparison.Ordinal));

        /// <summary>
        /// Los corredores que le escriben: el de la casa que está viendo; si no está viendo ninguna,
        /// los que le mostraron casas antes.
        /// </summary>
        public static IReadOnlyList<Character> Agents(World world, Character player)
        {
            if (player.HomePurchase != null)
            {
                return world.TryGetCharacter(player.HomePurchase.AgentId, out Character? agent) && agent.IsAlive
                    ? new[] { agent }
                    : Array.Empty<Character>();
            }

            string prefix = AgentFlagPrefix(player);
            return world.Characters.Where(c => c.IsAlive && c.Flags.Any(f => f.StartsWith(prefix, StringComparison.Ordinal))).ToList();
        }

        /// <summary>Si puede pedir una visita ahora: tiene la app, no está a medio camino con otra casa y no tiene ya una casa propia (vender llega después).</summary>
        public static bool CanSchedule(World world, ContentDatabase content, Character player) =>
            PurchaseRules.HasApp(world, content, player)
            && player.Home == null
            && (player.HomePurchase == null || player.HomePurchase.Stage == HomePurchaseStage.Visited);

        /// <summary>
        /// Pide una visita a la casa de ese aviso: gasta una tarde libre de este mes, conoce al corredor
        /// de esa comuna (nace ahora si todavía no lo conoce) y la visita queda para las semanas que
        /// diga el país. Si ya había visto otra casa sin decidirse, esa se deja. Es un error si no tiene
        /// la app, si está esperando otra visita u oferta, si ya eligió una casa, si el aviso ya no está
        /// o si no le quedan tardes.
        /// </summary>
        public static HomePurchase Schedule(World world, ContentDatabase content, Character player, string listingId)
        {
            if (!PurchaseRules.HasApp(world, content, player))
            {
                throw new InvalidOperationException("No tiene la app de casas.");
            }

            if (!CanSchedule(world, content, player))
            {
                throw new InvalidOperationException("Ya está viendo otra casa (visita pedida, oferta o casa elegida).");
            }

            SaleListing listing = PurchaseRules.Find(world, content, player, listingId)
                ?? throw new InvalidOperationException($"El aviso {listingId} ya no está.");
            if (FreeTimeRules.Left(world, content, player) < 1)
            {
                throw new InvalidOperationException("No le quedan tardes libres este mes para ir a ver una casa.");
            }

            PurchaseTermsDefinition terms = PurchaseRules.Terms(content, player)!;
            FreeTimeRules.Spend(world, player, 1, VisitKey);
            Character agent = AgentFor(world, content, player, listing.CommuneId);
            player.HomePurchase = new HomePurchase(listing.Id, listing.CommuneId, listing.TypeId, listing.UnitPrice, listing.BaseCommonFees, listing.Floor,
                agent.Id, world.Date.AddWeeks(terms.VisitWeeks))
            {
                Secret = SecretOf(world, content, player, listing),
            };
            world.WriteJournal(player.Id, ScheduledJournal);
            return player.HomePurchase;
        }

        /// <summary>Lo que puede esconder una casa y te cuenta el vecino (D7b-2a-4, idea 10).</summary>
        public const string Damp = "humedad";

        public const string Noise = "ruido";

        public const string CommonFeesDebt = "deuda_gastos_comunes";

        /// <summary>Lo que se anota en las tardes del mes al volver al barrio a preguntarle a un vecino.</summary>
        public const string NeighborKey = "accion.casa.vecino";

        /// <summary>
        /// Lo que esconde la casa de ese aviso: sale siempre igual de la semilla de la partida y del aviso
        /// (la misma casa esconde lo mismo aunque la vuelvas a ver). La deuda de gastos comunes solo en
        /// viviendas que los pagan. Null si no esconde nada.
        /// </summary>
        public static string? SecretOf(World world, ContentDatabase content, Character player, SaleListing listing)
        {
            PaperworkDefinition? definition = PaperworkRules.Definition(content, player);
            if (definition == null || definition.Secrets.Count == 0)
            {
                return null;
            }

            double roll = world.Random.Fork($"casa.secreto.{player.Id}.{listing.Id}").NextDouble();
            foreach (KeyValuePair<string, double> secret in definition.Secrets.OrderBy(s => s.Key, StringComparer.Ordinal))
            {
                if (roll < secret.Value)
                {
                    return secret.Key == CommonFeesDebt && listing.BaseCommonFees <= 0 ? null : secret.Key;
                }

                roll -= secret.Value;
            }

            return null;
        }

        /// <summary>La marca del vecino de la casa que está viendo (va en el vecino, así se guarda sola).</summary>
        public static string HouseNeighborFlag(Character player) => "vecino_casa_de." + player.Id.ToString(CultureInfo.InvariantCulture);

        /// <summary>El vecino de la casa que está viendo o que compró, si ya le preguntó y sigue vivo.</summary>
        public static Character? HouseNeighbor(World world, Character player)
        {
            string flag = HouseNeighborFlag(player);
            return world.Characters.FirstOrDefault(c => c.IsAlive && c.HasFlag(flag));
        }

        /// <summary>
        /// Si puede volver al barrio a preguntarle a un vecino (D7b-2a-4, idea 10): ya vio la casa (o la
        /// está viendo hoy), todavía no hace los papeles, no le preguntó antes y le queda una tarde libre.
        /// </summary>
        public static bool CanAskNeighbor(World world, ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            return purchase != null && !purchase.NeighborAsked && purchase.Paperwork == null
                && (purchase.Stage == HomePurchaseStage.Visited || (purchase.Stage == HomePurchaseStage.VisitScheduled && IsDue(world, player)))
                && FreeTimeRules.Left(world, content, player) >= 1;
        }

        /// <summary>
        /// Vuelve al barrio la semana siguiente a conversar con quien vive al lado (gasta una tarde libre):
        /// el vecino, una persona con nombre de esa comuna, te cuenta lo que la casa esconde. Ese día es
        /// un momento en la casa, con el vecino, y ahí decides de nuevo qué haces con ella.
        /// </summary>
        public static void AskNeighbor(World world, ContentDatabase content, Character player)
        {
            if (!CanAskNeighbor(world, content, player))
            {
                throw new InvalidOperationException("Ahora no puede volver a preguntarle a un vecino (ya preguntó, ya firma papeles o no le quedan tardes).");
            }

            HomePurchase purchase = player.HomePurchase!;
            FreeTimeRules.Spend(world, player, 1, NeighborKey);
            string flag = HouseNeighborFlag(player);
            foreach (Character old in world.Characters.Where(c => c.HasFlag(flag)).ToList())
            {
                // El vecino de una casa que no compró queda como conocido, nada más.
                old.ClearFlag(flag);
            }

            CommuneDefinition? commune = ListingRules.Commune(content, player, purchase.CommuneId);
            Character neighbor = FamilyFactory.CreateNeighbor(world, content, player, commune, 9);
            if (ListingRules.CityOf(content, player, purchase.CommuneId) is CityDefinition city)
            {
                neighbor.Residence = new Residence(player.Residence!.CountryId, city.Id, purchase.CommuneId);
            }

            neighbor.SetFlag(HouseNeighborFlag(player));
            purchase.NeighborAsked = true;
            purchase.NeighborVisit = true;
            purchase.Stage = HomePurchaseStage.VisitScheduled;
            purchase.VisitDate = world.Date.AddWeeks(1);
        }

        /// <summary>Si la visita que viene es la vuelta al barrio a conversar con el vecino.</summary>
        public static bool IsNeighborVisit(Character player) => player.HomePurchase?.NeighborVisit == true;

        /// <summary>Lo que el vecino le contó (o "nada"), o null si no le preguntó.</summary>
        public static string? Told(Character player) =>
            player.HomePurchase is HomePurchase purchase && purchase.NeighborAsked ? purchase.Secret ?? "nada" : null;

        /// <summary>Si su visita es esta semana (o ya pasó y todavía no la hace).</summary>
        public static bool IsDue(World world, Character player) =>
            player.HomePurchase != null && player.HomePurchase.Stage == HomePurchaseStage.VisitScheduled
            && player.HomePurchase.VisitDate.TotalWeeks <= world.Date.TotalWeeks;

        /// <summary>Si ya vio la casa (o le aceptaron la oferta) y la quiere: el paso que sigue es cómo pagarla.</summary>
        public static bool HasChosen(Character player) => player.HomePurchase?.Stage == HomePurchaseStage.Chosen;

        /// <summary>Si puede ofrecer menos: ya está viendo la casa y todavía no ofreció por ella.</summary>
        public static bool CanOffer(Character player) =>
            player.HomePurchase != null && player.HomePurchase.OfferUnitPrice == null
            && (player.HomePurchase.Stage == HomePurchaseStage.VisitScheduled || player.HomePurchase.Stage == HomePurchaseStage.Visited);

        /// <summary>Si puede decir que se la queda: la está viendo o ya la vio.</summary>
        public static bool CanChoose(Character player) =>
            player.HomePurchase != null
            && (player.HomePurchase.Stage == HomePurchaseStage.VisitScheduled || player.HomePurchase.Stage == HomePurchaseStage.Visited);

        /// <summary>Lo que ofrecería: el precio publicado menos la rebaja del país, redondeado de a 10 unidades como un aviso.</summary>
        public static decimal OfferPrice(ContentDatabase content, Character player)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está viendo ninguna casa.");
            PurchaseTermsDefinition terms = PurchaseRules.Terms(content, player) ?? throw new InvalidOperationException("En su país no se pueden comprar casas.");
            return Math.Max(10, Math.Round(purchase.UnitPrice * (decimal)(1 - terms.OfferDiscount) / 10, MidpointRounding.AwayFromZero) * 10);
        }

        /// <summary>Se la quiere quedar al precio acordado (el publicado, o el que le aceptaron).</summary>
        public static void Choose(Character player)
        {
            if (!CanChoose(player))
            {
                throw new InvalidOperationException("No está viendo ninguna casa que pueda elegir.");
            }

            player.HomePurchase!.Stage = HomePurchaseStage.Chosen;
            player.HomePurchase.NeighborVisit = false;
        }

        /// <summary>
        /// Ofrece menos: el corredor le lleva la oferta al dueño, que contesta en una o más semanas
        /// (las que diga el país, como mucho). La respuesta llega por el corredor.
        /// </summary>
        public static void Offer(World world, ContentDatabase content, Character player)
        {
            if (!CanOffer(player))
            {
                throw new InvalidOperationException("No puede ofrecer por esta casa (ya ofreció o no la está viendo).");
            }

            PurchaseTermsDefinition terms = PurchaseRules.Terms(content, player)!;
            HomePurchase purchase = player.HomePurchase!;
            GameRandom random = world.Random.Fork($"casa.oferta.dias.{player.Id}.{purchase.ListingId}");
            purchase.OfferUnitPrice = OfferPrice(content, player);
            purchase.AnswerDate = world.Date.AddWeeks(random.NextInt(1, terms.OfferAnswerWeeks + 1));
            purchase.Stage = HomePurchaseStage.OfferSent;
            purchase.NeighborVisit = false;
        }

        /// <summary>Ya la vio, pero lo quiere pensar: la casa sigue en su app para decidir después.</summary>
        public static void Think(Character player)
        {
            if (!CanChoose(player))
            {
                throw new InvalidOperationException("No está viendo ninguna casa.");
            }

            player.HomePurchase!.Stage = HomePurchaseStage.Visited;
            player.HomePurchase.NeighborVisit = false;
        }

        /// <summary>No es para él: deja esa casa y sigue buscando en la app.</summary>
        public static void KeepLooking(Character player)
        {
            if (player.HomePurchase == null)
            {
                throw new InvalidOperationException("No está viendo ninguna casa.");
            }

            player.HomePurchase = null;
        }

        /// <summary>
        /// La probabilidad de que el dueño acepte: la del país si pide el precio típico de la comuna,
        /// más si pide de más (tiene margen para bajar) y menos si ya pide barato. Entre 5 % y 95 %.
        /// </summary>
        public static double AcceptChance(ContentDatabase content, Character player)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está viendo ninguna casa.");
            PurchaseTermsDefinition terms = PurchaseRules.Terms(content, player) ?? throw new InvalidOperationException("En su país no se pueden comprar casas.");
            decimal? typical = ListingRules.Commune(content, player, purchase.CommuneId)?.SalePriceOf(purchase.TypeId);
            double over = typical == null || typical <= 0 ? 0 : (double)(purchase.UnitPrice / typical.Value) - 1;
            return Math.Max(0.05, Math.Min(0.95, terms.OfferAcceptance + (terms.OfferAcceptancePerOverprice * over)));
        }

        /// <summary>
        /// La semana en que contesta el dueño: si acepta, la casa queda elegida al precio ofrecido; si
        /// no, vuelve a estar vista al precio publicado (y no se puede volver a ofrecer). El corredor
        /// le avisa por Mensajito. Devuelve si aceptó, o null si todavía no contesta.
        /// </summary>
        public static bool? Answer(World world, ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            if (purchase == null || purchase.Stage != HomePurchaseStage.OfferSent || purchase.AnswerDate == null
                || purchase.AnswerDate.Value.TotalWeeks > world.Date.TotalWeeks)
            {
                return null;
            }

            GameRandom random = world.Random.Fork($"casa.oferta.{player.Id}.{purchase.ListingId}");
            bool accepted = random.Chance(AcceptChance(content, player));
            if (accepted)
            {
                purchase.AgreedUnitPrice = purchase.OfferUnitPrice!.Value;
                purchase.Stage = HomePurchaseStage.Chosen;
                world.WriteJournal(player.Id, OfferAcceptedJournal);
            }
            else
            {
                purchase.Stage = HomePurchaseStage.Visited;
                world.WriteJournal(player.Id, OfferRejectedJournal);
            }

            return accepted;
        }

        /// <summary>El corredor de esa comuna que ya conoce, o uno nuevo con nombre (de la ciudad donde vive).</summary>
        private static Character AgentFor(World world, ContentDatabase content, Character player, string communeId)
        {
            string flag = AgentFlag(player, communeId);
            Character? known = world.Characters.FirstOrDefault(c => c.IsAlive && c.HasFlag(flag));
            if (known != null)
            {
                return known;
            }

            CountryDefinition country = content.GetCountry(player.Residence!.CountryId);
            GameRandom random = world.Random.Fork($"casa.corredor.{player.Id}.{communeId}.{world.Date.TotalWeeks}");
            Sex sex = WorldFactory.RandomSex(random);
            int age = random.NextInt(MinAgentAge, MaxAgentAge + 1);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            Character agent = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            agent.Residence = player.Residence;
            Diversity.AssignAtBirth(agent, country, random);
            agent.SetFlag(flag);
            world.AddCharacter(agent);
            RelationshipRules.SetBond(world, player, agent, RelationshipBond.None);
            return agent;
        }
    }
}
