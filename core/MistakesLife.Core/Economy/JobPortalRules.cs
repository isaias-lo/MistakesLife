using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El portal de empleo del celular (D15-3d: Vacante en Chile, Laburo en Argentina).
    /// Cada semana trae avisos de las carreras y oficios del juego y de las empresas del
    /// país; cada aviso dice lo que pide y si lo cumples. Puedes postular aunque no
    /// cumplas: sin la experiencia te llaman menos, y sin el título o los requisitos del
    /// área no te llaman (la empresa o la ley los exigen). La probabilidad de que te
    /// llamen es la de la forma de buscar "portales" del país repartida entre sus
    /// postulaciones de una semana: postular a mano no da más llamados que buscar a ciegas.
    /// </summary>
    public static class JobPortalRules
    {
        /// <summary>Se anota cuando una empresa del portal avisa que quedaste fuera (llega como correo).</summary>
        public const string RejectionJournal = "diario.vacante.descartada";

        /// <summary>
        /// Se anota cuando el jugador cierra la franja "Mejor en la app" de la página web del portal
        /// (idea 1 del boceto de la versión web, 14-12-2026): sale una sola vez.
        /// </summary>
        public const string WebBannerClosedFlag = "portal_web.franja_cerrada";

        /// <summary>Cuántas postulaciones guarda la búsqueda (las más viejas ya contestadas se borran).</summary>
        public const int MaxApplications = 40;

        /// <summary>El portal del país donde vive, o null.</summary>
        public static JobPortalDefinition? Definition(ContentDatabase content, Character character) =>
            JobSearchRules.Definition(content, character)?.Portal;

        /// <summary>
        /// Los avisos de esta semana en ese país: siempre los mismos para la misma partida y
        /// semana. Vacío si el país no tiene portal.
        /// </summary>
        public static IReadOnlyList<JobPosting> Postings(World world, ContentDatabase content, string countryId)
        {
            CountryDefinition country = content.GetCountry(countryId);
            JobSearchDefinition? rules = country.Economy?.JobSearch;
            JobPortalDefinition? portal = rules?.Portal;
            SalaryDefinition? salaries = country.Economy?.Salaries;
            if (rules == null || portal == null || salaries == null)
            {
                return Array.Empty<JobPosting>();
            }

            List<CareerAreaDefinition> areas = content.Careers
                .Where(c => c.CompanyNames.Count > 0)
                .OrderBy(c => c.Id, StringComparer.Ordinal)
                .SelectMany(c => c.Areas)
                .ToList();
            int week = world.Date.TotalWeeks;
            GameRandom random = world.Random.Fork("vacante.avisos." + countryId + "." + week);
            var postings = new List<JobPosting>();
            for (int i = 0; i < portal.PostingsPerWeek; i++)
            {
                string id = "aviso." + week + "." + i;
                bool general = areas.Count == 0 || (rules.Companies.Count > 0 && random.Chance(portal.GeneralShare));
                if (general)
                {
                    if (rules.Companies.Count == 0)
                    {
                        break;
                    }

                    postings.Add(new JobPosting(id, random.Pick(rules.Companies), JobSearch.AnyJob, null, 0, salaries.Minimum));
                    continue;
                }

                CareerAreaDefinition area = random.Pick(areas);
                CareerDefinition career = content.GetCareer(area.CareerId);
                CareerPositionDefinition position = area.EntryPosition;
                int months = 0;
                for (int depth = PickDepth(random, portal); depth > 0 && position.NextPositions.Count > 0; depth--)
                {
                    position = position.NextPositions[0];
                    months += position.MinMonths;
                }

                decimal salary = CareerLadder.Salary(SalaryBasis(salaries, career, countryId), area, position);
                postings.Add(new JobPosting(id, random.Pick(StockMarketRules.EmployerNames(content, countryId, career)), area.Id, position.Id, months, salary));
            }

            return postings;
        }

        /// <summary>Lo que cumple y lo que no de ese aviso.</summary>
        public static JobPostingFit Fit(World world, ContentDatabase content, Character character, JobPosting posting)
        {
            JobPortalDefinition? portal = Definition(content, character);
            bool tooYoung = character.AgeInYears(world.Date) < (portal?.MinAge ?? 18);
            if (!content.TryGetCareerArea(posting.Target, out CareerAreaDefinition? area))
            {
                return new JobPostingFit(tooYoung, false, false, false);
            }

            CareerDefinition career = content.GetCareer(area!.CareerId);
            bool missingDegree = !career.IsOccupation && !character.Degrees.Any(d => content.GetCareerLevel(d).CareerId == career.Id);
            var scope = new EventScope(world, content, character, null, readOnly: true);
            bool missingRequirements = area.CompiledRequirements != null && !area.CompiledRequirements.IsTrue(scope);
            int needed = posting.PositionId == null ? 0 : content.GetCareerPosition(posting.PositionId).Depth;
            bool missingExperience = CareerLadder.StartingPosition(content, character, area).Depth < needed;
            return new JobPostingFit(tooYoung, missingDegree, missingRequirements, missingExperience);
        }

        /// <summary>
        /// Cuántas veces más puede postular esta semana: las postulaciones por semana de la
        /// forma "portales" del país, menos las que ya mandó.
        /// </summary>
        public static int ApplicationsLeft(World world, ContentDatabase content, Character character)
        {
            JobPortalDefinition? portal = Definition(content, character);
            JobSearchMethodDefinition? method = portal == null ? null : JobSearchRules.Definition(content, character)?.Method(portal.MethodId);
            if (method == null)
            {
                return 0;
            }

            int week = world.Date.TotalWeeks;
            int sent = character.JobSearch?.PortalApplications.Count(a => a.AppliedWeek == week) ?? 0;
            return Math.Max(0, method.ApplicationsPerWeek - sent);
        }

        /// <summary>Si ya postuló a ese aviso.</summary>
        public static bool Applied(Character character, string postingId) =>
            character.JobSearch?.PortalApplications.Any(a => a.PostingId == postingId) ?? false;

        /// <summary>
        /// Postula a ese aviso de esta semana. Tiene que estar buscando trabajo (la marca
        /// "buscando_trabajo"); si todavía no eligió cómo buscar, busca por portales. La
        /// respuesta se decide ahora y llega después; si lo llaman al minuto, la entrevista
        /// queda pendiente enseguida.
        /// </summary>
        public static JobApplication Apply(World world, ContentDatabase content, Character character, string postingId)
        {
            JobPortalDefinition portal = Definition(content, character)
                ?? throw new InvalidOperationException($"{character} vive en un país sin portal de empleo.");
            JobSearchDefinition rules = JobSearchRules.Definition(content, character)!;
            JobSearchMethodDefinition method = rules.Method(portal.MethodId)
                ?? throw new InvalidOperationException($"El portal usa la forma '{portal.MethodId}', que el país no tiene.");
            if (!character.HasFlag(JobSearchRules.SearchingFlag))
            {
                throw new InvalidOperationException($"{character} no está buscando trabajo.");
            }

            JobPosting posting = Postings(world, content, character.Residence!.CountryId).FirstOrDefault(p => p.Id == postingId)
                ?? throw new InvalidOperationException($"El aviso '{postingId}' no está en el portal esta semana.");
            if (Applied(character, postingId))
            {
                throw new InvalidOperationException($"{character} ya postuló al aviso '{postingId}'.");
            }

            if (ApplicationsLeft(world, content, character) <= 0)
            {
                throw new InvalidOperationException($"{character} ya mandó todas las postulaciones de esta semana.");
            }

            JobSearch search = character.JobSearch ??= new JobSearch(JobSearch.AnyJob);
            search.MethodId ??= portal.MethodId;
            search.Applications++;

            int week = world.Date.TotalWeeks;
            GameRandom random = world.Random.Fork("vacante.postula." + character.Id + "." + postingId);
            JobApplication application;
            if (random.Chance(CallChance(world, content, character, posting, method)))
            {
                int answer = random.Chance(portal.ImmediateCall) ? week : week + 1 + random.NextInt(Math.Max(1, portal.CallWeeks));
                application = new JobApplication(posting.Id, posting.CompanyNameId, posting.Target, posting.PositionId, posting.Salary, week, answer, JobApplicationOutcome.Call);
            }
            else if (random.Chance(portal.NotifiedRejection))
            {
                int answer = week + 1 + random.NextInt(Math.Max(1, portal.RejectionWeeks));
                application = new JobApplication(posting.Id, posting.CompanyNameId, posting.Target, posting.PositionId, posting.Salary, week, answer, JobApplicationOutcome.Rejected);
            }
            else
            {
                application = new JobApplication(posting.Id, posting.CompanyNameId, posting.Target, posting.PositionId, posting.Salary, week, week + portal.SilenceWeeks, JobApplicationOutcome.Silence);
            }

            search.PortalApplications.Add(application);
            Trim(search);
            DeliverAnswers(world, content, character);
            return application;
        }

        /// <summary>
        /// Probabilidad de que lo llamen por esa postulación: la semanal de la forma "portales"
        /// (con su experiencia, título, edad y la economía del país) repartida entre las
        /// postulaciones de una semana; menos si le falta experiencia (y si su Instante tiene fotos
        /// públicas que pesan: ver <see cref="JobSearchRules.InterviewChance"/>); cero sin la edad, el título o los requisitos del área.
        /// </summary>
        public static double CallChance(World world, ContentDatabase content, Character character, JobPosting posting, JobSearchMethodDefinition method)
        {
            JobPostingFit fit = Fit(world, content, character, posting);
            if (fit.Blocked)
            {
                return 0;
            }

            var sample = new JobSearch(posting.Target) { MethodId = method.Id, Weeks = character.JobSearch?.Weeks ?? 0 };
            double weekly = JobSearchRules.InterviewChance(world, content, character, sample);
            double chance = 1 - Math.Pow(1 - weekly, 1.0 / Math.Max(1, method.ApplicationsPerWeek));
            if (fit.MissingExperience)
            {
                chance *= Definition(content, character)?.MissingExperienceFactor ?? 1;
            }

            return Math.Max(0, Math.Min(1, chance));
        }

        /// <summary>
        /// Las respuestas que llegaron esta semana: un llamado deja la entrevista pendiente
        /// (si ya tiene una entrevista u oferta, espera a la semana siguiente); con celular, el
        /// llamado es una llamada de verdad (D15-3e, <see cref="JobCallRules.Ring"/>) y, sin
        /// celular, llega el correo del llamado. Un descarte se anota y llega como correo; el
        /// silencio solo cambia el estado a "sin respuesta".
        /// </summary>
        public static void DeliverAnswers(World world, ContentDatabase content, Character character)
        {
            JobSearch? search = character.JobSearch;
            if (search == null)
            {
                return;
            }

            int week = world.Date.TotalWeeks;
            foreach (JobApplication application in search.PortalApplications.Where(a => !a.Answered && a.AnswerWeek <= week).ToList())
            {
                switch (application.Outcome)
                {
                    case JobApplicationOutcome.Call:
                        if (search.Stage != JobSearchStage.Searching)
                        {
                            application.AnswerWeek = week + 1;
                            continue;
                        }

                        search.Stage = JobSearchStage.Interview;
                        search.Interviews++;
                        search.Target = application.Target;
                        search.CompanyNameId = application.CompanyNameId;
                        search.LastCompanyNameId = application.CompanyNameId;
                        search.PositionId = application.PositionId;
                        search.PostingSalary = application.Salary;
                        if (!JobCallRules.Ring(world, content, character, application))
                        {
                            world.WriteJournal(character.Id, JobSearchRules.InterviewJournal);
                        }

                        break;
                    case JobApplicationOutcome.Rejected:
                        search.Rejections++;
                        world.WriteJournal(character.Id, RejectionJournal);
                        break;
                }

                application.Answered = true;
            }
        }

        /// <summary>Si postuló por el portal: entonces el portal reemplaza las postulaciones a ciegas de la forma "portales".</summary>
        public static bool UsesPortal(ContentDatabase content, Character character)
        {
            JobPortalDefinition? portal = Definition(content, character);
            JobSearch? search = character.JobSearch;
            return portal != null && search != null && search.MethodId == portal.MethodId && search.PortalApplications.Count > 0;
        }

        /// <summary>
        /// La base del sueldo de un aviso de esa carrera: en un oficio, su sueldo base (veces el
        /// mínimo); en una carrera, lo típico del país por el mejor título de esa carrera.
        /// </summary>
        private static double SalaryBasis(SalaryDefinition salaries, CareerDefinition career, string countryId)
        {
            if (career.Occupation != null)
            {
                return Math.Round((double)salaries.Minimum * career.Occupation.BaseSalaryIn(countryId));
            }

            double relative = career.Levels.Count == 0 ? salaries.NoDegreeRelative : career.Levels.Max(l => l.SalaryRelative);
            return Math.Max((double)salaries.Minimum, Math.Round((double)salaries.Typical * relative));
        }

        private static int PickDepth(GameRandom random, JobPortalDefinition portal)
        {
            if (portal.PositionShares.Count == 0)
            {
                return 0;
            }

            double roll = random.NextDouble() * portal.PositionShares.Sum();
            for (int depth = 0; depth < portal.PositionShares.Count; depth++)
            {
                roll -= portal.PositionShares[depth];
                if (roll < 0)
                {
                    return depth;
                }
            }

            return portal.PositionShares.Count - 1;
        }

        private static void Trim(JobSearch search)
        {
            while (search.PortalApplications.Count > MaxApplications)
            {
                JobApplication? oldest = search.PortalApplications.FirstOrDefault(a => a.Answered);
                if (oldest == null)
                {
                    return;
                }

                search.PortalApplications.Remove(oldest);
            }
        }
    }
}
