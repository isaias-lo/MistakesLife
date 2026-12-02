using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Education;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// D15-3e: las llamadas de las empresas por las postulaciones del portal de empleo. Cuando una
    /// postulación termina en llamado, suena el celular (el momento <see cref="CallEventId"/>): si
    /// contestas, quien llama te hace tres preguntas que salen de tu vida (por qué esa empresa, un
    /// error que de verdad cometiste y una pregunta de un ramo que cursaste) y, si te va bien, te
    /// ofrece la pega en la misma llamada. Si cortas, queda perdida: te dejan un mensaje y puedes
    /// devolverla unos días; después la empresa sigue con otra persona. Todo queda en el historial
    /// de la app Llamadas.
    /// </summary>
    public static class JobCallRules
    {
        /// <summary>El momento de la llamada que suena (contestar o cortar).</summary>
        public const string CallEventId = "evento.busqueda.llamada";

        public const string OfferEventId = "evento.busqueda.oferta";
        public const string BetterOfferEventId = "evento.busqueda.contraoferta_mejor";
        public const string SameOfferEventId = "evento.busqueda.contraoferta_igual";

        /// <summary>Los momentos que, con una llamada en curso, se viven dentro de la llamada.</summary>
        public static readonly IReadOnlyList<string> CallEvents = new[] { CallEventId, OfferEventId, BetterOfferEventId, SameOfferEventId };

        /// <summary>La app del historial de llamadas (viene de fábrica en todo celular).</summary>
        public const string AppId = "app.llamadas";

        public const string MissedJournal = "diario.busqueda.llamada_perdida";
        public const string ExpiredJournal = "diario.busqueda.llamada_vencida";

        /// <summary>Las opciones del momento de la llamada (sus claves de texto).</summary>
        public const string AnswerOptionKey = "opcion.busqueda.llamada.contestar";
        public const string HangUpOptionKey = "opcion.busqueda.llamada.cortar";

        /// <summary>Cuántas preguntas tiene la mini entrevista.</summary>
        public const int Questions = 3;

        /// <summary>Cuántos errores reales del diario se ofrecen para contar, como mucho.</summary>
        public const int MaxMistakes = 2;

        /// <summary>Cuánto suma acertar la pregunta del ramo (y nada si se equivoca).</summary>
        public const double CorrectPoints = 6;

        /// <summary>Los puntos de quien contesta sin pasar por las preguntas (una regla propia, el simulador).</summary>
        public const double AutoPoints = 6;

        /// <summary>Desde cuánto domina un ramo para recordarlo bien: se le borra una alternativa mala.</summary>
        public const int RememberedMastery = 70;

        /// <summary>Lo que dura saludar y presentarse, en segundos.</summary>
        public const int GreetingSeconds = 45;

        /// <summary>Horario en que llaman las empresas: de 9:00 a 18:00 (en minutos).</summary>
        public const int FirstMinute = 9 * 60;
        public const int LastMinute = 18 * 60;

        /// <summary>Si su búsqueda tiene una llamada en curso o perdida (la entrevista es por teléfono).</summary>
        public static bool ByPhone(Character character) =>
            character.JobSearch?.Call != null && character.JobSearch.Stage != JobSearchStage.Searching;

        /// <summary>Si el celular está sonando (o el jugador devolvió la llamada): hay que contestar o cortar.</summary>
        public static bool Ringing(Character character) =>
            character.JobSearch?.Call is JobCall call && !call.Missed && character.JobSearch.Stage == JobSearchStage.Interview;

        /// <summary>Si tiene una llamada perdida que todavía puede devolver.</summary>
        public static bool CanCallBack(World world, Character character) =>
            character.JobSearch?.Call is JobCall call && call.Missed && character.JobSearch.Stage == JobSearchStage.Interview
            && world.Date.TotalWeeks <= call.CallbackUntilWeek;

        /// <summary>
        /// Suena el celular por esa postulación: quien llama tiene nombre del país (de selección de
        /// la empresa), y llama un día hábil en horario de oficina. Sin celular, no hay llamada (la
        /// entrevista sigue como antes, con el correo del llamado).
        /// </summary>
        public static bool Ring(World world, ContentDatabase content, Character character, JobApplication application)
        {
            JobSearch? search = character.JobSearch;
            if (search == null || character.Phone == null || character.Residence == null)
            {
                return false;
            }

            NamePool names = content.GetCountry(character.Residence.CountryId).Names;
            GameRandom random = world.Random.Fork("llamada." + character.Id + "." + application.PostingId);
            bool female = random.Chance(0.5);
            IReadOnlyList<string> given = female ? names.Female : names.Male;
            if (given.Count == 0 || names.Surnames.Count == 0)
            {
                return false;
            }

            string name = random.Pick(given) + " " + random.Pick(names.Surnames);
            int day = random.NextInt(5);
            int minute = FirstMinute + (5 * random.NextInt((LastMinute - FirstMinute) / 5));
            search.Call = new JobCall(name, female, application.PostingId, application.AppliedWeek, world.Date.TotalWeeks, day, minute);
            return true;
        }

        /// <summary>
        /// Contesta: arma las tres preguntas. La 1 (por qué esa empresa) y la 2 (un error real de su
        /// diario, o algo chico, o decir que no tiene) salen de llamadas/; la 3 es de un ramo que
        /// cursó en la carrera del aviso (o de su título), y si no tiene ninguno, una general.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si el celular no está sonando.</exception>
        public static JobCallInterview StartInterview(World world, ContentDatabase content, Character character)
        {
            if (!Ringing(character))
            {
                throw new InvalidOperationException("No hay una llamada que contestar.");
            }

            JobSearch search = character.JobSearch!;
            JobCall call = search.Call!;
            GameRandom random = world.Random.Fork("llamada.preguntas." + character.Id + "." + call.PostingId + "." + world.Date.TotalWeeks);
            var questions = new List<JobCallQuestion>();

            CallQuestionDefinition? motive = PickQuestion(content, CallQuestionDefinition.Motive, random);
            if (motive != null)
            {
                questions.Add(FromDefinition(motive, motive.Answers, character, random));
            }

            CallQuestionDefinition? mistake = PickQuestion(content, CallQuestionDefinition.Mistake, random);
            if (mistake != null)
            {
                questions.Add(FromDefinition(mistake, MistakeAnswers(world, mistake, character), character, random));
            }

            JobCallQuestion? subject = SubjectQuestion(content, character, search, random);
            if (subject != null)
            {
                questions.Add(subject);
            }
            else
            {
                CallQuestionDefinition? general = PickQuestion(content, CallQuestionDefinition.General, random);
                if (general != null)
                {
                    questions.Add(FromDefinition(general, general.Answers, character, random, shuffle: true));
                }
            }

            call.Seconds = GreetingSeconds;
            return new JobCallInterview(questions);
        }

        /// <summary>Responde la pregunta que va (la posición que eligió). Cada respuesta alarga la llamada.</summary>
        public static void Answer(World world, Character character, JobCallInterview interview, int position)
        {
            JobCallQuestion question = interview.Current ?? throw new InvalidOperationException("Ya respondió las tres preguntas.");
            if (position < 0 || position >= question.OptionKeys.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }

            interview.Answers.Add(position);
            JobCall? call = character.JobSearch?.Call;
            if (call != null)
            {
                GameRandom random = world.Random.Fork("llamada.segundos." + character.Id + "." + call.PostingId + "." + interview.Answers.Count);
                call.Seconds += 50 + random.NextInt(70);
            }
        }

        /// <summary>Deja anotados los puntos de lo que respondió, para que la opción de contestar los use.</summary>
        public static void Finish(Character character, JobCallInterview interview)
        {
            JobCall call = character.JobSearch?.Call ?? throw new InvalidOperationException("No hay una llamada en curso.");
            call.Points = interview.Points;
        }

        /// <summary>
        /// La opción "contestar" (jugador.contestar_llamada()): la entrevista se resuelve con lo que
        /// respondió (o con <see cref="AutoPoints"/> si eligió sin preguntas) y queda en el historial.
        /// Si no queda, llega el correo de siempre; si queda, la oferta sigue en la llamada.
        /// </summary>
        public static bool AnswerCall(World world, ContentDatabase content, Character character)
        {
            if (!Ringing(character))
            {
                throw new InvalidOperationException("No hay una llamada que contestar.");
            }

            JobSearch search = character.JobSearch!;
            JobCall call = search.Call!;
            int seconds = Math.Max(call.Seconds, GreetingSeconds) + 60;
            Log(world, character, search, call, call.Returned ? PhoneCallStatus.Returned : PhoneCallStatus.Answered, seconds);

            // D15-3f: en un puesto que pide experiencia o título la llamada es el primer filtro:
            // si sale bien, te citan a la oficina en vez de ofrecerte la pega por teléfono.
            if (JobMeetingRules.NeedsMeeting(content, search))
            {
                return JobMeetingRules.Schedule(world, content, character, call.Points ?? AutoPoints);
            }

            return JobSearchRules.Interview(world, content, character, call.Points ?? AutoPoints);
        }

        /// <summary>
        /// La opción "cortar" (jugador.cortar_llamada()): queda como llamada perdida. Te dejan un
        /// mensaje (llega por correo) y puedes devolverla hasta <see cref="JobPortalDefinition.CallbackWeeks"/> semanas después.
        /// </summary>
        public static void HangUp(World world, ContentDatabase content, Character character)
        {
            if (!Ringing(character))
            {
                throw new InvalidOperationException("No hay una llamada que cortar.");
            }

            JobSearch search = character.JobSearch!;
            JobCall call = search.Call!;
            call.Missed = true;
            call.Points = null;
            call.CallbackUntilWeek = world.Date.TotalWeeks + Math.Max(0, JobPortalRules.Definition(content, character)?.CallbackWeeks ?? 1);
            Log(world, character, search, call, PhoneCallStatus.Missed, 0);
            world.WriteJournal(character.Id, MissedJournal);
        }

        /// <summary>Devuelve la llamada perdida: vuelve a estar "sonando" para contestarla ahora.</summary>
        /// <exception cref="InvalidOperationException">Si no hay una llamada perdida que se pueda devolver.</exception>
        public static void CallBack(World world, Character character)
        {
            if (!CanCallBack(world, character))
            {
                throw new InvalidOperationException("No hay una llamada perdida que devolver.");
            }

            JobCall call = character.JobSearch!.Call!;
            call.Missed = false;
            call.Returned = true;
        }

        /// <summary>
        /// Cada semana: si dejó pasar el plazo para devolver una llamada perdida, la empresa sigue
        /// con otra persona (llega un correo) y vuelve a buscar. Los sistemas corren al cerrar la
        /// semana: al cerrar la última semana del plazo, el plazo se acabó.
        /// </summary>
        public static void Expire(World world, Character character)
        {
            JobSearch? search = character.JobSearch;
            if (search?.Call is JobCall call && call.Missed && world.Date.TotalWeeks >= call.CallbackUntilWeek)
            {
                search.Stage = JobSearchStage.Searching;
                search.CompanyNameId = null;
                JobSearchRules.ForgetPosting(search);
                world.WriteJournal(character.Id, ExpiredJournal);
            }
        }

        /// <summary>
        /// Con la llamada todavía en curso y una oferta abierta, el momento que sigue en la misma
        /// llamada: la oferta, o la respuesta a pedir más sueldo. Null si la llamada ya terminó.
        /// </summary>
        public static string? NextCallEvent(Character character)
        {
            JobSearch? search = character.JobSearch;
            if (search?.Call == null || search.Call.Missed || search.Stage != JobSearchStage.Offer)
            {
                return null;
            }

            if (!search.Negotiated)
            {
                return OfferEventId;
            }

            return search.Raise > 0 ? BetterOfferEventId : SameOfferEventId;
        }

        private static void Log(World world, Character character, JobSearch search, JobCall call, PhoneCallStatus status, int seconds)
        {
            if (character.Phone == null || search.CompanyNameId == null)
            {
                return;
            }

            bool returned = status == PhoneCallStatus.Returned;
            int week = returned ? world.Date.TotalWeeks : call.Week;
            int day = returned ? Math.Min(4, call.Day + 1) : call.Day;
            int minute = returned ? Math.Min(LastMinute, call.MinuteOfDay + 25) : call.MinuteOfDay;
            character.Phone.AddCall(new PhoneCall(call.CallerName, search.CompanyNameId, search.PositionId, week, day, minute, status, seconds));
        }

        internal static CallQuestionDefinition? PickQuestion(ContentDatabase content, string kind, GameRandom random)
        {
            IReadOnlyList<CallQuestionDefinition> pool = content.CallQuestionsOfKind(kind);
            return pool.Count == 0 ? null : random.Pick(pool);
        }

        /// <summary>
        /// Las respuestas de la pregunta de errores: hasta <see cref="MaxMistakes"/> errores que de
        /// verdad están en su diario (los más recientes primero) y las que no necesitan diario.
        /// </summary>
        private static List<CallAnswerDefinition> MistakeAnswers(World world, CallQuestionDefinition question, Character character)
        {
            var lastSeen = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < world.Journal.Count; i++)
            {
                JournalEntry entry = world.Journal[i];
                if (entry.CharacterId == character.Id)
                {
                    lastSeen[entry.TextKey] = i;
                }
            }

            List<CallAnswerDefinition> real = question.Answers
                .Where(a => a.OnJournal.Count > 0 && a.OnJournal.Any(lastSeen.ContainsKey))
                .OrderByDescending(a => a.OnJournal.Where(lastSeen.ContainsKey).Max(k => lastSeen[k]))
                .Take(MaxMistakes)
                .ToList();
            return real.Concat(question.Answers.Where(a => a.OnJournal.Count == 0)).ToList();
        }

        internal static JobCallQuestion FromDefinition(CallQuestionDefinition question, IReadOnlyList<CallAnswerDefinition> answers, Character character, GameRandom random, bool shuffle = false)
        {
            List<CallAnswerDefinition> list = answers.ToList();
            if (shuffle)
            {
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = random.NextInt(i + 1);
                    (list[i], list[j]) = (list[j], list[i]);
                }
            }

            var points = new List<double>();
            foreach (CallAnswerDefinition answer in list)
            {
                double value = answer.Points;
                if (answer.Trait != null)
                {
                    value += (Trait(character.Personality, answer.Trait) - 50) / 10.0;
                }

                if (answer.Spread > 0)
                {
                    value += ((random.NextDouble() * 2) - 1) * answer.Spread;
                }

                points.Add(Math.Round(value, 1));
            }

            IReadOnlyList<double>? raises = question.Kind == CallQuestionDefinition.Salary ? list.Select(a => a.Raise ?? 0).ToList() : null;
            return new JobCallQuestion(question.Id, null, list.Select(a => a.Id).ToList(), list.Select(a => (string?)a.HintKey).ToList(), points, null, raises);
        }

        private static int Trait(Personality personality, string trait)
        {
            switch (trait)
            {
                case "apertura": return personality.Openness;
                case "responsabilidad": return personality.Conscientiousness;
                case "extraversion": return personality.Extraversion;
                case "amabilidad": return personality.Agreeableness;
                case "neuroticismo": return personality.Neuroticism;
                default: return 50;
            }
        }

        /// <summary>
        /// La pregunta de un ramo: de la carrera del aviso si la estudió, o de su título, o de lo que
        /// estudia ahora; de un ramo que ya cursó (mejor uno que domina o dominó). Si lo domina bien,
        /// lo recuerda: se le borra una alternativa mala. Null si no cursó ningún ramo con preguntas.
        /// </summary>
        internal static JobCallQuestion? SubjectQuestion(ContentDatabase content, Character character, JobSearch search, GameRandom random)
        {
            var reached = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string levelId in character.Degrees)
            {
                CareerDefinition? career = content.Careers.FirstOrDefault(c => c.Levels.Any(l => l.Id == levelId));
                if (career != null)
                {
                    reached[career.Id] = int.MaxValue;
                }
            }

            if (character.Studies != null && !reached.ContainsKey(character.Studies.CareerId))
            {
                reached[character.Studies.CareerId] = Math.Max(1, character.Studies.CompletedSemesters);
            }

            string? postingCareer = search.TargetsArea && content.TryGetCareerArea(search.Target, out CareerAreaDefinition? area) ? area!.CareerId : null;
            List<QuestionSetDefinition> sets = new List<QuestionSetDefinition>();
            if (postingCareer != null && reached.TryGetValue(postingCareer, out int postingLevel))
            {
                sets = content.QuestionSets.Where(s => s.StageId == postingCareer && s.Level <= postingLevel).ToList();
            }

            if (sets.Count == 0)
            {
                sets = content.QuestionSets.Where(s => reached.TryGetValue(s.StageId, out int level) && s.Level <= level).ToList();
            }

            if (sets.Count == 0)
            {
                return null;
            }

            List<QuestionSetDefinition> known = sets.Where(s => Mastery(character, s.SubjectId).HasValue).ToList();
            QuestionSetDefinition set = random.Pick(known.Count > 0 ? known : sets);
            List<QuestionDefinition> pool = set.Units.SelectMany(u => u.Questions).ToList();
            if (pool.Count == 0)
            {
                return null;
            }

            QuestionDefinition question = random.Pick(pool);
            List<int> order = Enumerable.Range(0, question.Options).ToList();
            if ((Mastery(character, set.SubjectId) ?? 0) >= RememberedMastery && order.Count > 2)
            {
                List<int> wrong = order.Where(i => i != question.CorrectIndex).ToList();
                order.Remove(random.Pick(wrong));
            }

            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = random.NextInt(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            int correct = order.IndexOf(question.CorrectIndex);
            return new JobCallQuestion(
                question.Id,
                set.SubjectId,
                order.Select(question.OptionKey).ToList(),
                order.Select(_ => (string?)null).ToList(),
                order.Select(i => i == question.CorrectIndex ? CorrectPoints : 0.0).ToList(),
                correct);
        }

        /// <summary>Cuánto domina (o dominó el año pasado) ese ramo; null si nunca lo estudió con preguntas.</summary>
        private static int? Mastery(Character character, string subjectId)
        {
            SchoolRecord? record = character.SchoolRecord;
            if (record == null)
            {
                return null;
            }

            if (record.Mastery.TryGetValue(subjectId, out int now))
            {
                return now;
            }

            return record.LastMastery.TryGetValue(subjectId, out int last) ? last : (int?)null;
        }
    }
}
