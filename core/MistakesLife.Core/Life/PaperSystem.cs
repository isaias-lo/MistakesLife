using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Health;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Fase de consecuencias: guarda en la carpeta del jugador los papeles que su vida produjo
    /// esta semana (D15-5c, ver <see cref="PaperRules"/>). Compara su vida con lo que la carpeta
    /// ya anotó (<see cref="PaperTrail"/>): así ningún sistema tiene que acordarse de la carpeta.
    /// La primera vez (una partida nueva o un guardado de antes de la carpeta) anota lo que ya
    /// tiene: su contrato vigente, sus títulos, su arriendo, su casa y sus licencias.
    /// </summary>
    public sealed class PaperSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.carpeta";

        private readonly ContentDatabase _content;

        public PaperSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Consequences;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (player.IsAlive)
            {
                Update(world, _content, player);
            }
        }

        /// <summary>Anota en la carpeta los papeles nuevos de <paramref name="character"/>.</summary>
        public static void Update(World world, ContentDatabase content, Character character)
        {
            GameDate today = world.Date;
            bool first = character.PaperTrail == null;
            PaperTrail trail = character.PaperTrail ??= new PaperTrail();

            // El contrato con una empresa y, al irse, su finiquito.
            Job? job = character.Job;
            bool employee = job != null && job.Kind == JobKind.Employee;
            if (trail.ContractOpen && (!employee || job!.CompanyId != trail.ContractCompany))
            {
                character.Papers.Add(new Paper(PaperRules.Severance, today.TotalWeeks, null, CompanyName(world, trail.ContractCompany), 0));
                trail.ContractOpen = false;
                trail.ContractCompany = null;
            }

            if (employee && !trail.ContractOpen)
            {
                int signed = first ? today.TotalWeeks - (int)Math.Round(job!.MonthsInJob * GameDate.WeeksPerYear / 12.0) : today.TotalWeeks;
                character.Papers.Add(new Paper(PaperRules.Contract, Math.Max(character.BirthDate.TotalWeeks, signed), job!.Position?.PositionId,
                    CompanyName(world, job.CompanyId), 0));
                trail.ContractOpen = true;
                trail.ContractCompany = job.CompanyId;
            }

            // Cada título nuevo. Los de antes de la carpeta no saben su fecha.
            for (int i = trail.Degrees; i < character.Degrees.Count; i++)
            {
                string? institution = character.Studies?.Institution;
                character.Papers.Add(new Paper(PaperRules.Degree, first ? (int?)null : today.TotalWeeks, character.Degrees[i],
                    institution == null || first ? null : "ui.ficha.institucion." + institution, 0));
            }

            trail.Degrees = character.Degrees.Count;

            // Terminar una etapa del colegio con curso (la básica, la media): su licencia.
            if (!first && trail.SchoolStage != null && character.EducationStageId != trail.SchoolStage && character.Residence != null
                && content.GetCountry(character.Residence.CountryId).EducationStages.Any(s => s.Id == trail.SchoolStage && s.HasClass))
            {
                character.Papers.Add(new Paper(PaperRules.School, today.TotalWeeks, trail.SchoolStage, null, 0));
            }

            trail.SchoolStage = character.EducationStageId;

            // El contrato de arriendo.
            string? lease = character.Lease == null ? null : character.Lease.CommuneId + "|" + character.Lease.TypeId;
            if (lease != null && lease != trail.Lease)
            {
                character.Papers.Add(new Paper(PaperRules.Lease, first ? (int?)null : today.TotalWeeks, character.Lease!.TypeId, character.Lease.CommuneId, 0));
            }

            trail.Lease = lease;

            // La escritura de la casa propia, con la fecha de las llaves.
            if (character.Home != null && !trail.Home)
            {
                character.Papers.Add(new Paper(PaperRules.Deed, character.Home.KeysDate.TotalWeeks, character.Home.TypeId, character.Home.CommuneId, 0));
            }

            trail.Home = character.Home != null;

            // Cada licencia médica, por su folio.
            foreach (SickLeave leave in character.SickLeaves)
            {
                if (!character.Papers.Any(p => p.Kind == PaperRules.SickLeave && p.Number == leave.Folio))
                {
                    character.Papers.Add(new Paper(PaperRules.SickLeave, leave.Start.TotalWeeks, leave.CauseId, null, leave.Folio));
                }
            }

            // El dictamen de la pensión de invalidez.
            Disability? disability = character.Disability;
            string? ruling = disability != null && (disability.Status == DisabilityStatus.Approved || disability.Status == DisabilityStatus.Rejected
                || disability.Status == DisabilityStatus.FinalRejected) ? disability.Status.ToString() : null;
            if (ruling != null && ruling != trail.Disability)
            {
                character.Papers.Add(new Paper(PaperRules.Disability, today.TotalWeeks, ruling, disability!.CauseId, 0));
            }

            trail.Disability = ruling ?? trail.Disability;

            // La credencial de cada junta de accionistas a la que fuiste en persona (Mercado 4b, idea 14).
            foreach (StockMeeting meeting in StockMeetingRules.Of(world, character).Where(m => m.InPerson && m.Held && m.Units > 0).Reverse())
            {
                if (!character.Papers.Any(p => p.Kind == PaperRules.Meeting && p.Week == meeting.Date.TotalWeeks && p.Subject == meeting.InstrumentId))
                {
                    character.Papers.Add(new Paper(PaperRules.Meeting, meeting.Date.TotalWeeks, meeting.InstrumentId, null, meeting.Units));
                }
            }

            // La ficha "Lo que heredaste" de cada herencia que te tocó (herencia F2c-2).
            for (int i = 0; i < character.Inheritances.Count; i++)
            {
                if (!character.Papers.Any(p => p.Kind == PaperRules.Inheritance && p.Number == i))
                {
                    character.Papers.Add(new Paper(PaperRules.Inheritance, character.Inheritances[i].Date.TotalWeeks, null, null, i));
                }
            }
        }

        private static string? CompanyName(World world, int? companyId) => world.CompanyById(companyId)?.NameId;
    }
}
