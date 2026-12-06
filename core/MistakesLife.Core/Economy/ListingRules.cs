using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Buscar dónde vivir y arrendar por aviso (D7a, bocetos aprobados por Isaias el 28-11-2026):
    /// los avisos de cada comuna del mapa, lo que te piden para arrendar (como en la vida real del
    /// país: papeles, ganar varias veces el arriendo, no estar en DICOM, tener para entrar), tu aval,
    /// y firmar el contrato y mudarte. Los datos salen de "economia.vivienda" y de las comunas en
    /// country.json; aquí solo se aplican.
    /// </summary>
    public static class ListingRules
    {
        /// <summary>Movimiento de la cartola: el mes que se paga por adelantado al firmar.</summary>
        public const string AdvanceMovement = "movimiento.arriendo_adelantado";

        /// <summary>Movimiento de la cartola: la comisión de la corredora.</summary>
        public const string AgencyFeeMovement = "movimiento.comision_corredora";

        /// <summary>Diario: te mudaste a una vivienda por aviso.</summary>
        public const string MovedJournal = "diario.vivienda.mudanza";

        /// <summary>Diario: te fuiste antes de que terminara el contrato y perdiste la garantía.</summary>
        public const string DepositLostJournal = "diario.vivienda.garantia_perdida";

        /// <summary>Lo que se revisa al postular a un aviso, en el orden en que se muestra.</summary>
        public enum Requirement
        {
            /// <summary>Contrato de trabajo y liquidaciones (con corredora) o algún ingreso (con el dueño).</summary>
            Documents,

            /// <summary>Ganar las veces el arriendo que piden.</summary>
            Income,

            /// <summary>No estar en DICOM (solo la corredora lo revisa).</summary>
            Registry,

            /// <summary>Tener para entrar: garantía, mes adelantado y comisión.</summary>
            Money,
        }

        /// <summary>Por qué no te lo arriendan.</summary>
        public enum Refusal
        {
            None,

            /// <summary>Ese aviso ya no está (o es de otro país).</summary>
            NotFound,

            /// <summary>Es menor de edad: no puede firmar un contrato.</summary>
            Minor,

            /// <summary>No tiene contrato con las liquidaciones que pide la corredora, o ningún ingreso.</summary>
            Documents,

            /// <summary>No gana las veces el arriendo que piden.</summary>
            Income,

            /// <summary>Está en DICOM.</summary>
            Registry,

            /// <summary>No tiene la plata para entrar.</summary>
            Money,

            /// <summary>Quien iba a ser su aval no quiere.</summary>
            GuarantorRefuses,

            /// <summary>Ya vive ahí.</summary>
            AlreadyThere,

            /// <summary>Alguien con quien iba a arrendar no quiere o no le alcanza (D7a-2).</summary>
            RoommateRefuses,

            /// <summary>Son más de los que caben en esa vivienda (D7a-2).</summary>
            TooMany,

            /// <summary>No le queda una tarde libre este mes para ir a verla (D7a-5).</summary>
            NoTime,
        }

        /// <summary>Las tardes libres que gasta ir a ver una vivienda antes de postular (D7a-5).</summary>
        public const int VisitAfternoons = 1;

        /// <summary>Si ya fue a ver ese aviso este mes (los avisos duran el mes).</summary>
        public static bool Visited(World world, Character character, RentalListing listing) =>
            FreeTimeRules.ThisMonth(world, character)?.Done.Contains(VisitKey(listing)) ?? false;

        private static string VisitKey(RentalListing listing) => "vivienda.visita:" + listing.Id;

        /// <summary>Las comunas del mapa de Dónde vives en el país donde vive (las que tienen clase).</summary>
        public static IReadOnlyList<CommuneDefinition> MapCommunes(ContentDatabase content, Character character) =>
            character.Residence == null
                ? Array.Empty<CommuneDefinition>()
                : (IReadOnlyList<CommuneDefinition>)content.GetCountry(character.Residence.CountryId).Cities
                    .SelectMany(c => c.Communes).Where(c => c.Class != null).ToList();

        /// <summary>La comuna con ese id en el país donde vive, o null.</summary>
        public static CommuneDefinition? Commune(ContentDatabase content, Character character, string communeId) =>
            character.Residence == null
                ? null
                : content.GetCountry(character.Residence.CountryId).Cities.SelectMany(c => c.Communes).FirstOrDefault(c => c.Id == communeId);

        /// <summary>La ciudad de esa comuna en el país donde vive, o null.</summary>
        public static CityDefinition? CityOf(ContentDatabase content, Character character, string communeId) =>
            character.Residence == null
                ? null
                : content.GetCountry(character.Residence.CountryId).Cities.FirstOrDefault(c => c.Communes.Any(m => m.Id == communeId));

        /// <summary>
        /// Las tardes libres del mes que se van en el viaje a la pega o al estudio desde la comuna donde
        /// vive (acuerdo con Isaias del 28-11-2026). Solo para quien trabaja o estudia una carrera.
        /// </summary>
        public static int CommuteAfternoons(ContentDatabase content, Character character)
        {
            if (character.Residence == null || (character.Job == null && character.Studies == null))
            {
                return 0;
            }

            return Commune(content, character, character.Residence.CommuneId)?.CommuteAfternoons ?? 0;
        }

        /// <summary>
        /// Los avisos de este mes en una comuna: de cada vivienda que tiene precio ahí, unos pocos, con
        /// el precio cerca del típico (más arriba o más abajo), de corredora o del dueño, y en un piso
        /// si es depto. Salen siempre iguales de la semilla de la partida y del mes: no se guardan.
        /// </summary>
        public static IReadOnlyList<RentalListing> Listings(World world, ContentDatabase content, Character character, string communeId)
        {
            HousingDefinition? housing = HousingRules.RulesFor(content, character);
            CommuneDefinition? commune = Commune(content, character, communeId);
            RentalTermsDefinition? terms = housing?.Terms;
            if (housing == null || terms == null || commune?.Class == null)
            {
                return Array.Empty<RentalListing>();
            }

            int month = FreeTimeRules.MonthKey(world.Date);
            string shortCommune = Short(commune.Id, "comuna.");
            var listings = new List<RentalListing>();
            foreach (HousingTypeDefinition type in housing.Types.Where(t => t.Listed && commune.RentOf(t.Id) != null))
            {
                decimal typical = commune.RentOf(type.Id)!.Value;
                for (int i = 0; i < terms.ListingsPerType; i++)
                {
                    string id = $"aviso.{shortCommune}.{Short(type.Id, "vivienda.")}.{month}.{i}";
                    var random = new GameRandom(world.Seed ^ GameRandom.StableHash(id));
                    double factor = 1 + (((random.NextDouble() * 2) - 1) * terms.PriceSpread);
                    // Los avisos piden montos redondos, de a $5.000 (en dinero de los paquetes).
                    decimal rent = Math.Max(5000, Math.Round(typical * (decimal)factor / 5000, MidpointRounding.AwayFromZero) * 5000);
                    bool byAgency = random.Chance(terms.AgencyShare);
                    int floor = type.BuildingFloors > 0 ? random.NextInt(1, type.BuildingFloors + 1) : 0;
                    listings.Add(new RentalListing(id, commune.Id, type.Id, rent, commune.CommonFeeOf(type.Id), byAgency, floor));
                }
            }

            return listings.OrderBy(l => l.BaseRent).ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>El aviso de este mes con ese id, en cualquier comuna del mapa; null si ya no está.</summary>
        public static RentalListing? Find(World world, ContentDatabase content, Character character, string listingId) =>
            MapCommunes(content, character)
                .SelectMany(c => Listings(world, content, character, c.Id))
                .FirstOrDefault(l => l.Id == listingId);

        /// <summary>Lo que cuesta entrar, a precios de hoy: garantía, meses por adelantado y la comisión (con su impuesto) si es de corredora y en esa comuna se le cobra al que arrienda.</summary>
        public static EntryCost CostToEnter(World world, ContentDatabase content, Character character, RentalListing listing)
        {
            HousingDefinition housing = HousingRules.RulesFor(content, character)!;
            RentalTermsDefinition terms = housing.Terms!;
            decimal rent = Today(world, character, listing.BaseRent);
            decimal deposit = rent * housing.DepositMonths;
            decimal advance = rent * terms.MonthsInAdvance;
            double feeShare = Commune(content, character, listing.CommuneId)?.AgencyFee ?? terms.AgencyFee;
            decimal fee = listing.ByAgency
                ? Math.Round(rent * (decimal)feeShare * (decimal)(1 + terms.AgencyFeeTax), MidpointRounding.AwayFromZero)
                : 0;
            return new EntryCost(deposit, advance, fee);
        }

        /// <summary>El arriendo del aviso a precios de hoy.</summary>
        public static decimal Today(World world, Character character, decimal packMoney) =>
            PayrollCalculator.ToToday(packMoney, world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1);

        /// <summary>Lo que gana al mes en líquido (lo que muestran sus liquidaciones), o 0 sin trabajo.</summary>
        public static decimal NetIncome(Character character) =>
            character.Job != null && character.LastPayslip != null ? character.LastPayslip.Net : 0;

        /// <summary>Cuánto pide ganar el aviso al mes (líquido), a precios de hoy.</summary>
        public static decimal IncomeNeeded(World world, ContentDatabase content, Character character, RentalListing listing)
        {
            RentalTermsDefinition terms = HousingRules.RulesFor(content, character)!.Terms!;
            double times = listing.ByAgency ? terms.IncomeTimes : terms.OwnerIncomeTimes;
            return Math.Round(Today(world, character, listing.BaseRent) * (decimal)times, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Lo que gana al mes el hogar de quien sería tu aval: el promedio del decil de su hogar (su
        /// nivel del hogar dice su decil), a precios de hoy.
        /// </summary>
        public static decimal HouseholdIncome(World world, ContentDatabase content, Character guarantor)
        {
            RentalTermsDefinition? terms = guarantor.Residence == null ? null : content.GetCountry(guarantor.Residence.CountryId).Economy?.Housing?.Terms;
            if (terms == null || terms.HouseholdIncomeByDecile.Count != 10)
            {
                return 0;
            }

            int decile = Math.Max(0, Math.Min(9, guarantor.HouseholdLevel / 10));
            return PayrollCalculator.ToToday(terms.HouseholdIncomeByDecile[decile], world.EconomyOf(guarantor.Residence!.CountryId)?.PriceIndex ?? 1);
        }

        /// <summary>
        /// Quienes podrían ser tu aval: tu mamá, tu papá o tu otro papá o mamá, vivos y mayores de edad.
        /// Que acepten depende del cariño que te tienen; que sirvan, de lo que gana su hogar.
        /// </summary>
        public static IReadOnlyList<Character> GuarantorCandidates(World world, Character character)
        {
            var candidates = new List<Character>();
            foreach (int? id in new[] { character.MotherId, character.FatherId, character.SecondParentId })
            {
                if (id.HasValue && world.TryGetCharacter(id.Value, out Character? parent) && parent.IsAlive
                    && parent.AgeInYears(world.Date) >= CustodyRules.AdultAge && candidates.All(c => c.Id != parent.Id))
                {
                    candidates.Add(parent);
                }
            }

            return candidates;
        }

        /// <summary>Si esa persona acepta ser tu aval: te quiere lo suficiente y no está en DICOM.</summary>
        public static bool AcceptsToGuarantee(ContentDatabase content, Character guarantor, Character character)
        {
            RentalTermsDefinition? terms = HousingRules.RulesFor(content, character)?.Terms;
            int affection = guarantor.RelationshipWith(character.Id)?.Affection ?? 0;
            return terms != null && !guarantor.Delinquent && affection >= terms.GuarantorAffection;
        }

        /// <summary>
        /// Revisa lo que te piden para arrendar ese aviso, sin cambiar nada: cada requisito y si lo
        /// cumples. Con aval, sus ingresos reemplazan los tuyos (y sus papeles a los tuyos). Con
        /// roomies que firman contigo (D7a-2), la corredora suma sus sueldos al tuyo, basta que uno
        /// tenga los papeles, ninguno puede estar en DICOM y cada uno pone su parte de la entrada.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<Requirement, bool>> Check(World world, ContentDatabase content, Character character, RentalListing listing, Character? guarantor,
            IReadOnlyList<Character>? coTenants = null)
        {
            RentalTermsDefinition terms = HousingRules.RulesFor(content, character)!.Terms!;
            IReadOnlyList<Character> others = coTenants ?? Array.Empty<Character>();
            decimal needed = IncomeNeeded(world, content, character, listing);
            decimal othersIncome = others.Sum(o => RoommateRules.Income(world, content, o));
            bool documents;
            bool income;
            if (guarantor != null)
            {
                documents = true;
                income = HouseholdIncome(world, content, guarantor) + othersIncome >= needed;
            }
            else
            {
                documents = HasDocuments(character, listing, terms) || others.Any(o => HasDocuments(o, listing, terms));
                income = NetIncome(character) + othersIncome >= needed;
            }

            bool registry = !listing.ByAgency || (!character.Delinquent && others.All(o => !o.Delinquent));
            decimal part = EntryPart(world, content, character, listing, others.Count);
            bool money = character.Money >= part && others.All(o => o.Money >= part);
            return new[]
            {
                new KeyValuePair<Requirement, bool>(Requirement.Documents, documents),
                new KeyValuePair<Requirement, bool>(Requirement.Income, income),
                new KeyValuePair<Requirement, bool>(Requirement.Registry, registry),
                new KeyValuePair<Requirement, bool>(Requirement.Money, money),
            };
        }

        /// <summary>Lo que pone cada uno de la entrada (garantía, mes adelantado y comisión) si firman tú y esos roomies.</summary>
        public static decimal EntryPart(World world, ContentDatabase content, Character character, RentalListing listing, int coTenants) =>
            Math.Round(CostToEnter(world, content, character, listing).Total / (1 + Math.Max(0, coTenants)), MidpointRounding.AwayFromZero);

        /// <summary>
        /// Lo que pagaría al mes cada uno de ese aviso (arriendo y gastos comunes, a precios de hoy)
        /// si se van a vivir ahí tú, tu pareja si viven juntos y esos roomies.
        /// </summary>
        public static decimal MonthlyShare(World world, Character character, RentalListing listing, int coTenants)
        {
            int payers = 1 + (CoupleRules.LivesWithPartner(world, character) ? 1 : 0) + Math.Max(0, coTenants);
            return Math.Round(Today(world, character, listing.BaseRent + listing.BaseCommonFees) / payers, MidpointRounding.AwayFromZero);
        }

        /// <summary>Si tiene los papeles que pide el aviso: con corredora, contrato o boletas y unos meses en la pega; con el dueño, tener trabajo.</summary>
        private static bool HasDocuments(Character person, RentalListing listing, RentalTermsDefinition terms) =>
            listing.ByAgency
                ? person.Job != null && (person.Job.Kind == JobKind.Employee || person.Job.Kind == JobKind.Freelance) && person.Job.MonthsInJob >= terms.MonthsInJob
                : person.Job != null;

        /// <summary>Por qué no te arrendarían ese aviso ahora (None si sí), sin cambiar nada.</summary>
        public static Refusal Why(World world, ContentDatabase content, Character character, RentalListing listing, Character? guarantor,
            IReadOnlyList<Character>? coTenants = null)
        {
            IReadOnlyList<Character> others = coTenants ?? Array.Empty<Character>();
            if (character.AgeInYears(world.Date) < CustodyRules.AdultAge)
            {
                return Refusal.Minor;
            }

            if (character.Lease != null && character.Lease.TypeId == listing.TypeId && character.Lease.CommuneId == listing.CommuneId
                && character.Lease.BaseRent == listing.BaseRent)
            {
                return Refusal.AlreadyThere;
            }

            if (guarantor != null && !AcceptsToGuarantee(content, guarantor, character))
            {
                return Refusal.GuarantorRefuses;
            }

            if (others.Count > 0)
            {
                if (others.Count > RoommateRules.MaxRoommates(content, character, listing.TypeId) || others.Select(o => o.Id).Distinct().Count() != others.Count)
                {
                    return Refusal.TooMany;
                }

                decimal share = MonthlyShare(world, character, listing, others.Count);
                if (others.Any(o => RoommateRules.WouldAccept(world, content, character, o, share) != RoommateRules.Refusal.None))
                {
                    return Refusal.RoommateRefuses;
                }
            }

            foreach (KeyValuePair<Requirement, bool> requirement in Check(world, content, character, listing, guarantor, others).Where(r => !r.Value))
            {
                switch (requirement.Key)
                {
                    case Requirement.Documents:
                        return Refusal.Documents;
                    case Requirement.Income:
                        return Refusal.Income;
                    case Requirement.Registry:
                        return Refusal.Registry;
                    default:
                        return Refusal.Money;
                }
            }

            return Refusal.None;
        }

        /// <summary>
        /// Arrienda ese aviso: si te lo arriendan, deja el contrato de antes (si te vas antes de que
        /// termine, pierdes la garantía, como dice casi todo contrato), paga la garantía, el mes por
        /// adelantado y la comisión (con roomies, cada uno su parte), firma el contrato nuevo y te mudas a esa comuna (con tu pareja si
        /// viven juntos, y con los hijos menores que viven contigo).
        /// </summary>
        public static Refusal Rent(World world, ContentDatabase content, Character character, string listingId, Character? guarantor,
            IReadOnlyList<Character>? coTenants = null)
        {
            IReadOnlyList<Character> others = coTenants ?? Array.Empty<Character>();
            RentalListing? listing = Find(world, content, character, listingId);
            if (listing == null)
            {
                return Refusal.NotFound;
            }

            Refusal why = Why(world, content, character, listing, guarantor, others);
            if (why == Refusal.Minor || why == Refusal.AlreadyThere)
            {
                return why;
            }

            // Nadie arrienda sin ir a verla: la visita gasta una tarde, te la arrienden o no (una sola vez por aviso).
            if (!Visited(world, character, listing))
            {
                if (FreeTimeRules.Left(world, content, character) < VisitAfternoons)
                {
                    return Refusal.NoTime;
                }

                FreeTimeRules.Spend(world, character, VisitAfternoons, VisitKey(listing));
            }

            if (why != Refusal.None)
            {
                return why;
            }

            HousingDefinition housing = HousingRules.RulesFor(content, character)!;
            EntryCost cost = CostToEnter(world, content, character, listing);
            Lease? previous = character.Lease;
            if (previous != null && previous.MonthsLeft > 0)
            {
                character.Lease = null;
                world.WriteJournal(character.Id, DepositLostJournal);
            }
            else
            {
                HousingRules.Leave(world.Date, character);
            }

            // Cada uno pone su parte de la entrada (con roomies, a partes iguales).
            int signers = 1 + others.Count;
            foreach (Character signer in new[] { character }.Concat(others))
            {
                signer.Move(world.Date, "movimiento.garantia", -Part(cost.Deposit, signers), listing.TypeId);
                signer.Move(world.Date, AdvanceMovement, -Part(cost.Advance, signers), listing.TypeId);
                if (cost.AgencyFee > 0)
                {
                    signer.Move(world.Date, AgencyFeeMovement, -Part(cost.AgencyFee, signers), listing.TypeId);
                }
            }

            double priceIndex = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            character.Lease = new Lease(listing.TypeId, listing.CommuneId, listing.BaseRent, priceIndex, housing.TermMonths, Part(cost.Deposit, signers))
            {
                BaseCommonFees = listing.BaseCommonFees,
                PrepaidMonths = housing.Terms!.MonthsInAdvance,
                GuarantorId = guarantor?.Id,
            };
            character.SetFlag(HousingRules.LivesOnOwnFlag);
            HousingRules.LeaveOwnHome(character);
            MoveTo(world, content, character, listing.CommuneId);
            NeighborRules.MoveIn(world, content, character);
            world.WriteJournal(character.Id, MovedJournal);
            foreach (Character other in others)
            {
                RoommateRules.Add(world, content, character, other);
            }
            return Refusal.None;
        }

        /// <summary>Se cambia de comuna, con su pareja si viven juntos y con los hijos menores que viven con él.</summary>
        public static void MoveTo(World world, ContentDatabase content, Character character, string communeId)
        {
            CityDefinition? city = CityOf(content, character, communeId);
            if (city == null || character.Residence == null || character.Residence.CommuneId == communeId)
            {
                return;
            }

            var residence = new Residence(character.Residence.CountryId, city.Id, communeId);
            if (CoupleRules.LivesWithPartner(world, character) && world.TryGetCharacter(character.PartnerId!.Value, out Character? partner))
            {
                partner.Residence = residence;
            }

            foreach (Character child in CustodyRules.MinorChildren(world, character).Where(c => CustodyRules.LivesWith(world, c, character)))
            {
                child.Residence = residence;
            }

            character.Residence = residence;
        }

        private static decimal Part(decimal amount, int signers) =>
            Math.Round(amount / Math.Max(1, signers), MidpointRounding.AwayFromZero);

        private static string Short(string id, string prefix) => id.StartsWith(prefix, StringComparison.Ordinal) ? id.Substring(prefix.Length) : id;
    }
}
