using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Las licencias médicas (D8-2a, bocetos aprobados por Isaias el 30-11-2026), con la ley real del
    /// país (<see cref="SickLeaveRulesDefinition"/>). La licencia nace de algo que te pasó y de ir al
    /// médico (el efecto <c>jugador.dar_licencia</c> de un momento). La recibe tu empleador, la revisa
    /// Fonasa (la COMPIN) o tu isapre, que a veces la rechazan; puedes reclamar a la COMPIN. Mientras
    /// dura no vas a la pega, tu empleador no te paga esos días y el subsidio llega aparte. Cada paso
    /// queda en el diario, y de ahí salen el correo y los mensajes de tu gente.
    /// </summary>
    public static class SickLeaveRules
    {
        /// <summary>El movimiento de la cartola con el subsidio por incapacidad laboral.</summary>
        public const string SubsidyMovement = "movimiento.subsidio_licencia";

        /// <summary>Lo que se hizo con las tardes al reclamar (ver <see cref="FreeTimeRules.Spend"/>).</summary>
        public const string AppealKey = "licencia.reclamo";

        /// <summary>Días de un mes, para pagar el sueldo por días trabajados (como una liquidación chilena).</summary>
        public const int DaysPerMonth = 30;

        /// <summary>El lugar de los momentos de la pega: no pasan mientras estás con licencia.</summary>
        public const string WorkPlace = "lugar.trabajo";

        public const string StartedJournal = "diario.licencia.inicio";
        public const string NoCoverageJournal = "diario.licencia.sin_subsidio";
        public const string ApprovedPublicJournal = "diario.licencia.autorizada.compin";
        public const string ApprovedPrivateJournal = "diario.licencia.autorizada.isapre";
        public const string RejectedPublicJournal = "diario.licencia.rechazada.compin";
        public const string RejectedPrivateJournal = "diario.licencia.rechazada.isapre";
        public const string AppealJournal = "diario.licencia.reclamo";
        public const string AppealWonJournal = "diario.licencia.reclamo_ganado";
        public const string AppealLostJournal = "diario.licencia.reclamo_perdido";
        public const string BackJournal = "diario.licencia.vuelta";
        public const string WorkAccidentJournal = "diario.licencia.mutual";

        /// <summary>Le llevaste el certificado a tu empleador y te sigue pagando el sueldo (Argentina, D8-2d).</summary>
        public const string EmployerJournal = "diario.licencia.empleador";

        /// <summary>Un accidente del trabajo o in itinere: la ART se hace cargo (Argentina, Ley 24.557).</summary>
        public const string EmployerWorkJournal = "diario.licencia.art";

        /// <summary>Quién paga cuando paga el empleador, y cuando es un accidente del trabajo (la ART).</summary>
        public const string EmployerPayer = "pagador.empleador";
        public const string InsurerPayer = "pagador.art";

        /// <summary>Las claves de texto que estas reglas usan desde el código en todo país con licencias.</summary>
        public static readonly string[] TextKeys = { NoCoverageJournal, BackJournal, MailDefinition.SickLeaveAttachment };

        /// <summary>Las que usan cuando la licencia se revisa y se paga como subsidio (Chile).</summary>
        public static readonly string[] ReviewTextKeys =
        {
            StartedJournal, ApprovedPublicJournal, ApprovedPrivateJournal, RejectedPublicJournal, RejectedPrivateJournal,
            AppealJournal, AppealWonJournal, AppealLostJournal, WorkAccidentJournal, SubsidyMovement, PublicPayer, PrivatePayer, WorkPayer,
        };

        /// <summary>Las que usan cuando la paga el empleador (Argentina), con el detalle del expediente.</summary>
        public static readonly string[] EmployerTextKeys =
        {
            EmployerJournal, EmployerWorkJournal, EmployerPayer, InsurerPayer,
            "ui.licencia.dias.empleador", "ui.licencia.dias.art", "ui.licencia.subsidio.empleador", "ui.licencia.subsidio.art",
            "ui.licencia.cuanto.detalle.empleador", "ui.licencia.protegida.detalle.empleador",
        };

        /// <summary>Quién paga el subsidio con la previsión pública (el detalle del movimiento de la cartola).</summary>
        public const string PublicPayer = "pagador.compin";

        /// <summary>Quien paga la licencia de un accidente del trabajo o de trayecto: la mutual de la empresa (Ley 16.744).</summary>
        public const string WorkPayer = "pagador.mutual";

        /// <summary>Quién paga el subsidio con un plan privado.</summary>
        public const string PrivatePayer = "pagador.isapre";

        /// <summary>Quién paga esa licencia: la mutual, la isapre o Fonasa (COMPIN).</summary>
        public static string PayerOf(SickLeave leave) =>
            leave.WorkRelated ? WorkPayer : leave.PrivatePlan ? PrivatePayer : PublicPayer;

        /// <summary>Quién paga esa licencia con las reglas del país: si paga el empleador, él o la ART.</summary>
        public static string PayerOf(SickLeave leave, SickLeaveRulesDefinition rules) =>
            !rules.EmployerPays ? PayerOf(leave) : leave.WorkRelated ? InsurerPayer : EmployerPayer;

        /// <summary>
        /// Cuántos meses de licencia te sigue pagando el empleador (Argentina, LCT art. 208): 3 con menos
        /// de 5 años en la pega y 6 desde los 5, el doble con cargas de familia (pareja o hijos menores).
        /// </summary>
        public static int PaidMonths(World world, Character character, SickLeaveRulesDefinition rules)
        {
            int years = (character.Job?.MonthsInJob ?? 0) / 12;
            int months = rules.SeniorityYears > 0 && years >= rules.SeniorityYears ? rules.PaidMonthsSenior : rules.PaidMonths;
            bool family = character.SpouseId != null || CustodyRules.MinorChildren(world, character).Count > 0;
            return family ? months * Math.Max(1, rules.FamilyFactor) : months;
        }

        /// <summary>Su última licencia, o null.</summary>
        public static SickLeave? Last(Character character) =>
            character.SickLeaves.Count == 0 ? null : character.SickLeaves[character.SickLeaves.Count - 1];

        /// <summary>La licencia que cubre esa semana, o null.</summary>
        public static SickLeave? Active(Character character, GameDate date)
        {
            SickLeave? last = Last(character);
            return last != null && last.Covers(date) ? last : null;
        }

        /// <summary>Si esa semana está con licencia.</summary>
        public static bool OnLeave(Character character, GameDate date) => Active(character, date) != null;

        /// <summary>
        /// El médico le da una licencia de <paramref name="days"/> días por <paramref name="causeId"/>.
        /// Sin trabajo no hay licencia (descansa, nada más); en un país sin reglas de licencias tampoco.
        /// Con un trabajo informal o sin los meses cotizados, la licencia no tiene subsidio. Si ya está
        /// con licencia, no se da otra. Devuelve la licencia nueva, o null si no hubo.
        /// </summary>
        public static SickLeave? Give(World world, ContentDatabase content, Character character, string causeId, int days, bool workRelated = false)
        {
            if (days <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(days), "Una licencia tiene al menos un día.");
            }

            if (content.Diagnosis(causeId) == null)
            {
                throw new ArgumentException($"La causa '{causeId}' no es un diagnóstico de salud/.", nameof(causeId));
            }

            Job? job = character.Job;
            SickLeaveRulesDefinition? rules = character.Residence == null ? null : content.SickLeaveRules(character.Residence.CountryId);
            if (job == null || rules == null || OnLeave(character, world.Date))
            {
                return null;
            }

            // El seguro de accidentes del trabajo (Ley 16.744) cubre desde el primer día de contrato;
            // la licencia común pide meses cotizados.
            // En Argentina no pide meses: la paga tu empleador desde que entras, pero no al monotributo.
            bool covered = job.Kind != JobKind.Informal && (job.Kind != JobKind.Freelance || rules.CoversFreelance)
                && (workRelated || rules.EmployerPays || job.MonthsInJob >= rules.MonthsContributed);
            GameRandom random = world.Random.Fork($"licencia.folio.{character.Id}.{world.Date.TotalWeeks}");
            bool byEmployer = covered && rules.EmployerPays;
            bool byMutual = covered && workRelated && !byEmployer;
            var leave = new SickLeave(world.Date, days, causeId, random.NextInt(10_000_000, 100_000_000), character.HealthPlanId != null,
                covered ? DailyPay(world, content, character, job) : 0,
                byMutual ? SickLeaveStatus.Approved : covered ? SickLeaveStatus.Pending : SickLeaveStatus.NoCoverage, workRelated);
            if (byMutual || byEmployer)
            {
                // La mutual la da y la paga ella misma, o la recibe tu empleador con el certificado: queda autorizada al tiro.
                leave.Status = SickLeaveStatus.Approved;
                leave.DecidedDate = world.Date;
            }

            character.SickLeaves.Add(leave);
            world.WriteJournal(character.Id, byEmployer ? (workRelated ? EmployerWorkJournal : EmployerJournal)
                : byMutual ? WorkAccidentJournal : covered ? StartedJournal : NoCoverageJournal);
            return leave;
        }

        /// <summary>
        /// Lo que paga el subsidio por día: su sueldo de hoy sin sus cotizaciones (lo imponible de su
        /// liquidación), dividido en 30. El subsidio no paga impuesto.
        /// </summary>
        public static decimal DailyPay(World world, ContentDatabase content, Character character, Job job)
        {
            EconomyDefinition? economy = content.GetCountry(character.Residence!.CountryId).Economy;
            CountryEconomy? state = world.EconomyOf(character.Residence.CountryId);
            if (economy == null || state == null)
            {
                return 0;
            }

            HealthCareDefinition? health = economy.HealthCare;
            HealthPlanDefinition? plan = health == null ? null : HealthCareRules.PlanOf(health, character);
            decimal planPrice = plan == null ? 0 : PayrollCalculator.ToToday(HealthCareRules.PlanPrice(health!, plan, character.AgeInYears(world.Date)), state.PriceIndex);
            Payslip payslip = PayrollCalculator.Compute(world.Date, job.Kind, job.Salary, economy.Payroll, state.PriceIndex,
                health?.DeductionId, health?.ExtraDeductionId, planPrice);
            return Math.Round(Math.Max(0, payslip.Taxable) / DaysPerMonth, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Los días que ya corresponde pagar hasta <paramref name="date"/>: los que pasaron, menos los
        /// primeros días de una licencia corta (en Chile, los 3 primeros si dura 10 días o menos).
        /// </summary>
        public static int PayableDays(SickLeave leave, SickLeaveRulesDefinition rules, GameDate date)
        {
            int elapsed = date >= leave.End ? leave.Days : Math.Min(leave.Days, Math.Max(0, date.WeeksSince(leave.Start)) * 7);
            // Por accidente del trabajo el subsidio se paga desde el primer día, aunque la licencia sea corta.
            int unpaid = !leave.WorkRelated && leave.Days <= rules.UnpaidUpToDays ? Math.Min(rules.UnpaidDays, elapsed) : 0;
            return elapsed - unpaid;
        }

        /// <summary>Paga los días del subsidio que se deben (si está autorizada). Devuelve lo que pagó.</summary>
        public static decimal Pay(Character character, SickLeave leave, SickLeaveRulesDefinition rules, GameDate date)
        {
            // Si paga el empleador, no hay subsidio aparte: el sueldo sigue llegando con la liquidación.
            if (leave.Status != SickLeaveStatus.Approved || rules.EmployerPays)
            {
                return 0;
            }

            int owed = PayableDays(leave, rules, date) - leave.PaidDays;
            if (owed <= 0)
            {
                return 0;
            }

            decimal amount = owed * leave.DailyPay;
            leave.PaidDays += owed;
            if (amount > 0)
            {
                character.Move(date, SubsidyMovement, amount, PayerOf(leave));
            }

            return amount;
        }

        /// <summary>
        /// Los días del mes que terminó en que estuvo con licencia (la semana de hoy es la primera del
        /// mes nuevo). Si estuvo todo el mes con licencia, son los 30.
        /// </summary>
        public static int DaysOffLastMonth(Character character, GameDate date)
        {
            SickLeave? last = Last(character);
            if (last == null || date.TotalWeeks == 0)
            {
                return 0;
            }

            int month = date.AddWeeks(-1).Month;
            int weeks = 0;
            int covered = 0;
            for (GameDate week = date.AddWeeks(-1); week.TotalWeeks >= 0 && week.Month == month; week = week.AddWeeks(-1))
            {
                weeks++;
                if (last.Covers(week))
                {
                    covered++;
                }

                if (week.TotalWeeks == 0)
                {
                    break;
                }
            }

            return covered == 0 ? 0 : covered == weeks ? DaysPerMonth : Math.Min(DaysPerMonth, covered * 7);
        }

        /// <summary>
        /// Los días del mes que terminó que el empleador no paga por la licencia. Con subsidio (Chile)
        /// son todos los días con licencia. Si paga el empleador (Argentina), ninguno mientras la
        /// licencia quepa en los meses pagados; si dura más, los días con licencia de ese mes
        /// (simplificación: el juego no parte el mes en el día justo en que se acaban). Por un accidente
        /// del trabajo, ninguno.
        /// </summary>
        public static int UnpaidDaysLastMonth(World world, ContentDatabase content, Character character, GameDate date)
        {
            int daysOff = DaysOffLastMonth(character, date);
            SickLeaveRulesDefinition? rules = character.Residence == null ? null : content.SickLeaveRules(character.Residence.CountryId);
            SickLeave? last = Last(character);
            if (daysOff == 0 || rules == null || !rules.EmployerPays || last == null || last.Status != SickLeaveStatus.Approved)
            {
                return daysOff;
            }

            // Por un accidente del trabajo se cobra todo el tiempo que dure (los primeros días el empleador y después la ART).
            int paidDays = PaidMonths(world, character, rules) * DaysPerMonth;
            return last.WorkRelated || date.WeeksSince(last.Start) * 7 <= paidDays ? 0 : daysOff;
        }

        /// <summary>
        /// Reclama a la COMPIN el rechazo (gasta una tarde, dos si pide antes un informe a su médico,
        /// lo que le quede si tiene menos).
        /// </summary>
        public static void Appeal(World world, ContentDatabase content, Character character, bool withReport)
        {
            SickLeave? leave = Last(character);
            if (leave == null || leave.Status != SickLeaveStatus.Rejected)
            {
                throw new InvalidOperationException("No tiene una licencia rechazada que reclamar.");
            }

            int afternoons = Math.Min(withReport ? 2 : 1, FreeTimeRules.Left(world, content, character));
            if (afternoons > 0)
            {
                FreeTimeRules.Spend(world, character, afternoons, AppealKey);
            }

            leave.Status = SickLeaveStatus.Appealed;
            leave.AppealDate = world.Date;
            leave.AppealWithReport = withReport;
            world.WriteJournal(character.Id, AppealJournal);
        }

        /// <summary>No reclama: el rechazo queda firme y esos días no se pagan.</summary>
        public static void AcceptRejection(Character character)
        {
            SickLeave? leave = Last(character);
            if (leave == null || leave.Status != SickLeaveStatus.Rejected)
            {
                throw new InvalidOperationException("No tiene una licencia rechazada.");
            }

            leave.Status = SickLeaveStatus.FinalRejected;
        }

        /// <summary>
        /// Cómo estaba la licencia ese día (D8-2b), para mostrar el papel adjunto a un correo tal como
        /// llegó: en trámite antes de la respuesta, rechazada antes del reclamo, reclamada mientras
        /// se espera, y lo que quedó después. Sin subsidio se queda así siempre.
        /// </summary>
        public static SickLeaveStatus StatusAt(SickLeave leave, SickLeaveRulesDefinition rules, GameDate date)
        {
            if (leave.Status == SickLeaveStatus.NoCoverage || leave.Status == SickLeaveStatus.Pending)
            {
                return leave.Status;
            }

            if (leave.AppealDate is GameDate appeal)
            {
                if (date >= appeal)
                {
                    bool answered = leave.Status != SickLeaveStatus.Appealed && leave.DecidedDate is GameDate decided && decided > appeal && date >= decided;
                    return answered ? leave.Status : SickLeaveStatus.Appealed;
                }

                // La primera respuesta (el rechazo) llegó a las semanas de respuesta: después del
                // reclamo, DecidedDate guarda la segunda.
                return date.WeeksSince(leave.Start) >= rules.ResponseWeeks ? SickLeaveStatus.Rejected : SickLeaveStatus.Pending;
            }

            if (!(leave.DecidedDate is GameDate first) || date < first)
            {
                return SickLeaveStatus.Pending;
            }

            // La semana del rechazo todavía se podía reclamar, aunque después haya quedado firme.
            return leave.Status == SickLeaveStatus.FinalRejected && date.WeeksSince(first) < 1 ? SickLeaveStatus.Rejected : leave.Status;
        }

        /// <summary>La licencia que estaba en curso o recién tramitándose ese día: la última que empezó hasta entonces, o null.</summary>
        public static SickLeave? At(Character character, GameDate date) =>
            character.SickLeaves.LastOrDefault(l => l.Start <= date);

        /// <summary>Si su última licencia está rechazada y todavía puede reclamar.</summary>
        public static bool CanAppeal(Character character) => Last(character)?.Status == SickLeaveStatus.Rejected;

        /// <summary>
        /// Si el momento no pasa mientras está con licencia: los de la pega (no vas) y los que te dejan
        /// sin trabajo, porque mientras dura no te pueden despedir por necesidades de la empresa
        /// (Código del Trabajo, art. 161). La quiebra de la empresa sí pasa igual.
        /// </summary>
        public static bool Holds(EventDefinition ev) =>
            ev.Place == WorkPlace
            || ev.Effects.Any(EndsJob)
            || ev.Options.Any(o => o.Effects.Any(EndsJob));

        private static bool EndsJob(string effect) => effect.IndexOf("dejar_trabajo", StringComparison.Ordinal) >= 0;
    }
}
