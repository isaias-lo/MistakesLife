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
    /// Reglas de la búsqueda de trabajo. Nada llega solo: el trabajo es la
    /// consecuencia de buscarlo. Cada semana, con la forma de buscar que eligió, hay
    /// una probabilidad de que lo llamen a una entrevista (más con experiencia o
    /// título; menos con edad avanzada, una cesantía larga o una economía mala). En
    /// la entrevista cuentan cómo se preparó y su personalidad; si queda, recibe una
    /// oferta. Los números son del país (economia.busqueda_trabajo).
    /// </summary>
    public static class JobSearchRules
    {
        /// <summary>Marca de quien está buscando trabajo (la usan los eventos y el simulador).</summary>
        public const string SearchingFlag = "buscando_trabajo";

        /// <summary>Marca de quien trabaja.</summary>
        public const string WorkingFlag = "trabajando";

        public const string RejectionJournal = "diario.busqueda.rechazo";
        public const string WithdrawnJournal = "diario.busqueda.oferta_retirada";
        public const string HiredJournal = "diario.busqueda.nuevo_trabajo";
        public const string InterviewJournal = "diario.busqueda.llamado";

        /// <summary>Edades en que un conocido puede recomendar a alguien en su trabajo.</summary>
        public const int ContactMinAge = 18;
        public const int ContactMaxAge = 70;

        /// <summary>Probabilidad mínima y máxima de quedar después de una entrevista.</summary>
        public const double MinSuccess = 0.05;
        public const double MaxSuccess = 0.95;

        /// <summary>Cómo se busca trabajo en el país donde vive, o null.</summary>
        public static JobSearchDefinition? Definition(ContentDatabase content, Character character) =>
            character.Residence == null ? null : content.GetCountry(character.Residence.CountryId).Economy?.JobSearch;

        /// <summary>
        /// El conocido que lo puede recomendar: una amistad o un colega vivo, en edad de
        /// trabajar (<see cref="ContactMinAge"/> a <see cref="ContactMaxAge"/> años), que le
        /// tenga al menos ese cariño. Si hay varios, el que más lo quiere.
        /// </summary>
        public static Character? FindContact(World world, Character character, int minAffection)
        {
            Character? best = null;
            int bestAffection = -1;
            foreach (Relationship mine in character.Relationships.OrderBy(r => r.OtherId))
            {
                if (mine.Bond != RelationshipBond.Friend && mine.Bond != RelationshipBond.Colleague)
                {
                    continue;
                }

                if (!world.TryGetCharacter(mine.OtherId, out Character? other) || !other.IsAlive)
                {
                    continue;
                }

                int age = other.AgeInYears(world.Date);
                if (age < ContactMinAge || age > ContactMaxAge)
                {
                    continue;
                }

                int affection = RelationshipRules.Feelings(world, other, character).Affection;
                if (affection >= minAffection && affection > bestAffection)
                {
                    best = other;
                    bestAffection = affection;
                }
            }

            return best;
        }

        /// <summary>Probabilidad de que lo llamen a una entrevista esta semana (0 a 1). Baja si su Instante público tiene fotos que pesan (<see cref="Devices.InstanteSystem.HiringFactor"/>).</summary>
        public static double InterviewChance(World world, ContentDatabase content, Character character, JobSearch search)
        {
            JobSearchDefinition? rules = Definition(content, character);
            JobSearchMethodDefinition? method = search.MethodId == null ? null : rules?.Method(search.MethodId);
            if (rules == null || method == null)
            {
                return 0;
            }

            double chance = method.WeeklyInterview;
            double experience = 1 + (character.ContributedMonths / 12.0) * rules.PerYearOfExperience;
            chance *= Math.Min(Math.Max(1, rules.ExperienceCap), experience);
            if (character.Degrees.Count > 0)
            {
                chance *= rules.DegreeFactor;
            }

            if (search.TargetsArea && character.HasFlag(Education.ProjectRules.ElectiveFlag(search.Target)))
            {
                // Hizo su electivo de especialidad en esa área: tiene algo concreto que mostrar.
                chance *= rules.ElectiveFactor;
            }

            if (rules.HardAge.HasValue && character.AgeInYears(world.Date) >= rules.HardAge.Value)
            {
                chance *= rules.AgeFactor;
            }

            if (rules.VeryHardAge.HasValue && character.AgeInYears(world.Date) >= rules.VeryHardAge.Value)
            {
                chance *= rules.VeryHardAgeFactor;
            }

            if (rules.LongSearchWeeks.HasValue && search.Weeks >= rules.LongSearchWeeks.Value)
            {
                chance *= rules.LongSearchFactor;
            }

            // Muchas empresas revisan las redes de quien postula: las fotos públicas de Instante que
            // pesan en una entrevista bajan la probabilidad de que te llamen, sea cual sea la forma de buscar.
            chance *= Devices.InstanteSystem.HiringFactor(content, character);

            if (method.NeedsContact && !(search.ContactId.HasValue && world.TryGetCharacter(search.ContactId.Value, out Character? contact) && contact.IsAlive))
            {
                // El contacto murió: queda como mandar el currículum sin recomendación.
                chance /= 2;
            }

            CountryDefinition country = content.GetCountry(character.Residence!.CountryId);
            string? phaseId = world.EconomyOf(country.Id)?.PhaseId;
            chance *= (phaseId == null ? null : country.Economy?.Cycle?.Phase(phaseId))?.HiringFactor ?? 1;
            return Math.Max(0, Math.Min(1, chance));
        }

        /// <summary>
        /// Probabilidad de quedar en la entrevista: la base del país, lo que suma la forma
        /// de buscar, los puntos de cómo fue (de la opción que eligió, 10 = 10 % más), su
        /// extraversión (una persona extrovertida cae mejor en una conversación corta) y su
        /// apariencia (pesa poco, como en la vida: de 10 % menos a 10 % más).
        /// </summary>
        public static double SuccessChance(JobSearchDefinition rules, JobSearchMethodDefinition? method, Character character, double points) =>
            SuccessChance(rules.InterviewSuccess, method, character, points);

        /// <summary>Igual, desde otra base (D15-3f: la de la entrevista en persona).</summary>
        public static double SuccessChance(double baseChance, JobSearchMethodDefinition? method, Character character, double points)
        {
            double chance = baseChance + (method?.ExtraSuccess ?? 0) + points / 100.0
                + (character.Personality.Extraversion - 50) / 500.0
                + (character.Stats.Looks - Stats.UnknownLooks) / 500.0;
            return Math.Max(MinSuccess, Math.Min(MaxSuccess, chance));
        }

        /// <summary>
        /// Va a la entrevista: queda (pasa a tener una oferta) o no (sigue buscando y lo
        /// anota en su diario). Devuelve si quedó.
        /// </summary>
        public static bool Interview(World world, ContentDatabase content, Character character, double points)
        {
            JobSearch search = character.JobSearch ?? throw new InvalidOperationException($"{character} no está buscando trabajo.");
            if (search.Stage != JobSearchStage.Interview)
            {
                throw new InvalidOperationException($"{character} no tiene una entrevista pendiente.");
            }

            JobSearchDefinition rules = Definition(content, character) ?? new JobSearchDefinition();
            JobSearchMethodDefinition? method = search.MethodId == null ? null : rules.Method(search.MethodId);
            GameRandom random = world.Random.Fork("busqueda.entrevista." + character.Id + "." + world.Date.TotalWeeks);
            if (random.Chance(SuccessChance(rules, method, character, points)))
            {
                search.Stage = JobSearchStage.Offer;
                search.Negotiated = false;
                search.Raise = 0;
                return true;
            }

            NotSelected(world, character, search);
            return false;
        }

        /// <summary>No quedó: sigue buscando y lo anota en su diario (llega el correo de que siguen con otros).</summary>
        internal static void NotSelected(World world, Character character, JobSearch search)
        {
            search.Stage = JobSearchStage.Searching;
            search.CompanyNameId = null;
            ForgetPosting(search);
            search.Rejections++;
            world.WriteJournal(character.Id, RejectionJournal);
        }

        /// <summary>
        /// D15-3f: lo que pidió en la entrevista en persona (la pretensión de renta) es la base de la
        /// oferta; pedir más se suma a eso. Sin entrevista en persona, 0.
        /// </summary>
        public static double BaseRaise(JobSearch search) => search.Meeting?.AskedRaise ?? 0;

        /// <summary>Si al pedir más le subieron la oferta (sobre lo que ya había pedido en la entrevista).</summary>
        public static bool Improved(JobSearch search) => search.Raise > BaseRaise(search) + 1e-9;

        /// <summary>
        /// Pide más sueldo por la oferta: pueden subirlo, mantenerlo o retirar la oferta
        /// (entonces sigue buscando y lo anota en su diario). Devuelve si la oferta sigue.
        /// </summary>
        public static bool Negotiate(World world, ContentDatabase content, Character character)
        {
            JobSearch search = RequireOffer(character);
            JobNegotiationDefinition rules = (Definition(content, character) ?? new JobSearchDefinition()).Negotiation;
            GameRandom random = world.Random.Fork("busqueda.negociar." + character.Id + "." + world.Date.TotalWeeks);
            double roll = random.NextDouble();
            search.Negotiated = true;
            if (roll < rules.RaiseChance)
            {
                search.Raise = BaseRaise(search) + rules.Raise;
                return true;
            }

            if (roll < rules.RaiseChance + rules.WithdrawChance)
            {
                search.Stage = JobSearchStage.Searching;
                search.CompanyNameId = null;
                search.Negotiated = false;
                ForgetPosting(search);
                world.WriteJournal(character.Id, WithdrawnJournal);
                return false;
            }

            search.Raise = BaseRaise(search);
            return true;
        }

        /// <summary>
        /// Qué empresa lo llama a entrevista: una de las de su carrera u oficio si busca en un
        /// área (mejor una que todavía no exista en el mundo), o una de las del país si busca
        /// cualquier trabajo. Nunca la misma de la entrevista anterior, si hay otra. Null si no hay nombres.
        /// </summary>
        public static string? CallingCompany(World world, ContentDatabase content, Character character, JobSearch search)
        {
            IReadOnlyList<string> names = Array.Empty<string>();
            if (search.TargetsArea && content.TryGetCareerArea(search.Target, out CareerAreaDefinition? area))
            {
                names = StockMarketRules.EmployerNames(content, character.Residence?.CountryId, content.GetCareer(area!.CareerId));
            }
            else if (!search.TargetsArea)
            {
                names = Definition(content, character)?.Companies ?? (IReadOnlyList<string>)Array.Empty<string>();
            }

            if (names.Count == 0)
            {
                return null;
            }

            int? currentCompany = character.Job?.CompanyId;
            string? workingAt = currentCompany.HasValue ? world.Companies.FirstOrDefault(c => c.Id == currentCompany.Value)?.NameId : null;
            List<string> fresh = names.Where(n => n != search.LastCompanyNameId && n != workingAt).ToList();
            GameRandom random = world.Random.Fork("busqueda.empresa." + character.Id + "." + world.Date.TotalWeeks);
            string picked = random.Pick(fresh.Count > 0 ? fresh : names.ToList());
            search.LastCompanyNameId = picked;
            return picked;
        }

        /// <summary>Rechaza la oferta y sigue buscando.</summary>
        public static void Reject(Character character)
        {
            JobSearch search = RequireOffer(character);
            search.Stage = JobSearchStage.Searching;
            search.CompanyNameId = null;
            search.Negotiated = false;
            search.Raise = 0;
            ForgetPosting(search);
        }

        /// <summary>La entrevista u oferta terminó: el cargo y el sueldo del aviso del portal (y su llamada) ya no cuentan.</summary>
        internal static void ForgetPosting(JobSearch search)
        {
            search.PositionId = null;
            search.PostingSalary = null;
            search.Call = null;
            search.Meeting = null;
            search.OfferInPerson = false;
            search.OfferByMail = false;
            search.MailPending = false;
        }

        /// <summary>
        /// Sueldo de una oferta fuera de su carrera, en dinero de los paquetes: quien no
        /// tiene título ni experiencia (pocos meses cotizados) parte con el mínimo; el resto,
        /// con lo que paga el mercado por su título (o lo típico sin título).
        /// </summary>
        public static decimal GeneralSalary(JobSearchDefinition rules, SalaryDefinition salaries, Character character, double degreeSalary)
        {
            if (character.Degrees.Count == 0 && character.ContributedMonths < rules.MonthsForTypicalSalary)
            {
                return salaries.Minimum;
            }

            return (decimal)degreeSalary;
        }

        internal static JobSearch RequireOffer(Character character)
        {
            JobSearch? search = character.JobSearch;
            if (search == null || search.Stage != JobSearchStage.Offer)
            {
                throw new InvalidOperationException($"{character} no tiene una oferta de trabajo.");
            }

            return search;
        }
    }
}
