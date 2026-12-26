using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Llegar a gerente general de una empresa de la bolsa (Mercado parte 4c). El cargo lo nombra el
    /// directorio y lo puede cambiar cuando quiera (Ley 18.046 art. 49): nada se regala. El puesto
    /// se abre cuando el gerente se jubila o se va (la mitad dura menos de 4,7 años, ESE 2020). Si
    /// trabajas ahí en el cargo más alto de tu carrera (o, menos probable, si quien preside el
    /// directorio te conoce y confía en ti), te llaman a una entrevista en la sala del directorio,
    /// contra alguien de afuera que trajo la consultora. El directorio decide con tu desempeño, lo
    /// que contestaste y si te conoce. Ya arriba, en el mes antes de cada publicación de resultados
    /// no puedes comprar ni vender acciones de tu empresa (periodo de bloqueo, Ley 18.045 art. 16).
    /// </summary>
    public static class ManagerSuccessionRules
    {
        /// <summary>El diario cuando quien preside el directorio te llama a la entrevista (y de ahí, su mensaje).</summary>
        public const string CalledJournal = "diario.bolsa.gerencia.llamado";

        /// <summary>El diario cuando el directorio te nombra gerente general.</summary>
        public const string WonJournal = "diario.bolsa.gerencia.nombrado";

        /// <summary>El diario cuando el directorio elige a la otra persona.</summary>
        public const string LostJournal = "diario.bolsa.gerencia.perdiste";

        /// <summary>Lo que escribe la búsqueda en el diario (las líneas de la entrevista las escribe su momento).</summary>
        public static readonly IReadOnlyList<string> Journals = new[] { CalledJournal, WonJournal, LostJournal };

        /// <summary>Dónde pasa la entrevista: la sala del directorio, en el último piso.</summary>
        public const string InterviewPlace = "lugar.sala_directorio";

        /// <summary>La forma de la escena 3D de la entrevista (modelo salida.sala_directorio).</summary>
        public const string InterviewShape = "sala_directorio";

        /// <summary>Contestar con tus resultados: pesa más si a la empresa le va bien.</summary>
        public const string AnswerResults = "resultados";

        /// <summary>Contestar con un plan para la empresa: pesa más si la empresa está estancada.</summary>
        public const string AnswerPlan = "plan";

        /// <summary>Contestar con franqueza sobre lo que falla: pesa más si a la empresa le va mal.</summary>
        public const string AnswerCandor = "franqueza";

        /// <summary>Decir que no estás listo: te retiras y el cargo es de la otra persona.</summary>
        public const string AnswerWithdraw = "retirarse";

        public static readonly IReadOnlyList<string> Answers = new[] { AnswerResults, AnswerPlan, AnswerCandor, AnswerWithdraw };

        /// <summary>Cuánto cambió la acción en el año para decir que a la empresa le va bien o mal (cifra del juego).</summary>
        public const double GoodYear = 0.05;

        /// <summary>Lo que suma o resta una respuesta que calza o no con cómo le va a la empresa (cifra del juego).</summary>
        public const double AnswerWeight = 0.15;

        /// <summary>Lo que suma que el directorio ya te conozca y confíe en ti (cifra del juego).</summary>
        public const double KnownWeight = 0.1;

        /// <summary>La gerencia general de la bolsa de ese país, o null si no tiene.</summary>
        public static GeneralManagerDefinition? Definition(ContentDatabase content, string countryId) =>
            StockMarketRules.Definition(content, countryId)?.GeneralManager;

        /// <summary>
        /// El cargo de gerente general de su carrera y área, si trabaja en esa empresa en una carrera
        /// que lo tiene (y todavía no es gerente general); null si no.
        /// </summary>
        public static CareerPositionDefinition? BoardPositionFor(World world, ContentDatabase content, Character character, StockQuote quote)
        {
            Job? job = character.Job;
            if (!character.IsAlive || job?.Position == null || job.CompanyId != quote.CompanyId
                || !content.TryGetCareerArea(job.Position.AreaId, out CareerAreaDefinition? area) || area!.BoardPosition == null)
            {
                return null;
            }

            return content.GetCareerPosition(job.Position.PositionId).ByBoard ? null : area.BoardPosition;
        }

        /// <summary>
        /// Si el directorio lo considera por su cargo: está en el cargo más alto (desde el que se
        /// elige), con los meses y el desempeño que pide el país.
        /// </summary>
        public static bool FromTop(World world, ContentDatabase content, Character character, StockQuote quote, GeneralManagerDefinition rules)
        {
            CareerPositionDefinition? board = BoardPositionFor(world, content, character, quote);
            Job? job = character.Job;
            return board != null && job!.Position!.PositionId == board.From
                && job.MonthsInPosition >= rules.MinMonths && job.Performance >= rules.MinPerformance;
        }

        /// <summary>
        /// Si el directorio lo podría llamar por conocerlo: quien preside el directorio confía en él
        /// (lo conoció en la junta), lleva al menos dos ascensos y rinde lo que pide el país.
        /// </summary>
        public static bool ByContacts(World world, ContentDatabase content, Character character, StockQuote quote, GeneralManagerDefinition rules)
        {
            CareerPositionDefinition? board = BoardPositionFor(world, content, character, quote);
            return board != null && content.GetCareerPosition(character.Job!.Position!.PositionId).Depth >= 2
                && character.Job.Performance >= rules.MinPerformance && BoardTrusts(world, character, quote, rules);
        }

        /// <summary>Si quien preside el directorio de esa empresa lo conoce y le tiene la confianza que pide el país.</summary>
        public static bool BoardTrusts(World world, Character character, StockQuote quote, GeneralManagerDefinition rules) =>
            quote.ChairId is int chairId && world.TryGetCharacter(chairId, out Character? chair) && chair.IsAlive
            && chair.RelationshipWith(character.Id) is Relationship trust && trust.Trust >= rules.MinTrust;

        /// <summary>
        /// Cada semana, antes de que la bolsa vea a sus gerentes: la empresa donde trabaja el jugador
        /// tiene su gerente general (para que el puesto se pueda abrir) y, si el directorio ya decidió
        /// la búsqueda, se cumple.
        /// </summary>
        public static void Week(World world, ContentDatabase content, StockMarket market, StockMarketDefinition definition)
        {
            Character player = world.Player;
            StockQuote? employer = player.IsAlive ? StockMarketRules.EmployerQuote(world, player) : null;
            if (employer != null && definition.GeneralManager != null && !employer.GeneralManagerId.HasValue
                && world.CompanyById(employer.CompanyId) is Company company)
            {
                StockMarketRules.ManagerFor(world, content, company);
            }

            foreach (StockQuote quote in market.Quotes.Values.Where(q => q.Succession != null && q.Succession.IsOpen && world.Date.TotalWeeks >= q.Succession.DecisionDate.TotalWeeks).OrderBy(q => q.InstrumentId, StringComparer.Ordinal).ToList())
            {
                Decide(world, content, market, definition, quote, world.Random.Fork("bolsa.gerencia." + quote.InstrumentId + "." + world.Date.TotalWeeks));
            }
        }

        /// <summary>
        /// El puesto de gerente general de esa empresa queda libre (se jubila, se va o murió). Si el
        /// jugador puede competir, abre la búsqueda: llega la otra persona, quien preside el
        /// directorio lo llama y el gerente que se va se queda hasta que decidan. True si la abrió.
        /// </summary>
        internal static bool TryOpen(World world, ContentDatabase content, StockMarket market, StockMarketDefinition definition, StockQuote quote, Company company, Character? outgoing, GameRandom random)
        {
            GeneralManagerDefinition? rules = definition.GeneralManager;
            Character player = world.Player;
            if (rules == null || !player.IsAlive || quote.Succession?.IsOpen == true)
            {
                return false;
            }

            bool top = FromTop(world, content, player, quote, rules);
            bool contacts = !top && ByContacts(world, content, player, quote, rules) && random.Chance(rules.ByContacts);
            if (!top && !contacts)
            {
                return false;
            }

            StockMeetingRules.ChairFor(world, content, player, quote.InstrumentId);
            Character rival = NewRival(world, content, company, random);
            GameDate interview = world.Date.AddWeeks(rules.InterviewWeeks);
            quote.Succession = new ManagerSuccession(player.Id, rival.Id, outgoing?.Id, interview, interview.AddWeeks(rules.DecisionWeeks), contacts);
            if (outgoing == null)
            {
                // Ya no estaba (murió o se fue): la gerencia queda vacante hasta que el directorio decida.
                quote.GeneralManagerId = null;
            }

            world.WriteJournal(player.Id, CalledJournal);
            return true;
        }

        /// <summary>La búsqueda abierta en la que compite el jugador, o null.</summary>
        public static ManagerSuccession? Open(World world, Character character) =>
            QuoteOfOpen(world, character)?.Succession;

        /// <summary>La acción de la empresa con una búsqueda abierta en la que compite, o null.</summary>
        public static StockQuote? QuoteOfOpen(World world, Character character) =>
            MarketOf(world, character)?.Quotes.Values.FirstOrDefault(q => q.Succession != null && q.Succession.IsOpen && q.Succession.CandidateId == character.Id);

        /// <summary>La acción de la empresa de su última búsqueda (abierta o decidida), o null.</summary>
        public static StockQuote? QuoteOfLast(World world, Character character) =>
            MarketOf(world, character)?.Quotes.Values.Where(q => q.Succession != null && q.Succession.CandidateId == character.Id)
                .OrderByDescending(q => q.Succession!.DecisionDate.TotalWeeks).FirstOrDefault();

        /// <summary>Si esta semana es su entrevista con el directorio (el día en que pasa la semana).</summary>
        public static ManagerSuccession? InterviewNow(World world, Character character) =>
            Open(world, character) is ManagerSuccession open && open.Answer == null && open.InterviewDate == world.Date ? open : null;

        /// <summary>
        /// Su entrevista, vista desde el momento: el momento se elige la semana de la entrevista y se
        /// juega cuando ya empezó la siguiente, así que vale esa semana o la anterior.
        /// </summary>
        public static ManagerSuccession? InterviewMoment(World world, Character character) =>
            Open(world, character) is ManagerSuccession open && open.Answer == null
            && (open.InterviewDate == world.Date || open.InterviewDate.AddWeeks(1) == world.Date) ? open : null;

        /// <summary>
        /// Lo que contesta en la entrevista. Desde ahí quien preside el directorio lo conoce. False si
        /// no está en su entrevista.
        /// </summary>
        public static bool Answer(World world, Character character, string answer)
        {
            if (!Answers.Contains(answer))
            {
                throw new ArgumentException($"'{answer}' no es una respuesta de la entrevista (usa {string.Join(", ", Answers)}).", nameof(answer));
            }

            StockQuote? quote = QuoteOfOpen(world, character);
            ManagerSuccession? open = InterviewMoment(world, character);
            if (quote == null || open == null)
            {
                return false;
            }

            open.Answer = answer;
            if (quote.ChairId is int chairId && world.TryGetCharacter(chairId, out Character? chair) && chair.IsAlive)
            {
                Life.RelationshipRules.Edit(world, character, chair).LastTogetherWeek = world.Date.TotalWeeks;
                Life.RelationshipRules.Edit(world, chair, character);
            }

            return true;
        }

        /// <summary>Quien preside el directorio de la empresa de su búsqueda abierta (o la última), o null.</summary>
        public static Character? Chair(World world, Character character)
        {
            StockQuote? quote = QuoteOfOpen(world, character) ?? QuoteOfLast(world, character);
            return quote?.ChairId is int id && world.TryGetCharacter(id, out Character? chair) && chair.IsAlive ? chair : null;
        }

        /// <summary>
        /// Qué tan bien calza lo que contestó con cómo le va a la empresa en el año: los resultados
        /// convencen si la acción subió, la franqueza si bajó y el plan si está estancada.
        /// </summary>
        public static double AnswerFit(StockQuote quote, string? answer)
        {
            if (answer == null || answer == AnswerWithdraw)
            {
                return 0;
            }

            double year = quote.YearChange;
            string best = year >= GoodYear ? AnswerResults : year <= -GoodYear ? AnswerCandor : AnswerPlan;
            string worst = year >= GoodYear ? AnswerCandor : year <= -GoodYear ? AnswerResults : string.Empty;
            return answer == best ? AnswerWeight : answer == worst ? -AnswerWeight : 0;
        }

        /// <summary>
        /// La probabilidad de que el directorio lo elija: la parte de los cambios que elige a alguien
        /// de adentro, por qué tan fuerte es (su desempeño, lo que contestó y si el directorio lo
        /// conoce), y menos si llegó por conocidos. 0 si no fue a la entrevista o se retiró.
        /// </summary>
        public static double WinChance(World world, Character character, StockQuote quote, ManagerSuccession succession, GeneralManagerDefinition rules)
        {
            if (succession.Answer == null || succession.Answer == AnswerWithdraw || character.Job == null)
            {
                return 0;
            }

            double strength = (character.Job.Performance / 100.0) + AnswerFit(quote, succession.Answer)
                + (BoardTrusts(world, character, quote, rules) ? KnownWeight : 0);
            double chance = rules.Internal * Math.Max(0.1, Math.Min(1, strength));
            return succession.ViaContacts ? chance * rules.ContactsWeight : chance;
        }

        /// <summary>
        /// El directorio decide: o te nombra gerente general (con el sueldo del cargo) o nombra a la
        /// otra persona. El gerente que se iba deja el cargo. Queda como hecho en el gráfico.
        /// </summary>
        private static void Decide(World world, ContentDatabase content, StockMarket market, StockMarketDefinition definition, StockQuote quote, GameRandom random)
        {
            ManagerSuccession succession = quote.Succession!;
            GeneralManagerDefinition rules = definition.GeneralManager!;
            Company? company = world.CompanyById(quote.CompanyId);
            StockInstrumentDefinition? instrument = definition.Instrument(quote.InstrumentId);
            world.TryGetCharacter(succession.CandidateId, out Character? candidate);
            CareerPositionDefinition? board = candidate == null || company == null ? null : BoardPositionFor(world, content, candidate, quote);
            bool won = board != null && random.Chance(WinChance(world, candidate!, quote, succession, rules));
            succession.Decided = true;
            succession.Won = won;
            if (company == null || instrument == null || !company.IsOpen)
            {
                return;
            }

            if (succession.OutgoingId is int outgoingId && world.TryGetCharacter(outgoingId, out Character? outgoing) && outgoing.IsAlive && outgoing.Job?.CompanyId == company.Id)
            {
                outgoing.Job = null;
                outgoing.WorkStatus = outgoing.AgeInYears(world.Date) >= StockMarketRules.ManagerRetirementAge ? WorkStatus.Retired : WorkStatus.Unemployed;
            }

            double priceIndex = world.EconomyOf(company.CountryId)?.PriceIndex ?? 1;
            if (won)
            {
                CareerAreaDefinition area = content.GetCareerArea(candidate!.Job!.Position!.AreaId);
                Job job = CareerLadder.Place(candidate, JobKind.Employee, rules.Salary, priceIndex, area, board!);
                job.CompanyId = company.Id;
                job.ContractSet = true; // El directorio nombra al gerente general con contrato indefinido.
                candidate.Job = job;
                candidate.WorkStatus = WorkStatus.Working;
                quote.GeneralManagerId = candidate.Id;
                world.WriteJournal(candidate.Id, WonJournal);
            }
            else
            {
                Character? rival = world.TryGetCharacter(succession.RivalId, out Character? found) && found.IsAlive ? found : null;
                quote.GeneralManagerId = rival != null
                    ? StockMarketRules.PlaceManager(world, content, company, instrument, rival, random).Id
                    : StockMarketRules.NewManager(world, content, company, instrument, random).Id;
                if (candidate != null && candidate.IsAlive)
                {
                    world.WriteJournal(candidate.Id, LostJournal);
                }
            }

            market.AddEvent(new StockMarketEvent(world.Date, Math.Max(0, market.DaysClosed - 1), quote.InstrumentId, StockMarketRules.ManagerEvent, 0));
        }

        /// <summary>
        /// La otra persona: alguien de afuera con nombre, gerente en otra empresa, que trajo la
        /// consultora. Todavía no trabaja en la empresa (si gana, entra como gerente general).
        /// </summary>
        private static Character NewRival(World world, ContentDatabase content, Company company, GameRandom random)
        {
            Character person = StockMarketRules.NewExecutive(world, content, company, random);
            person.WorkStatus = WorkStatus.Working;
            world.AddCharacter(person);
            return person;
        }

        /// <summary>
        /// Si está en el periodo de bloqueo de esa acción: dirige la empresa (es su gerente general o
        /// está en el cargo desde el que se elige) y este es un mes de publicación de resultados. Ley
        /// 18.045 art. 16: no puede comprar ni vender acciones de su empresa.
        /// </summary>
        public static bool Blackout(World world, ContentDatabase content, Character character, string instrumentId)
        {
            StockMarket? market = MarketOf(world, character);
            StockQuote? quote = market?.Quote(instrumentId);
            GeneralManagerDefinition? rules = character.Residence == null ? null : Definition(content, character.Residence.CountryId);
            return quote != null && rules != null && rules.ResultsMonths.Contains(world.Date.Month) && Leads(content, character, quote);
        }

        /// <summary>Si es gerente general de esa empresa o está en el cargo desde el que se elige (un ejecutivo principal).</summary>
        public static bool Leads(ContentDatabase content, Character character, StockQuote quote)
        {
            Job? job = character.Job;
            if (job?.Position == null || job.CompanyId != quote.CompanyId || !content.TryGetCareerArea(job.Position.AreaId, out CareerAreaDefinition? area))
            {
                return false;
            }

            CareerPositionDefinition position = content.GetCareerPosition(job.Position.PositionId);
            return position.ByBoard || (area!.BoardPosition != null && area.BoardPosition.From == position.Id);
        }

        /// <summary>
        /// Pone a esa persona a trabajar en esa empresa de la bolsa, en ese cargo de su carrera (en la
        /// primera área), con esos meses en el cargo y ese desempeño. Para pruebas y capturas: en el
        /// juego se llega postulando y ascendiendo. Null si la empresa no cotiza o el cargo no existe.
        /// </summary>
        public static Job? WorkAt(World world, ContentDatabase content, Character character, string instrumentId, string positionId, int months, int performance)
        {
            StockQuote? quote = character.Residence == null ? null : StockMarketRules.Ensure(world, content, character.Residence.CountryId)?.Quote(instrumentId);
            if (quote?.CompanyId == null || !content.TryGetCareerPosition(positionId, out CareerPositionDefinition? position))
            {
                return null;
            }

            CareerDefinition career = content.GetCareer(position!.CareerId);
            CareerAreaDefinition area = career.Areas.FirstOrDefault(a => a.BoardPosition != null) ?? career.Areas[0];
            Job job = CareerLadder.Place(character, JobKind.Employee, 3000000m, world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1, area, position);
            job.CompanyId = quote.CompanyId;
            job.MonthsInPosition = months;
            job.Performance = performance;
            character.Job = job;
            character.WorkStatus = WorkStatus.Working;
            return job;
        }

        /// <summary>Si es hoy gerente general de una empresa de la bolsa.</summary>
        public static bool IsGeneralManager(World world, Character character) => StockMarketRules.IsManager(world, character);

        private static StockMarket? MarketOf(World world, Character character) =>
            character.Residence?.CountryId is string country ? world.StockMarketOf(country) : null;
    }
}
