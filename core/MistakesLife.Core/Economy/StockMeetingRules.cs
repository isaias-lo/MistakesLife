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
    /// La junta ordinaria de accionistas (Mercado parte 4a). Cada año, en la misma semana, todas
    /// las empresas de la bolsa hacen su junta: aprueban el balance, el dividendo que después
    /// llega a tu cuenta y eligen su directorio. Si tienes acciones, te citan por correo unas
    /// semanas antes con la tabla, y puedes votar desde Mercado (cada acción es un voto, Ley
    /// 18.046 art. 21) o no votar. Tus votos cuentan de verdad, aunque sean pocos: el resultado
    /// del acta los suma. En la junta manda el accionista controlador; las AFP y los fondos suelen
    /// elegir a la persona independiente del directorio con voto acumulativo.
    /// </summary>
    public static class StockMeetingRules
    {
        /// <summary>Línea del diario cuando te citan a la junta (llega el correo de la citación).</summary>
        public const string CallJournal = "diario.bolsa.junta.citacion";

        /// <summary>Línea del diario cuando se hizo la junta (llega el acta por correo).</summary>
        public const string MinutesJournal = "diario.bolsa.junta.acta";

        public static readonly IReadOnlyList<string> Journals = new[] { CallJournal, MinutesJournal };

        /// <summary>El hecho esencial de la junta, que queda marcado en el gráfico de cada empresa.</summary>
        public const string MeetingEvent = "bolsa.hecho.junta";

        /// <summary>
        /// Las semanas de la citación: a quien tiene acciones de una empresa le llega la citación
        /// a su junta (una línea del diario aunque tenga acciones de varias). Solo al jugador,
        /// porque solo el jugador decide cómo votar.
        /// </summary>
        public static void Call(World world, ContentDatabase content, StockMarket market, StockMarketDefinition definition, GameDate week)
        {
            StockMeetingDefinition? rules = definition.Meeting;
            Character player = world.Player;
            if (rules == null || week.WeekOfYear != rules.Week - rules.NoticeWeeks || !player.IsAlive || player.Portfolio == null
                || player.Residence?.CountryId != market.CountryId || !StockMarketRules.HasApp(world, content, player))
            {
                return;
            }

            GameDate date = week.AddWeeks(rules.NoticeWeeks);
            bool called = false;
            foreach (StockHolding holding in player.Portfolio.Holdings.Where(h => h.Units > 0).OrderBy(h => h.InstrumentId, StringComparer.Ordinal))
            {
                StockInstrumentDefinition? instrument = definition.Instrument(holding.InstrumentId);
                StockQuote? quote = market.Quote(holding.InstrumentId);
                if (instrument == null || !instrument.IsShare || quote == null
                    || market.Meetings.Any(m => m.CharacterId == player.Id && m.InstrumentId == holding.InstrumentId && m.Date == date))
                {
                    continue;
                }

                decimal dividend = Math.Round(quote.Price * (decimal)instrument.DividendYield, 2, MidpointRounding.AwayFromZero);
                market.AddMeeting(new StockMeeting(player.Id, holding.InstrumentId, date, dividend));
                called = true;
            }

            if (called)
            {
                world.WriteJournal(player.Id, CallJournal);
            }
        }

        /// <summary>La junta que viene de esa empresa a la que citaron a esa persona, o null.</summary>
        public static StockMeeting? Pending(World world, Character character, string instrumentId) =>
            MarketOf(world, character)?.Meetings.FirstOrDefault(m => m.CharacterId == character.Id && m.InstrumentId == instrumentId && !m.Held);

        /// <summary>Las juntas a las que citaron a esa persona en el último año, de la más nueva a la más antigua.</summary>
        public static IReadOnlyList<StockMeeting> Of(World world, Character character) =>
            MarketOf(world, character)?.Meetings.Where(m => m.CharacterId == character.Id).OrderByDescending(m => m.Date.TotalWeeks).ThenBy(m => m.InstrumentId, StringComparer.Ordinal).ToList()
            ?? (IReadOnlyList<StockMeeting>)Array.Empty<StockMeeting>();

        /// <summary>
        /// Vota desde el celular en la junta que viene (se puede cambiar hasta el día de la junta).
        /// False si no hay junta pendiente o ya no tienes acciones de esa empresa.
        /// </summary>
        public static bool Vote(World world, Character character, string instrumentId, StockMeetingVote vote, StockMeetingDirector director)
        {
            StockMeeting? meeting = Pending(world, character, instrumentId);
            if (meeting == null || (character.Portfolio?.Holding(instrumentId)?.Units ?? 0) <= 0)
            {
                return false;
            }

            meeting.Vote = vote;
            meeting.Director = director;
            return true;
        }

        /// <summary>
        /// La semana de la junta: todas las empresas la hacen (queda el hecho esencial en su
        /// gráfico) y, a quien citaron, se le cuentan sus votos con las acciones que tiene ese día y
        /// le llega el acta. El resto de los accionistas vota casi todo a favor: en contra va una
        /// parte sorteada hasta "en_contra_max".
        /// </summary>
        public static void Hold(World world, StockMarket market, StockMarketDefinition definition, GameDate week, GameRandom random)
        {
            StockMeetingDefinition? rules = definition.Meeting;
            if (rules == null)
            {
                return;
            }

            market.ForgetOldMeetings(week);
            if (week.WeekOfYear != rules.Week)
            {
                return;
            }

            foreach (StockInstrumentDefinition instrument in definition.Instruments.Where(i => i.IsShare && market.Quote(i.Id) != null))
            {
                market.AddEvent(new StockMarketEvent(week, Math.Max(0, market.DaysClosed - 1), instrument.Id, MeetingEvent, 0));
            }

            var told = new SortedSet<int>();
            foreach (StockMeeting meeting in market.Meetings.Where(m => !m.Held && m.Date.TotalWeeks <= week.TotalWeeks).OrderBy(m => m.CharacterId).ThenBy(m => m.InstrumentId, StringComparer.Ordinal).ToList())
            {
                int units = world.TryGetCharacter(meeting.CharacterId, out Character? holder) && holder.IsAlive
                    ? holder.Portfolio?.Holding(meeting.InstrumentId)?.Units ?? 0
                    : 0;
                meeting.Units = units;
                if (units <= 0)
                {
                    meeting.Vote = StockMeetingVote.None;
                    meeting.Director = StockMeetingDirector.None;
                    meeting.InPerson = false;
                }

                // En la sala se vota: quien fue en persona sin haber votado por el celular vota a favor
                // del dividendo, como casi todos los presentes (el directorio lo decide en el momento).
                if (meeting.InPerson && meeting.Vote == StockMeetingVote.None)
                {
                    meeting.Vote = StockMeetingVote.InFavor;
                }

                double mine = Share(definition, meeting.InstrumentId, units);
                double against = random.NextDouble() * rules.MaxAgainst;
                double abstain = 0;
                if (meeting.Vote == StockMeetingVote.Against)
                {
                    against += mine;
                }
                else if (meeting.Vote == StockMeetingVote.Abstain)
                {
                    abstain = mine;
                }

                meeting.InFavor = Math.Max(0, Math.Min(1, 1 - against - abstain));
                meeting.Held = true;
                if (holder != null && holder.IsAlive)
                {
                    told.Add(holder.Id);
                }
            }

            foreach (int id in told)
            {
                world.WriteJournal(id, MinutesJournal);
            }
        }

        /// <summary>Por qué se puede preguntar al pedir la palabra: por el dividendo y los planes del año.</summary>
        public const string QuestionDividend = "dividendo";

        /// <summary>Por qué se puede preguntar al pedir la palabra: por los trabajadores (despidos, sueldos).</summary>
        public const string QuestionWorkers = "trabajadores";

        public static readonly IReadOnlyList<string> Questions = new[] { QuestionDividend, QuestionWorkers };

        /// <summary>El lugar del momento de la junta en persona: el salón del hotel.</summary>
        public const string MeetingPlace = "lugar.junta_accionistas";

        /// <summary>La forma 3D del salón (el modelo de Blender es "salida.junta_accionistas").</summary>
        public const string MeetingShape = "junta_accionistas";

        /// <summary>
        /// Las edades de quien preside el directorio cuando llega al juego. Estimación del juego:
        /// no hay una cifra pública de la edad de los presidentes de directorio del IPSA.
        /// </summary>
        public const int ChairMinAge = 55;

        public const int ChairMaxAge = 72;

        /// <summary>
        /// Decide ir (o no ir) a la junta que viene de esa empresa en persona (parte 4b). Como
        /// todas las juntas son la misma semana, se va a una sola: elegir una deja las demás por
        /// celular. La primera vez que alguien va, llega quien preside el directorio. False si no
        /// hay junta pendiente o ya no tienes acciones de esa empresa.
        /// </summary>
        public static bool GoInPerson(World world, ContentDatabase content, Character character, string instrumentId, bool go)
        {
            StockMeeting? meeting = Pending(world, character, instrumentId);
            if (meeting == null || (character.Portfolio?.Holding(instrumentId)?.Units ?? 0) <= 0)
            {
                return false;
            }

            if (go)
            {
                foreach (StockMeeting other in MarketOf(world, character)!.Meetings.Where(m => m.CharacterId == character.Id && !m.Held && m != meeting))
                {
                    other.InPerson = false;
                }

                if (ChairFor(world, content, character, instrumentId) == null)
                {
                    return false;
                }
            }

            meeting.InPerson = go;
            return true;
        }

        /// <summary>
        /// La junta a la que esa persona fue en persona esta semana (con acciones ese día), o null.
        /// Es la semana del momento con "fecha": "junta_accionistas".
        /// </summary>
        public static StockMeeting? InPersonNow(World world, Character character) =>
            MarketOf(world, character)?.Meetings.FirstOrDefault(m => m.CharacterId == character.Id && m.InPerson && m.Held && m.Units > 0
                && m.Date.TotalWeeks == world.Date.TotalWeeks);

        /// <summary>
        /// La junta en persona del momento que está pasando: la de esta semana o la de la semana
        /// pasada (la semana avanza apenas se detiene el tiempo, y el momento se decide después).
        /// </summary>
        public static StockMeeting? InPersonMoment(World world, Character character) =>
            MarketOf(world, character)?.Meetings.FirstOrDefault(m => m.CharacterId == character.Id && m.InPerson && m.Held && m.Units > 0
                && world.Date.TotalWeeks - m.Date.TotalWeeks >= 0 && world.Date.TotalWeeks - m.Date.TotalWeeks <= 1);

        /// <summary>
        /// Quien preside la junta a la que fuiste en persona: la de esta semana o, si no, la última
        /// a la que fuiste. Null si nunca fuiste o ya no está.
        /// </summary>
        public static Character? Chair(World world, Character character)
        {
            StockMarket? market = MarketOf(world, character);
            StockMeeting? meeting = InPersonMoment(world, character)
                ?? Of(world, character).FirstOrDefault(m => m.InPerson);
            return market == null || meeting == null ? null : ChairOf(world, market, meeting.InstrumentId);
        }

        /// <summary>Quien preside hoy el directorio de esa empresa, o null si todavía nadie lo conoce o ya no está.</summary>
        public static Character? ChairOf(World world, StockMarket market, string instrumentId) =>
            market.Quote(instrumentId)?.ChairId is int id && world.TryGetCharacter(id, out Character? chair) && chair.IsAlive ? chair : null;

        /// <summary>
        /// Quien preside el directorio de esa empresa. Si todavía nadie lo había conocido (o murió),
        /// llega ahora: una persona con nombre, que no trabaja en la empresa (es directora, no
        /// empleada). Null si la empresa no cotiza.
        /// </summary>
        public static Character? ChairFor(World world, ContentDatabase content, Character character, string instrumentId)
        {
            StockMarket? market = MarketOf(world, character);
            StockQuote? quote = market?.Quote(instrumentId);
            Company? company = quote == null ? null : world.CompanyById(quote.CompanyId);
            if (market == null || quote == null || company == null)
            {
                return null;
            }

            if (ChairOf(world, market, instrumentId) is Character chair)
            {
                return chair;
            }

            Character person = NewChair(world, content, company, world.Random.Fork("bolsa.presidencia." + instrumentId + "." + world.Date.TotalWeeks));
            quote.ChairId = person.Id;
            return person;
        }

        /// <summary>
        /// Pide la palabra en la junta a la que fue en persona esta semana: su pregunta queda en el
        /// acta. False si no está en una junta.
        /// </summary>
        public static bool Speak(World world, Character character, string question)
        {
            if (!Questions.Contains(question))
            {
                throw new ArgumentException($"'{question}' no es una pregunta de la junta (usa {string.Join(", ", Questions)}).", nameof(question));
            }

            StockMeeting? meeting = InPersonMoment(world, character);
            if (meeting == null)
            {
                return false;
            }

            meeting.Question = question;
            Meet(world, character);
            return true;
        }

        /// <summary>
        /// Saluda a quien preside el directorio después de la junta a la que fue en persona esta
        /// semana: desde ahí se conocen (sale en tu gente). Es el beneficio de ir en persona: conocer
        /// a alguien del directorio. False si no está en una junta.
        /// </summary>
        public static bool Greet(World world, Character character) => InPersonMoment(world, character) != null && Meet(world, character);

        /// <summary>
        /// La empresa (id del instrumento) cuyo directorio preside esa persona, o null. Para decir
        /// en tu gente de dónde la conoces.
        /// </summary>
        public static string? ChairedInstrument(World world, Character person)
        {
            string? country = person.Residence?.CountryId;
            StockMarket? market = country == null ? null : world.StockMarketOf(country);
            return market?.Quotes.Values.Where(q => q.ChairId == person.Id).Select(q => q.InstrumentId).OrderBy(id => id, StringComparer.Ordinal).FirstOrDefault();
        }

        /// <summary>Desde que hablaste en la junta o la saludaste, conoces a quien preside (y te conoce).</summary>
        private static bool Meet(World world, Character character)
        {
            if (!(Chair(world, character) is Character chair))
            {
                return false;
            }

            Life.RelationshipRules.Edit(world, character, chair).LastTogetherWeek = world.Date.TotalWeeks;
            Life.RelationshipRules.Edit(world, chair, character);
            return true;
        }

        private static Character NewChair(World world, ContentDatabase content, Company company, GameRandom random)
        {
            // Vive, como el gerente general, en la comuna de más altos ingresos de la ciudad principal.
            CountryDefinition country = content.GetCountry(company.CountryId);
            CityDefinition city = country.Cities[0];
            CommuneDefinition commune = city.Communes.OrderByDescending(c => c.HouseholdLevelMax).First();
            Sex sex = WorldFactory.RandomSex(random);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            int age = random.NextInt(ChairMinAge, ChairMaxAge + 1);
            Character person = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            person.Residence = new Residence(country.Id, city.Id, commune.Id);
            person.HouseholdLevel = commune.HouseholdLevelMax;
            Life.Diversity.AssignAtBirth(person, country, random);

            // Trabaja en algo que el juego no tiene (directorios): no busca pega ni tiene jefe.
            person.WorkStatus = WorkStatus.Working;
            world.AddCharacter(person);
            return person;
        }

        /// <summary>Qué parte de los votos de la empresa son esas acciones (0 si no se sabe cuántas tiene).</summary>
        public static double Share(StockMarketDefinition definition, string instrumentId, int units)
        {
            long outstanding = definition.Instrument(instrumentId)?.SharesOutstanding ?? 0;
            return outstanding <= 0 || units <= 0 ? 0 : units / (double)outstanding;
        }

        /// <summary>
        /// Con voto acumulativo, la parte de los votos que asegura una silla del directorio: más
        /// de 1 de cada (sillas + 1). Es aritmética: con 7 sillas, más de 1 de cada 8.
        /// </summary>
        public static double SeatShare(StockMeetingDefinition rules) => 1.0 / (rules.Seats + 1);

        private static StockMarket? MarketOf(World world, Character character) =>
            character.Residence?.CountryId is string country ? world.StockMarketOf(country) : null;
    }
}
