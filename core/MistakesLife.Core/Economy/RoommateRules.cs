using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Vivir con roomies (D7a-2): con quién se puede compartir la vivienda, si esa persona acepta
    /// (según el cariño que te tiene y si le alcanza para su parte) y cómo se suma o se va. Primero
    /// la gente que conoces: amigos, hermanos, primos, compañeros de la u o de la pega. Cada roomie
    /// paga su parte del arriendo y de los gastos comunes (ver <see cref="ExpenseSystem"/>) y, al
    /// arrendar por aviso, la corredora suma su sueldo al tuyo (ver <see cref="ListingRules.Check"/>).
    /// </summary>
    public static class RoommateRules
    {
        /// <summary>Lo que se anota en el diario cuando alguien se viene a vivir contigo.</summary>
        public const string MovedInJournal = "diario.vivienda.roomie_llega";

        /// <summary>Por qué alguien no se vendría a vivir contigo (None si sí).</summary>
        public enum Refusal
        {
            None,
            NoLease,
            Full,
            AlreadyThere,
            NotEligible,
            NotAdult,
            HasHome,
            Affection,
            Money,
        }

        /// <summary>
        /// Cuántos roomies caben: los que permite el país (roomies_max) y, en una vivienda de aviso,
        /// uno por cada dormitorio que sobra (el tuyo lo compartes con tu pareja). En una pieza, nadie.
        /// </summary>
        public static int MaxRoommates(ContentDatabase content, Character character, string typeId)
        {
            HousingDefinition? housing = HousingRules.RulesFor(content, character);
            int max = housing?.Terms?.MaxRoommates ?? 1;
            HousingTypeDefinition? type = housing?.Type(typeId);
            if (type != null && type.Bedrooms > 0)
            {
                return Math.Max(0, Math.Min(max, type.Bedrooms - 1));
            }

            return (type?.FormId ?? typeId) == "vivienda.pieza" ? 0 : max;
        }

        /// <summary>Si en su vivienda cabe otro roomie.</summary>
        public static bool HasRoom(World world, ContentDatabase content, Character character) =>
            character.Lease != null
            && HousingRules.Roommates(world, character).Count < MaxRoommates(content, character, character.Lease.TypeId);

        /// <summary>
        /// Lo que gana al mes en líquido alguien que podría vivir contigo, a precios de hoy: lo que
        /// dice su última liquidación si tiene una pega del juego; la mitad de los ocupados del país
        /// (Encuesta Suplementaria de Ingresos) si trabaja en otra cosa o todavía no recibe su primera
        /// liquidación; 0 si no trabaja.
        /// </summary>
        public static decimal Income(World world, ContentDatabase content, Character person)
        {
            if (person.Job != null && person.LastPayslip != null)
            {
                return person.LastPayslip.Net;
            }

            if ((person.WorkStatus != WorkStatus.Working && person.Job == null) || person.Residence == null)
            {
                return 0;
            }

            decimal median = content.GetCountry(person.Residence.CountryId).Economy?.Housing?.Terms?.WorkerMedianIncome ?? 0;
            return ListingRules.Today(world, person, median);
        }

        /// <summary>
        /// Lo que le tocaría pagar al mes a cada uno si se suman <paramref name="newcomers"/> personas a
        /// ese arriendo y esos gastos comunes (en dinero de hoy): se divide entre tú, tu pareja si viven
        /// juntos, los roomies que ya tienes y los que llegan.
        /// </summary>
        public static decimal ShareWith(World world, Character character, decimal monthlyCost, int newcomers)
        {
            int payers = 1 + (CoupleRules.LivesWithPartner(world, character) ? 1 : 0) + HousingRules.Roommates(world, character).Count + newcomers;
            return Math.Round(monthlyCost / Math.Max(1, payers), MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// La gente que conoces y que podría vivir contigo, de la que más te quiere a la que menos:
        /// mayores de edad, vivos, del mismo país, que no sean tu pareja, tus papás ni tus hijos, ni
        /// un rival o un ex, que no vivan ya contigo ni con su propia pareja.
        /// </summary>
        public static IReadOnlyList<Character> Candidates(World world, Character character)
        {
            var candidates = new List<Character>();
            foreach (Relationship relationship in character.Relationships)
            {
                if (relationship.Bond == RelationshipBond.Rival || relationship.Bond == RelationshipBond.Ex
                    || !world.TryGetCharacter(relationship.OtherId, out Character? person))
                {
                    continue;
                }

                if (Basic(world, character, person) == Refusal.None)
                {
                    candidates.Add(person);
                }
            }

            return candidates
                .OrderByDescending(p => p.RelationshipWith(character.Id)?.Affection ?? 0)
                .ThenBy(p => p.Id)
                .ToList();
        }

        /// <summary>
        /// Si esa persona aceptaría vivir contigo pagando <paramref name="share"/> al mes (en dinero de
        /// hoy): te quiere lo suficiente (carino_roomie) y su parte no pasa de lo que pide un dueño
        /// directo sobre el sueldo (renta_veces_dueno: con renta 2 veces, la mitad de lo que gana).
        /// </summary>
        public static Refusal WouldAccept(World world, ContentDatabase content, Character character, Character person, decimal share)
        {
            Refusal basic = Basic(world, character, person);
            if (basic != Refusal.None)
            {
                return basic;
            }

            RentalTermsDefinition? terms = HousingRules.RulesFor(content, character)?.Terms;
            int affection = person.RelationshipWith(character.Id)?.Affection ?? 0;
            if (affection < (terms?.RoommateAffection ?? 50))
            {
                return Refusal.Affection;
            }

            double times = terms?.OwnerIncomeTimes ?? 2;
            return Income(world, content, person) >= share * (decimal)times ? Refusal.None : Refusal.Money;
        }

        /// <summary>
        /// Por qué esa persona no se vendría a vivir a tu arriendo de ahora (None si sí), sin
        /// cambiar nada.
        /// </summary>
        public static Refusal Why(World world, ContentDatabase content, Character character, Character person)
        {
            if (character.Lease == null)
            {
                return Refusal.NoLease;
            }

            if (HousingRules.IsRoommate(world, character, person.Id))
            {
                return Refusal.AlreadyThere;
            }

            if (!HasRoom(world, content, character))
            {
                return Refusal.Full;
            }

            double priceIndex = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal cost = character.Lease.MonthlyRent + PayrollCalculator.ToToday(character.Lease.BaseCommonFees, priceIndex);
            return WouldAccept(world, content, character, person, ShareWith(world, character, cost, 1));
        }

        /// <summary>Le pides a esa persona que se venga a vivir contigo: si acepta, se suma (ver <see cref="Add"/>) y lo anota el diario.</summary>
        public static Refusal Invite(World world, ContentDatabase content, Character character, Character person)
        {
            Refusal why = Why(world, content, character, person);
            if (why == Refusal.None)
            {
                Add(world, content, character, person);
                world.WriteJournal(character.Id, MovedInJournal);
            }

            return why;
        }

        /// <summary>
        /// Esa persona se viene a vivir contigo: queda en el contrato y se cambia a tu comuna. No hace nada si no hay contrato o ya vive contigo. Los eventos lo usan
        /// con jugador.compartir_arriendo(), que no revisa si acepta (el evento ya lo decidió).
        /// </summary>
        public static void Add(World world, ContentDatabase content, Character character, Character person)
        {
            if (character.Lease == null || person.Id == character.Id || character.Lease.RoommateIds.Contains(person.Id))
            {
                return;
            }

            character.Lease.RoommateIds.Add(person.Id);
            if (character.Residence != null)
            {
                person.Residence = new Residence(character.Residence.CountryId, character.Residence.CityId, character.Residence.CommuneId);
            }
        }

        /// <summary>Esa persona deja de vivir contigo (se va del contrato).</summary>
        public static void Remove(Character character, Character person) =>
            character.Lease?.RemoveRoommate(person.Id);

        /// <summary>Lo que anota el diario cuando te escriben por el aviso de "busco roomie".</summary>
        public const string RepliesJournal = "diario.vivienda.respuestas_aviso";

        /// <summary>Lo que anota el diario cuando se viene a vivir contigo alguien que llegó por el aviso.</summary>
        public const string AdMovedInJournal = "diario.vivienda.roomie_aviso_llega";

        /// <summary>
        /// Publicas "busco roomie" (D7a-2b): en unas semanas te escribe gente que no conoces (ver
        /// <see cref="RoommateAdSystem"/>). Solo si tienes arriendo y te sobra una pieza. Un aviso nuevo
        /// borra las respuestas del anterior. Devuelve si se publicó.
        /// </summary>
        public static bool PostAd(World world, ContentDatabase content, Character character)
        {
            if (!HasRoom(world, content, character))
            {
                return false;
            }

            character.Lease!.RoommateAdWeek = world.Date.TotalWeeks;
            character.Lease.ApplicantIds.Clear();
            return true;
        }

        /// <summary>Quienes te escribieron por el aviso y siguen disponibles (vivos y sin vivir ya contigo).</summary>
        public static IReadOnlyList<Character> Applicants(World world, Character character)
        {
            var applicants = new List<Character>();
            if (character.Lease == null)
            {
                return applicants;
            }

            foreach (int id in character.Lease.ApplicantIds)
            {
                if (world.TryGetCharacter(id, out Character? person) && person.IsAlive && !character.Lease.RoommateIds.Contains(id))
                {
                    applicants.Add(person);
                }
            }

            return applicants;
        }

        /// <summary>
        /// Por qué no podría venirse a vivir contigo alguien que te escribió por el aviso (None si
        /// puede): tiene que caber y alcanzarle para su parte. No hace falta cariño: te buscó él. Lo
        /// demás (si paga, si hace ruido, si está en DICOM) no lo sabes hasta vivir juntos.
        /// </summary>
        public static Refusal WhyApplicant(World world, ContentDatabase content, Character character, Character applicant)
        {
            if (character.Lease == null)
            {
                return Refusal.NoLease;
            }

            if (character.Lease.RoommateIds.Contains(applicant.Id))
            {
                return Refusal.AlreadyThere;
            }

            if (!character.Lease.ApplicantIds.Contains(applicant.Id) || !applicant.IsAlive)
            {
                return Refusal.NotEligible;
            }

            if (!HasRoom(world, content, character))
            {
                return Refusal.Full;
            }

            double priceIndex = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal cost = character.Lease.MonthlyRent + PayrollCalculator.ToToday(character.Lease.BaseCommonFees, priceIndex);
            double times = HousingRules.RulesFor(content, character)?.Terms?.OwnerIncomeTimes ?? 2;
            return Income(world, content, applicant) >= ShareWith(world, character, cost, 1) * (decimal)times ? Refusal.None : Refusal.Money;
        }

        /// <summary>Eliges a alguien que te escribió por el aviso: se viene a vivir contigo como roomie que llegó por aviso.</summary>
        public static Refusal AcceptApplicant(World world, ContentDatabase content, Character character, Character applicant)
        {
            Refusal why = WhyApplicant(world, content, character, applicant);
            if (why != Refusal.None)
            {
                return why;
            }

            Add(world, content, character, applicant);
            character.Lease!.AdRoommateIds.Add(applicant.Id);
            character.Lease.ApplicantIds.Remove(applicant.Id);
            world.WriteJournal(character.Id, AdMovedInJournal);
            return Refusal.None;
        }

        /// <summary>Lo que descarta a alguien antes del cariño y la plata.</summary>
        private static Refusal Basic(World world, Character character, Character person)
        {
            if (!person.IsAlive || person.Id == character.Id || person.Id == character.PartnerId
                || character.IsChildOf(person.Id) || person.IsChildOf(character.Id)
                || person.Residence == null || character.Residence == null || person.Residence.CountryId != character.Residence.CountryId)
            {
                return Refusal.NotEligible;
            }

            if (person.AgeInYears(world.Date) < CustodyRules.AdultAge)
            {
                return Refusal.NotAdult;
            }

            if (HousingRules.IsRoommate(world, character, person.Id))
            {
                return Refusal.AlreadyThere;
            }

            return CoupleRules.LivesWithPartner(world, person) ? Refusal.HasHome : Refusal.None;
        }
    }
}
