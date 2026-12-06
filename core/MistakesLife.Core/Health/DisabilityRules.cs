using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// La pensión de invalidez (D8-3a, bocetos aprobados por Isaias el 03-12-2026), con la ley real del
    /// país (<see cref="DisabilityRulesDefinition"/>). Nace de una licencia por algo grave que termina
    /// con una secuela: tu médico te dice que corresponde pedirla. Tú decides pedirla, intentar volver
    /// a la pega o buscar otra opinión. Si la pides, te cita la comisión médica, cuentas tu caso y
    /// semanas después llega el dictamen: rechazada, invalidez parcial o total. Un rechazo se puede
    /// reclamar. Aprobada, recibes la pensión cada mes y decides qué pasa con tu pega. Cada paso queda
    /// en el diario, y de ahí salen los correos y los mensajes de tu gente.
    /// </summary>
    public static class DisabilityRules
    {
        /// <summary>Los pasos que detienen el tiempo (lo que devuelve <c>jugador.invalidez_paso</c>).</summary>
        public const string ProposalStep = "propuesta";
        public const string HearingStep = "comision";
        public const string RejectionStep = "rechazo";
        public const string JobStep = "pega";

        public const string AppliedJournal = "diario.invalidez.pedida";
        public const string HearingJournal = "diario.invalidez.comision";
        public const string ApprovedTotalJournal = "diario.invalidez.aprobada.total";
        public const string ApprovedPartialJournal = "diario.invalidez.aprobada.parcial";
        public const string RejectedJournal = "diario.invalidez.rechazada";
        public const string AppealJournal = "diario.invalidez.reclamo";
        public const string AppealLostJournal = "diario.invalidez.reclamo_perdido";
        public const string HalfTimeJournal = "diario.invalidez.media_jornada";
        public const string LeftJobJournal = "diario.invalidez.dejo_pega";

        /// <summary>El movimiento de la cartola con la pensión de invalidez, y el del examen para reclamar.</summary>
        public const string PensionMovement = "movimiento.pension_invalidez";
        public const string ExamMovement = "movimiento.examen_invalidez";

        /// <summary>Quién paga: la AFP con el seguro de invalidez, tu propio ahorro o el Estado (pensión solidaria).</summary>
        public const string InsuredPayer = "pagador.invalidez.seguro";
        public const string SavingsPayer = "pagador.invalidez.ahorro";
        public const string StatePayer = "pagador.invalidez.estado";

        /// <summary>Lo que se hizo con las tardes (ver <see cref="FreeTimeRules.Spend"/>).</summary>
        public const string OpinionKey = "invalidez.otra_opinion";
        public const string AppealKey = "invalidez.reclamo";

        /// <summary>Semanas hasta volver donde tu médico después de pedir otra opinión.</summary>
        public const int SecondOpinionWeeks = 2;

        /// <summary>D8-3b parte 2: la sala de la comisión médica (lugar del momento y su forma 3D).</summary>
        public const string BoardPlace = "lugar.comision_medica";
        public const string BoardShape = "comision_medica";

        /// <summary>Quien preside la comisión: médica o médico con años de oficio, de hogar acomodado.</summary>
        public const int BoardDoctorMinAge = 45;
        public const int BoardDoctorMaxAge = 66;
        public const int BoardDoctorHousehold = 75;

        /// <summary>Las claves de texto que estas reglas usan desde el código en un país con invalidez.</summary>
        public static readonly string[] TextKeys =
        {
            AppliedJournal, HearingJournal, ApprovedTotalJournal, ApprovedPartialJournal, RejectedJournal, AppealJournal, AppealLostJournal,
            HalfTimeJournal, LeftJobJournal, PensionMovement, ExamMovement, InsuredPayer, SavingsPayer, StatePayer,
        };

        private static DisabilityRulesDefinition? RulesOf(ContentDatabase content, Character character) =>
            character.Residence == null ? null : content.DisabilityRules(character.Residence.CountryId);

        /// <summary>El paso que espera su momento esta semana, o vacío.</summary>
        public static string Step(Character character) => character.Disability?.Step ?? string.Empty;

        /// <summary>Si un momento de la invalidez espera al jugador.</summary>
        public static bool IsDue(Character character) => Step(character).Length > 0;

        /// <summary>Si el trámite lo mantiene con licencia: pedida, evaluada, reclamada o rechazada con plazo para reclamar.</summary>
        public static bool KeepsOnLeave(Character character) =>
            character.Disability != null && (character.Disability.InProcess || character.Disability.Status == DisabilityStatus.Rejected);

        /// <summary>El grado de invalidez que tiene aprobado.</summary>
        public static DisabilityDegree DegreeOf(Character character) =>
            character.Disability?.Status == DisabilityStatus.Approved ? character.Disability.Degree : DisabilityDegree.None;

        /// <summary>
        /// Si está cubierto por el seguro de invalidez: trabaja con contrato, o a honorarios en un país
        /// donde quien da boletas cotiza (Chile, Ley 21.133). Sin contrato no hay seguro.
        /// </summary>
        public static bool Covered(ContentDatabase content, Character character)
        {
            Job? job = character.Job;
            if (job == null || character.Residence == null)
            {
                return false;
            }

            return job.Kind == JobKind.Employee
                || (job.Kind == JobKind.Freelance && (content.SickLeaveRules(character.Residence.CountryId)?.CoversFreelance ?? false));
        }

        /// <summary>
        /// Su ingreso base, en dinero de los paquetes: el promedio de sus sueldos de los últimos años
        /// (<see cref="Character.PensionSalaryBase"/>); si todavía no hay promedio, su sueldo de hoy.
        /// </summary>
        public static decimal IncomeBase(Character character) =>
            character.PensionSalaryBase > 0 ? character.PensionSalaryBase : character.Job?.BaseSalary ?? 0;

        /// <summary>
        /// La pensión al mes con ese grado, en dinero de los paquetes, y quién la paga. Cubierto: el
        /// porcentaje del ingreso base. Sin seguro: lo que dé su ahorro. Si eso es menos que la pensión
        /// solidaria de invalidez, el Estado completa hasta ese monto.
        /// </summary>
        public static decimal PensionFor(ContentDatabase content, Character character, DisabilityRulesDefinition rules, DisabilityDegree degree, out string payer)
        {
            payer = string.Empty;
            if (degree == DisabilityDegree.None)
            {
                return 0;
            }

            decimal pension;
            if (Covered(content, character))
            {
                pension = IncomeBase(character) * (decimal)(degree == DisabilityDegree.Total ? rules.TotalShare : rules.PartialShare);
                payer = InsuredPayer;
            }
            else
            {
                PensionsDefinition? pensions = content.GetCountry(character.Residence!.CountryId).Economy?.Pensions;
                pension = PensionSystem.EstimatedPension(character, pensions) * (decimal)(degree == DisabilityDegree.Total ? 1 : rules.UninsuredPartialShare);
                payer = SavingsPayer;
            }

            if (pension < rules.SolidarityPension)
            {
                pension = rules.SolidarityPension;
                payer = payer == InsuredPayer ? InsuredPayer : StatePayer;
            }

            return Math.Round(pension, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Al terminar una licencia: si su causa puede dejar secuela, a veces la deja, y su médico le
        /// dice que corresponde pedir la pensión de invalidez. No pasa si ya tiene edad de jubilar, si
        /// ya está pensionado, si ya tiene una invalidez aprobada o en trámite, o si hace menos de un año no la pidió o se la rechazaron. Devuelve la invalidez
        /// propuesta, o null.
        /// </summary>
        public static Disability? Propose(World world, ContentDatabase content, Character character, SickLeave leave)
        {
            DisabilityRulesDefinition? rules = RulesOf(content, character);
            DisabilityCauseDefinition? cause = rules?.Causes.Find(c => c.DiagnosisId == leave.CauseId);
            if (rules == null || cause == null || character.Pension.HasValue || character.AgeInYears(world.Date) >= rules.MaximumAge
                || (character.Disability != null && !character.Disability.Closed))
            {
                return null;
            }

            // Después de no pedirla o de un rechazo firme, no se vuelve a proponer hasta pasado un año.
            if (character.Disability is Disability closed && world.Date.WeeksSince(closed.Decided ?? closed.Proposed) < Time.GameDate.WeeksPerYear)
            {
                return null;
            }

            GameRandom random = world.Random.Fork($"invalidez.secuela.{character.Id}.{leave.Folio}");
            if (!random.Chance(cause.Chance))
            {
                return null;
            }

            var disability = new Disability(world.Date, cause.DiagnosisId, cause.SequelId, DisabilityStatus.Proposed) { Step = ProposalStep };
            character.Disability = disability;
            return disability;
        }

        private static Disability Require(Character character, DisabilityStatus status, string what)
        {
            Disability? disability = character.Disability;
            if (disability == null || disability.Status != status)
            {
                throw new InvalidOperationException(what);
            }

            return disability;
        }

        /// <summary>Pide la pensión de invalidez en su AFP.</summary>
        public static void Apply(World world, Character character)
        {
            Disability disability = Require(character, DisabilityStatus.Proposed, "Su médico no le ha propuesto pedir la pensión de invalidez.");
            disability.Status = DisabilityStatus.Applied;
            disability.Applied = world.Date;
            disability.Step = string.Empty;
            world.WriteJournal(character.Id, AppliedJournal);
        }

        /// <summary>No la pide: vuelve a la pega con su secuela.</summary>
        public static void Decline(Character character)
        {
            Disability disability = Require(character, DisabilityStatus.Proposed, "Su médico no le ha propuesto pedir la pensión de invalidez.");
            disability.Status = DisabilityStatus.Declined;
            disability.Step = string.Empty;
        }

        /// <summary>Pide otra opinión (una tarde, una sola vez): en unas semanas vuelve donde su médico a decidir.</summary>
        public static void AskSecondOpinion(World world, ContentDatabase content, Character character)
        {
            Disability disability = Require(character, DisabilityStatus.Proposed, "Su médico no le ha propuesto pedir la pensión de invalidez.");
            if (FreeTimeRules.Left(world, content, character) > 0)
            {
                FreeTimeRules.Spend(world, character, 1, OpinionKey);
            }

            disability.SecondOpinion = true;
            disability.ProposalDate = world.Date.AddWeeks(SecondOpinionWeeks);
            disability.Step = string.Empty;
        }

        /// <summary>
        /// La citación de la comisión médica (D8-3b parte 2): nombra a quien la preside, una médica o
        /// un médico de entre 45 y 66 años, que es la persona que se ve en la sala cuando el jugador va
        /// a contar su caso. Se conocen ahí: no queda ningún lazo.
        /// </summary>
        public static void CallBoard(World world, ContentDatabase content, Character character)
        {
            Disability? disability = character.Disability;
            if (disability == null || disability.BoardDoctorId != null || character.Residence == null)
            {
                return;
            }

            GameRandom random = world.Random.Fork($"invalidez.comision.{character.Id}.{disability.Proposed.TotalWeeks}");
            CountryDefinition country = content.GetCountry(character.Residence.CountryId);
            Sex sex = WorldFactory.RandomSex(random);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            int age = random.NextInt(BoardDoctorMinAge, BoardDoctorMaxAge + 1);
            Character doctor = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            doctor.Residence = character.Residence;
            doctor.HouseholdLevel = Math.Max(0, Math.Min(100, BoardDoctorHousehold + random.NextInt(-10, 11)));
            Diversity.AssignAtBirth(doctor, country, random);
            world.AddCharacter(doctor);
            disability.BoardDoctorId = doctor.Id;
        }

        /// <summary>Lo que cuenta delante de la comisión médica (<see cref="Disability.Statements"/>).</summary>
        public static void Testify(World world, Character character, string statement)
        {
            if (Array.IndexOf(Disability.Statements, statement) < 0)
            {
                throw new ArgumentException($"'{statement}' no es una forma de contar su caso ({string.Join(", ", Disability.Statements)}).", nameof(statement));
            }

            Disability disability = Require(character, DisabilityStatus.Applied, "No tiene una citación de la comisión médica.");
            disability.Status = DisabilityStatus.Evaluated;
            disability.Statement = statement;
            disability.Hearing = world.Date;
            disability.Step = string.Empty;
            world.WriteJournal(character.Id, HearingJournal);
        }

        /// <summary>
        /// El dictamen: la aprueban según lo que contó; de las aprobadas, una parte es total y el
        /// resto parcial. La pérdida de capacidad de trabajo queda dentro del tramo de su grado.
        /// </summary>
        public static void Decide(World world, ContentDatabase content, Character character, DisabilityRulesDefinition rules)
        {
            Disability disability = Require(character, DisabilityStatus.Evaluated, "No está esperando un dictamen.");
            GameRandom random = world.Random.Fork($"invalidez.dictamen.{character.Id}.{disability.Proposed.TotalWeeks}");
            double approval = disability.Statement == Disability.Downplayed ? rules.ApprovalDownplayed
                : disability.Statement == Disability.Exaggerated ? rules.ApprovalExaggerated : rules.Approval;
            disability.Folio = random.NextInt(1000, 100000);
            if (random.Chance(approval))
            {
                Approve(world, content, character, rules, random);
                return;
            }

            int partial = (int)Math.Ceiling(rules.PartialFrom * 100);
            disability.Status = DisabilityStatus.Rejected;
            disability.Degree = DisabilityDegree.None;
            disability.LossPercent = random.NextInt(Math.Min(20, partial - 1), partial);
            disability.Decided = world.Date;
            disability.Step = RejectionStep;
            world.WriteJournal(character.Id, RejectedJournal);
        }

        private static void Approve(World world, ContentDatabase content, Character character, DisabilityRulesDefinition rules, GameRandom random)
        {
            Disability disability = character.Disability!;
            int partial = (int)Math.Ceiling(rules.PartialFrom * 100);
            int total = (int)Math.Ceiling(rules.TotalFrom * 100);
            bool isTotal = random.Chance(rules.TotalAmongApproved);
            disability.Status = DisabilityStatus.Approved;
            disability.Degree = isTotal ? DisabilityDegree.Total : DisabilityDegree.Partial;
            disability.LossPercent = isTotal ? random.NextInt(total, 91) : random.NextInt(partial, total);
            disability.Decided = world.Date;
            disability.Pension = PensionFor(content, character, rules, disability.Degree, out string payer);
            disability.Payer = payer;
            disability.JobSettled = character.Job == null;
            disability.Step = character.Job == null ? string.Empty : JobStep;
            world.WriteJournal(character.Id, isTotal ? ApprovedTotalJournal : ApprovedPartialJournal);
        }

        /// <summary>
        /// Reclama el rechazo a la comisión médica central: una tarde, o dos y el precio de un examen
        /// nuevo, que da más probabilidad (las tardes que le queden, si tiene menos).
        /// </summary>
        public static void Appeal(World world, ContentDatabase content, Character character, bool withExam)
        {
            Disability disability = Require(character, DisabilityStatus.Rejected, "No tiene un dictamen rechazado que reclamar.");
            DisabilityRulesDefinition rules = RulesOf(content, character) ?? throw new InvalidOperationException("Su país no tiene pensión de invalidez.");
            int afternoons = Math.Min(withExam ? 2 : 1, FreeTimeRules.Left(world, content, character));
            if (afternoons > 0)
            {
                FreeTimeRules.Spend(world, character, afternoons, AppealKey);
            }

            CountryEconomy? economy = world.EconomyOf(character.Residence!.CountryId);
            if (withExam && rules.ExamPrice > 0 && economy != null)
            {
                character.Move(world.Date, ExamMovement, -PayrollCalculator.ToToday(rules.ExamPrice, economy.PriceIndex));
            }

            disability.Status = DisabilityStatus.Appealed;
            disability.AppealDate = world.Date;
            disability.AppealWithExam = withExam;
            disability.Step = string.Empty;
            world.WriteJournal(character.Id, AppealJournal);
        }

        /// <summary>No reclama: el rechazo queda firme.</summary>
        public static void AcceptRejection(Character character)
        {
            Disability disability = Require(character, DisabilityStatus.Rejected, "No tiene un dictamen rechazado.");
            disability.Status = DisabilityStatus.FinalRejected;
            disability.Step = string.Empty;
        }

        /// <summary>La respuesta del reclamo.</summary>
        public static void DecideAppeal(World world, ContentDatabase content, Character character, DisabilityRulesDefinition rules)
        {
            Disability disability = Require(character, DisabilityStatus.Appealed, "No está esperando la respuesta de un reclamo.");
            GameRandom random = world.Random.Fork($"invalidez.reclamo.{character.Id}.{disability.Proposed.TotalWeeks}");
            if (random.Chance(disability.AppealWithExam ? rules.AppealWinWithExam : rules.AppealWin))
            {
                Approve(world, content, character, rules, random);
                return;
            }

            disability.Status = DisabilityStatus.FinalRejected;
            disability.Decided = world.Date;
            world.WriteJournal(character.Id, AppealLostJournal);
        }

        private static Disability RequireJobStep(Character character)
        {
            Disability disability = Require(character, DisabilityStatus.Approved, "No tiene una invalidez aprobada.");
            if (disability.JobSettled)
            {
                throw new InvalidOperationException("Ya resolvió qué pasa con su pega.");
            }

            disability.JobSettled = true;
            disability.Step = string.Empty;
            return disability;
        }

        /// <summary>Sigue en su pega con media jornada: la mitad del sueldo, más su pensión.</summary>
        public static void GoHalfTime(World world, Character character)
        {
            RequireJobStep(character);
            Job? job = character.Job;
            if (job != null && !job.HalfTime)
            {
                job.HalfTime = true;
                job.BaseSalary = Math.Round(job.BaseSalary / 2, 2, MidpointRounding.AwayFromZero);
                world.WriteJournal(character.Id, HalfTimeJournal);
            }
        }

        /// <summary>Deja la pega y vive de su pensión.</summary>
        public static void LeaveJob(World world, Character character)
        {
            RequireJobStep(character);
            if (character.Job != null)
            {
                character.Job = null;
                character.ClearFlag(JobSearchRules.WorkingFlag);
                world.WriteJournal(character.Id, LeftJobJournal);
            }
        }

        /// <summary>Sigue en su pega igual que antes.</summary>
        public static void KeepJob(Character character) => RequireJobStep(character);
    }
}
