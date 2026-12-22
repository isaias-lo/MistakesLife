using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Worlds
{
    /// <summary>
    /// Todo el estado de una partida: fecha, personajes, diario y azar.
    /// La simulación solo cambia el mundo a través de los sistemas del ciclo semanal.
    /// </summary>
    public sealed class World
    {
        private readonly Dictionary<int, Character> _characters = new Dictionary<int, Character>();
        private readonly List<JournalEntry> _journal = new List<JournalEntry>();
        private readonly List<PendingEvent> _pendingEvents = new List<PendingEvent>();
        private readonly List<PendingEvent> _cards = new List<PendingEvent>();
        private readonly List<EventRecord> _eventHistory = new List<EventRecord>();
        private readonly List<int> _formerPlayers = new List<int>();
        private readonly List<NewsRecord> _news = new List<NewsRecord>();
        private readonly List<Courts.CourtCase> _courtCases = new List<Courts.CourtCase>();
        private readonly Dictionary<string, Scripting.Value> _lawChanges = new Dictionary<string, Scripting.Value>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, Economy.CountryEconomy> _economies = new SortedDictionary<string, Economy.CountryEconomy>(StringComparer.Ordinal);
        private int _nextCharacterId = 1;

        public World(ulong seed)
            : this(seed, GameDate.Start)
        {
        }

        /// <summary>Crea un mundo que empieza en una fecha dada (para que haya pasado: padres, abuelos).</summary>
        public World(ulong seed, GameDate startDate)
            : this(seed, startDate, seed)
        {
        }

        /// <summary>Crea un mundo con el azar en un estado dado (al cargar una partida).</summary>
        internal World(ulong seed, GameDate date, ulong randomState)
        {
            Seed = seed;
            Random = GameRandom.FromState(randomState);
            Date = date;
        }

        /// <summary>Semilla de azar de la partida. Con ella se repite la vida exacta.</summary>
        public ulong Seed { get; }

        /// <summary>Generador de azar principal de la partida.</summary>
        public GameRandom Random { get; }

        public GameDate Date { get; private set; }

        /// <summary>Id del personaje que controla el jugador.</summary>
        public int PlayerId { get; private set; }

        public Character Player => GetCharacter(PlayerId);

        public IReadOnlyCollection<Character> Characters => _characters.Values;

        public IReadOnlyList<JournalEntry> Journal => _journal;

        /// <summary>Todas las semillas (consecuencias diferidas) del mundo.</summary>
        public SeedBook Seeds { get; } = new SeedBook();

        /// <summary>Eventos que esperan que el jugador elija una opción.</summary>
        public IReadOnlyList<PendingEvent> PendingEvents => _pendingEvents;

        /// <summary>
        /// Las decisiones chicas del mes que esperan como cartas (D15-7, idea 17): no detienen el
        /// tiempo; se responden al cerrar el mes. En el orden en que llegaron.
        /// </summary>
        public IReadOnlyList<PendingEvent> Cards => _cards;

        /// <summary>La forma de vivir de la partida (P4a): Vida intensa o Vida ágil.</summary>
        public LifePace Pace { get; internal set; }

        /// <summary>
        /// La forma de vivir que el jugador eligió en Configuración y que rige al cerrar el año
        /// (mientras tanto la carpeta muestra el timbre PENDIENTE); null si no hay cambio esperando.
        /// </summary>
        public LifePace? NextPace { get; internal set; }

        /// <summary>
        /// Desde los 18 (P4d): la fecha en que el jugador tomó su vida, al empezar el último año del colegio,
        /// después de que el simulador vivió su infancia. Null si la vive desde que nace.
        /// </summary>
        public GameDate? TookOverDate { get; internal set; }

        /// <summary>
        /// Mientras el simulador vive la infancia (Desde los 18): todo lo del jugador lo decide la costumbre,
        /// según sus rasgos. No se guarda: solo dura lo que tarda <c>LifeSession.LiveChildhood</c>.
        /// </summary>
        internal bool LivingChildhood { get; set; }

        /// <summary>
        /// Los momentos de rutina que el jugador decide él mismo aunque viva en Vida ágil ("Decido yo desde
        /// ahora", idea 39): la costumbre no los toma y detienen el tiempo.
        /// </summary>
        public IReadOnlyCollection<string> DecideYourself => _decideYourself;

        /// <summary>
        /// Las personas que el jugador marcó con una estrella (pausa por persona, idea 45): todo lo que pasa
        /// con ellas detiene el tiempo, aunque sea rutina.
        /// </summary>
        public IReadOnlyCollection<int> PausePeople => _pausePeople;

        /// <summary>
        /// Las partes de la vida que el jugador apagó en "Qué te detiene el tiempo" (Configuración, boceto CF4):
        /// sus momentos de rutina los decide la costumbre y llegan igual al diario. Los momentos clave detienen siempre.
        /// </summary>
        public IReadOnlyCollection<string> QuietTopics => _quietTopics;

        private readonly HashSet<string> _quietTopics = new HashSet<string>();

        /// <summary>Apaga o enciende una parte de la vida en "Qué te detiene el tiempo".</summary>
        internal void SetQuietTopic(string topic, bool quiet)
        {
            if (quiet)
            {
                _quietTopics.Add(topic);
            }
            else
            {
                _quietTopics.Remove(topic);
            }
        }

        private readonly HashSet<string> _decideYourself = new HashSet<string>();
        private readonly HashSet<int> _pausePeople = new HashSet<int>();

        /// <summary>Marca o desmarca un momento como "Decido yo desde ahora".</summary>
        internal void SetDecideYourself(string eventId, bool yourself)
        {
            if (yourself)
            {
                _decideYourself.Add(eventId);
            }
            else
            {
                _decideYourself.Remove(eventId);
            }
        }

        /// <summary>Pone o quita la estrella de una persona.</summary>
        internal void SetPausePerson(int personId, bool pause)
        {
            if (pause)
            {
                _pausePeople.Add(personId);
            }
            else
            {
                _pausePeople.Remove(personId);
            }
        }

        /// <summary>Eventos ya vividos.</summary>
        public IReadOnlyList<EventRecord> EventHistory => _eventHistory;

        /// <summary>Cuántas veces le pasó ya un evento a un personaje con una persona (o sin nadie, si es null).</summary>
        public int TimesHappened(string eventId, int characterId, int? personId)
        {
            int count = 0;
            foreach (EventRecord record in _eventHistory)
            {
                if (record.EventId == eventId && record.CharacterId == characterId && record.PersonId == personId)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Cuántas veces le pasó antes al personaje, como lo cuenta el evento: con esa persona si
        /// es <c>por_persona</c>, o en toda su vida si no.
        /// </summary>
        public int TimesHappened(EventDefinition definition, int characterId, int? personId) =>
            definition.PerPerson ? TimesHappened(definition.Id, characterId, personId) : TimesHappened(definition.Id, characterId);

        /// <summary>Cuántas veces le pasó ya un evento a un personaje (según el historial).</summary>
        public int TimesHappened(string eventId, int characterId)
        {
            int count = 0;
            foreach (EventRecord record in _eventHistory)
            {
                if (record.EventId == eventId && record.CharacterId == characterId)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Las noticias del mundo, de la más antigua a la más nueva.</summary>
        public IReadOnlyList<NewsRecord> News => _news;

        /// <summary>
        /// La última vez que pasó una noticia en un país, vista desde una ciudad: cuenta
        /// la del país entero y la de esa ciudad (no la de otra ciudad). Null si nunca pasó.
        /// </summary>
        public NewsRecord? LastNews(string newsId, string countryId, string? cityId)
        {
            for (int i = _news.Count - 1; i >= 0; i--)
            {
                NewsRecord record = _news[i];
                if (record.NewsId == newsId && record.CountryId == countryId && (record.CityId == null || record.CityId == cityId))
                {
                    return record;
                }
            }

            return null;
        }

        /// <summary>Cuántas veces pasó una noticia en un país (para elegir otro titular cuando se repite).</summary>
        public int TimesNews(string newsId, string countryId)
        {
            int count = 0;
            foreach (NewsRecord record in _news)
            {
                if (record.NewsId == newsId && record.CountryId == countryId)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Semanas que el mundo recuerda las noticias (12 años): más que la espera más
        /// larga de una noticia (10 años), y así el guardado de una vida larga sigue liviano.
        /// </summary>
        public const int NewsMemoryWeeks = 12 * Time.GameDate.WeeksPerYear;

        internal void AddNews(NewsRecord record)
        {
            _news.Add(record);
            _news.RemoveAll(n => record.Date.WeeksSince(n.Date) > NewsMemoryWeeks);
        }

        /// <summary>Las causas judiciales del mundo (abiertas y terminadas), de la más antigua a la más nueva.</summary>
        public IReadOnlyList<Courts.CourtCase> CourtCases => _courtCases;

        /// <summary>
        /// La causa de ese tipo de un personaje: la abierta si hay, si no la última que
        /// terminó. Null si nunca tuvo una.
        /// </summary>
        public Courts.CourtCase? CourtCaseOf(int ownerId, string typeId)
        {
            Courts.CourtCase? last = null;
            foreach (Courts.CourtCase courtCase in _courtCases)
            {
                if (courtCase.OwnerId == ownerId && courtCase.TypeId == typeId)
                {
                    if (courtCase.IsOpen)
                    {
                        return courtCase;
                    }

                    last = courtCase;
                }
            }

            return last;
        }

        /// <summary>
        /// Abre una causa con un RIT nuevo: la letra del tribunal, un número que crece
        /// con cada causa de la partida y el año en que entró, como "C-1532-81".
        /// </summary>
        internal Courts.CourtCase OpenCourtCase(string typeId, string ritPrefix, int ownerId, int? otherPartyId)
        {
            int id = _courtCases.Count == 0 ? 1 : _courtCases[_courtCases.Count - 1].Id + 1;
            string rit = $"{ritPrefix}-{1000 + (id * 137) % 9000}-{Date.Year}";
            var courtCase = new Courts.CourtCase(id, typeId, rit, ownerId, otherPartyId, Date);
            _courtCases.Add(courtCase);
            return courtCase;
        }

        /// <summary>Para leer un guardado.</summary>
        internal void AddCourtCase(Courts.CourtCase courtCase) => _courtCases.Add(courtCase);

        internal void AddPendingEvent(PendingEvent pending) => _pendingEvents.Add(pending);

        internal void RemovePendingEvent(PendingEvent pending) => _pendingEvents.Remove(pending);

        private static bool Contains(IReadOnlyList<PendingEvent> list, PendingEvent pending)
        {
            foreach (PendingEvent item in list)
            {
                if (ReferenceEquals(item, pending))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Deja los momentos que esperan en este orden (el primero es el que se vive ahora).</summary>
        internal void OrderPendingEvents(IReadOnlyList<PendingEvent> order)
        {
            var rest = new List<PendingEvent>();
            foreach (PendingEvent pending in _pendingEvents)
            {
                if (!Contains(order, pending))
                {
                    rest.Add(pending);
                }
            }

            var first = new List<PendingEvent>();
            foreach (PendingEvent pending in order)
            {
                if (_pendingEvents.Contains(pending) && !first.Contains(pending))
                {
                    first.Add(pending);
                }
            }

            _pendingEvents.Clear();
            _pendingEvents.AddRange(first);
            _pendingEvents.AddRange(rest);
        }

        internal void AddCard(PendingEvent card) => _cards.Add(card);

        internal void RemoveCard(PendingEvent card) => _cards.Remove(card);

        internal void RecordEvent(EventRecord record) => _eventHistory.Add(record);

        /// <summary>El próximo id de personaje (para guardar la partida).</summary>
        internal int NextCharacterIdValue => _nextCharacterId;

        /// <summary>Todos los cambios de leyes, con clave "país|ley" (para guardar la partida).</summary>
        internal IReadOnlyDictionary<string, Scripting.Value> LawChanges => _lawChanges;

        /// <summary>Repone lo que no se puede reconstruir paso a paso (al cargar una partida).</summary>
        internal void RestoreState(int playerId, int nextCharacterId, IEnumerable<int> formerPlayers)
        {
            PlayerId = playerId;
            _nextCharacterId = nextCharacterId;
            _formerPlayers.Clear();
            _formerPlayers.AddRange(formerPlayers);
        }

        /// <summary>Repone un cambio de ley con su clave "país|ley" (al cargar una partida).</summary>
        internal void RestoreLawChange(string key, Scripting.Value value) => _lawChanges[key] = value;

        /// <summary>Repone una línea del diario tal como se guardó (al cargar una partida).</summary>
        internal void RestoreJournal(JournalEntry entry) => _journal.Add(entry);

        /// <summary>Entrega un id nuevo, que nunca se repite en este mundo.</summary>
        public int NextCharacterId() => _nextCharacterId++;

        public void AddCharacter(Character character)
        {
            if (character == null)
            {
                throw new ArgumentNullException(nameof(character));
            }

            if (_characters.ContainsKey(character.Id))
            {
                throw new InvalidOperationException($"Ya existe un personaje con id {character.Id}.");
            }

            _characters.Add(character.Id, character);
        }

        public Character GetCharacter(int id)
        {
            if (!_characters.TryGetValue(id, out Character? character))
            {
                throw new KeyNotFoundException($"No existe el personaje {id}.");
            }

            return character;
        }

        public bool TryGetCharacter(int id, [MaybeNullWhen(false)] out Character character)
        {
            return _characters.TryGetValue(id, out character);
        }

        /// <summary>Hijos de un personaje (vivos o no), del mayor al menor.</summary>
        public IReadOnlyList<Character> ChildrenOf(int parentId)
        {
            var children = new List<Character>();
            foreach (Character character in _characters.Values)
            {
                if (character.IsChildOf(parentId))
                {
                    children.Add(character);
                }
            }

            children.Sort((a, b) => a.BirthDate.TotalWeeks != b.BirthDate.TotalWeeks ? a.BirthDate.TotalWeeks.CompareTo(b.BirthDate.TotalWeeks) : a.Id.CompareTo(b.Id));
            return children;
        }

        public void SetPlayer(int characterId)
        {
            GetCharacter(characterId);
            if (PlayerId != 0 && PlayerId != characterId)
            {
                _formerPlayers.Add(PlayerId);
            }

            PlayerId = characterId;
        }

        /// <summary>
        /// Los personajes que el jugador controló antes (el linaje), del primero
        /// al último. Siguen en el mundo: lo que hicieron queda en la historia.
        /// </summary>
        public IReadOnlyList<int> FormerPlayers => _formerPlayers;

        /// <summary>
        /// Cambia una ley de un país durante la partida (por ejemplo, un evento
        /// histórico que la aprueba). Desde ahora vale para todos en ese país.
        /// </summary>
        public void ChangeLaw(string countryId, string lawId, Scripting.Value value) => _lawChanges[countryId + "|" + lawId] = value;

        /// <summary>El valor de una ley si cambió durante la partida.</summary>
        public bool TryGetChangedLaw(string countryId, string lawId, out Scripting.Value value) =>
            _lawChanges.TryGetValue(countryId + "|" + lawId, out value);

        /// <summary>La economía de un país durante la partida (precios e inflación), o null si el país no tiene datos de economía.</summary>
        public Economy.CountryEconomy? EconomyOf(string countryId) =>
            _economies.TryGetValue(countryId, out Economy.CountryEconomy? economy) ? economy : null;

        /// <summary>Las economías de todos los países, ordenadas por id.</summary>
        public IEnumerable<Economy.CountryEconomy> Economies => _economies.Values;

        private readonly SortedDictionary<int, Economy.Company> _companies = new SortedDictionary<int, Economy.Company>();

        /// <summary>Las empresas que conoce el mundo (abiertas y quebradas), por número.</summary>
        public IReadOnlyCollection<Economy.Company> Companies => _companies.Values;

        internal int NextCompanyIdValue { get; set; } = 1;

        internal Economy.Company CreateCompany(string countryId, string careerId, string sizeId, string? nameId)
        {
            var company = new Economy.Company(NextCompanyIdValue++, countryId, careerId, sizeId, nameId, Date);
            _companies.Add(company.Id, company);
            return company;
        }

        internal void RestoreCompany(Economy.Company company)
        {
            _companies.Add(company.Id, company);
            NextCompanyIdValue = Math.Max(NextCompanyIdValue, company.Id + 1);
        }

        /// <summary>La empresa con ese número, o null si no existe.</summary>
        public Economy.Company? CompanyById(int? id) =>
            id.HasValue && _companies.TryGetValue(id.Value, out Economy.Company? company) ? company : null;

        internal void AddEconomy(Economy.CountryEconomy economy) => _economies.Add(economy.CountryId, economy);

        private readonly SortedDictionary<string, Economy.StockMarket> _stockMarkets = new SortedDictionary<string, Economy.StockMarket>(StringComparer.Ordinal);

        /// <summary>Las bolsas de los países que tienen una (la app Mercado), ordenadas por país.</summary>
        public IEnumerable<Economy.StockMarket> StockMarkets => _stockMarkets.Values;

        /// <summary>La bolsa de un país, o null si todavía no existe.</summary>
        public Economy.StockMarket? StockMarketOf(string countryId) =>
            _stockMarkets.TryGetValue(countryId, out Economy.StockMarket? market) ? market : null;

        internal void AddStockMarket(Economy.StockMarket market) => _stockMarkets.Add(market.CountryId, market);

        /// <summary>Generación del jugador actual: 1 para el primero, 2 para su hijo, etc.</summary>
        public int Generation => _formerPlayers.Count + 1;

        public void WriteJournal(int characterId, string textKey)
        {
            _journal.Add(new JournalEntry(Date, characterId, textKey));
        }

        /// <summary>Avanza la fecha una semana. Solo lo llama el ciclo semanal.</summary>
        internal void AdvanceWeek()
        {
            Date = Date.AddWeeks(1);
        }
    }
}
