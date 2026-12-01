using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// D15-3f: la entrevista en persona en la oficina y la oferta según el canal. En un puesto que
    /// pide experiencia o título, la llamada (D15-3e) es el primer filtro: si sale bien, te citan
    /// la semana siguiente (llega el correo con el día, la hora y con quién). Ese día el tiempo se
    /// detiene en la sala de reuniones frente a quien sería tu jefa o jefe, que te hace tres
    /// preguntas, la última tu pretensión de renta. Si quedas, la oferta llega según la empresa:
    /// en las chicas te la ofrecen ahí mismo (y se negocia en ese minuto); en las demás llega una
    /// carta oferta por correo la semana siguiente, y se negocia por correo.
    /// </summary>
    public static class JobMeetingRules
    {
        /// <summary>El momento de la cita en la oficina (ir o faltar).</summary>
        public const string MeetingEventId = "evento.busqueda.entrevista_presencial";

        /// <summary>La oferta en persona, al final de la entrevista, y la respuesta a pedir más ahí mismo.</summary>
        public const string OfferInPersonEventId = "evento.busqueda.oferta_en_persona";
        public const string BetterInPersonEventId = "evento.busqueda.contraoferta_en_persona_mejor";
        public const string SameInPersonEventId = "evento.busqueda.contraoferta_en_persona_igual";

        /// <summary>La carta oferta que llega por correo y la respuesta a pedir más por correo.</summary>
        public const string LetterEventId = "evento.busqueda.carta_oferta";
        public const string BetterLetterEventId = "evento.busqueda.carta_respuesta_mejor";
        public const string SameLetterEventId = "evento.busqueda.carta_respuesta_igual";

        /// <summary>El lugar de los momentos en la oficina: la sala de reuniones de la empresa (no está en el mapa del barrio).</summary>
        public const string MeetingPlace = "lugar.entrevista";

        /// <summary>La forma de la escena de la sala de reuniones (su modelo de Blender es "salida.sala_reuniones").</summary>
        public const string MeetingShape = "sala_reuniones";

        /// <summary>Los momentos que pasan en la sala de reuniones, frente a quien te entrevista.</summary>
        public static readonly IReadOnlyList<string> InPersonEvents = new[] { MeetingEventId, OfferInPersonEventId, BetterInPersonEventId, SameInPersonEventId };

        /// <summary>Los momentos de la oferta por correo.</summary>
        public static readonly IReadOnlyList<string> LetterEvents = new[] { LetterEventId, BetterLetterEventId, SameLetterEventId };

        public const string CitedJournal = "diario.busqueda.citacion";
        public const string MissedJournal = "diario.busqueda.falto_entrevista";
        public const string LetterJournal = "diario.busqueda.carta_oferta";
        public const string ReplyJournal = "diario.busqueda.carta_respuesta";

        /// <summary>Las líneas del diario de la entrevista en persona (todas llegan como correo).</summary>
        public static readonly IReadOnlyList<string> Journals = new[] { CitedJournal, MissedJournal, LetterJournal, ReplyJournal };

        /// <summary>Las opciones del momento de la cita (sus claves de texto).</summary>
        public const string GoOptionKey = "opcion.busqueda.entrevista_presencial.ir";
        public const string MissOptionKey = "opcion.busqueda.entrevista_presencial.faltar";

        /// <summary>Los puntos de quien va sin pasar por las preguntas (una regla propia, el simulador).</summary>
        public const double AutoPoints = 6;

        /// <summary>Horario de las citas: de 9:00 a 17:00, cada media hora (en minutos).</summary>
        public const int FirstMinute = 9 * 60;
        public const int LastMinute = 17 * 60;

        /// <summary>Si cierra la semana de la cita más estas sin ir, la empresa sigue con otra persona.</summary>
        public const int GraceWeeks = 2;

        /// <summary>
        /// Si ese puesto pide entrevista en persona: un aviso de una carrera con título (no un
        /// oficio), o de un oficio en un cargo que pide experiencia. Los de entrada a un oficio y
        /// los de cualquier trabajo se resuelven en la llamada, como siempre.
        /// </summary>
        public static bool NeedsMeeting(ContentDatabase content, JobSearch search)
        {
            if (!search.TargetsArea || !content.TryGetCareerArea(search.Target, out CareerAreaDefinition? area))
            {
                return false;
            }

            if (!content.GetCareer(area!.CareerId).IsOccupation)
            {
                return true;
            }

            return search.PositionId != null && content.GetCareerPosition(search.PositionId).Depth > 0;
        }

        /// <summary>Si tiene una cita en la oficina a la que todavía no va (esta semana o la que viene).</summary>
        public static bool HasMeeting(Character character) =>
            character.JobSearch?.Meeting is JobMeeting meeting && !meeting.Attended && character.JobSearch.Stage == JobSearchStage.Interview;

        /// <summary>Si la cita es esta semana (o ya pasó y todavía puede ir).</summary>
        public static bool Due(World world, Character character) =>
            HasMeeting(character) && world.Date.TotalWeeks >= character.JobSearch!.Meeting!.Week;

        /// <summary>
        /// Si esta semana toca un momento de la cita (la fecha "entrevista_presencial"): el día de la
        /// entrevista, la oferta en persona abierta o la carta oferta (o su respuesta) que ya llegó.
        /// </summary>
        public static bool IsDue(World world, Character character)
        {
            JobSearch? search = character.JobSearch;
            if (search == null)
            {
                return false;
            }

            return Due(world, character)
                || (search.Stage == JobSearchStage.Offer && (search.OfferInPerson || (search.OfferByMail && !search.MailPending)));
        }

        /// <summary>Quien te entrevista (sería tu jefa o jefe), si sigue vivo; null si no.</summary>
        public static Character? Interviewer(World world, Character character) =>
            character.JobSearch?.Meeting is JobMeeting meeting && world.TryGetCharacter(meeting.InterviewerId, out Character? person) && person.IsAlive
                ? person
                : null;

        /// <summary>El tamaño de la empresa de la cita, o null.</summary>
        public static CompanySizeDefinition? Size(ContentDatabase content, Character character) =>
            character.JobSearch?.Meeting is JobMeeting meeting ? CompanyRules.Definition(content, character)?.Size(meeting.SizeId) : null;

        /// <summary>
        /// La llamada salió (la opción contestar en un puesto que pide entrevista en persona): con
        /// la misma probabilidad de siempre pasa el primer filtro y lo citan a la oficina la semana
        /// siguiente, con quien sería su jefa o jefe. Si no, llega el correo de que siguen con otros.
        /// Devuelve si lo citaron.
        /// </summary>
        public static bool Schedule(World world, ContentDatabase content, Character character, double callPoints)
        {
            if (!JobSearchRules.Interview(world, content, character, callPoints))
            {
                return false;
            }

            JobSearch search = character.JobSearch!;
            GameRandom random = world.Random.Fork("busqueda.citacion." + character.Id + "." + world.Date.TotalWeeks);
            Character interviewer = Work.WorkRules.NewInterviewer(world, content, character, random);
            int day = random.NextInt(5);
            int minute = FirstMinute + (30 * random.NextInt(((LastMinute - FirstMinute) / 30) + 1));
            search.Stage = JobSearchStage.Interview;
            search.Negotiated = false;
            search.Raise = 0;
            search.Call = null;
            search.Meeting = new JobMeeting(interviewer.Id, world.Date.TotalWeeks + 1, day, minute, PickSize(world, content, character, search, random));
            world.WriteJournal(character.Id, CitedJournal);
            return true;
        }

        /// <summary>
        /// Las tres preguntas de la oficina: una que solo se hace en persona, una de un ramo que
        /// cursó (o una general si no tiene) y la pretensión de renta, con las cifras del aviso.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si no tiene una cita esta semana.</exception>
        public static JobCallInterview StartInterview(World world, ContentDatabase content, Character character)
        {
            if (!Due(world, character))
            {
                throw new InvalidOperationException("No tiene una entrevista en persona esta semana.");
            }

            JobSearch search = character.JobSearch!;
            GameRandom random = world.Random.Fork("busqueda.presencial.preguntas." + character.Id + "." + world.Date.TotalWeeks);
            var questions = new List<JobCallQuestion>();
            CallQuestionDefinition? first = JobCallRules.PickQuestion(content, CallQuestionDefinition.InPerson, random);
            if (first != null)
            {
                questions.Add(JobCallRules.FromDefinition(first, first.Answers, character, random));
            }

            JobCallQuestion? subject = JobCallRules.SubjectQuestion(content, character, search, random);
            CallQuestionDefinition? general = subject == null ? JobCallRules.PickQuestion(content, CallQuestionDefinition.General, random) : null;
            if (subject != null)
            {
                questions.Add(subject);
            }
            else if (general != null)
            {
                questions.Add(JobCallRules.FromDefinition(general, general.Answers, character, random, shuffle: true));
            }

            CallQuestionDefinition? salary = JobCallRules.PickQuestion(content, CallQuestionDefinition.Salary, random);
            if (salary != null && search.PostingSalary.HasValue)
            {
                questions.Add(JobCallRules.FromDefinition(salary, salary.Answers, character, random));
            }

            return new JobCallInterview(questions);
        }

        /// <summary>Responde la pregunta que va (la posición que eligió).</summary>
        public static void Answer(JobCallInterview interview, int position)
        {
            JobCallQuestion question = interview.Current ?? throw new InvalidOperationException("Ya respondió las tres preguntas.");
            if (position < 0 || position >= question.OptionKeys.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }

            interview.Answers.Add(position);
        }

        /// <summary>Deja anotado lo que respondió (los puntos y cuánto pidió), para que la opción "ir" lo use.</summary>
        public static void Finish(Character character, JobCallInterview interview)
        {
            JobMeeting meeting = character.JobSearch?.Meeting ?? throw new InvalidOperationException("No tiene una entrevista en persona.");
            meeting.Points = interview.Points;
            for (int i = 0; i < interview.Answers.Count; i++)
            {
                if (interview.Questions[i].Raises is IReadOnlyList<double> raises)
                {
                    meeting.AskedRaise = raises[interview.Answers[i]];
                }
            }
        }

        /// <summary>
        /// La opción "ir" (jugador.ir_entrevista()): la entrevista se resuelve con lo que respondió
        /// (o con <see cref="AutoPoints"/>). Si queda, lo que pidió de renta es la base de la oferta,
        /// que llega en persona (empresas chicas) o por correo la semana siguiente. Devuelve si quedó.
        /// </summary>
        public static bool Attend(World world, ContentDatabase content, Character character)
        {
            if (!Due(world, character))
            {
                throw new InvalidOperationException("No tiene una entrevista en persona esta semana.");
            }

            JobSearch search = character.JobSearch!;
            JobMeeting meeting = search.Meeting!;
            meeting.Attended = true;
            JobSearchDefinition rules = JobSearchRules.Definition(content, character) ?? new JobSearchDefinition();
            JobSearchMethodDefinition? method = search.MethodId == null ? null : rules.Method(search.MethodId);
            GameRandom random = world.Random.Fork("busqueda.presencial." + character.Id + "." + world.Date.TotalWeeks);
            double chance = JobSearchRules.SuccessChance(rules.InPersonSuccess ?? rules.InterviewSuccess, method, character, meeting.Points ?? AutoPoints);
            if (!random.Chance(chance))
            {
                JobSearchRules.NotSelected(world, character, search);
                return false;
            }

            search.Stage = JobSearchStage.Offer;
            search.Negotiated = false;
            search.Raise = JobSearchRules.BaseRaise(search);
            if (Size(content, character)?.OfferInPerson == true)
            {
                search.OfferInPerson = true;
            }
            else
            {
                search.OfferByMail = true;
                search.MailPending = true;
            }

            return true;
        }

        /// <summary>La opción "faltar" (jugador.faltar_entrevista()): la empresa sigue con otra persona y llega un correo.</summary>
        public static void Miss(World world, Character character)
        {
            JobSearch search = character.JobSearch ?? throw new InvalidOperationException("No está buscando trabajo.");
            search.Stage = JobSearchStage.Searching;
            search.CompanyNameId = null;
            JobSearchRules.ForgetPosting(search);
            world.WriteJournal(character.Id, MissedJournal);
        }

        /// <summary>
        /// La opción "lo pienso" de la oferta en persona (jugador.pensar_oferta()): la oferta llega
        /// por escrito, como carta oferta por correo, la semana siguiente, y se responde por correo.
        /// </summary>
        public static void ThinkItOver(Character character)
        {
            JobSearch search = JobSearchRules.RequireOffer(character);
            if (!search.OfferInPerson)
            {
                throw new InvalidOperationException("La oferta no se la hicieron en persona.");
            }

            search.OfferInPerson = false;
            search.OfferByMail = true;
            search.MailPending = true;
        }

        /// <summary>
        /// Responde la carta oferta pidiendo un poco más (jugador.pedir_mas_por_correo()): la
        /// respuesta llega por correo la semana siguiente (mejor, igual o retiran la oferta).
        /// </summary>
        public static void AskByMail(Character character)
        {
            JobSearch search = JobSearchRules.RequireOffer(character);
            if (!search.OfferByMail || search.MailPending || search.Negotiated)
            {
                throw new InvalidOperationException("No hay una carta oferta que responder pidiendo más.");
            }

            // Ya pidió: la respuesta (que decide Negotiate al llegar) viene en camino.
            search.Negotiated = true;
            search.MailPending = true;
        }

        /// <summary>
        /// Cada semana: llega el correo que venía en camino (la carta oferta, o la respuesta a pedir
        /// más) y, si no fue a la cita a tiempo, la empresa sigue con otra persona.
        /// </summary>
        public static void Tick(World world, ContentDatabase content, Character character)
        {
            JobSearch? search = character.JobSearch;
            if (search == null)
            {
                return;
            }

            if (HasMeeting(character) && world.Date.TotalWeeks >= search.Meeting!.Week + GraceWeeks)
            {
                Miss(world, character);
                return;
            }

            if (search.Stage != JobSearchStage.Offer || !search.OfferByMail || !search.MailPending)
            {
                return;
            }

            search.MailPending = false;
            if (!search.Negotiated)
            {
                world.WriteJournal(character.Id, LetterJournal);
                return;
            }

            if (JobSearchRules.Negotiate(world, content, character))
            {
                world.WriteJournal(character.Id, ReplyJournal);
            }
        }

        /// <summary>
        /// El momento que sigue en la oficina, en el mismo minuto: la oferta en persona o la
        /// respuesta a pedir más. Null si no hay una oferta en persona abierta.
        /// </summary>
        public static string? NextEvent(Character character)
        {
            JobSearch? search = character.JobSearch;
            if (search == null || search.Stage != JobSearchStage.Offer || !search.OfferInPerson)
            {
                return null;
            }

            if (!search.Negotiated)
            {
                return OfferInPersonEventId;
            }

            return JobSearchRules.Improved(search) ? BetterInPersonEventId : SameInPersonEventId;
        }

        private static string PickSize(World world, ContentDatabase content, Character character, JobSearch search, GameRandom random)
        {
            Company? existing = search.CompanyNameId == null ? null
                : world.Companies.FirstOrDefault(c => c.IsOpen && c.NameId == search.CompanyNameId && c.CountryId == character.Residence?.CountryId);
            if (existing != null)
            {
                return existing.SizeId;
            }

            CompaniesDefinition? companies = CompanyRules.Definition(content, character);
            if (companies == null || companies.Sizes.Count == 0)
            {
                return string.Empty;
            }

            return companies.Sizes[random.PickWeightedIndex(companies.Sizes.Select(s => (int)Math.Round(s.Weight * 1000)).ToList())].Id;
        }
    }
}
