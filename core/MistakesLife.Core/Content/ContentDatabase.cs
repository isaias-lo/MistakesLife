using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Todo el contenido cargado de los paquetes: países, carreras, eventos, semillas y textos.
    /// Se llena con Add* y se cierra con Build(), que lee las condiciones y
    /// revisa que todo esté bien antes de jugar.
    /// </summary>
    public sealed class ContentDatabase
    {
        /// <summary>Las clases de las comunas y las viviendas de Dónde vives (D7a).</summary>
        public static readonly string[] HousingClasses = { "baja", "media", "alta" };

        private readonly SortedDictionary<string, EventDefinition> _events = new SortedDictionary<string, EventDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, SeedTypeDefinition> _seedTypes = new SortedDictionary<string, SeedTypeDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, NewsDefinition> _news = new SortedDictionary<string, NewsDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CourtCaseDefinition> _courtCases = new SortedDictionary<string, CourtCaseDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ChapterTitleDefinition> _chapterTitles = new SortedDictionary<string, ChapterTitleDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ChildhoodMemoryDefinition> _childhoodMemories = new SortedDictionary<string, ChildhoodMemoryDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, SceneObjectDefinition> _sceneObjects = new SortedDictionary<string, SceneObjectDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ActivityDefinition> _activities = new SortedDictionary<string, ActivityDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ActionDefinition> _actions = new SortedDictionary<string, ActionDefinition>(StringComparer.Ordinal);
        private readonly List<MapPlaceDefinition> _mapPlaces = new List<MapPlaceDefinition>();
        private readonly List<QuestionSetDefinition> _questionSets = new List<QuestionSetDefinition>();
        private readonly SortedDictionary<string, WishDefinition> _wishes = new SortedDictionary<string, WishDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, AppDefinition> _apps = new SortedDictionary<string, AppDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, MailDefinition> _mails = new SortedDictionary<string, MailDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, DiagnosisDefinition> _diagnoses = new SortedDictionary<string, DiagnosisDefinition>(StringComparer.Ordinal);
        private readonly List<HealthRiskDefinition> _healthRisks = new List<HealthRiskDefinition>();
        private readonly List<HealthPlaceDefinition> _healthPlaces = new List<HealthPlaceDefinition>();
        private readonly List<CommuneHealthDefinition> _communeHealth = new List<CommuneHealthDefinition>();
        private readonly List<SickLeaveRulesDefinition> _sickLeaveRules = new List<SickLeaveRulesDefinition>();
        private readonly List<TherapyRulesDefinition> _therapyRules = new List<TherapyRulesDefinition>();
        private readonly List<FertilityCareDefinition> _fertilityCare = new List<FertilityCareDefinition>();
        private readonly List<DisabilityRulesDefinition> _disabilityRules = new List<DisabilityRulesDefinition>();
        private readonly List<MedicineDefinition> _medicines = new List<MedicineDefinition>();
        private readonly Dictionary<string, List<MailDefinition>> _mailsByJournal = new Dictionary<string, List<MailDefinition>>(StringComparer.Ordinal);
        private readonly List<MailDefinition> _periodicMails = new List<MailDefinition>();
        private readonly SortedDictionary<string, ChatDefinition> _chats = new SortedDictionary<string, ChatDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, GroupMessageDefinition> _groupMessages = new SortedDictionary<string, GroupMessageDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, GroupRequestDefinition> _groupRequests = new SortedDictionary<string, GroupRequestDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<ChatDefinition>> _chatsByJournal = new Dictionary<string, List<ChatDefinition>>(StringComparer.Ordinal);
        private readonly List<ChatDefinition> _randomChats = new List<ChatDefinition>();
        private readonly SortedDictionary<string, MiTuboCategoryDefinition> _miTuboCategories = new SortedDictionary<string, MiTuboCategoryDefinition>(StringComparer.Ordinal);

        private readonly SortedDictionary<string, MiTuboChannelDefinition> _miTuboChannels = new SortedDictionary<string, MiTuboChannelDefinition>(StringComparer.Ordinal);

        private readonly SortedDictionary<string, MiTuboPeopleVideoDefinition> _miTuboPeopleVideos = new SortedDictionary<string, MiTuboPeopleVideoDefinition>(StringComparer.Ordinal);

        private readonly SortedDictionary<string, MiTuboIdeaDefinition> _miTuboIdeas = new SortedDictionary<string, MiTuboIdeaDefinition>(StringComparer.Ordinal);

        private readonly SortedDictionary<string, MiTuboCommentDefinition> _miTuboComments = new SortedDictionary<string, MiTuboCommentDefinition>(StringComparer.Ordinal);

        private readonly SortedDictionary<string, InstantPhotoDefinition> _instantPhotos = new SortedDictionary<string, InstantPhotoDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CallQuestionDefinition> _callQuestions = new SortedDictionary<string, CallQuestionDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<InstantPhotoDefinition>> _instantPhotosByJournal = new Dictionary<string, List<InstantPhotoDefinition>>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, FlechazoInterestDefinition> _flechazoInterests = new SortedDictionary<string, FlechazoInterestDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ChatOpenerDefinition> _chatOpeners = new SortedDictionary<string, ChatOpenerDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CountryDefinition> _countries = new SortedDictionary<string, CountryDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CareerDefinition> _careers = new SortedDictionary<string, CareerDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, CareerLevelDefinition> _careerLevels = new Dictionary<string, CareerLevelDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, CareerAreaDefinition> _careerAreas = new Dictionary<string, CareerAreaDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, CareerPositionDefinition> _careerPositions = new Dictionary<string, CareerPositionDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, CareerTaskDefinition> _careerTasks = new Dictionary<string, CareerTaskDefinition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, Dictionary<string, string>> _texts = new SortedDictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        private readonly List<ContentError> _errors = new List<ContentError>();
        private bool _built;

        /// <summary>
        /// Mientras se lee un evento del paquete de un país, ese país: sus condiciones
        /// y efectos solo se revisan contra él (los demás países no tienen por qué
        /// definir sus deudas o leyes). Null: se revisan contra todos.
        /// </summary>
        private CountryDefinition? _checkedCountry;

        public IEnumerable<EventDefinition> Events => _events.Values;

        public IEnumerable<SeedTypeDefinition> SeedTypes => _seedTypes.Values;

        /// <summary>Los objetos de la escena 3D que dependen de la vida del jugador, ordenados por id.</summary>
        public IEnumerable<SceneObjectDefinition> SceneObjects => _sceneObjects.Values;

        /// <summary>Los títulos de capítulo que pueden dar las líneas del diario (chapters/).</summary>
        public IEnumerable<ChapterTitleDefinition> ChapterTitles => _chapterTitles.Values;

        /// <summary>El título que puede dar al año esa línea del diario, o null si no da ninguno.</summary>
        public ChapterTitleDefinition? ChapterTitleFor(string journalKey) =>
            _chapterTitles.TryGetValue(journalKey, out ChapterTitleDefinition? definition) ? definition : null;

        /// <summary>Cómo se cuentan en "Tus 17 años" las cosas que pasaron en la infancia (infancia/).</summary>
        public IEnumerable<ChildhoodMemoryDefinition> ChildhoodMemories => _childhoodMemories.Values;

        /// <summary>Cómo se cuenta esa línea del diario o esa semilla en "Tus 17 años", o null si no tiene texto propio.</summary>
        public ChildhoodMemoryDefinition? ChildhoodMemoryFor(string source) =>
            _childhoodMemories.TryGetValue(source, out ChildhoodMemoryDefinition? definition) ? definition : null;

        /// <summary>Las noticias del mundo, ordenadas por id.</summary>
        public IEnumerable<NewsDefinition> News => _news.Values;

        public bool TryGetNews(string id, out NewsDefinition? definition) => _news.TryGetValue(id, out definition);

        /// <summary>Los tipos de causa judicial de todos los paquetes (carpeta courts/).</summary>
        public IEnumerable<CourtCaseDefinition> CourtCases => _courtCases.Values;

        public bool TryGetCourtCase(string id, out CourtCaseDefinition? definition) => _courtCases.TryGetValue(id, out definition);

        public IEnumerable<CountryDefinition> Countries => _countries.Values;

        /// <summary>Lo que se puede poner en el horario, ordenado por id.</summary>
        public IEnumerable<ActivityDefinition> Activities => _activities.Values;

        public ActivityDefinition? Activity(string id) => _activities.TryGetValue(id, out ActivityDefinition? activity) ? activity : null;

        /// <summary>Lo que se puede hacer con el tiempo parado (acciones/), por id.</summary>
        public IEnumerable<ActionDefinition> Actions => _actions.Values;

        /// <summary>Las preguntas de la mini entrevista por teléfono (llamadas/, D15-3e), por id.</summary>
        public IEnumerable<CallQuestionDefinition> CallQuestions => _callQuestions.Values;

        /// <summary>Las preguntas de la mini entrevista por teléfono de ese tipo ("motivo", "error" o "general").</summary>
        public IReadOnlyList<CallQuestionDefinition> CallQuestionsOfKind(string kind) =>
            _callQuestions.Values.Where(q => q.Kind == kind).ToList();

        /// <summary>Las preguntas de estudio de todos los ramos y cursos (preguntas/, D5a).</summary>
        public IEnumerable<QuestionSetDefinition> QuestionSets => _questionSets;

        /// <summary>Las preguntas de ese ramo en ese curso de la etapa; null si no hay.</summary>
        /// <summary>El tema de preguntas con ese id (de cualquier ramo); null si no existe.</summary>
        public QuestionUnitDefinition? QuestionUnit(string unitId) =>
            _questionSets.SelectMany(s => s.Units).FirstOrDefault(u => u.Id == unitId);

        public QuestionSetDefinition? QuestionSet(string stageId, int level, string subjectId) =>
            _questionSets.Find(q => q.StageId == stageId && q.Level == level && q.SubjectId == subjectId);

        public ActionDefinition? Action(string id) => _actions.TryGetValue(id, out ActionDefinition? action) ? action : null;

        /// <summary>Los lugares del mapa de tu barrio (barrio/, D5c2), en el orden de los paquetes.</summary>
        public IReadOnlyList<MapPlaceDefinition> MapPlaces => _mapPlaces;

        /// <summary>El lugar del mapa con ese id; null si no existe.</summary>
        public MapPlaceDefinition? MapPlace(string id) => _mapPlaces.Find(p => p.Id == id);

        /// <summary>Lo que un personaje puede querer en una etapa (carpeta deseos/), ordenado por id.</summary>
        public IEnumerable<WishDefinition> Wishes => _wishes.Values;

        public WishDefinition? Wish(string id) => _wishes.TryGetValue(id, out WishDefinition? wish) ? wish : null;

        /// <summary>Las apps del celular, ordenadas por id.</summary>
        public IEnumerable<AppDefinition> Apps => _apps.Values;

        /// <summary>Los correos que pueden llegar, ordenados por id.</summary>
        public IEnumerable<MailDefinition> Mails => _mails.Values;

        /// <summary>La app con ese id, o null.</summary>
        public AppDefinition? App(string id) => _apps.TryGetValue(id, out AppDefinition? app) ? app : null;

        /// <summary>Los diagnósticos que puede tener una ficha médica (salud/, D8-1), en orden de id.</summary>
        public IEnumerable<DiagnosisDefinition> Diagnoses => _diagnoses.Values;

        /// <summary>El diagnóstico con ese id, o null.</summary>
        public DiagnosisDefinition? Diagnosis(string id) => _diagnoses.TryGetValue(id, out DiagnosisDefinition? diagnosis) ? diagnosis : null;

        /// <summary>Los lugares donde atenderse (salud/ de un país, D8-1b), en el orden de los paquetes.</summary>
        public IReadOnlyList<HealthPlaceDefinition> HealthPlaces => _healthPlaces;

        /// <summary>La salud de esa comuna (salud/ de un país, D8-1b), o null si no tiene datos.</summary>
        public CommuneHealthDefinition? CommuneHealth(string communeId) => _communeHealth.Find(c => c.CommuneId == communeId);

        /// <summary>Cómo funcionan las licencias médicas en ese país (D8-2a), o null si todavía no las tiene.</summary>
        public SickLeaveRulesDefinition? SickLeaveRules(string countryId) => _sickLeaveRules.Find(r => r.CountryId == countryId);

        /// <summary>Cómo se llega a un embarazo y cómo sigue (D8-5a, packs/base/salud/), o null si los paquetes no lo traen.</summary>
        public FertilityDefinition? Fertility { get; private set; }

        /// <summary>Cómo funciona la terapia con psicóloga en ese país (D8-4a), o null si su paquete no la trae.</summary>
        public TherapyRulesDefinition? TherapyRules(string countryId) => _therapyRules.Find(r => r.CountryId == countryId);

        /// <summary>Los tratamientos de fertilidad de un país (D8-5b), o null.</summary>
        public FertilityCareDefinition? FertilityCare(string countryId) => _fertilityCare.Find(r => r.CountryId == countryId);

        /// <summary>Cómo funciona la pensión de invalidez en ese país (D8-3a), o null si su paquete no la trae.</summary>
        public DisabilityRulesDefinition? DisabilityRules(string countryId) => _disabilityRules.Find(r => r.CountryId == countryId);

        /// <summary>Un remedio en las farmacias de un país (D8-E1c), o null si ese país no lo tiene con precio.</summary>
        public MedicineDefinition? Medicine(string countryId, string medicineId) => _medicines.Find(m => m.CountryId == countryId && m.Id == medicineId);

        /// <summary>Los riesgos por hábitos de la ficha médica (salud/, D8-1), en el orden de los paquetes.</summary>
        public IReadOnlyList<HealthRiskDefinition> HealthRisks => _healthRisks;

        /// <summary>El correo con ese id, o null.</summary>
        public MailDefinition? Mail(string id) => _mails.TryGetValue(id, out MailDefinition? mail) ? mail : null;

        /// <summary>Los correos que llegan cuando se anota esa línea en el diario (ordenados por id).</summary>
        /// <summary>Los correos periódicos (con "cada"), en orden de id.</summary>
        public IReadOnlyList<MailDefinition> PeriodicMails => _periodicMails;

        public IReadOnlyList<MailDefinition> MailsForJournal(string journalKey) =>
            _mailsByJournal.TryGetValue(journalKey, out List<MailDefinition>? mails) ? mails : (IReadOnlyList<MailDefinition>)Array.Empty<MailDefinition>();

        /// <summary>Los mensajes de Mensajito que pueden llegar, ordenados por id.</summary>
        public IEnumerable<ChatDefinition> Chats => _chats.Values;

        /// <summary>Los mensajes del grupo de la familia (packs/*/grupo/), por id.</summary>
        public IEnumerable<GroupMessageDefinition> GroupMessages => _groupMessages.Values;

        public GroupMessageDefinition? GroupMessage(string id) => _groupMessages.TryGetValue(id, out GroupMessageDefinition? message) ? message : null;

        /// <summary>Los motivos para pedir cambiar el fin de semana (packs/*/grupo_pedir/), por id.</summary>
        public IEnumerable<GroupRequestDefinition> GroupRequests => _groupRequests.Values;

        /// <summary>El mensaje de Mensajito con ese id, o null.</summary>
        public ChatDefinition? Chat(string id) => _chats.TryGetValue(id, out ChatDefinition? chat) ? chat : null;

        /// <summary>Los mensajes que alguien puede mandar cuando el jugador anota esa línea en su diario (ordenados por id).</summary>
        public IReadOnlyList<ChatDefinition> ChatsForJournal(string journalKey) =>
            _chatsByJournal.TryGetValue(journalKey, out List<ChatDefinition>? chats) ? chats : (IReadOnlyList<ChatDefinition>)Array.Empty<ChatDefinition>();

        /// <summary>Lo que el jugador puede escribir primero por Mensajito, ordenado por id.</summary>
        public IEnumerable<ChatOpenerDefinition> ChatOpeners => _chatOpeners.Values;

        /// <summary>Lo que el jugador puede escribir con ese id, o null.</summary>
        public ChatOpenerDefinition? ChatOpener(string id) => _chatOpeners.TryGetValue(id, out ChatOpenerDefinition? opener) ? opener : null;

        /// <summary>Los mensajes que llegan de vez en cuando ("probabilidad"), en orden de id.</summary>
        public IReadOnlyList<ChatDefinition> RandomChats => _randomChats;

        /// <summary>Las categorías de videos de MiTubo (packs/*/mitubo/), en orden de id.</summary>
        public IEnumerable<MiTuboCategoryDefinition> MiTuboCategories => _miTuboCategories.Values;

        /// <summary>La categoría de MiTubo con ese id, o null.</summary>
        public MiTuboCategoryDefinition? MiTuboCategory(string id) => _miTuboCategories.TryGetValue(id, out MiTuboCategoryDefinition? category) ? category : null;

        /// <summary>Los canales de MiTubo de desconocidos, en orden de id.</summary>
        public IEnumerable<MiTuboChannelDefinition> MiTuboChannels => _miTuboChannels.Values;

        /// <summary>El canal de MiTubo con ese id, o null.</summary>
        public MiTuboChannelDefinition? MiTuboChannel(string id) => _miTuboChannels.TryGetValue(id, out MiTuboChannelDefinition? channel) ? channel : null;

        /// <summary>Los videos que puede subir tu gente, en orden de id.</summary>
        public IEnumerable<MiTuboPeopleVideoDefinition> MiTuboPeopleVideos => _miTuboPeopleVideos.Values;

        /// <summary>El video de tu gente con ese id, o null.</summary>
        public MiTuboPeopleVideoDefinition? MiTuboPeopleVideo(string id) => _miTuboPeopleVideos.TryGetValue(id, out MiTuboPeopleVideoDefinition? video) ? video : null;

        /// <summary>Las cartas de idea para grabar en tu canal de MiTubo, en orden de id.</summary>
        public IEnumerable<MiTuboIdeaDefinition> MiTuboIdeas => _miTuboIdeas.Values;

        /// <summary>La carta de idea de MiTubo con ese id, o null.</summary>
        public MiTuboIdeaDefinition? MiTuboIdea(string id) => _miTuboIdeas.TryGetValue(id, out MiTuboIdeaDefinition? idea) ? idea : null;

        /// <summary>Los comentarios que deja la gente en MiTubo, en orden de id.</summary>
        public IEnumerable<MiTuboCommentDefinition> MiTuboComments => _miTuboComments.Values;

        /// <summary>Las fotos de Instante de los paquetes (packs/*/instante/).</summary>
        public IEnumerable<InstantPhotoDefinition> InstantPhotos => _instantPhotos.Values;

        /// <summary>La foto de Instante con ese id, o null.</summary>
        public InstantPhotoDefinition? InstantPhoto(string id) => _instantPhotos.TryGetValue(id, out InstantPhotoDefinition? photo) ? photo : null;

        /// <summary>Los gustos de los perfiles de Flechazo (packs/*/flechazo/), en orden de id.</summary>
        public IReadOnlyList<FlechazoInterestDefinition> FlechazoInterests => _flechazoInterests.Values.ToList();

        /// <summary>El gusto de Flechazo con ese id, o null.</summary>
        public FlechazoInterestDefinition? FlechazoInterest(string id) =>
            _flechazoInterests.TryGetValue(id, out FlechazoInterestDefinition? interest) ? interest : null;

        /// <summary>Las fotos de Instante que deja lista para subir esa línea del diario.</summary>
        public IReadOnlyList<InstantPhotoDefinition> InstantPhotosForJournal(string journalKey) =>
            _instantPhotosByJournal.TryGetValue(journalKey, out List<InstantPhotoDefinition>? photos) ? photos : (IReadOnlyList<InstantPhotoDefinition>)Array.Empty<InstantPhotoDefinition>();

        /// <summary>Las carreras, ordenadas por id.</summary>
        public IEnumerable<CareerDefinition> Careers => _careers.Values;

        public CareerDefinition GetCareer(string id) =>
            _careers.TryGetValue(id, out CareerDefinition? career) ? career : throw new KeyNotFoundException($"No existe la carrera '{id}'.");

        public CareerLevelDefinition GetCareerLevel(string id) =>
            _careerLevels.TryGetValue(id, out CareerLevelDefinition? level) ? level : throw new KeyNotFoundException($"No existe el nivel de carrera '{id}'.");

        /// <summary>Si existe ese nivel de carrera.</summary>
        public bool HasCareerLevel(string id) => _careerLevels.ContainsKey(id);

        /// <summary>Si existe esa carrera.</summary>
        public bool HasCareer(string id) => _careers.ContainsKey(id);

        public CareerAreaDefinition GetCareerArea(string id) =>
            _careerAreas.TryGetValue(id, out CareerAreaDefinition? area) ? area : throw new KeyNotFoundException($"No existe el área de carrera '{id}'.");

        public bool TryGetCareerArea(string id, out CareerAreaDefinition? area) => _careerAreas.TryGetValue(id, out area);

        /// <summary>Busca una carrera o un oficio por su id.</summary>
        public bool TryGetCareer(string id, out CareerDefinition? career) => _careers.TryGetValue(id, out career);

        public CareerPositionDefinition GetCareerPosition(string id) =>
            _careerPositions.TryGetValue(id, out CareerPositionDefinition? position) ? position : throw new KeyNotFoundException($"No existe el cargo '{id}'.");

        /// <summary>Busca un cargo por su id.</summary>
        public bool TryGetCareerPosition(string id, out CareerPositionDefinition? position) => _careerPositions.TryGetValue(id, out position);

        /// <summary>Una tarea de la pega de una carrera (D5b).</summary>
        public CareerTaskDefinition GetCareerTask(string id) =>
            _careerTasks.TryGetValue(id, out CareerTaskDefinition? task) ? task : throw new KeyNotFoundException($"No existe la tarea '{id}'.");

        /// <summary>Idioma base: todo texto debe existir en este idioma.</summary>
        public const string BaseLanguage = "es";

        /// <summary>Claves de texto que usa el núcleo directamente.</summary>
        public static readonly IReadOnlyList<string> CoreTextKeys = new[] { "diario.nacimiento", "diario.cumpleanos", "diario.muerte", "diario.muerte_madre", "diario.muerte_padre", "diario.muerte_pareja", "diario.muerte_hija", "diario.muerte_hijo", "diario.nace_hija", "diario.nace_hijo", "diario.legado", "diario.nace_nieta", "diario.nace_nieto", "diario.adopcion_hija", "diario.adopcion_hijo", "diario.llega_nieta", "diario.llega_nieto", Game.LifeSession.JournalIntuition, Game.LifeSession.JournalIntuitionDecision }
            .Concat(Game.LifeStages.All).ToArray();

        /// <summary>Idiomas con textos cargados.</summary>
        public IEnumerable<string> Languages => _texts.Keys;

        /// <summary>
        /// El texto para el jugador. Si no existe en ese idioma, usa el idioma base;
        /// si tampoco, devuelve la clave (así se nota el texto faltante sin romper el juego).
        /// </summary>
        /// <summary>Si hay un texto con esa clave en ese idioma (o en su idioma general).</summary>
        public bool HasText(string key, string language = BaseLanguage) =>
            (_texts.TryGetValue(language, out Dictionary<string, string>? table) && table.ContainsKey(key))
            || (_texts.TryGetValue(GeneralLanguage(language), out table) && table.ContainsKey(key));

        public string Text(string key, string language = BaseLanguage)
        {
            if (_texts.TryGetValue(language, out Dictionary<string, string>? table) && table.TryGetValue(key, out string? text))
            {
                return text;
            }

            // Una variante (es-CL) sin ese texto usa el idioma general (es).
            string general = GeneralLanguage(language);
            if (general != language && _texts.TryGetValue(general, out table) && table.TryGetValue(key, out text))
            {
                return text;
            }

            if (general != BaseLanguage && _texts.TryGetValue(BaseLanguage, out table) && table.TryGetValue(key, out text))
            {
                return text;
            }

            return key;
        }

        /// <summary>
        /// El idioma que se usa en un país: su variante si la tiene (para "es" en Chile,
        /// "es-CL"), o el mismo idioma si no.
        /// </summary>
        public string LanguageFor(string? countryId, string language = BaseLanguage)
        {
            if (countryId != null && _countries.TryGetValue(countryId, out CountryDefinition? country)
                && country.LanguageVariants.TryGetValue(language, out string? variant))
            {
                return variant;
            }

            return language;
        }

        /// <summary>El idioma general de una variante: "es-CL" → "es".</summary>
        public static string GeneralLanguage(string language)
        {
            int dash = language.IndexOf('-');
            return dash > 0 ? language.Substring(0, dash) : language;
        }

        /// <summary>
        /// Agrega textos de un idioma desde un archivo lang/&lt;idioma&gt;.json
        /// (un objeto clave → texto).
        /// </summary>
        public void AddTextsJson(string packId, string sourceName, string language, string json)
        {
            Dictionary<string, string>? entries;
            try
            {
                entries = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
            }
            catch (JsonException ex)
            {
                _errors.Add(new ContentError(sourceName, "JSON no válido: " + ex.Message));
                return;
            }

            if (!_texts.TryGetValue(language, out Dictionary<string, string>? table))
            {
                table = new Dictionary<string, string>(StringComparer.Ordinal);
                _texts.Add(language, table);
            }

            foreach (KeyValuePair<string, string> entry in entries ?? new Dictionary<string, string>())
            {
                if (table.ContainsKey(entry.Key))
                {
                    _errors.Add(new ContentError(sourceName, $"el texto '{entry.Key}' ya existe en '{language}'."));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    _errors.Add(new ContentError(sourceName, $"el texto '{entry.Key}' está vacío."));
                    continue;
                }

                table.Add(entry.Key, entry.Value);
            }
        }

        public CountryDefinition GetCountry(string id) =>
            _countries.TryGetValue(id, out CountryDefinition? definition) ? definition : throw new KeyNotFoundException($"No existe el país '{id}'.");

        public bool TryGetEvent(string id, out EventDefinition? definition) => _events.TryGetValue(id, out definition);

        public EventDefinition GetEvent(string id) =>
            _events.TryGetValue(id, out EventDefinition? definition) ? definition : throw new KeyNotFoundException($"No existe el evento '{id}'.");

        public SeedTypeDefinition GetSeedType(string id) =>
            _seedTypes.TryGetValue(id, out SeedTypeDefinition? definition) ? definition : throw new KeyNotFoundException($"No existe la semilla '{id}'.");

        public bool HasSeedType(string id) => _seedTypes.ContainsKey(id);

        /// <summary>Agrega los eventos de un archivo JSON (una lista de eventos).</summary>
        public void AddEventsJson(string packId, string sourceName, string json)
        {
            foreach (EventDefinition definition in Deserialize<EventDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_events.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de evento repetido."));
                    continue;
                }

                _events.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega las noticias de un archivo JSON de news/ (una lista).</summary>
        public void AddNewsJson(string packId, string sourceName, string json)
        {
            foreach (NewsDefinition definition in Deserialize<NewsDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_news.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de noticia repetido."));
                    continue;
                }

                _news.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los tipos de causa judicial de un archivo JSON de courts/ (una lista).</summary>
        public void AddCourtCasesJson(string packId, string sourceName, string json)
        {
            foreach (CourtCaseDefinition definition in Deserialize<CourtCaseDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_courtCases.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de causa repetido."));
                    continue;
                }

                _courtCases.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los títulos de capítulo de un archivo JSON de chapters/ (una lista).</summary>
        public void AddChaptersJson(string packId, string sourceName, string json)
        {
            foreach (ChapterTitleDefinition definition in Deserialize<ChapterTitleDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                string where = $"{sourceName} [{definition.JournalKey}]";
                if (_chapterTitles.ContainsKey(definition.JournalKey))
                {
                    _errors.Add(new ContentError(where, "esa línea del diario ya tiene título de capítulo."));
                    continue;
                }

                if (definition.Weight < 1 || definition.Weight > ChapterTitleDefinition.MaxWeight)
                {
                    _errors.Add(new ContentError(where, $"el peso va de 1 a {ChapterTitleDefinition.MaxWeight}."));
                }

                _chapterTitles.Add(definition.JournalKey, definition);
            }
        }

        /// <summary>Agrega cómo se cuentan los recuerdos de la infancia de un archivo JSON de infancia/ (una lista).</summary>
        public void AddChildhoodJson(string packId, string sourceName, string json)
        {
            foreach (ChildhoodMemoryDefinition definition in Deserialize<ChildhoodMemoryDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                string where = $"{sourceName} [{definition.Source}]";
                if (_childhoodMemories.ContainsKey(definition.Source))
                {
                    _errors.Add(new ContentError(where, "ese recuerdo de la infancia ya tiene texto."));
                    continue;
                }

                foreach (string? with in new[] { definition.With, definition.BackWith })
                {
                    if (with != null && !ChildhoodMemoryDefinition.PeopleKinds.Contains(with))
                    {
                        _errors.Add(new ContentError(where, $"'{with}' no es una persona que se conozca (madre, padre, padres o hermano)."));
                    }
                }

                if (definition.IsSeed != (definition.BackTitleKey != null))
                {
                    _errors.Add(new ContentError(where, "una semilla necesita 'vuelve', y una línea del diario no lo lleva."));
                }

                _childhoodMemories.Add(definition.Source, definition);
            }
        }

        /// <summary>Agrega los objetos de la escena de un archivo JSON de scene/ (una lista).</summary>
        public void AddSceneJson(string packId, string sourceName, string json)
        {
            foreach (SceneObjectDefinition definition in Deserialize<SceneObjectDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_sceneObjects.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de objeto de escena repetido."));
                    continue;
                }

                _sceneObjects.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega las actividades del horario de un archivo JSON de actividades/ (una lista).</summary>
        public void AddActivitiesJson(string packId, string sourceName, string json)
        {
            foreach (ActivityDefinition definition in Deserialize<ActivityDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_activities.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de actividad repetido."));
                    continue;
                }

                _activities.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega lo que se puede hacer con el tiempo parado, de un archivo JSON de acciones/ (una lista).</summary>
        public void AddActionsJson(string packId, string sourceName, string json)
        {
            foreach (ActionDefinition definition in Deserialize<ActionDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_actions.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de acción repetido."));
                    continue;
                }

                _actions.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los lugares del mapa de tu barrio, de un archivo JSON de barrio/ (una lista).</summary>
        public void AddMapPlacesJson(string packId, string sourceName, string json)
        {
            foreach (MapPlaceDefinition definition in Deserialize<MapPlaceDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (MapPlace(definition.Id) != null)
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de lugar del barrio repetido."));
                    continue;
                }

                _mapPlaces.Add(definition);
            }
        }

        /// <summary>Agrega las preguntas de un ramo en un curso, de un archivo JSON de preguntas/ (un objeto).</summary>
        public void AddQuestionsJson(string packId, string sourceName, string json)
        {
            QuestionSetDefinition? set;
            try
            {
                set = JsonConvert.DeserializeObject<QuestionSetDefinition>(json, new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            }
            catch (JsonException ex)
            {
                _errors.Add(new ContentError(sourceName, "JSON no válido: " + ex.Message));
                return;
            }

            if (set == null)
            {
                _errors.Add(new ContentError(sourceName, "el archivo de preguntas está vacío."));
                return;
            }

            set.PackId = packId;
            if (QuestionSet(set.StageId, set.Level, set.SubjectId) != null)
            {
                _errors.Add(new ContentError(sourceName, $"ya hay preguntas de {set.SubjectId} en el curso {set.Level} de {set.StageId}."));
                return;
            }

            _questionSets.Add(set);
        }

        /// <summary>Agrega los deseos de un archivo JSON de deseos/ (una lista).</summary>
        public void AddWishesJson(string packId, string sourceName, string json)
        {
            foreach (WishDefinition definition in Deserialize<WishDefinition>(sourceName, json))
            {
                if (_wishes.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de deseo repetido."));
                    continue;
                }

                _wishes.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega las apps del celular de un archivo JSON de apps/ (una lista).</summary>
        public void AddAppsJson(string packId, string sourceName, string json)
        {
            foreach (AppDefinition definition in Deserialize<AppDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_apps.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de app repetido."));
                    continue;
                }

                _apps.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los diagnósticos y riesgos de un archivo JSON de salud/ (un objeto, D8-1).</summary>
        public void AddHealthJson(string packId, string sourceName, string json)
        {
            HealthContentFile? file;
            try
            {
                file = JsonConvert.DeserializeObject<HealthContentFile>(json, new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            }
            catch (JsonException ex)
            {
                _errors.Add(new ContentError(sourceName, "JSON no válido: " + ex.Message));
                return;
            }

            if (file == null)
            {
                _errors.Add(new ContentError(sourceName, "el archivo de salud está vacío."));
                return;
            }

            foreach (DiagnosisDefinition diagnosis in file.Diagnoses)
            {
                diagnosis.PackId = packId;
                if (_diagnoses.ContainsKey(diagnosis.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{diagnosis.Id}]", "id de diagnóstico repetido."));
                    continue;
                }

                _diagnoses.Add(diagnosis.Id, diagnosis);
            }

            foreach (HealthPlaceDefinition place in file.Places)
            {
                place.PackId = packId;
                if (_healthPlaces.Any(p => p.Id == place.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{place.Id}]", "id de lugar de salud repetido."));
                    continue;
                }

                _healthPlaces.Add(place);
            }

            foreach (CommuneHealthDefinition commune in file.Communes)
            {
                commune.PackId = packId;
                if (_communeHealth.Any(c => c.CommuneId == commune.CommuneId))
                {
                    _errors.Add(new ContentError($"{sourceName} [{commune.CommuneId}]", "la salud de esa comuna está repetida."));
                    continue;
                }

                _communeHealth.Add(commune);
            }

            if (file.SickLeave != null)
            {
                file.SickLeave.PackId = packId;
                if (_sickLeaveRules.Any(r => r.PackId == packId))
                {
                    _errors.Add(new ContentError(sourceName, "el paquete ya tiene sus reglas de licencias médicas."));
                }
                else
                {
                    _sickLeaveRules.Add(file.SickLeave);
                }
            }

            if (file.Disability != null)
            {
                file.Disability.PackId = packId;
                if (_disabilityRules.Any(r => r.PackId == packId))
                {
                    _errors.Add(new ContentError(sourceName, "el paquete ya tiene sus reglas de invalidez."));
                }
                else
                {
                    _disabilityRules.Add(file.Disability);
                }
            }

            if (file.Fertility != null)
            {
                if (Fertility != null)
                {
                    _errors.Add(new ContentError(sourceName, "las reglas del embarazo (fertilidad) ya vienen en otro archivo."));
                }
                else
                {
                    Fertility = file.Fertility;
                }
            }

            if (file.FertilityCare != null)
            {
                file.FertilityCare.PackId = packId;
                if (_fertilityCare.Any(r => r.PackId == packId))
                {
                    _errors.Add(new ContentError(sourceName, "el paquete ya tiene sus tratamientos de fertilidad."));
                }
                else
                {
                    _fertilityCare.Add(file.FertilityCare);
                }
            }

            if (file.Therapy != null)
            {
                file.Therapy.PackId = packId;
                if (_therapyRules.Any(r => r.PackId == packId))
                {
                    _errors.Add(new ContentError(sourceName, "el paquete ya tiene sus reglas de terapia."));
                }
                else
                {
                    _therapyRules.Add(file.Therapy);
                }
            }

            foreach (MedicineDefinition medicine in file.Medicines)
            {
                medicine.PackId = packId;
                if (_medicines.Any(m => m.PackId == packId && m.Id == medicine.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{medicine.Id}]", "remedio repetido en el paquete."));
                    continue;
                }

                _medicines.Add(medicine);
            }

            foreach (HealthRiskDefinition risk in file.Risks)
            {
                risk.PackId = packId;
                if (_healthRisks.Any(r => r.Id == risk.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{risk.Id}]", "id de riesgo repetido."));
                    continue;
                }

                _healthRisks.Add(risk);
            }
        }

        /// <summary>Agrega los correos de un archivo JSON de mail/ (una lista).</summary>
        public void AddMailJson(string packId, string sourceName, string json)
        {
            foreach (MailDefinition definition in Deserialize<MailDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_mails.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de correo repetido."));
                    continue;
                }

                _mails.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los mensajes de Mensajito de un archivo JSON de chats/ (una lista).</summary>
        public void AddChatsJson(string packId, string sourceName, string json)
        {
            foreach (ChatDefinition definition in Deserialize<ChatDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_chats.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de mensaje repetido."));
                    continue;
                }

                _chats.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los mensajes del grupo de la familia de un archivo JSON de grupo/ (una lista).</summary>
        public void AddGroupMessagesJson(string packId, string sourceName, string json)
        {
            foreach (GroupMessageDefinition definition in Deserialize<GroupMessageDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_groupMessages.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de mensaje del grupo repetido."));
                    continue;
                }

                _groupMessages.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los motivos para cambiar el fin de semana de un archivo JSON de grupo_pedir/ (una lista).</summary>
        public void AddGroupRequestsJson(string packId, string sourceName, string json)
        {
            foreach (GroupRequestDefinition definition in Deserialize<GroupRequestDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_groupRequests.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de motivo repetido."));
                    continue;
                }

                _groupRequests.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega los gustos de Flechazo de un archivo JSON de flechazo/ (una lista).</summary>
        public void AddFlechazoInterestsJson(string packId, string sourceName, string json)
        {
            foreach (FlechazoInterestDefinition definition in Deserialize<FlechazoInterestDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_flechazoInterests.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de gusto repetido."));
                    continue;
                }

                _flechazoInterests.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega lo de MiTubo de un archivo JSON de mitubo/ (un objeto).</summary>
        public void AddMiTuboJson(string packId, string sourceName, string json)
        {
            MiTuboPackDefinition? file;
            try
            {
                file = JsonConvert.DeserializeObject<MiTuboPackDefinition>(json, new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            }
            catch (JsonException ex)
            {
                _errors.Add(new ContentError(sourceName, "JSON no válido: " + ex.Message));
                return;
            }

            if (file == null)
            {
                _errors.Add(new ContentError(sourceName, "el archivo de MiTubo está vacío."));
                return;
            }

            foreach (MiTuboCategoryDefinition category in file.Categories)
            {
                category.PackId = packId;
                if (!_miTuboCategories.ContainsKey(category.Id))
                {
                    _miTuboCategories.Add(category.Id, category);
                    continue;
                }

                _errors.Add(new ContentError($"{sourceName} [{category.Id}]", "id de categoría de MiTubo repetido."));
            }

            foreach (MiTuboChannelDefinition channel in file.Channels)
            {
                channel.PackId = packId;
                if (!_miTuboChannels.ContainsKey(channel.Id))
                {
                    _miTuboChannels.Add(channel.Id, channel);
                    continue;
                }

                _errors.Add(new ContentError($"{sourceName} [{channel.Id}]", "id de canal de MiTubo repetido."));
            }

            foreach (MiTuboPeopleVideoDefinition video in file.PeopleVideos)
            {
                video.PackId = packId;
                if (!_miTuboPeopleVideos.ContainsKey(video.Id))
                {
                    _miTuboPeopleVideos.Add(video.Id, video);
                    continue;
                }

                _errors.Add(new ContentError($"{sourceName} [{video.Id}]", "id de video de MiTubo repetido."));
            }

            foreach (MiTuboIdeaDefinition idea in file.Ideas)
            {
                idea.PackId = packId;
                if (!_miTuboIdeas.ContainsKey(idea.Id))
                {
                    _miTuboIdeas.Add(idea.Id, idea);
                    continue;
                }

                _errors.Add(new ContentError($"{sourceName} [{idea.Id}]", "id de idea de MiTubo repetido."));
            }

            foreach (MiTuboCommentDefinition comment in file.Comments)
            {
                comment.PackId = packId;
                if (!_miTuboComments.ContainsKey(comment.Id))
                {
                    _miTuboComments.Add(comment.Id, comment);
                    continue;
                }

                _errors.Add(new ContentError($"{sourceName} [{comment.Id}]", "id de comentario de MiTubo repetido."));
            }
        }

        /// <summary>Agrega las fotos de Instante de un archivo JSON de instante/ (una lista).</summary>
        public void AddInstantPhotosJson(string packId, string sourceName, string json)
        {
            foreach (InstantPhotoDefinition definition in Deserialize<InstantPhotoDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_instantPhotos.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de foto repetido."));
                    continue;
                }

                _instantPhotos.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega preguntas de la mini entrevista por teléfono, de un archivo JSON de llamadas/ (una lista).</summary>
        public void AddCallQuestionsJson(string packId, string sourceName, string json)
        {
            foreach (CallQuestionDefinition definition in Deserialize<CallQuestionDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_callQuestions.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de pregunta de llamada repetido."));
                    continue;
                }

                _callQuestions.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega lo que el jugador puede escribir primero, de un archivo JSON de escribir/ (una lista).</summary>
        public void AddChatOpenersJson(string packId, string sourceName, string json)
        {
            foreach (ChatOpenerDefinition definition in Deserialize<ChatOpenerDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_chatOpeners.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de mensaje para escribir repetido."));
                    continue;
                }

                _chatOpeners.Add(definition.Id, definition);
            }
        }

        /// <summary>Agrega un país desde su archivo country.json.</summary>
        public void AddCountryJson(string packId, string sourceName, string json)
        {
            CountryDefinition? country;
            try
            {
                country = JsonConvert.DeserializeObject<CountryDefinition>(json, new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            }
            catch (JsonException ex)
            {
                _errors.Add(new ContentError(sourceName, "JSON no válido: " + ex.Message));
                return;
            }

            if (country == null)
            {
                _errors.Add(new ContentError(sourceName, "archivo vacío."));
                return;
            }

            country.PackId = packId;
            if (_countries.ContainsKey(country.Id))
            {
                _errors.Add(new ContentError(sourceName, $"el país {country.Id} ya existe."));
                return;
            }

            _countries.Add(country.Id, country);
        }

        /// <summary>Agrega una carrera desde su archivo career.json.</summary>
        public void AddCareerJson(string packId, string sourceName, string json)
        {
            CareerDefinition? career;
            try
            {
                career = JsonConvert.DeserializeObject<CareerDefinition>(json, new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            }
            catch (JsonException ex)
            {
                _errors.Add(new ContentError(sourceName, "JSON no válido: " + ex.Message));
                return;
            }

            if (career == null)
            {
                _errors.Add(new ContentError(sourceName, "archivo vacío."));
                return;
            }

            career.PackId = packId;
            if (_careers.ContainsKey(career.Id))
            {
                _errors.Add(new ContentError(sourceName, $"la carrera {career.Id} ya existe."));
                return;
            }

            _careers.Add(career.Id, career);
        }

        /// <summary>Agrega los tipos de semilla de un archivo JSON (una lista).</summary>
        public void AddSeedsJson(string packId, string sourceName, string json)
        {
            foreach (SeedTypeDefinition definition in Deserialize<SeedTypeDefinition>(sourceName, json))
            {
                definition.PackId = packId;
                if (_seedTypes.ContainsKey(definition.Id))
                {
                    _errors.Add(new ContentError($"{sourceName} [{definition.Id}]", "id de semilla repetido."));
                    continue;
                }

                _seedTypes.Add(definition.Id, definition);
            }
        }

        /// <summary>
        /// Lee todas las condiciones y efectos y revisa los ids. Si hay errores,
        /// lanza ContentLoadException con la lista completa.
        /// </summary>
        public ContentDatabase Build()
        {
            if (_built)
            {
                throw new InvalidOperationException("El contenido ya se armó.");
            }

            foreach (CountryDefinition country in _countries.Values)
            {
                ValidateCountry(country);
            }

            foreach (CareerDefinition career in _careers.Values)
            {
                ValidateCareer(career);
            }

            // Los requisitos se leen después de registrar todas las áreas y cargos,
            // porque pueden nombrar los de cualquier carrera.
            foreach (CareerAreaDefinition area in _careerAreas.Values)
            {
                area.CompiledRequirements = CompileCondition($"carrera {area.CareerId}, {area.Id}", area.Requirements);
            }

            foreach (CareerPositionDefinition position in _careerPositions.Values)
            {
                position.CompiledRequirements = CompileCondition($"carrera {position.CareerId}, {position.Id}", position.Requirements);
            }

            foreach (CareerTaskDefinition task in _careerTasks.Values)
            {
                task.CompiledConditions = CompileCondition($"carrera {task.CareerId}, {task.Id}", task.Conditions);
                foreach (string unitId in task.Units)
                {
                    // Los temas de una tarea son de los ramos de su misma carrera, con preguntas.
                    if (!_questionSets.Any(s => s.StageId == task.CareerId && s.Units.Any(u => u.Id == unitId)))
                    {
                        _errors.Add(new ContentError($"carrera {task.CareerId}, {task.Id}", $"el tema '{unitId}' no está en las preguntas de la carrera."));
                    }
                }

                // Una tarea se vive en un momento: algún evento tiene que preguntar por ella.
                if (!_events.Values.Any(e => e.Conditions != null && e.Conditions.Contains("'" + task.Id + "'")))
                {
                    _errors.Add(new ContentError($"carrera {task.CareerId}, {task.Id}", "ningún evento la vive: falta uno con \"jugador.tarea_pendiente == '" + task.Id + "'\"."));
                }
            }

            foreach (CountryDefinition country in _countries.Values.Where(c => c.Night != null && !_activities.ContainsKey(c.Night.Activity)))
            {
                _errors.Add(new ContentError($"país {country.Id}, noche", $"la actividad '{country.Night!.Activity}' no existe en actividades/."));
            }

            foreach (EventDefinition ev in _events.Values.Where(e => e.CareerOptions))
            {
                AddCareerOptions(ev);
            }

            // Los eventos del paquete de un país solo le pasan a quien vive en ese país.
            Dictionary<string, string> countryOfPack = _countries.Values.Where(c => c.PackId.Length > 0).ToDictionary(c => c.PackId, c => c.Id, StringComparer.Ordinal);
            foreach (EventDefinition ev in _events.Values)
            {
                ev.CountryId = countryOfPack.TryGetValue(ev.PackId, out string? countryId) ? countryId : null;
            }

            foreach (ActionDefinition action in _actions.Values)
            {
                action.CountryId = countryOfPack.TryGetValue(action.PackId, out string? countryId) ? countryId : null;
            }

            foreach (MapPlaceDefinition place in _mapPlaces)
            {
                place.CountryId = countryOfPack.TryGetValue(place.PackId, out string? countryId) ? countryId : null;
            }

            foreach (HealthPlaceDefinition place in _healthPlaces)
            {
                place.CountryId = countryOfPack.TryGetValue(place.PackId, out string? countryId) ? countryId : null;
                ValidateHealthPlace(place);
            }

            foreach (SickLeaveRulesDefinition rules in _sickLeaveRules)
            {
                rules.CountryId = countryOfPack.TryGetValue(rules.PackId, out string? countryId) ? countryId : null;
                ValidateSickLeaveRules(rules);
            }

            foreach (DisabilityRulesDefinition rules in _disabilityRules)
            {
                rules.CountryId = countryOfPack.TryGetValue(rules.PackId, out string? countryId) ? countryId : null;
                ValidateDisabilityRules(rules);
            }

            if (Fertility != null)
            {
                ValidateFertility(Fertility);
            }

            foreach (TherapyRulesDefinition rules in _therapyRules)
            {
                rules.CountryId = countryOfPack.TryGetValue(rules.PackId, out string? countryId) ? countryId : null;
                ValidateTherapyRules(rules);
            }

            foreach (FertilityCareDefinition care in _fertilityCare)
            {
                care.CountryId = countryOfPack.TryGetValue(care.PackId, out string? careCountry) ? careCountry : null;
                ValidateFertilityCare(care);
            }

            foreach (MedicineDefinition medicine in _medicines)
            {
                medicine.CountryId = countryOfPack.TryGetValue(medicine.PackId, out string? countryId) ? countryId : null;
                ValidateMedicine(medicine);
            }

            foreach (CommuneHealthDefinition commune in _communeHealth)
            {
                string? country = countryOfPack.TryGetValue(commune.PackId, out string? countryId) ? countryId : null;
                bool exists = country != null && _countries.TryGetValue(country, out CountryDefinition? owner)
                    && owner.Cities.Any(c => c.Communes.Any(m => m.Id == commune.CommuneId));
                if (!exists)
                {
                    _errors.Add(new ContentError($"salud de la comuna {commune.CommuneId}", "esa comuna no existe en el país del paquete."));
                }
            }

            foreach (NewsDefinition news in _news.Values)
            {
                news.CountryId = countryOfPack.TryGetValue(news.PackId, out string? countryId) ? countryId : null;
                ValidateNews(news);
            }

            foreach (CourtCaseDefinition courtCase in _courtCases.Values)
            {
                courtCase.CountryId = countryOfPack.TryGetValue(courtCase.PackId, out string? countryId) ? countryId : null;
                ValidateCourtCase(courtCase);
            }

            foreach (SeedTypeDefinition seed in _seedTypes.Values)
            {
                string where = $"semilla {seed.Id}";
                CheckId(where, seed.Id, "semilla.");
                try
                {
                    seed.ParsePolarity();
                }
                catch (FormatException ex)
                {
                    _errors.Add(new ContentError(where, ex.Message));
                }

                if (seed.Strength < 0 || seed.Strength > 100)
                {
                    _errors.Add(new ContentError(where, "la fuerza debe estar entre 0 y 100."));
                }

                if (seed.ExpiresAfterYears <= 0)
                {
                    _errors.Add(new ContentError(where, "vence_anios debe ser mayor que 0."));
                }

                seed.CompiledConditions = CompileCondition(where, seed.Conditions);
            }

            foreach (AppDefinition app in _apps.Values)
            {
                CheckId($"app {app.Id}", app.Id, "app.");
                if (app.MinAge < 0 || app.MinAge > 99)
                {
                    _errors.Add(new ContentError($"app {app.Id}", "edad_minima va de 0 a 99."));
                }

                if (app.Requirement.Length > 0 && app.Requirement != Devices.AppStoreRules.AccountRequirement)
                {
                    _errors.Add(new ContentError($"app {app.Id}", $"requisito '{app.Requirement}' no existe (solo '{Devices.AppStoreRules.AccountRequirement}')."));
                }
            }

            ValidateMails();
            ValidateHealth();
            ValidateChats();
            ValidateFamilyGroup();
            ValidateInstantPhotos();
            ValidateMiTubo();
            ValidateFlechazoInterests();
            ValidateStockMarkets();
            ValidateCallQuestions();
            ValidateChatOpeners();
            ValidateActivities();
            ValidateActions();
            ValidateMapPlaces();
            ValidateQuestions();
            ValidateWishes();

            foreach (SceneObjectDefinition scene in _sceneObjects.Values)
            {
                string where = $"objeto de escena {scene.Id}";
                if (Array.IndexOf(SceneObjectDefinition.Places, scene.Place) < 0)
                {
                    _errors.Add(new ContentError(where, $"lugar '{scene.Place}' no existe (usa {string.Join(", ", SceneObjectDefinition.Places)})."));
                }
                else
                {
                    CheckId(where, scene.Id, $"escena.{scene.Place}.");
                }

                scene.CompiledConditions = CompileCondition(where, scene.Conditions);
                if (scene.CompiledConditions == null && string.IsNullOrWhiteSpace(scene.Conditions))
                {
                    _errors.Add(new ContentError(where, "falta la condición."));
                }
            }

            foreach (EventDefinition ev in _events.Values)
            {
                string where = $"evento {ev.Id}";
                CheckId(where, ev.Id, "evento.");
                if (ev.Weight <= 0)
                {
                    _errors.Add(new ContentError(where, "el peso debe ser mayor que 0."));
                }

                if (ev.AnnualProbability.HasValue && (ev.AnnualProbability <= 0 || ev.AnnualProbability > 1))
                {
                    _errors.Add(new ContentError(where, "probabilidad_anual debe ser mayor que 0 y como máximo 1."));
                }

                if (ev.AnnualProbability.HasValue && ev.SeedType != null)
                {
                    _errors.Add(new ContentError(where, "un evento de semilla no lleva probabilidad_anual: ocurre cuando la semilla despierta."));
                }

                if (ev.CooldownWeeks < 0)
                {
                    _errors.Add(new ContentError(where, "enfriamiento_semanas no puede ser negativo."));
                }

                if (ev.MaxTimes.HasValue && ev.MaxTimes <= 0)
                {
                    _errors.Add(new ContentError(where, "veces_maximas debe ser mayor que 0."));
                }

                if (ev.Tone != null && ev.Tone != EventDefinition.ToneGrave && ev.Tone != EventDefinition.ToneGood)
                {
                    _errors.Add(new ContentError(where, "tono solo puede ser \"grave\" o \"buena\"."));
                }

                if (ev.Hour != null && !System.Text.RegularExpressions.Regex.IsMatch(ev.Hour, "^([01][0-9]|2[0-3]):[0-5][0-9]$"))
                {
                    _errors.Add(new ContentError(where, "hora debe ir en 24 horas, como \"03:00\" o \"17:45\"."));
                }

                if (ev.Hour != null && !ev.KeyDay)
                {
                    _errors.Add(new ContentError(where, "hora va solo en un dia_clave."));
                }

                if (ev.Tone != null && !ev.KeyDay)
                {
                    _errors.Add(new ContentError(where, "tono va solo en un dia_clave: los momentos de rutina hablan tranquilos."));
                }

                if (ev.Card && (ev.KeyDay || ev.SeedType != null || ev.IsScheduled || ev.Options.Count != 2 || ev.CareerOptions
                    || EventDefinition.IsNewPersonRole(ev.With)))
                {
                    _errors.Add(new ContentError(where, "carta va solo en un momento de rutina con dos opciones: sin dia_clave, semilla, fecha, a_pedido, actividad, opciones_carreras ni alguien nuevo."));
                }

                if (ev.Card && MistakesLife.Core.Events.CardTouches.Of(ev).Count == 0)
                {
                    _errors.Add(new ContentError(where, "una carta tiene que mover algo de tu vida (dinero, energía, ánimo, salud, tu gente, la pega o el estudio): sus puntos al pie salen de ahí."));
                }

                if (ev.ComesFrom != null)
                {
                    if (ev.ComesFrom.Sources.Count == 0 || ev.ComesFrom.FromMonths < 0 || ev.ComesFrom.ToMonths < ev.ComesFrom.FromMonths)
                    {
                        _errors.Add(new ContentError(where, "viene_de necesita al menos una cosa en \"de\" y desde_meses <= hasta_meses."));
                    }

                    foreach (string source in ev.ComesFrom.Sources)
                    {
                        bool known = source == ComesFromDefinition.FlechazoMatch
                            || (source.StartsWith(ComesFromDefinition.PhotoPrefix, StringComparison.Ordinal) ? _instantPhotos.ContainsKey(source) : source.StartsWith("diario.", StringComparison.Ordinal));
                        if (!known)
                        {
                            _errors.Add(new ContentError(where, $"viene_de: '{source}' no es una línea del diario (diario.*), una foto de Instante (foto.*) ni flechazo.match."));
                        }
                    }
                }

                foreach (string next in ev.Options.SelectMany(o => o.Next))
                {
                    if (!_events.TryGetValue(next, out EventDefinition? follows))
                    {
                        _errors.Add(new ContentError(where, $"sigue: el momento '{next}' no existe."));
                    }
                    else if (follows.IsScheduled || follows.AnnualProbability.HasValue || follows.SeedType != null || follows.Card || follows.CountryId != null && follows.CountryId != ev.CountryId)
                    {
                        _errors.Add(new ContentError(where, $"sigue: '{next}' solo se abre después de esta opción: no lleva a_pedido, actividad, fecha, probabilidad_anual, semilla ni carta, y es del mismo país."));
                    }
                    else
                    {
                        follows.FollowsAnother = true;
                    }
                }

                if (ev.PerPerson && ev.With == null)
                {
                    _errors.Add(new ContentError(where, "por_persona necesita con: cuenta las veces con cada persona."));
                }

                if (ev.Variants.Any(string.IsNullOrWhiteSpace) || ev.AllTextKeys.Distinct().Count() != ev.Variants.Count + 1)
                {
                    _errors.Add(new ContentError(where, "las variantes no pueden estar vacías ni repetir el texto principal u otra variante."));
                }

                ValidateMoment(where, ev);

                if (ev.SeedType != null)
                {
                    if (_seedTypes.TryGetValue(ev.SeedType, out SeedTypeDefinition? seedType))
                    {
                        seedType.PossibleEvents.Add(ev.Id);
                    }
                    else
                    {
                        _errors.Add(new ContentError(where, $"la semilla '{ev.SeedType}' no existe."));
                    }
                }

                _checkedCountry = ev.CountryId == null ? null : _countries[ev.CountryId];
                ev.CompiledConditions = CompileCondition(where, ev.Conditions);
                ev.CompiledProbabilityFactor = CompileCondition(where + ", probabilidad_por", ev.ProbabilityFactor);
                if (ev.ProbabilityFactor != null && (!ev.AnnualProbability.HasValue || ev.Date != null || ev.Activity != null))
                {
                    _errors.Add(new ContentError(where, "probabilidad_por necesita probabilidad_anual y no va en eventos con fecha ni con actividad."));
                }

                if (ev.OnRequest != null)
                {
                    ev.OnRequest.CompiledPerYear = CompileCondition(where + ", a_pedido", ev.OnRequest.PerYear);
                }

                CompileEffects(where, ev.Effects, ev.CompiledEffects);
                for (int i = 0; i < ev.Options.Count; i++)
                {
                    EventOptionDefinition option = ev.Options[i];
                    string optionWhere = $"{where}, opción {i + 1}";
                    option.CompiledConditions = CompileCondition(optionWhere, option.Conditions);
                    option.CompiledTendency = CompileCondition(optionWhere, option.Tendency);
                    CompileEffects(optionWhere, option.Effects, option.CompiledEffects);
                    CompileHabitReturn(optionWhere, ev, option);
                }
            }

            _checkedCountry = null;

            if (_texts.ContainsKey(BaseLanguage))
            {
                ValidateTexts();
            }

            foreach (SeedTypeDefinition seed in _seedTypes.Values.Where(s => s.PossibleEvents.Count == 0))
            {
                _errors.Add(new ContentError($"semilla {seed.Id}", "ningún evento la usa: al despertar no pasaría nada."));
            }

            if (_errors.Count > 0)
            {
                throw new ContentLoadException(_errors.ToList());
            }

            _built = true;
            return this;
        }

        /// <summary>Lo que se usa en una noticia: solo el mundo, nunca el jugador.</summary>
        private static readonly string[] NewsEffectNames =
        {
            EventScope.ChangeCycleFunction + "()", EventScope.ChangeInflationFunction + "()", EventScope.ChangeLawFunction + "()", EventScope.IfFunction + "()", EventScope.LawFunction + "()", "mundo",
        };

        private void ValidateCourtCase(CourtCaseDefinition courtCase)
        {
            string where = $"causa {courtCase.Id}";
            CheckId(where, courtCase.Id, "causa.");
            CheckId(where, courtCase.CourtKey, "tribunal.");
            if (courtCase.CountryId == null)
            {
                _errors.Add(new ContentError(where, "una causa es de un país: va en courts/ del paquete de ese país, con sus tribunales y plazos."));
            }

            if (string.IsNullOrWhiteSpace(courtCase.RitPrefix))
            {
                _errors.Add(new ContentError(where, "prefijo_rit no puede estar vacío."));
            }

            if (courtCase.Stages.Count == 0)
            {
                _errors.Add(new ContentError(where, "necesita al menos una etapa."));
            }

            if (courtCase.Stages.Select(s => s.Id).Distinct(StringComparer.Ordinal).Count() != courtCase.Stages.Count || courtCase.Stages.Any(s => string.IsNullOrWhiteSpace(s.Id)))
            {
                _errors.Add(new ContentError(where, "las etapas necesitan un id no vacío y sin repetirse."));
            }

            if (courtCase.Outcomes.Count == 0 || courtCase.Outcomes.Distinct(StringComparer.Ordinal).Count() != courtCase.Outcomes.Count)
            {
                _errors.Add(new ContentError(where, "resultados necesita al menos uno y sin repetirse."));
            }

            if (courtCase.Stages.Count > 0 && !courtCase.Stages[courtCase.Stages.Count - 1].Waits && !courtCase.Outcomes.Contains(Courts.CourtSystem.FinishedOutcome))
            {
                _errors.Add(new ContentError(where, $"la última etapa no espera, así que la causa puede terminar sola: agrega '{Courts.CourtSystem.FinishedOutcome}' a resultados."));
            }

            if (courtCase.EndsIfOtherPartyDies && !courtCase.Outcomes.Contains(Courts.CourtSystem.DeathOutcome))
            {
                _errors.Add(new ContentError(where, $"termina_si_muere_la_otra_parte: agrega '{Courts.CourtSystem.DeathOutcome}' a resultados."));
            }

            foreach (CourtStageDefinition stage in courtCase.Stages.Where(s => s.Weeks < 0))
            {
                _errors.Add(new ContentError(where, $"la etapa '{stage.Id}' no puede durar semanas negativas."));
            }
        }

        private void ValidateNews(NewsDefinition news)
        {
            string where = $"noticia {news.Id}";
            CheckId(where, news.Id, "noticia.");
            if (Array.IndexOf(NewsDefinition.Topics, news.Topic) < 0)
            {
                _errors.Add(new ContentError(where, $"tema '{news.Topic}' no existe (usa {string.Join(", ", NewsDefinition.Topics)})."));
            }

            if (news.AnnualProbability <= 0 || news.AnnualProbability > 1)
            {
                _errors.Add(new ContentError(where, "probabilidad_anual debe ser mayor que 0 y como máximo 1."));
            }

            if (news.CooldownWeeks < 0)
            {
                _errors.Add(new ContentError(where, "enfriamiento_semanas no puede ser negativo."));
            }

            if (news.Variants.Any(string.IsNullOrWhiteSpace) || news.AllTextKeys.Distinct().Count() != news.Variants.Count + 1)
            {
                _errors.Add(new ContentError(where, "las variantes no pueden estar vacías ni repetir el titular u otra variante."));
            }

            IEnumerable<CountryDefinition> countries = news.CountryId == null ? _countries.Values : new[] { _countries[news.CountryId] };
            foreach (string city in news.Cities.Where(c => !countries.Any(country => country.Cities.Any(k => k.Id == c))))
            {
                _errors.Add(new ContentError(where, $"la ciudad '{city}' no existe en {(news.CountryId ?? "ningún país")}."));
            }

            _checkedCountry = news.CountryId == null ? null : _countries[news.CountryId];
            news.CompiledConditions = CompileCondition(where, news.Conditions);
            if (news.CompiledConditions != null && news.CompiledConditions.Names().Contains("jugador"))
            {
                _errors.Add(new ContentError(where, "una noticia no depende del jugador: sus condiciones solo pueden leer el mundo (mundo.mes, mundo.ciclo, ley(...), noticia_reciente(...))."));
            }

            CompileEffects(where, news.Effects, news.CompiledEffects);
            foreach (string name in news.CompiledEffects.SelectMany(e => e.Names()).Distinct().Where(n => Array.IndexOf(NewsEffectNames, n) < 0))
            {
                _errors.Add(new ContentError(where, $"una noticia solo cambia el país (cambiar_ciclo, cambiar_inflacion, cambiar_ley), no '{name}': lo que le pasa al jugador va en un evento que lee noticia_reciente()."));
            }

            _checkedCountry = null;
        }

        /// <summary>Cuántas vidas logran cada sello: solo sellos que existen, cada parte entre 0 y 1, medido en alguna vida.</summary>
        private void ValidateSealOdds(string where, SealOddsDefinition? odds)
        {
            if (odds == null)
            {
                return;
            }

            where += ", sellos";
            if (odds.Lives <= 0)
            {
                _errors.Add(new ContentError(where, "'vidas' dice cuántas vidas jugó el simulador para medirlo: tiene que ser más de 0."));
            }

            foreach (KeyValuePair<string, double> share in odds.Shares)
            {
                if (System.Array.IndexOf(Life.SealRules.SealIds, share.Key) < 0)
                {
                    _errors.Add(new ContentError(where, $"no existe el sello '{share.Key}' (los sellos son {string.Join(", ", Life.SealRules.SealIds)})."));
                }
                else if (share.Value < 0 || share.Value > 1)
                {
                    _errors.Add(new ContentError(where, $"el sello '{share.Key}' dice {share.Value}: es la parte de las vidas que lo logran, de 0 a 1."));
                }
            }
        }

        /// <summary>Los tramos de ingresos del país: suman cerca de 100 %, cada tope es mayor que el anterior y solo el último no tiene tope.</summary>
        private void ValidateIncomeDistribution(string where, IncomeDistributionDefinition? incomes)
        {
            if (incomes == null)
            {
                return;
            }

            where += ", ingresos_del_pais";
            double total = incomes.Brackets.Sum(b => b.Percent);
            if (incomes.Brackets.Count < 2 || Math.Abs(total - 100) > 0.5)
            {
                _errors.Add(new ContentError(where, $"los tramos suman {total} %: tienen que sumar 100 (con el redondeo de la fuente, entre 99,5 y 100,5)."));
            }

            decimal last = 0;
            for (int i = 0; i < incomes.Brackets.Count; i++)
            {
                IncomeBracketDefinition bracket = incomes.Brackets[i];
                bool isLast = i == incomes.Brackets.Count - 1;
                if (bracket.Percent < 0 || (isLast ? bracket.UpTo != null : bracket.UpTo == null || bracket.UpTo <= last))
                {
                    _errors.Add(new ContentError(where, $"el tramo {i + 1} no se entiende: cada 'hasta' es mayor que el anterior, solo el último va sin 'hasta' y ningún porcentaje es negativo."));
                }

                last = bracket.UpTo ?? last;
            }
        }

        /// <summary>El tiempo libre del país (12-12-2026): base, tope y causas con id, condición y cuánto.</summary>
        private void ValidateFreeTime(string where, FreeTimeDefinition? freeTime)
        {
            if (freeTime == null)
            {
                return;
            }

            where += ", tiempo_libre";
            if (freeTime.Base < 0 || freeTime.Min < 0 || freeTime.Max < freeTime.Min || freeTime.Max > Life.FreeTimeRules.MaxPerMonth)
            {
                _errors.Add(new ContentError(where, $"base y minimo no pueden ser negativos; el tope va del minimo a {Life.FreeTimeRules.MaxPerMonth}."));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (FreeTimeCauseDefinition cause in freeTime.Causes)
            {
                string causeWhere = $"{where}, {cause.Id}";
                CheckId(causeWhere, cause.Id, "tiempo.");
                if (!seen.Add(cause.Id))
                {
                    _errors.Add(new ContentError(causeWhere, "causa repetida."));
                }

                cause.CompiledConditions = CompileCondition(causeWhere, cause.Conditions);
                cause.CompiledAmount = CompileCondition(causeWhere + " (cuanto)", cause.Amount);
                if (cause.CompiledAmount == null && string.IsNullOrWhiteSpace(cause.Amount))
                {
                    _errors.Add(new ContentError(causeWhere, "falta cuanto."));
                }
            }
        }

        /// <summary>La noche del país (D8-E2): vueltas con id, precio y riesgos entre 0 y 1.</summary>
        private void ValidateNight(string where, NightDefinition? night)
        {
            if (night == null)
            {
                return;
            }

            where += ", noche";
            if (night.Rides.Count == 0)
            {
                _errors.Add(new ContentError(where, "faltan las vueltas."));
            }

            foreach (NightRideDefinition ride in night.Rides)
            {
                string rideWhere = $"{where}, {ride.Id}";
                CheckId(rideWhere, ride.Id, "vuelta.");
                if (ride.Price < 0)
                {
                    _errors.Add(new ContentError(rideWhere, "el precio no puede ser negativo."));
                }

                foreach (KeyValuePair<string, double> risk in ride.Risks)
                {
                    if (!Night.NightRules.Incidents.Contains(risk.Key))
                    {
                        _errors.Add(new ContentError(rideWhere, $"riesgo '{risk.Key}' no existe: usa {string.Join(", ", Night.NightRules.Incidents)}."));
                    }

                    if (risk.Value < 0 || risk.Value > 1)
                    {
                        _errors.Add(new ContentError(rideWhere, $"el riesgo '{risk.Key}' va de 0 a 1."));
                    }
                }
            }

            if (night.Rides.GroupBy(r => r.Id).Any(g => g.Count() > 1))
            {
                _errors.Add(new ContentError(where, "una vuelta está repetida."));
            }

            NightRideDefinition? habit = night.Ride(night.DefaultRide);
            if (habit == null || habit.RequiredFlag != null)
            {
                _errors.Add(new ContentError(where, $"costumbre '{night.DefaultRide}' tiene que ser una de sus vueltas, sin marca."));
            }

            if (night.LateFactor < 1)
            {
                _errors.Add(new ContentError(where, "hasta_tarde no puede bajar el riesgo (mínimo 1)."));
            }
        }

        private void ValidateFraud(string where, CountryDefinition country, FraudDefinition? fraud)
        {
            if (fraud == null)
            {
                return;
            }

            foreach (double chance in new[] { fraud.CarelessChance, fraud.CarefulChance })
            {
                if (chance < 0 || chance > 1)
                {
                    _errors.Add(new ContentError(where, "las probabilidades van entre 0 y 1."));
                }
            }

            if (fraud.CarefulChance > fraud.CarelessChance)
            {
                _errors.Add(new ContentError(where, "cuidarse no puede subir la probabilidad (probabilidad_cuidado <= probabilidad_descuidado)."));
            }

            if (fraud.Transfer < 0 || fraud.Loan < 0 || fraud.Family < 0 || fraud.Threshold < 0 || fraud.UnitValue <= 0 || fraud.Lawyer < 0 || fraud.PhoneDeductible < 0 || fraud.LoanMonths < 1)
            {
                _errors.Add(new ContentError(where, "montos negativos, valor_unidad o credito_meses sin valor."));
            }

            foreach (string? service in new[] { fraud.PhoneInsurance, fraud.BankInsurance })
            {
                if (service != null && (country.Economy?.Services ?? new List<ServiceDefinition>()).All(x => x.Id != service))
                {
                    _errors.Add(new ContentError(where, $"el seguro '{service}' no está en economia.servicios."));
                }
            }

            if (!fraud.CourtCase.StartsWith("causa." + country.Id.Substring("pais.".Length) + ".", StringComparison.Ordinal) || !_courtCases.ContainsKey(fraud.CourtCase))
            {
                _errors.Add(new ContentError(where, $"la causa '{fraud.CourtCase}' tiene que existir y ser del país."));
            }
        }

        private void ValidateCountry(CountryDefinition country)
        {
            foreach (string union in country.CivilUnions)
            {
                CheckId($"país {country.Id}, uniones_civiles", union, "union.");
            }

            string where = $"país {country.Id}";
            CheckId(where, country.Id, "pais.");
            ValidateIncomeDistribution(where, country.Economy?.IncomeDistribution);
            ValidateSealOdds(where, country.SealOdds);
            ValidateNight(where, country.Night);
            ValidateFreeTime(where, country.FreeTime);
            ValidateFraud($"{where}, noche.fraude", country, country.Night?.Fraud);
            if (country.SchoolYearStart != null)
            {
                country.SchoolYearStartDay = ParseDayMonth(country.SchoolYearStart);
                if (country.SchoolYearStartDay == null)
                {
                    _errors.Add(new ContentError(where, $"inicio_ano_escolar '{country.SchoolYearStart}' no se entiende: usa día-mes, por ejemplo \"04-03\"."));
                }
            }

            if (country.SchoolYearEnd != null)
            {
                country.SchoolYearEndDay = ParseDayMonth(country.SchoolYearEnd);
                if (country.SchoolYearEndDay == null || country.SchoolYearStart == null)
                {
                    _errors.Add(new ContentError(where, $"fin_ano_escolar '{country.SchoolYearEnd}' no se entiende o falta inicio_ano_escolar: usa día-mes, por ejemplo \"13-12\"."));
                }
            }

            if (country.WinterBreak != null)
            {
                country.WinterBreak.FromDay = ParseDayMonth(country.WinterBreak.From);
                country.WinterBreak.ToDay = ParseDayMonth(country.WinterBreak.To);
                if (country.WinterBreak.FromDay == null || country.WinterBreak.ToDay == null)
                {
                    _errors.Add(new ContentError(where, "vacaciones_invierno necesita 'desde' y 'hasta' como día-mes, por ejemplo \"23-06\"."));
                }
            }

            if (country.SchoolClass != null)
            {
                SchoolClassDefinition cls = country.SchoolClass;
                if (cls.Named < 1 || cls.Students < cls.Named + 1)
                {
                    _errors.Add(new ContentError(where, "curso: con_nombre debe ser 1 o más y alumnos debe ser mayor que con_nombre (te cuenta a ti)."));
                }

                foreach (double chance in new[] { cls.TeacherChange, cls.KeepOnNewStage, cls.YearlyChange, cls.FemaleTeachers })
                {
                    if (chance < 0 || chance > 1)
                    {
                        _errors.Add(new ContentError(where, "curso: las probabilidades van de 0 a 1."));
                    }
                }
            }
            if (country.BirthWeight < 0)
            {
                _errors.Add(new ContentError(where, "peso_nacimiento no puede ser negativo (0: solo se nace ahí si se elige)."));
            }

            if (country.MotherAgeMin < 12 || country.MotherAgeMax < country.MotherAgeMin)
            {
                _errors.Add(new ContentError(where, "edad_madre_min y edad_madre_max no son válidas."));
            }

            if (country.Names.Female.Count == 0 || country.Names.Male.Count == 0 || country.Names.Surnames.Count == 0)
            {
                _errors.Add(new ContentError(where, "faltan nombres femeninos, masculinos o apellidos."));
            }

            if (country.Cities.Count == 0)
            {
                _errors.Add(new ContentError(where, "debe tener al menos una ciudad."));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (CityDefinition city in country.Cities)
            {
                string cityWhere = $"{where}, {city.Id}";
                CheckId(cityWhere, city.Id, "ciudad.");
                CheckUnique(cityWhere, city.Id, seen);
                if (city.BirthWeight <= 0)
                {
                    _errors.Add(new ContentError(cityWhere, "peso_nacimiento debe ser mayor que 0."));
                }

                if (city.Communes.Count == 0)
                {
                    _errors.Add(new ContentError(cityWhere, "debe tener al menos una comuna."));
                }
                else if (city.Communes.All(c => c.BirthWeight <= 0))
                {
                    _errors.Add(new ContentError(cityWhere, "al menos una comuna debe tener peso_nacimiento mayor que 0."));
                }

                foreach (CommuneDefinition commune in city.Communes)
                {
                    string communeWhere = $"{cityWhere}, {commune.Id}";
                    CheckId(communeWhere, commune.Id, "comuna.");
                    CheckUnique(communeWhere, commune.Id, seen);
                    if (commune.BirthWeight < 0)
                    {
                        _errors.Add(new ContentError(communeWhere, "peso_nacimiento no puede ser negativo (0: ahí no se nace)."));
                    }

                    if (commune.Class != null && System.Array.IndexOf(HousingClasses, commune.Class) < 0)
                    {
                        _errors.Add(new ContentError(communeWhere, $"clase '{commune.Class}' no existe (usa {string.Join(", ", HousingClasses)})."));
                    }

                    if (commune.CommuteMinutes < 0 || commune.CommuteAfternoons < 0)
                    {
                        _errors.Add(new ContentError(communeWhere, "traslado_minutos y tardes_traslado no pueden ser negativos."));
                    }

                    if (commune.Rents.Values.Any(r => r < 0))
                    {
                        _errors.Add(new ContentError(communeWhere, "el arriendo no puede ser negativo."));
                    }

                    if (commune.AgencyFee < 0)
                    {
                        _errors.Add(new ContentError(communeWhere, "comision_corredora no puede ser negativa."));
                    }

                    CommuneFactsDefinition? facts = commune.Facts;
                    if (facts != null)
                    {
                        if (facts.CrimeReportsPer100k < 0 || facts.PublicSchools < 0 || facts.SubsidizedSchools < 0 || facts.PrivateSchools < 0 || facts.Clinics < 0)
                        {
                            _errors.Add(new ContentError(communeWhere, "los datos de la ficha no pueden ser negativos."));
                        }

                        if ((facts.CrimeReportsPer100k != null && facts.CrimeReportsYear == null)
                            || ((facts.PublicSchools ?? facts.SubsidizedSchools ?? facts.PrivateSchools) != null && facts.SchoolsYear == null)
                            || (facts.Clinics != null && facts.ClinicsYear == null))
                        {
                            _errors.Add(new ContentError(communeWhere, "cada dato de la ficha lleva su año (denuncias_ano, colegios_ano, consultorios_ano)."));
                        }
                    }

                    CommuneStreetDefinition? street = commune.Street;
                    if (street != null)
                    {
                        if (street.Houses.Count == 0 || street.PlayerHouse < 0 || street.PlayerHouse >= street.Houses.Count)
                        {
                            _errors.Add(new ContentError(communeWhere, "la calle necesita casas, y tu_casa debe ser una de ellas (se cuenta desde 0)."));
                        }

                        if (street.Trees < 0 || street.Trees > CommuneStreetDefinition.MaxTrees)
                        {
                            _errors.Add(new ContentError(communeWhere, $"la calle lleva entre 0 y {CommuneStreetDefinition.MaxTrees} árboles."));
                        }

                        foreach (string model in street.Houses.Concat(street.Front))
                        {
                            if (string.IsNullOrWhiteSpace(model) || model != model.ToLowerInvariant() || !model.Contains("."))
                            {
                                _errors.Add(new ContentError(communeWhere, $"'{model}' no es un id de modelo de la calle (minúsculas con puntos, como barrio.casa_media)."));
                            }
                        }
                    }

                    // La casa de la familia (D7a-5f): viviendas del país, de menor a mayor nivel.
                    int previousLevel = -1;
                    foreach (CommuneFamilyHomeDefinition home in commune.FamilyHomes)
                    {
                        if (home.UpToLevel <= previousLevel || home.UpToLevel > 100)
                        {
                            _errors.Add(new ContentError(communeWhere, "casa_familia va de menor a mayor hasta_nivel, sin repetir y hasta 100."));
                        }

                        previousLevel = home.UpToLevel;
                        if (country.Economy?.Housing?.Type(home.Dwelling) == null)
                        {
                            _errors.Add(new ContentError(communeWhere, $"casa_familia usa la vivienda '{home.Dwelling}', que no está en economia.vivienda.tipos del país."));
                        }
                    }

                    if (commune.HouseholdLevelMin < 0 || commune.HouseholdLevelMax > 100 || commune.HouseholdLevelMin > commune.HouseholdLevelMax)
                    {
                        _errors.Add(new ContentError(communeWhere, "nivel_hogar_min y nivel_hogar_max deben estar entre 0 y 100, con min <= max."));
                    }
                }
            }

            int previousEnd = -1;
            foreach (EducationStageDefinition stage in country.EducationStages)
            {
                string stageWhere = $"{where}, {stage.Id}";
                CheckId(stageWhere, stage.Id, "etapa.");
                CheckUnique(stageWhere, stage.Id, seen);
                if (stage.ToAge <= stage.FromAge)
                {
                    _errors.Add(new ContentError(stageWhere, "edad_hasta debe ser mayor que edad_desde."));
                }

                if (stage.FromAge < previousEnd)
                {
                    _errors.Add(new ContentError(stageWhere, "se cruza con la etapa anterior; deben ir en orden y sin solaparse."));
                }

                previousEnd = stage.ToAge;
                if ((stage.Subjects.Count > 0 || stage.Promotion.Count > 0) && (!stage.HasClass || country.GradeScale == null))
                {
                    _errors.Add(new ContentError(stageWhere, "ramos y promocion van solo en etapas con \"curso\": true y en un país con escala_notas."));
                }

                foreach (SubjectDefinition subject in stage.Subjects)
                {
                    CheckId(stageWhere, subject.Id, "ramo.");
                    if (subject.FromLevel < 1 || subject.ToLevel < subject.FromLevel)
                    {
                        _errors.Add(new ContentError(stageWhere, $"ramo {subject.Id}: desde debe ser 1 o más y hasta no puede ser menor que desde."));
                    }
                }

                foreach (PromotionRuleDefinition rule in stage.Promotion)
                {
                    if (rule.Failed < 0)
                    {
                        _errors.Add(new ContentError(stageWhere, "promocion: reprobados no puede ser negativo."));
                    }
                }
            }

            if (country.Admission != null)
            {
                AdmissionDefinition admission = country.Admission;
                if (country.GradeScale == null || admission.Tests.Count == 0
                    || admission.MinimumToApply < AdmissionDefinition.MinScore || admission.MinimumToApply > AdmissionDefinition.MaxScore
                    || admission.SchoolAverage <= 1 || admission.SchoolAverage >= 7)
                {
                    _errors.Add(new ContentError(where, "admision: necesita escala_notas, al menos una prueba, minimo_postulacion de 100 a 1000 y promedio_colegio entre 1 y 7 (en la escala de 1 a 7)."));
                }

                foreach (AdmissionTestDefinition test in admission.Tests)
                {
                    if (string.IsNullOrWhiteSpace(test.Id) || test.Id == LevelAdmissionDefinition.Nem || test.Id == LevelAdmissionDefinition.Ranking
                        || admission.Tests.Count(t => t.Id == test.Id) > 1
                        || !country.EducationStages.Any(st => st.Subjects.Any(sub => sub.Id == test.SubjectId)))
                    {
                        _errors.Add(new ContentError($"{where}, admision {test.Id}", "cada prueba tiene un id propio (que no sea nem ni ranking) y un ramo de las etapas del país."));
                    }
                }
            }

            if (country.GradeScale != null)
            {
                GradeScaleDefinition scale = country.GradeScale;
                if (!(scale.Min < scale.Pass && scale.Pass <= scale.Max) || scale.MarksPerYear < 1 || scale.Decimals < 0 || scale.Decimals > 2)
                {
                    _errors.Add(new ContentError(where, "escala_notas: debe ser minima < aprueba <= maxima, notas_por_ano 1 o más y decimales de 0 a 2."));
                }
            }

            int previousAge = -1;
            foreach (MortalityRateDefinition row in country.Mortality)
            {
                string rowWhere = $"{where}, mortalidad edad {row.Age}";
                if (row.Age <= previousAge)
                {
                    _errors.Add(new ContentError(rowWhere, "las edades deben ir de menor a mayor, sin repetirse."));
                }

                if (row.Female < 0 || row.Female > 1 || row.Male < 0 || row.Male > 1)
                {
                    _errors.Add(new ContentError(rowWhere, "femenino y masculino son probabilidades: deben estar entre 0 y 1."));
                }

                previousAge = row.Age;
            }

            foreach (PriorLifeDefinition prior in country.PriorLife)
            {
                if (prior.Age < 0 || prior.Flags.Count == 0 || prior.Flags.Any(string.IsNullOrWhiteSpace))
                {
                    _errors.Add(new ContentError($"{where}, vida_previa edad {prior.Age}", "la edad no puede ser negativa y debe tener al menos una marca no vacía."));
                }

                if (prior.Housing != null && country.Economy?.Housing?.Type(prior.Housing) == null)
                {
                    _errors.Add(new ContentError($"{where}, vida_previa edad {prior.Age}", $"la vivienda '{prior.Housing}' no está en economia.vivienda.tipos."));
                }

                if (prior.GroceryBasket != null && country.Economy?.Groceries?.Basket(prior.GroceryBasket) == null)
                {
                    _errors.Add(new ContentError($"{where}, vida_previa edad {prior.Age}", $"la compra '{prior.GroceryBasket}' no está en economia.supermercado.compras."));
                }
            }

            foreach (KeyValuePair<string, Newtonsoft.Json.Linq.JToken> law in country.LawsJson)
            {
                string lawWhere = $"{where}, {law.Key}";
                CheckId(lawWhere, law.Key, "ley.");
                if (CountryDefinition.LawValue(law.Value) == null)
                {
                    _errors.Add(new ContentError(lawWhere, "el valor de una ley debe ser sí/no (true/false), un número o un texto."));
                }
            }

            if (country.Diversity != null)
            {
                CheckWeights($"{where}, diversidad.orientaciones", country.Diversity.Orientations, DiversityDefinition.OrientationKeys);
                CheckWeights($"{where}, diversidad.identidades", country.Diversity.Identities, DiversityDefinition.IdentityKeys);
            }

            if (country.Faces != null)
            {
                CheckFaceWeights($"{where}, rostros.piel", country.Faces.Skin, Life.FaceRules.SkinBands);
                CheckFaceWeights($"{where}, rostros.ojos", country.Faces.Eyes, 4);
                CheckFaceWeights($"{where}, rostros.pelo", country.Faces.Hair, 5);
                if (country.Faces.MyopiaPerThousand < 0 || country.Faces.MyopiaPerThousand > 1000)
                {
                    _errors.Add(new ContentError($"{where}, rostros.miopes_por_mil", "debe estar entre 0 y 1000."));
                }
            }

            if (country.Economy != null)
            {
                ValidateInflation($"{where}, economia.inflacion", country.Economy.Inflation);
                if (country.Economy.Cycle != null)
                {
                    ValidateCycle($"{where}, economia.ciclo", country.Economy.Cycle, country.Economy.Inflation);
                }

                ValidatePayroll($"{where}, economia", country.Economy);
                ValidateHousing($"{where}, economia.vivienda", country);
                ValidateGroceries($"{where}, economia.supermercado", country.Economy.Groceries);
                ValidateServices($"{where}, economia.servicios", country.Economy.Services);
                if (country.Economy.HealthCare != null)
                {
                    ValidateHealthCare($"{where}, economia.salud", country.Economy);
                }
                if (country.Economy.Companies != null)
                {
                    ValidateCompanies($"{where}, economia.empresas", country.Economy.Companies);
                }

                if (country.Economy.JobSearch != null)
                {
                    ValidateJobSearch($"{where}, economia.busqueda_trabajo", country.Economy.JobSearch);
                }

                if (country.Economy.Ventures is VenturesDefinition ventures
                    && (ventures.FormalProfit <= 0 || ventures.InformalProfit <= 0 || ventures.Spread < 0
                        || ventures.FirstYearClosure < 0 || ventures.FirstYearClosure >= 1 || ventures.YearlyClosure < 0 || ventures.YearlyClosure >= 1
                        || ventures.FormalTax < 0 || ventures.FormalTax >= 1))
                {
                    _errors.Add(new ContentError($"{where}, economia.negocios", "las ganancias deben ser positivas y las probabilidades e impuesto entre 0 y 1."));
                }

                if (country.Economy.Vacations != null)
                {
                    ValidateVacations($"{where}, economia.vacaciones", country.Economy.Vacations);
                }

                if (country.Economy.Contracts != null)
                {
                    ValidateContracts($"{where}, economia.contratos", country.Economy.Contracts);
                }

                if (country.Economy.UnemploymentInsurance != null)
                {
                    ValidateUnemploymentInsurance($"{where}, economia.seguro_desempleo", country.Economy);
                }

                if (country.Economy.Banks != null)
                {
                    ValidateBanks($"{where}, economia.bancos", country.Economy.Banks, country.Economy.Debts, country.Economy.Services);
                }
            }

            FamilyRatesDefinition? family = country.NonPlayedFamily;
            if (family != null)
            {
                bool badRate = new[] { family.PartnerPerYear, family.ChildPerYear, family.SeparationPerYear, family.AdoptionPerYear }.Any(r => r < 0 || r > 1);
                if (badRate || family.PartnerMinAge < 12 || family.FertileMaxAge < family.PartnerMinAge || family.MaxChildren < 0)
                {
                    _errors.Add(new ContentError($"{where}, familia_no_jugada", "las probabilidades van de 0 a 1, edad_pareja_min desde 12, edad_fertil_max mayor que edad_pareja_min y max_hijos no negativo."));
                }
            }

            BirthFamilyDefinition? birth = country.BirthFamily;
            if (birth != null)
            {
                bool badKey = birth.Homes.Keys.Any(k => !BirthFamilyDefinition.HomeKeys.Contains(k));
                bool badWeights = birth.Homes.Values.Any(w => w < 0) || birth.Homes.Values.Sum() <= 0
                    || birth.OlderSiblings.Count == 0 || birth.OlderSiblings.Any(w => w < 0) || birth.OlderSiblings.Sum() <= 0;
                bool badRate = birth.FatherUnknown < 0 || birth.FatherUnknown > 1 || birth.WithGrandparents < 0 || birth.WithGrandparents > 1
                    || birth.PartnerWithChildren < 0 || birth.PartnerWithChildren > 1
                    || (birth.PartnerChildren.Count > 0 && (birth.PartnerChildren.Any(w => w < 0) || birth.PartnerChildren.Sum() <= 0));
                if (badKey || badWeights || badRate || birth.SiblingGapMin < 1 || birth.SiblingGapMax < birth.SiblingGapMin)
                {
                    _errors.Add(new ContentError($"{where}, familia_al_nacer", "con_quien usa solo " + string.Join(", ", BirthFamilyDefinition.HomeKeys) + " con pesos no negativos que suman más de 0; hermanos_mayores trae pesos no negativos que suman más de 0; papa_no_reconoce, con_abuelos y pareja_con_hijos van de 0 a 1; hijos_de_la_pareja trae pesos no negativos que suman más de 0; anos_entre_hermanos_min desde 1 y _max no menor que _min."));
                }
            }

            if (country.PeopleWork != null)
            {
                ValidatePeopleWork($"{where}, trabajo_de_la_gente", country.PeopleWork);
            }
        }

        /// <summary>
        /// "trabajo_de_la_gente": tramos de edad sin huecos raros, tasas de 0 a 1 y pegas que
        /// existen enteras en el juego (una carrera u oficio cargado), sin sumar más que todos.
        /// </summary>
        private void ValidatePeopleWork(string where, PeopleWorkDefinition work)
        {
            bool Rate(double r) => r >= 0 && r <= 1;
            if (work.Ages.Count == 0 || work.Ages.Any(a => a.From > a.To || a.From < work.MinAge || !Rate(a.Employed) || !Rate(a.Unemployment) || a.Unemployment >= 1 || a.Employed + a.Unemployed > 1))
            {
                _errors.Add(new ContentError(where + ".edades", "cada tramo necesita desde <= hasta (desde edad_min), ocupados y desocupacion entre 0 y 1, y ocupados más desocupados no pueden pasar de todos."));
            }

            if (work.HigherEducation != null && (work.HigherEducation.From > work.HigherEducation.To || !Rate(work.HigherEducation.Share)))
            {
                _errors.Add(new ContentError(where + ".estudia_superior", "desde <= hasta y parte entre 0 y 1."));
            }

            if (!Rate(work.WomenShare) || work.WomenShare == 0 || work.WomenShare == 1)
            {
                _errors.Add(new ContentError(where + ".mujeres_ocupadas", "va entre 0 y 1 (sin ser 0 ni 1)."));
            }

            foreach (PeopleJobDefinition job in work.Jobs)
            {
                if (!_careers.TryGetValue(job.CareerId, out CareerDefinition? career) || career.Areas.Count == 0)
                {
                    _errors.Add(new ContentError(where + ".pegas", $"la pega '{job.CareerId}' no es una carrera u oficio con áreas del juego: la gente solo trabaja en pegas que existen enteras."));
                }

                if (!Rate(job.Share) || (job.Women.HasValue && !Rate(job.Women.Value)))
                {
                    _errors.Add(new ContentError(where + ".pegas", $"'{job.CareerId}': parte y mujeres van de 0 a 1."));
                }
            }

            if (work.Jobs.Sum(j => j.Share) > 1)
            {
                _errors.Add(new ContentError(where + ".pegas", "las partes de las pegas suman más que todos los ocupados."));
            }
        }

        private void ValidateUnemploymentInsurance(string where, EconomyDefinition economy)
        {
            UnemploymentInsuranceDefinition insurance = economy.UnemploymentInsurance!;
            if (!economy.Payroll.Employee.Any(d => d.Id == insurance.Deduction))
            {
                _errors.Add(new ContentError(where, $"el descuento '{insurance.Deduction}' no está en liquidacion.dependiente."));
            }

            if (insurance.EmployerRate < 0 || insurance.EmployerRate > 1 || insurance.MinimumContributions < 1 || insurance.AverageMonths < 1)
            {
                _errors.Add(new ContentError(where, "aporte_empleador_cuenta de 0 a 1; cotizaciones_minimas y meses_promedio desde 1."));
            }

            if (insurance.Payments.Count == 0 || insurance.Payments.Any(p => p <= 0 || p > 1))
            {
                _errors.Add(new ContentError(where, "pagos necesita al menos un porcentaje, cada uno mayor que 0 y hasta 1."));
            }

            SolidarityFundDefinition? fund = insurance.SolidarityFund;
            if (fund != null && (fund.Flags.Count == 0 || fund.Payments < 1 || fund.Payments > insurance.Payments.Count
                || fund.MonthsWithLastEmployer < 0 || fund.FirstMinimum < 0 || fund.FirstMaximum < fund.FirstMinimum))
            {
                _errors.Add(new ContentError($"{where}.fondo_solidario", "necesita marcas, entre 1 y tantos pagos como la lista pagos, y un mínimo no mayor que el máximo."));
            }
        }

        private void ValidateHealthCare(string where, EconomyDefinition economy)
        {
            HealthCareDefinition health = economy.HealthCare!;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            CheckId(where, health.PublicId, "prevision.");
            seen.Add(health.PublicId);
            CheckId($"{where}, sin_ingresos", health.NoIncomeTierId, health.PublicId + ".");
            CheckUnique($"{where}, sin_ingresos", health.NoIncomeTierId, seen);
            if (health.Tiers.Count == 0)
            {
                _errors.Add(new ContentError($"{where}, tramos", "la previsión pública necesita al menos un tramo."));
            }

            for (int i = 0; i < health.Tiers.Count; i++)
            {
                HealthTierDefinition tier = health.Tiers[i];
                string tierWhere = $"{where}, tramos, {tier.Id}";
                CheckId(tierWhere, tier.Id, health.PublicId + ".");
                CheckUnique(tierWhere, tier.Id, seen);
                bool last = i == health.Tiers.Count - 1;
                if (last != !tier.UpToMinimumWages.HasValue
                    || (tier.UpToMinimumWages.HasValue && (tier.UpToMinimumWages <= 0 || (i > 0 && tier.UpToMinimumWages <= health.Tiers[i - 1].UpToMinimumWages))))
                {
                    _errors.Add(new ContentError(tierWhere, "hasta_sueldos_minimos va en todos los tramos menos el último, mayor que 0 y de menor a mayor."));
                }
            }

            foreach (HealthPlanDefinition plan in health.Plans)
            {
                string planWhere = $"{where}, planes, {plan.Id}";
                CheckId(planWhere, plan.Id, "prevision.");
                CheckUnique(planWhere, plan.Id, seen);
                if (plan.BasePrice < 0 || plan.Coverage < 0 || plan.Coverage > 1)
                {
                    _errors.Add(new ContentError(planWhere, "precio_base no negativo y cobertura de 0 a 1."));
                }
            }

            for (int i = 0; i < health.AgeFactors.Count; i++)
            {
                HealthAgeFactorDefinition band = health.AgeFactors[i];
                if (band.Factor <= 0 || band.FromAge < 0 || (i > 0 && band.FromAge <= health.AgeFactors[i - 1].FromAge))
                {
                    _errors.Add(new ContentError($"{where}, factores_edad", "cada factor mayor que 0, con edades desde 0 y de menor a mayor."));
                }
            }

            foreach (HealthCareServiceDefinition service in health.Services)
            {
                string serviceWhere = $"{where}, atenciones, {service.Id}";
                CheckId(serviceWhere, service.Id, "atencion.");
                CheckUnique(serviceWhere, service.Id, seen);
                if (service.Price < 0 || service.PublicCopay < 0)
                {
                    _errors.Add(new ContentError(serviceWhere, "precio y bono_publico no pueden ser negativos."));
                }
            }

            if (!economy.Payroll.Employee.Any(d => d.Id == health.DeductionId))
            {
                _errors.Add(new ContentError($"{where}, descuento", $"'{health.DeductionId}' no está en economia.liquidacion.dependiente."));
            }

            CheckId($"{where}, descuento_adicional", health.ExtraDeductionId, "descuento.");
            if (health.FreelanceRate < 0 || health.FreelanceRate > 1)
            {
                _errors.Add(new ContentError($"{where}, cotizacion_honorarios", "va de 0 a 1."));
            }
        }

        private void ValidateServices(string where, List<ServiceDefinition> services)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ServiceDefinition service in services)
            {
                string serviceWhere = $"{where}, {service.Id}";
                CheckId(serviceWhere, service.Id, "servicio.");
                if (!seen.Add(service.Id))
                {
                    _errors.Add(new ContentError(serviceWhere, "servicio repetido."));
                }

                if (service.BudgetGroup != null && System.Array.IndexOf(ServiceDefinition.BudgetGroups, service.BudgetGroup) < 0)
                {
                    _errors.Add(new ContentError(serviceWhere, $"presupuesto '{service.BudgetGroup}' no existe (usa {string.Join(", ", ServiceDefinition.BudgetGroups)})."));
                }

                service.CompiledConditions = CompileCondition(serviceWhere, service.Conditions);
                service.CompiledQuantity = CompileCondition(serviceWhere + " (cantidad)", service.Quantity);
                if (service.Options.Count == 0)
                {
                    _errors.Add(new ContentError(serviceWhere, "un servicio necesita al menos una opción."));
                }

                foreach (ServiceOptionDefinition option in service.Options)
                {
                    if (!option.Id.StartsWith(service.Id + ".", StringComparison.Ordinal))
                    {
                        _errors.Add(new ContentError($"{serviceWhere}, {option.Id}", $"el id de la opción debe empezar con '{service.Id}.'."));
                    }

                    if (!seen.Add(option.Id))
                    {
                        _errors.Add(new ContentError($"{serviceWhere}, {option.Id}", "opción repetida."));
                    }

                    if (option.Price < 0)
                    {
                        _errors.Add(new ContentError($"{serviceWhere}, {option.Id}", "el precio no puede ser negativo."));
                    }

                    ValidateHouseholdChoice($"{serviceWhere}, {option.Id}", option);
                }
            }
        }

        private void ValidateHouseholdChoice(string where, HouseholdChoiceDefinition choice)
        {
            foreach (KeyValuePair<string, int> pair in choice.Contributes)
            {
                if (Array.IndexOf(HouseholdChoiceDefinition.Contributions, pair.Key) < 0)
                {
                    _errors.Add(new ContentError(where, $"aporta '{pair.Key}' no existe (usa {string.Join(", ", HouseholdChoiceDefinition.Contributions)})."));
                }
                else if (Math.Abs(pair.Value) > HouseholdChoiceDefinition.MaxContribution)
                {
                    _errors.Add(new ContentError(where, $"aporta {pair.Key}: va de -{HouseholdChoiceDefinition.MaxContribution} a {HouseholdChoiceDefinition.MaxContribution}."));
                }
            }

            if (choice.Months.Any(m => m < 1 || m > 12))
            {
                _errors.Add(new ContentError(where, "meses van de 1 a 12."));
            }
        }

        private void ValidateGroceries(string where, GroceriesDefinition? groceries)
        {
            if (groceries == null)
            {
                return;
            }

            if (groceries.ChildFactor < 0 || groceries.ChildFactor > 2)
            {
                _errors.Add(new ContentError(where, "factor_hijo va de 0 a 2 (1 = un hijo come lo mismo que un adulto)."));
            }

            var seen = new HashSet<string>();
            foreach (GroceryBasketDefinition basket in groceries.Baskets)
            {
                CheckId($"{where}, {basket.Id}", basket.Id, "compra.");
                if (!seen.Add(basket.Id))
                {
                    _errors.Add(new ContentError($"{where}, {basket.Id}", "compra repetida."));
                }

                if (basket.PerPerson < 0)
                {
                    _errors.Add(new ContentError($"{where}, {basket.Id}", "costo_persona no puede ser negativo."));
                }

                ValidateHouseholdChoice($"{where}, {basket.Id}", basket);
            }
        }

        private void ValidateHousing(string where, CountryDefinition country)
        {
            HousingDefinition? housing = country.Economy?.Housing;
            List<CommuneDefinition> communes = country.Cities.SelectMany(c => c.Communes).ToList();
            if (housing == null)
            {
                if (communes.Any(c => c.Rents.Count > 0))
                {
                    _errors.Add(new ContentError(where, "las comunas tienen arriendos pero el país no define economia.vivienda."));
                }

                return;
            }

            if (housing.TermMonths < 1 || housing.DepositMonths < 0 || housing.AdjustEveryMonths < 1)
            {
                _errors.Add(new ContentError(where, "plazo_meses y reajuste_meses desde 1; garantia_meses no negativo."));
            }

            var seenTypes = new HashSet<string>();
            foreach (HousingTypeDefinition type in housing.Types)
            {
                string typeWhere = $"{where}, {type.Id}";
                CheckId(typeWhere, type.Id, "vivienda.");
                if (!seenTypes.Add(type.Id))
                {
                    _errors.Add(new ContentError(typeWhere, "tipo de vivienda repetido."));
                }

                if (!type.Listed)
                {
                    continue;
                }

                // Una vivienda con aviso: su clase, su forma (una genérica) y su tamaño.
                if (System.Array.IndexOf(HousingClasses, type.Class) < 0)
                {
                    _errors.Add(new ContentError(typeWhere, $"clase '{type.Class}' no existe (usa {string.Join(", ", HousingClasses)})."));
                }

                HousingTypeDefinition? form = housing.Type(type.FormId);
                if (type.FormId != type.Id && (form == null || form.Listed))
                {
                    _errors.Add(new ContentError(typeWhere, $"forma '{type.Form}' debe ser una vivienda genérica (sin clase) del país."));
                }

                if (type.Area <= 0 || type.Bedrooms <= 0 || type.Bathrooms < 0)
                {
                    _errors.Add(new ContentError(typeWhere, "m2 y dormitorios deben ser mayores que 0, y banos no negativo."));
                }

                if (!communes.Any(c => c.RentOf(type.Id) != null && c.Class == type.Class))
                {
                    _errors.Add(new ContentError(typeWhere, $"ninguna comuna de clase '{type.Class}' tiene su arriendo: no saldría en ningún aviso."));
                }
            }

            if (housing.Types.Any(t => t.Listed) && housing.Terms == null)
            {
                _errors.Add(new ContentError(where, "hay viviendas con aviso (con clase) pero falta economia.vivienda.arrendar."));
            }

            RentalTermsDefinition? terms = housing.Terms;
            if (terms != null && (terms.IncomeTimes <= 0 || terms.OwnerIncomeTimes <= 0 || terms.MonthsInJob < 0 || terms.MonthsInAdvance < 0
                || terms.AgencyFee < 0 || terms.AgencyFeeTax < 0 || terms.AgencyShare < 0 || terms.AgencyShare > 1
                || terms.ListingsPerType < 1 || terms.PriceSpread < 0 || terms.PriceSpread >= 1 || terms.GuarantorAffection < 0 || terms.GuarantorAffection > 100
                || terms.MaxRoommates < 0 || terms.WorkerMedianIncome < 0 || terms.AdReplyWeeks < 1 || terms.AdReplies < 1 || terms.DelinquencyRate < 0 || terms.DelinquencyRate > 1 || terms.RoommateAffection < 0 || terms.RoommateAffection > 100
                || terms.HouseholdIncomeByDecile.Count != 10 || terms.HouseholdIncomeByDecile.Any(i => i < 0)))
            {
                _errors.Add(new ContentError($"{where}.arrendar", "renta_veces y renta_veces_dueno mayores que 0; meses no negativos; avisos_corredora entre 0 y 1; avisos_por_vivienda desde 1; variacion_precio entre 0 y 1; carino_aval y carino_roomie entre 0 y 100; roomies_max e ingreso_ocupado_mediano no negativos; semanas_aviso_roomie y respuestas_aviso_roomie desde 1; morosidad entre 0 y 1; ingreso_hogar_deciles con 10 montos no negativos."));
            }

            PurchaseTermsDefinition? purchase = housing.Purchase;
            if (purchase != null && (!purchase.AppId.StartsWith("app.", StringComparison.Ordinal) || purchase.UnitValue <= 0
                || purchase.MinDownPayment <= 0 || purchase.MinDownPayment >= 1 || purchase.AnnualRate < 0
                || purchase.TermsYears.Count == 0 || purchase.TermsYears.Any(y => y < 1) || !purchase.TermsYears.Contains(purchase.ListingTermYears)
                || purchase.MaxPaymentShare <= 0 || purchase.MaxPaymentShare > 1 || purchase.MonthsInJob < 0 || purchase.MonthlyInsurance < 0
                || purchase.PurchaseCosts < 0 || purchase.ListingsPerType < 1 || purchase.PriceSpread < 0 || purchase.PriceSpread >= 1 || purchase.AppAge < 0
                || purchase.VisitWeeks < 1 || purchase.OfferDiscount <= 0 || purchase.OfferDiscount >= 1 || purchase.OfferAnswerWeeks < 1
                || purchase.OfferAcceptance < 0 || purchase.OfferAcceptance > 1 || purchase.OfferAcceptancePerOverprice < 0))
            {
                _errors.Add(new ContentError($"{where}.comprar", "app empieza con 'app.'; valor_unidad mayor que 0; pie_minimo entre 0 y 1; tasa_anual no negativa; plazos_anos con años desde 1 y que incluyan plazo_aviso; maximo_dividendo_sueldo entre 0 y 1; meses_trabajo, seguros_mes, gastos_compra y edad_app no negativos; avisos_por_vivienda desde 1; variacion_precio entre 0 y 1; semanas_visita y semanas_respuesta_oferta desde 1; rebaja_oferta entre 0 y 1; acepta_oferta entre 0 y 1; acepta_por_sobreprecio no negativo."));
            }

            foreach (MortgageBankDefinition bank in purchase?.Banks ?? new List<MortgageBankDefinition>())
            {
                if (bank.AnnualRate < 0 || bank.AnswerWeeks < 1 || bank.MinScore < 0
                    || country.Economy?.Banks?.Banks.All(b => b.Id != bank.BankId) != false)
                {
                    _errors.Add(new ContentError($"{where}.comprar.bancos", $"{bank.BankId}: tiene que ser un banco de economia.bancos, con tasa_anual y puntaje_minimo no negativos y semanas_respuesta desde 1."));
                }
            }

            if (purchase?.DownPaymentHelp is DownPaymentHelpDefinition help
                && (help.Roles.Count == 0 || help.Roles.Any(r => r != "madre" && r != "padre") || help.Shares.Count == 0 || help.Shares.Any(x => x <= 0 || x > 1) || help.WorkingSalaries < 0 || help.RetiredSalaries < 0
                    || help.MinAffection < 0 || help.FullAffection < help.MinAffection || help.AnswerWeeks < 1
                    || country.Economy?.Banks?.Savings?.Goal(help.Goal) == null))
            {
                _errors.Add(new ContentError($"{where}.comprar.ayuda_pie", "a_quien con 'madre' o 'padre'; partes entre 0 (sin incluirlo) y 1; sueldos_trabaja y sueldos_jubilado no negativos; carino_todo desde carino_minimo; semanas_respuesta desde 1; meta tiene que ser una meta de economia.bancos.ahorro."));
            }

            if (purchase?.HomeValue is HomeValueDefinition value && (value.AnnualSpread < 0 || value.Range < 0 || value.Range >= 1 || value.AnnualRise <= -1))
            {
                _errors.Add(new ContentError($"{where}.comprar.valor_casa", "alza_anual mayor que -1; variacion_anual no negativa; rango entre 0 y 1 (sin incluir el 1)."));
            }

            if (purchase?.Rental is HomeRentalDefinition rental
                && (rental.PriceSteps.Count == 0 || rental.PriceSteps.Count != rental.ApplicantsByPrice.Count || rental.PriceSteps.Any(p => p <= -1)
                    || rental.ApplicantsByPrice.Any(a => a < 0) || rental.ApplicantWeeks < 0 || rental.BrokerApplicantWeeks < 0
                    || rental.DepositMonths.Count == 0 || rental.DepositMonths.Any(m => m < 0) || rental.BrokerFeeMonths < 0 || rental.BrokerFeeContractShare < 0
                    || rental.BrokerFeeTax < 0 || rental.TermMonths < 1 || rental.NoticeMonths < 0 || rental.NoticeMonthsPerYear < 0 || rental.NoticeMonthsMax < 0
                    || rental.ReferenceLies < 0 || rental.ReferenceLies > 1 || rental.RentTaxExemptArea < 0
                    || rental.DiscountAskChance < 0 || rental.DiscountAskChance > 1 || rental.DiscountAsked < 0 || rental.DiscountAsked >= 1
                    || rental.MiddleAccepted < 0 || rental.MiddleAccepted > 1 || rental.KnowsSomeoneChance < 0 || rental.KnowsSomeoneChance > 1
                    || rental.StopsPayingChance < 0 || rental.StopsPayingChance > 1 || rental.PaysWhenDemanded < 0 || rental.PaysWhenDemanded > 1
                    || rental.AcceptsInstallments < 0 || rental.AcceptsInstallments > 1 || rental.Installments < 1 || rental.LawyerFee < 0
                    || rental.CopiedChance < 0 || rental.CopiedChance > 1 || rental.CopiedPrice < 0 || rental.CopiedPrice > 1 || rental.AdjustAskChance < 0 || rental.AdjustAskChance > 1
                    || (rental.StopsPayingMonths.Count != 0 && (rental.StopsPayingMonths.Count != 2 || rental.StopsPayingMonths[0] < 1 || rental.StopsPayingMonths[1] < rental.StopsPayingMonths[0]))
                    || (rental.LawsuitMonths.Count != 0 && (rental.LawsuitMonths.Count != 2 || rental.LawsuitMonths[0] < 1 || rental.LawsuitMonths[1] < rental.LawsuitMonths[0]))
                    || (rental.StopsPayingByReference.Count != 0 && rental.StopsPayingByReference.Count != 3)
                    || rental.ApplicantAges.Count != 2 || rental.ApplicantAges[0] < 18 || rental.ApplicantAges[1] < rental.ApplicantAges[0]))
            {
                _errors.Add(new ContentError($"{where}.comprar.arrendar_casa", "precios y postulantes_por_precio del mismo largo (precios mayores que -1, postulantes no negativos); semanas no negativas; garantia_meses con al menos una opción no negativa; comisiones, impuesto y avisos no negativos; plazo_meses desde 1; referencia_miente, pide_rebaja, rebaja, acepta_al_medio y conocido_en_comun entre 0 y 1; edad_postulantes [mínima desde 18, máxima]."));
            }

            foreach (PropertyTaxDefinition tax in purchase?.PropertyTaxes ?? new List<PropertyTaxDefinition>())
            {
                if (!tax.Id.StartsWith("impuesto.", StringComparison.Ordinal) || tax.AppraisalShare <= 0 || tax.Exempt < 0 || tax.Brackets.Count == 0
                    || tax.Brackets.Any(b => b.Rate < 0) || tax.Brackets.Take(tax.Brackets.Count - 1).Any(b => b.UpTo == null) || tax.Brackets[tax.Brackets.Count - 1].UpTo != null
                    || tax.Months.Count == 0 || tax.Months.Any(m => m < 1 || m > 12) || tax.Months.Distinct().Count() != tax.Months.Count
                    || tax.Communes.Any(c => communes.All(k => k.Id != c)))
                {
                    _errors.Add(new ContentError($"{where}.comprar.impuestos_casa", $"{tax.Id}: id empieza con 'impuesto.'; parte_avaluo mayor que 0; exento no negativo; tramos con tasa no negativa, todos con 'hasta' menos el último; meses del 1 al 12 sin repetir; comunas del país."));
                }
            }

            foreach (CommuneDefinition commune in communes)
            {
                // Las genéricas las arriendan los eventos en cualquier comuna: tienen que tener precio en todas.
                foreach (HousingTypeDefinition type in housing.Types.Where(t => !t.Listed && commune.RentOf(t.Id) == null))
                {
                    _errors.Add(new ContentError($"{where}, {commune.Id}", $"la comuna no tiene el arriendo de {type.Id}. Toda comuna debe tener el precio de cada vivienda genérica."));
                }

                foreach (string unknown in commune.Rents.Keys.Where(k => housing.Type(k) == null))
                {
                    _errors.Add(new ContentError($"{where}, {commune.Id}", $"el arriendo de '{unknown}' no es un tipo de economia.vivienda.tipos."));
                }

                foreach (string type in commune.Rents.Keys.Where(k => housing.Type(k)?.Listed == true && housing.Type(k)!.Class != commune.Class))
                {
                    _errors.Add(new ContentError($"{where}, {commune.Id}", $"'{type}' es de clase '{housing.Type(type)!.Class}' y la comuna es de clase '{commune.Class}': no se publica ahí."));
                }

                foreach (KeyValuePair<string, decimal> sale in commune.SalePrices)
                {
                    if (housing.Purchase == null || housing.Type(sale.Key)?.Listed != true || commune.RentOf(sale.Key) == null || sale.Value <= 0)
                    {
                        _errors.Add(new ContentError($"{where}, {commune.Id}", $"ventas de '{sale.Key}': falta economia.vivienda.comprar, no es una vivienda con aviso que se arriende en la comuna, o el precio no es mayor que 0."));
                    }
                }

                foreach (KeyValuePair<string, decimal> fee in commune.CommonFees)
                {
                    if (commune.RentOf(fee.Key) == null || fee.Value < 0)
                    {
                        _errors.Add(new ContentError($"{where}, {commune.Id}", $"gastos_comunes de '{fee.Key}': la comuna no tiene ese arriendo o el monto es negativo."));
                    }
                }
            }
        }

        private void ValidatePayroll(string where, EconomyDefinition economy)
        {
            SalaryDefinition? salaries = economy.Salaries;
            if (salaries != null && (salaries.Minimum < 0 || salaries.Typical < salaries.Minimum || salaries.NoDegreeRelative <= 0 || salaries.AdjustmentMonths < 1))
            {
                _errors.Add(new ContentError($"{where}.sueldos", "minimo no negativo, tipico no menor que minimo, relativo_sin_titulo mayor que 0 y reajuste_meses desde 1."));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (DeductionDefinition deduction in economy.Payroll.Employee.Concat(economy.Payroll.Freelance))
            {
                string deductionWhere = $"{where}.liquidacion, {deduction.Id}";
                CheckId(deductionWhere, deduction.Id, "descuento.");
                if (deduction.Rate < 0 || deduction.Rate > 1 || deduction.Cap < 0)
                {
                    _errors.Add(new ContentError(deductionWhere, "la tasa va de 0 a 1 y el tope no puede ser negativo."));
                }
            }

            foreach (List<DeductionDefinition> list in new[] { economy.Payroll.Employee, economy.Payroll.Freelance })
            {
                seen.Clear();
                foreach (DeductionDefinition deduction in list.Where(d => !seen.Add(d.Id)))
                {
                    _errors.Add(new ContentError($"{where}.liquidacion, {deduction.Id}", "descuento repetido."));
                }
            }

            CheckBrackets($"{where}.liquidacion.impuesto_mensual", economy.Payroll.MonthlyTax);

            ExpensesDefinition? expenses = economy.Expenses;
            if (expenses != null)
            {
                if (expenses.FromAge < 0 || expenses.HappinessInRed < 0)
                {
                    _errors.Add(new ContentError($"{where}.gastos", "edad_desde y felicidad_en_rojo no pueden ser negativos."));
                }

                var seenExpenses = new HashSet<string>(StringComparer.Ordinal);
                foreach (ExpenseDefinition expense in expenses.Categories)
                {
                    string expenseWhere = $"{where}.gastos, {expense.Id}";
                    CheckId(expenseWhere, expense.Id, "gasto.");
                    if (!seenExpenses.Add(expense.Id))
                    {
                        _errors.Add(new ContentError(expenseWhere, "gasto repetido."));
                    }

                    expense.CompiledAmount = CompileCondition(expenseWhere + " (monto)", expense.Amount);
                    expense.CompiledConditions = CompileCondition(expenseWhere, expense.Conditions);
                    if (expense.CompiledAmount == null && string.IsNullOrWhiteSpace(expense.Amount))
                    {
                        _errors.Add(new ContentError(expenseWhere, "falta el monto."));
                    }
                }

                if (expenses.DeficitLimit < 0 || (expenses.DeficitLimit.HasValue && expenses.DeficitDebt == null))
                {
                    _errors.Add(new ContentError($"{where}.gastos.cupo_deficit", "el cupo no puede ser negativo y necesita deuda_por_deficit."));
                }

                if (expenses.LateSurcharge < 0 || expenses.LateSurcharge > 1)
                {
                    _errors.Add(new ContentError($"{where}.gastos.recargo_atraso", "el recargo va de 0 a 1 (0,03 = 3 % al mes)."));
                }

                if (expenses.DeficitDebt != null && economy.Debts?.Type(expenses.DeficitDebt) == null)
                {
                    _errors.Add(new ContentError($"{where}.gastos.deuda_por_deficit", $"la deuda '{expenses.DeficitDebt}' no está en economia.deudas."));
                }
            }

            string? mortgageDebt = economy.Housing?.Purchase?.Paperwork?.MortgageDebt;
            if (mortgageDebt != null && economy.Debts?.Type(mortgageDebt) == null)
            {
                _errors.Add(new ContentError($"{where}.vivienda.comprar.tramites.deuda_hipotecaria", $"la deuda '{mortgageDebt}' no está en economia.deudas."));
            }

            PensionsDefinition? pensions = economy.Pensions;
            PensionAccountDefinition? account = pensions?.IndividualAccount;
            if (account != null)
            {
                if (!economy.Payroll.Employee.Any(d => d.Id == account.Deduction))
                {
                    _errors.Add(new ContentError($"{where}.jubilacion.cuenta_individual", $"el descuento '{account.Deduction}' no está en liquidacion.dependiente."));
                }

                if (account.ShareToAccount < 0 || account.ShareToAccount > 1 || account.FreelanceRate < 0 || account.FreelanceRate > 1 || account.RealAnnualReturn <= -1 || account.PensionYears < 1 || account.WomenPensionYears < 1 || account.MenPensionYears < 1)
                {
                    _errors.Add(new ContentError($"{where}.jubilacion.cuenta_individual", "parte_a_la_cuenta y tasa_honorarios de 0 a 1, rentabilidad_real_anual mayor que -1 y anos_de_pension (también los de mujeres y hombres) desde 1."));
                }
            }

            PayAsYouGoPensionDefinition? payAsYouGo = pensions?.PayAsYouGo;
            if (payAsYouGo != null)
            {
                if (account != null)
                {
                    _errors.Add(new ContentError($"{where}.jubilacion", "un país tiene cuenta_individual o reparto, no los dos."));
                }

                if (!economy.Payroll.Employee.Any(d => d.Id == payAsYouGo.Deduction))
                {
                    _errors.Add(new ContentError($"{where}.jubilacion.reparto", $"el descuento '{payAsYouGo.Deduction}' no está en liquidacion.dependiente."));
                }

                if (payAsYouGo.MinimumYears < 0 || payAsYouGo.SharePerYear < 0 || payAsYouGo.AverageYears < 1 || payAsYouGo.UniversalBase < 0 || payAsYouGo.Minimum < 0)
                {
                    _errors.Add(new ContentError($"{where}.jubilacion.reparto", "anos_minimos, porcentaje_por_ano, base_universal y minima no negativos; anos_promedio desde 1."));
                }
            }

            UniversalPensionDefinition? universal = pensions?.UniversalPension;
            if (universal != null && (universal.Amount < 0 || universal.FullUpTo < 0 || (universal.FullUpTo.HasValue != universal.NoneFrom.HasValue) || universal.NoneFrom <= universal.FullUpTo))
            {
                _errors.Add(new ContentError($"{where}.jubilacion.pension_universal", "monto no negativo; completa_hasta y sin_pension_desde van juntos y el segundo es mayor."));
            }

            DebtsDefinition? debts = economy.Debts;
            if (debts != null)
            {
                if (debts.MonthsToDelinquent < 1 || debts.MonthsToPrescription < debts.MonthsToDelinquent)
                {
                    _errors.Add(new ContentError($"{where}.deudas", "meses_para_moroso desde 1 y meses_prescripcion no menor que meses_para_moroso."));
                }

                var seenDebts = new HashSet<string>(StringComparer.Ordinal);
                foreach (DebtTypeDefinition type in debts.Types)
                {
                    string debtWhere = $"{where}.deudas, {type.Id}";
                    CheckId(debtWhere, type.Id, "deuda.");
                    if (!seenDebts.Add(type.Id))
                    {
                        _errors.Add(new ContentError(debtWhere, "deuda repetida."));
                    }

                    if (type.AnnualRate < 0 || type.Installments < 1 || type.MinimumPaymentRate <= 0 || type.MinimumPaymentRate > 1
                        || type.MinimumPaymentAmount < 0 || type.RescheduleInstallments < 1 || type.WriteOffMonths < 1)
                    {
                        _errors.Add(new ContentError(debtWhere, "tasa_anual no negativa, cuotas, cuotas_repactacion y meses_para_castigo desde 1, pago_minimo mayor que 0 y hasta 1, pago_minimo_monto no negativo."));
                    }

                    type.CompiledPaymentCondition = CompileCondition(debtWhere + " (condicion_pago)", type.PaymentCondition);
                }
            }

            if (economy.Inheritance != null && economy.Inheritance.PartnerShares < 0)
            {
                _errors.Add(new ContentError($"{where}.herencia", "porciones_pareja no puede ser negativo."));
            }

            InheritanceDefinition? inheritance = economy.Inheritance;
            if (inheritance != null)
            {
                bool badPortion = inheritance.FreePortion < 0 || inheritance.Betterment < 0 || inheritance.WillPortion >= 1;
                bool badChance = inheritance.WillShare < 0 || inheritance.WillShare > 1
                    || inheritance.HomeOwnership.Any(h => h.Probability < 0 || h.Probability > 1 || h.FromAge < 0);
                if (badPortion || badChance)
                {
                    _errors.Add(new ContentError($"{where}.herencia", "libre_disposicion y mejoras no negativas y sumadas bajo 1; con_testamento y casa_propia.probabilidad entre 0 y 1; desde_edad no negativa."));
                }
            }

            AnnualTaxDefinition? annual = economy.AnnualTax;
            if (annual != null)
            {
                CheckBrackets($"{where}.declaracion_anual.tramos", annual.Brackets);
                bool badRate = new[] { annual.FreelancePresumedExpenses, annual.FreelanceContributionBase, annual.FreelanceContributionRate, annual.LatePenalty }.Any(r => r < 0 || r > 1);
                if (annual.Month < 1 || annual.Month > 12 || badRate || annual.FreelancePresumedExpensesCap < 0)
                {
                    _errors.Add(new ContentError($"{where}.declaracion_anual", "mes de 1 a 12; gastos presuntos, base y tasa de cotización y multa entre 0 y 1; tope no negativo."));
                }
            }
        }

        private void CheckBrackets(string where, IReadOnlyList<TaxBracketDefinition> brackets)
        {
            for (int i = 0; i < brackets.Count; i++)
            {
                if (brackets[i].Rate < 0 || brackets[i].Rate > 1 || brackets[i].From < 0 || (i > 0 && brackets[i].From <= brackets[i - 1].From))
                {
                    _errors.Add(new ContentError(where, "los tramos van de menor a mayor (desde), sin repetirse, con tasa de 0 a 1."));
                    return;
                }
            }
        }

        private void ValidateCycle(string where, EconomicCycleDefinition cycle, InflationDefinition inflation)
        {
            if (cycle.Phase(cycle.InitialPhase) == null)
            {
                _errors.Add(new ContentError(where, $"fase_inicial '{cycle.InitialPhase}' no es una de sus fases."));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (EconomicPhaseDefinition phase in cycle.Phases)
            {
                string phaseWhere = $"{where}, {phase.Id}";
                CheckId(phaseWhere, phase.Id, "economia.ciclo.");
                if (!seen.Add(phase.Id))
                {
                    _errors.Add(new ContentError(phaseWhere, "fase repetida."));
                }

                if (phase.InflationRegime != null && inflation.Regime(phase.InflationRegime) == null)
                {
                    _errors.Add(new ContentError(phaseWhere, $"inflacion: '{phase.InflationRegime}' no es un régimen de inflación de este país."));
                }

                if (phase.PensionFundShock <= -1)
                {
                    _errors.Add(new ContentError(phaseWhere, "golpe_fondos debe ser mayor que -1."));
                }

                foreach (KeyValuePair<string, double> change in phase.AnnualSwitch)
                {
                    if (cycle.Phase(change.Key) == null || change.Key == phase.Id || change.Value < 0 || change.Value > 1)
                    {
                        _errors.Add(new ContentError(phaseWhere, $"cambio_anual: '{change.Key}' debe ser otra fase de este país, con probabilidad entre 0 y 1."));
                    }
                }

                if (phase.AnnualSwitch.Values.Sum() > 1)
                {
                    _errors.Add(new ContentError(phaseWhere, "cambio_anual: las probabilidades suman más de 1."));
                }
            }
        }

        private void ValidateInflation(string where, InflationDefinition inflation)
        {
            if (inflation.Regimes.Count == 0)
            {
                _errors.Add(new ContentError(where, "debe tener al menos un régimen."));
            }

            if (inflation.InitialIndex <= 0 || inflation.InitialIndex > 1)
            {
                _errors.Add(new ContentError(where, "indice_inicial debe ser mayor que 0 y hasta 1 (los montos de los paquetes son los precios de hoy)."));
            }

            // Quitar ceros con menos de lo que se quita dejaría la moneda en cero o sin fin.
            if (inflation.CurrencyReform is CurrencyReformDefinition reform)
            {
                CheckId($"{where}, quitar_ceros", reform.Journal, "diario.");
                if (reform.Zeros < 1 || reform.Zeros > 6 || reform.Threshold <= 1)
                {
                    _errors.Add(new ContentError($"{where}, quitar_ceros", "ceros debe estar entre 1 y 6, y al_llegar debe ser mayor que 1."));
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (InflationRegimeDefinition regime in inflation.Regimes)
            {
                string regimeWhere = $"{where}, {regime.Id}";
                CheckId(regimeWhere, regime.Id, "economia.inflacion.");
                if (!seen.Add(regime.Id))
                {
                    _errors.Add(new ContentError(regimeWhere, "régimen repetido."));
                }

                if (regime.AnnualMin <= -1 || regime.AnnualMax < regime.AnnualMin || regime.MonthlyVariation < 0)
                {
                    _errors.Add(new ContentError(regimeWhere, "anual_min debe ser mayor que -1, anual_max no menor que anual_min y variacion_mensual no negativa."));
                }

                foreach (KeyValuePair<string, double> change in regime.AnnualSwitch)
                {
                    if (inflation.Regime(change.Key) == null || change.Key == regime.Id)
                    {
                        _errors.Add(new ContentError(regimeWhere, $"cambio_anual: '{change.Key}' no es otro régimen de este país."));
                    }

                    if (change.Value < 0 || change.Value > 1)
                    {
                        _errors.Add(new ContentError(regimeWhere, $"cambio_anual: la probabilidad de '{change.Key}' debe estar entre 0 y 1."));
                    }
                }

                if (regime.AnnualSwitch.Values.Sum() > 1)
                {
                    _errors.Add(new ContentError(regimeWhere, "cambio_anual: las probabilidades suman más que 1."));
                }
            }

            if (inflation.Regime(inflation.InitialRegime) == null)
            {
                _errors.Add(new ContentError(where, $"regimen_inicial '{inflation.InitialRegime}' no es uno de sus regímenes."));
            }
        }

        private void ValidateSavings(string where, SavingsDefinition savings)
        {
            string[] kinds = { SavingsProductDefinition.Account, SavingsProductDefinition.Deposit, SavingsProductDefinition.Fund };
            if (savings.Products.Count == 0 || savings.Products.Select(p => p.Id).Distinct().Count() != savings.Products.Count)
            {
                _errors.Add(new ContentError(where, "debe haber al menos un producto, sin ids repetidos."));
            }

            foreach (SavingsProductDefinition product in savings.Products)
            {
                bool deposit = product.Kind == SavingsProductDefinition.Deposit;
                if (!product.Id.StartsWith("ahorro.", StringComparison.Ordinal) || !kinds.Contains(product.Kind)
                    || product.RealRate < -0.15 || product.RealRate > 0.1
                    || (product.NominalRate.HasValue && (product.NominalRate.Value < 0 || product.NominalRate.Value > 1 || product.RealRate != 0))
                    || deposit != (product.TermsDays.Count > 0) || product.TermsDays.Any(d => d < 7) || product.TermsDays.Distinct().Count() != product.TermsDays.Count
                    || product.AnnualSwing < 0 || product.ShockShare < 0 || product.ShockShare > 1)
                {
                    _errors.Add(new ContentError($"{where}, {product.Id}", "el id parte con 'ahorro.', el tipo es cuenta, deposito o fondo, la tasa_real va de -0,15 a 0,1 (o una tasa_nominal de 0 a 1, sin tasa_real), solo el depósito tiene plazos_dias (de 7 días o más, sin repetir) y variacion_anual y parte_golpe no son negativas (parte_golpe hasta 1)."));
                }
            }

            if (savings.Goals.Count == 0 || savings.Goals.Select(g => g.Id).Distinct().Count() != savings.Goals.Count)
            {
                _errors.Add(new ContentError(where, "debe haber al menos una meta, sin ids repetidos."));
            }

            foreach (SavingsGoalKindDefinition goal in savings.Goals)
            {
                if (!goal.Id.StartsWith("meta.", StringComparison.Ordinal) || savings.Product(goal.Product) == null || goal.Salaries < 0 || goal.Amount < 0 || (goal.Salaries > 0 && goal.Amount > 0))
                {
                    _errors.Add(new ContentError($"{where}, {goal.Id}", "el id parte con 'meta.', el producto está en ahorro.productos y la meta va en sueldos o en monto (no las dos, ni negativas)."));
                }
            }

            SavingsGoalKindDefinition? aside = savings.Goal(savings.AsideGoal);
            if (aside == null || savings.Product(aside.Product)?.Kind == SavingsProductDefinition.Deposit)
            {
                _errors.Add(new ContentError(where, $"meta_apartado '{savings.AsideGoal}' debe ser una de sus metas, guardada en cuenta o fondo (no en un depósito a plazo)."));
            }

            if (savings.AsideRates.Count == 0 || savings.AsideRates[0] != 0 || savings.AsideRates.Any(r => r < 0 || r >= 1)
                || !savings.AsideRates.Zip(savings.AsideRates.Skip(1), (a, b) => a < b).All(x => x))
            {
                _errors.Add(new ContentError(where, "apartar parte en 0 y sigue de menor a mayor, siempre bajo 1."));
            }
        }

        private void ValidateBanks(string where, BanksDefinition banks, DebtsDefinition? debts, IReadOnlyList<ServiceDefinition>? services)
        {
            if (banks.Banks.Count == 0 || banks.MinAge < 14)
            {
                _errors.Add(new ContentError(where, "debe haber al menos un banco y la edad mínima es de 14 años o más."));
            }

            if (banks.Banks.Select(b => b.Id).Distinct().Count() != banks.Banks.Count)
            {
                _errors.Add(new ContentError(where, "hay bancos con el mismo id."));
            }

            foreach (BankDefinition bank in banks.Banks)
            {
                if (bank.MonthlyFee < 0 || bank.MinIncome < 0 || !bank.Id.StartsWith("banco.", StringComparison.Ordinal))
                {
                    _errors.Add(new ContentError($"{where}, {bank.Id}", "el id parte con 'banco.' y la mantención y la renta mínima no son negativas."));
                }

                if (bank.LoanMax < 0 || bank.LoanMinScore < 0 || bank.LoanMinScore > CreditScoreRules.Max)
                {
                    _errors.Add(new ContentError($"{where}, {bank.Id}", $"consumo_maximo no es negativo y consumo_puntaje_minimo va de 0 a {CreditScoreRules.Max}."));
                }

                if (bank.Kind != "estatal" && bank.Kind != "grande" && bank.Kind != "digital")
                {
                    _errors.Add(new ContentError($"{where}, {bank.Id}", $"el tipo '{bank.Kind}' no existe (estatal, grande o digital)."));
                }
            }

            ConsumerLoanDefinition? loan = banks.Loan;
            if (loan != null)
            {
                DebtTypeDefinition? type = debts?.Type(loan.Debt);
                if (type == null || !type.GivesMoney || type.MinimumPaymentRate.HasValue || type.PaysFromBalance)
                {
                    _errors.Add(new ContentError($"{where}, consumo", $"la deuda '{loan.Debt}' debe estar en economia.deudas, entregar dinero y pagarse en cuotas fijas."));
                }

                bool amountsOk = loan.Amounts.Count > 0 && loan.Amounts[0] > 0 && loan.Amounts.Zip(loan.Amounts.Skip(1), (a, b) => a < b).All(x => x);
                bool termsOk = loan.Terms.Count > 0 && loan.Terms.All(t => t >= 2) && loan.Terms.Distinct().Count() == loan.Terms.Count;
                if (!amountsOk || !termsOk || loan.MaxDebtShare <= 0 || loan.MaxDebtShare >= 1 || loan.MinMonthsInJob < 0
                    || loan.TaxPerMonth < 0 || loan.MaxTax < 0 || loan.MaxTax >= 1)
                {
                    _errors.Add(new ContentError($"{where}, consumo", "los montos son positivos y de menor a mayor, los plazos de 2 cuotas o más y sin repetir, el máximo de cuotas va entre 0 y 1 y el impuesto no es negativo."));
                }
            }

            CreditCardsDefinition? cards = banks.Cards;
            if (cards != null)
            {
                DebtTypeDefinition? type = debts?.Type(cards.Debt);
                if (type == null || type.GivesMoney || !type.MinimumPaymentRate.HasValue)
                {
                    _errors.Add(new ContentError($"{where}, tarjetas", $"la deuda '{cards.Debt}' debe estar en economia.deudas, no entregar dinero y tener pago mínimo (rotativa)."));
                }

                if (cards.Cards.Count == 0 || cards.Cards.Select(c => c.Id).Distinct().Count() != cards.Cards.Count
                    || cards.Cards.Any(c => !c.Id.StartsWith("tarjeta.", StringComparison.Ordinal) || c.MinIncome < 0 || c.MinScore < 0 || c.MinScore > CreditScoreRules.Max || c.LimitTimesIncome <= 0))
                {
                    _errors.Add(new ContentError($"{where}, tarjetas", $"hay al menos una tarjeta, sin ids repetidos, cada id parte con 'tarjeta.', la renta no es negativa, el puntaje va de 0 a {CreditScoreRules.Max} y el cupo es más que 0."));
                }

                foreach (string key in cards.Expenses.Where(k => k != Economy.CreditCardRules.GroceriesKey && k != Economy.CreditCardRules.HealthPlanKey
                    && (services == null || !services.Any(sv => sv.Id == k))))
                {
                    _errors.Add(new ContentError($"{where}, tarjetas, gastos", $"'{key}' no es un servicio de economia.servicios, '{Economy.CreditCardRules.GroceriesKey}' ni '{Economy.CreditCardRules.HealthPlanKey}'."));
                }
            }

            foreach (BankDefinition bank in banks.Banks.Where(b => b.Cards.Count > 0))
            {
                if (cards == null || bank.Cards.Any(id => cards.Card(id) == null))
                {
                    _errors.Add(new ContentError($"{where}, {bank.Id}", "sus tarjetas deben estar en economia.bancos.tarjetas."));
                }
            }

            SavingsDefinition? savings = banks.Savings;
            if (savings != null)
            {
                ValidateSavings($"{where}, ahorro", savings);
            }

            CreditScoreDefinition? score = banks.Score;
            if (score != null)
            {
                bool bandsOk = score.Bands.Count > 0 && score.Bands[0].From == 1
                    && score.Bands.Zip(score.Bands.Skip(1), (a, b) => a.From < b.From).All(x => x)
                    && score.Bands.All(b => b.From <= CreditScoreRules.Max);
                if (!bandsOk)
                {
                    _errors.Add(new ContentError($"{where}, puntaje", $"los tramos van de menor a mayor, el primero desde 1 y ninguno pasado {CreditScoreRules.Max}."));
                }

                if (score.Initial < 1 || score.Initial > CreditScoreRules.Max || score.MaxWhileDelinquent < 1 || score.MaxWhileDelinquent > CreditScoreRules.Max
                    || score.MaxRisePerMonth <= 0 || score.MaxDropPerMonth <= 0 || score.MaxDebtShare <= 0 || score.MaxDebtShare >= 1
                    || score.PerMonthOnTime < 0 || score.MaxMonthsOnTime < 0 || score.PerYearWithAccount < 0 || score.MaxYearsWithAccount < 0
                    || score.PerPointOverMax < 0 || score.PerMonthLate < 0)
                {
                    _errors.Add(new ContentError($"{where}, puntaje", $"el inicial y el máximo en el registro van de 1 a {CreditScoreRules.Max}, lo que sube y baja al mes es más que 0, el máximo de cuotas va entre 0 y 1 y los puntos no son negativos."));
                }
            }
        }

        private void ValidateVacations(string where, VacationsDefinition vacations)
        {
            if (vacations.Tiers.Count == 0 || vacations.Tiers[0].FromYears != 0)
            {
                _errors.Add(new ContentError(where, "los tramos deben partir con uno desde 0 años."));
            }

            for (int i = 0; i < vacations.Tiers.Count; i++)
            {
                if (vacations.Tiers[i].Days <= 0 || (i > 0 && vacations.Tiers[i].FromYears <= vacations.Tiers[i - 1].FromYears))
                {
                    _errors.Add(new ContentError(where, "cada tramo tiene días positivos y empieza después del anterior."));
                }
            }

            if (vacations.Unit != "habiles" && vacations.Unit != "corridos")
            {
                _errors.Add(new ContentError(where, $"la unidad '{vacations.Unit}' no existe (habiles o corridos)."));
            }

            if (vacations.MaxYearsSaved < 1 || vacations.DayDivisor <= 0 || vacations.PaidDaysPerDay <= 0
                || vacations.ProgressiveFromYears < 0 || vacations.ProgressiveEveryYears < 0 || vacations.ProgressiveMaxPriorYears < 0
                || (vacations.ProgressiveFromYears > 0 && vacations.ProgressiveEveryYears == 0))
            {
                _errors.Add(new ContentError(where, "acumula_maximo_anos, divisor_dia y dias_pagados_por_dia deben ser positivos, y el progresivo necesita cada cuántos años."));
            }
        }

        private void ValidateContracts(string where, FixedTermContractsDefinition contracts)
        {
            if (contracts.YoungShare < 0 || contracts.YoungShare > 1 || contracts.Share < 0 || contracts.Share > 1)
            {
                _errors.Add(new ContentError(where, "las proporciones de plazo fijo van entre 0 y 1."));
            }

            if (contracts.Months.Count == 0 || contracts.Months.Any(m => m <= 0) || contracts.YoungMonths.Any(m => m <= 0) || contracts.MaxRenewals < 0)
            {
                _errors.Add(new ContentError(where, "necesita al menos un largo en meses (positivo) y renovaciones_maximas no puede ser negativo."));
            }

            if (contracts.Renewal.Count == 0 || contracts.Renewal[contracts.Renewal.Count - 1].PerformanceBelow != null
                || contracts.Renewal.Take(contracts.Renewal.Count - 1).Any(b => b.PerformanceBelow == null)
                || contracts.Renewal.Any(b => b.Probability < 0 || b.Probability > 1))
            {
                _errors.Add(new ContentError(where, "renovar necesita tramos con probabilidad entre 0 y 1; solo el último va sin desempeno_menor_a."));
            }
        }

        private void ValidateJobSearch(string where, JobSearchDefinition search)
        {
            if (search.Methods.Count == 0)
            {
                _errors.Add(new ContentError(where, "debe tener al menos una forma de buscar."));
            }

            foreach (string company in search.Companies)
            {
                CheckId($"{where}, empresas", company, "empresa.");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (JobSearchMethodDefinition method in search.Methods)
            {
                string methodWhere = $"{where}, {method.Id}";
                CheckId(methodWhere, method.Id, "busqueda.forma.");
                if (!seen.Add(method.Id))
                {
                    _errors.Add(new ContentError(methodWhere, "forma repetida."));
                }

                if (method.WeeklyInterview < 0 || method.WeeklyInterview > 1 || method.ApplicationsPerWeek < 0)
                {
                    _errors.Add(new ContentError(methodWhere, "entrevista_semanal entre 0 y 1, y postulaciones_semana desde 0."));
                }
            }

            JobNegotiationDefinition n = search.Negotiation;
            bool badChance = new[] { search.InterviewSuccess, n.RaiseChance, n.WithdrawChance }.Any(p => p < 0 || p > 1) || n.RaiseChance + n.WithdrawChance > 1;
            bool badFactor = new[] { search.DegreeFactor, search.AgeFactor, search.LongSearchFactor, search.ExperienceCap }.Any(f => f < 0) || search.PerYearOfExperience < 0 || n.Raise < 0;
            if (badChance || badFactor || search.ContactAffection < 0 || search.ContactAffection > 100 || search.MonthsForTypicalSalary < 0)
            {
                _errors.Add(new ContentError(where, "probabilidades entre 0 y 1 (prob_mejora + prob_retiro hasta 1), factores no negativos y carino_contacto entre 0 y 100."));
            }
        }

        private void ValidateCompanies(string where, CompaniesDefinition companies)
        {
            if (companies.Sizes.Count == 0 || companies.Sizes.Sum(s => s.Weight) <= 0 || companies.SameCompany < 0 || companies.SameCompany > 1)
            {
                _errors.Add(new ContentError(where, "debe tener al menos un tamaño con peso, y misma_empresa entre 0 y 1."));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (CompanySizeDefinition size in companies.Sizes)
            {
                string sizeWhere = $"{where}, {size.Id}";
                CheckId(sizeWhere, size.Id, "empresa.tamano.");
                if (!seen.Add(size.Id))
                {
                    _errors.Add(new ContentError(sizeWhere, "tamaño repetido."));
                }

                bool badChance = new[] { size.AnnualBankruptcy, size.AnnualGrowth, size.AnnualShrink }.Any(p => p < 0 || p > 1);
                if (size.Weight < 0 || size.SalaryRelative <= 0 || size.MaxPositionDepth < 0 || badChance)
                {
                    _errors.Add(new ContentError(sizeWhere, "peso no negativo, sueldo_relativo mayor que 0, cargo_maximo desde 0 y probabilidades entre 0 y 1."));
                }
            }
        }

        private void ValidateCareer(CareerDefinition career)
        {
            string where = $"carrera {career.Id}";
            CheckId(where, career.Id, career.IsOccupation ? "oficio." : "carrera.");
            string taskPrefix = "tarea." + career.Id.Substring(career.Id.IndexOf('.') + 1) + ".";
            foreach (CareerTaskDefinition task in career.Tasks)
            {
                task.CareerId = career.Id;
                CheckId(where + ", tareas", task.Id, taskPrefix);
                if (!_careerTasks.ContainsKey(task.Id))
                {
                    _careerTasks.Add(task.Id, task);
                }
                else
                {
                    _errors.Add(new ContentError($"{where}, {task.Id}", "id de tarea repetido."));
                }

                if (task.Day.HasValue && (task.Day < 1 || task.Day > 28))
                {
                    _errors.Add(new ContentError($"{where}, {task.Id}", "dia debe estar entre 1 y 28 (todos los meses lo tienen)."));
                }
            }

            if (career.Tasks.Count > 0 && career.Tasks.Count < Work.WorkTaskRules.MinPerCareer)
            {
                _errors.Add(new ContentError(where + ", tareas", $"con tareas, hacen falta al menos {Work.WorkTaskRules.MinPerCareer} para turnarlas mes a mes."));
            }
            if (career.Occupation != null)
            {
                OccupationDefinition job = career.Occupation;
                if (job.BaseSalary <= 0 || job.BaseSalaryByCountry.Values.Any(v => v <= 0) || job.TypicalVariable < 0 || (job.Season.Count != 0 && job.Season.Count != 12) || job.Season.Any(m => m <= 0))
                {
                    _errors.Add(new ContentError(where + ", oficio", "sueldo_base mayor que 0, variable_tipico desde 0 y temporada con 12 meses mayores que 0."));
                }

                if (job.VariableKind != null && !OccupationDefinition.VariableKinds.Contains(job.VariableKind))
                {
                    _errors.Add(new ContentError(where + ", oficio", $"pago_variable debe ser uno de: {string.Join(", ", OccupationDefinition.VariableKinds)}."));
                }

                if (career.Levels.Count > 0)
                {
                    _errors.Add(new ContentError(where, "un oficio no tiene niveles de estudio."));
                }
            }

            foreach (CourseDefinition course in career.Courses)
            {
                CheckId(where + ", ramos", course.Id, "ramo.");
                if (course.Institutions.Any(i => !CareerLevelDefinition.Institutions.Contains(i)))
                {
                    _errors.Add(new ContentError($"{where}, {course.Id}", $"instituciones debe ser de: {string.Join(", ", CareerLevelDefinition.Institutions)}."));
                }

                if (course.FromSemester < 1 || course.LastSemester < course.FromSemester)
                {
                    _errors.Add(new ContentError($"{where}, {course.Id}", "desde va de 1 en adelante y hasta no puede ser menor que desde."));
                }

                if (course.Deliveries < 0 || course.Deliveries > 4 || (course.Deliveries > 0 && (course.WrittenTests || course.Last)))
                {
                    _errors.Add(new ContentError($"{where}, {course.Id}", "entregas va de 0 a 4 y solo en un ramo con \"prueba_escrita\": false que no sea el de título (D5a4)."));
                }

                if (course.ChoosesArea && (course.Deliveries == 0 || career.Areas.Count == 0))
                {
                    _errors.Add(new ContentError($"{where}, {course.Id}", "elige_area necesita entregas y que la carrera tenga áreas."));
                }
            }

            // Si la carrera tiene ramos, cada semestre de cada nivel tiene al menos uno.
            if (career.Courses.Count > 0)
            {
                foreach (CareerLevelDefinition level in career.Levels)
                {
                    for (int semester = 1; semester <= level.Semesters; semester++)
                    {
                        if (!career.Courses.Any(c => c.In(level.Institution, semester, level.Semesters)))
                        {
                            _errors.Add(new ContentError($"{where}, {level.Id}", $"el semestre {semester} no tiene ramos."));
                        }
                    }
                }
            }
            foreach (string name in career.CompanyNames)
            {
                CheckId(where + ", nombres_empresa", name, "empresa.");
            }

            if (career.WorkplaceKind != null && !CareerDefinition.WorkplaceKinds.Contains(career.WorkplaceKind))
            {
                _errors.Add(new ContentError(where, $"lugar_de_trabajo debe ser uno de: {string.Join(", ", CareerDefinition.WorkplaceKinds)}."));
            }

            if (career.Levels.Count == 0 && !career.IsOccupation)
            {
                _errors.Add(new ContentError(where, "debe tener al menos un nivel."));
            }

            foreach (CareerLevelDefinition level in career.Levels)
            {
                string levelWhere = $"{where}, {level.Id}";
                level.CareerId = career.Id;
                CheckId(levelWhere, level.Id, career.Id + ".nivel.");
                if (_careerLevels.ContainsKey(level.Id))
                {
                    _errors.Add(new ContentError(levelWhere, "id de nivel repetido."));
                    continue;
                }

                _careerLevels.Add(level.Id, level);
                if (!CareerLevelDefinition.Institutions.Contains(level.Institution))
                {
                    _errors.Add(new ContentError(levelWhere, $"institucion debe ser una de: {string.Join(", ", CareerLevelDefinition.Institutions)}."));
                }

                if (level.Semesters <= 0)
                {
                    _errors.Add(new ContentError(levelWhere, "semestres debe ser mayor que 0."));
                }

                if (level.SalaryRelative <= 0)
                {
                    _errors.Add(new ContentError(levelWhere, "sueldo_relativo debe ser mayor que 0."));
                }

                if (level.Admission != null)
                {
                    LevelAdmissionDefinition admission = level.Admission;
                    if (admission.Cutoff < AdmissionDefinition.MinScore || admission.Cutoff > AdmissionDefinition.MaxScore)
                    {
                        _errors.Add(new ContentError(levelWhere, $"admision.corte va de {AdmissionDefinition.MinScore} a {AdmissionDefinition.MaxScore}."));
                    }

                    if (admission.Weights.Count == 0 || admission.Weights.Values.Any(w => w < 0 || w > 1)
                        || Math.Abs(admission.Weights.Values.Sum() - 1) > 0.001)
                    {
                        _errors.Add(new ContentError(levelWhere, "admision.ponderacion: cada peso va de 0 a 1 y todos suman 1."));
                    }
                }
            }

            ValidateAreas(where, career);
        }

        /// <summary>Mínimo de áreas por carrera (regla 3 del diseño de carreras).</summary>
        public const int MinimumAreas = 3;

        private void ValidateAreas(string where, CareerDefinition career)
        {
            if (career.Areas.Count == 0)
            {
                if (career.Positions.Count > 0)
                {
                    _errors.Add(new ContentError(where, "tiene cargos pero ninguna área: los cargos se usan dentro de un área."));
                }

                return;
            }

            if (career.Areas.Count < MinimumAreas)
            {
                _errors.Add(new ContentError(where, $"debe tener al menos {MinimumAreas} áreas (tiene {career.Areas.Count})."));
            }

            var positionIds = new HashSet<string>(StringComparer.Ordinal);
            CareerPositionDefinition? sharedBoard = null;
            IReadOnlyList<CareerPositionDefinition>? shared = career.Positions.Count > 0 ? ValidateLadder(where, career, career.Positions, positionIds, out sharedBoard) : null;
            foreach (CareerAreaDefinition area in career.Areas)
            {
                string areaWhere = $"{where}, {area.Id}";
                area.CareerId = career.Id;
                CheckId(areaWhere, area.Id, career.Id + ".area.");
                if (_careerAreas.ContainsKey(area.Id))
                {
                    _errors.Add(new ContentError(areaWhere, "id de área repetido."));
                    continue;
                }

                _careerAreas.Add(area.Id, area);
                if (area.SalaryRelative <= 0)
                {
                    _errors.Add(new ContentError(areaWhere, "sueldo_relativo debe ser mayor que 0."));
                }

                CareerPositionDefinition? board = sharedBoard;
                IReadOnlyList<CareerPositionDefinition>? ladder = area.Positions != null && area.Positions.Count > 0
                    ? ValidateLadder(areaWhere, career, area.Positions, positionIds, out board)
                    : shared;
                area.BoardPosition = board;
                if (ladder == null || ladder.Count == 0)
                {
                    _errors.Add(new ContentError(areaWhere, "no tiene cargos: define \"cargos\" en la carrera o en el área."));
                    area.Ladder = new List<CareerPositionDefinition>();
                    continue;
                }

                area.Ladder = ladder;
            }
        }

        /// <summary>
        /// Revisa una escalera de cargos y enlaza cada cargo con sus siguientes y su anterior.
        /// Todo cargo debe poder alcanzarse desde el primero, y por un solo camino.
        /// </summary>
        private IReadOnlyList<CareerPositionDefinition> ValidateLadder(string where, CareerDefinition career, List<CareerPositionDefinition> allPositions, HashSet<string> careerPositionIds, out CareerPositionDefinition? board)
        {
            // El cargo que nombra el directorio (gerente general) no va en la escalera: se valida aparte.
            List<CareerPositionDefinition> positions = allPositions.Where(p => !p.ByBoard).ToList();
            List<CareerPositionDefinition> boardPositions = allPositions.Where(p => p.ByBoard).ToList();
            board = boardPositions.FirstOrDefault();
            if (boardPositions.Count > 1)
            {
                _errors.Add(new ContentError(where, "solo un cargo de la escalera puede ser \"directorio\"."));
            }

            var byId = new Dictionary<string, CareerPositionDefinition>(StringComparer.Ordinal);
            foreach (CareerPositionDefinition position in allPositions)
            {
                string positionWhere = $"{where}, {position.Id}";
                position.CareerId = career.Id;
                CheckId(positionWhere, position.Id, career.Id + ".cargo.");
                if (!careerPositionIds.Add(position.Id) || _careerPositions.ContainsKey(position.Id))
                {
                    _errors.Add(new ContentError(positionWhere, "id de cargo repetido (cada escalera usa cargos propios)."));
                    continue;
                }

                byId.Add(position.Id, position);
                _careerPositions.Add(position.Id, position);
                if (position.SalaryRelative <= 0)
                {
                    _errors.Add(new ContentError(positionWhere, "sueldo_relativo debe ser mayor que 0."));
                }

                if (position.MinMonths < 0)
                {
                    _errors.Add(new ContentError(positionWhere, "meses_minimos no puede ser negativo."));
                }

                if (position.MinPerformance < 0 || position.MinPerformance > 100)
                {
                    _errors.Add(new ContentError(positionWhere, "desempeno_minimo debe estar entre 0 y 100."));
                }
            }

            for (int i = 0; i < positions.Count; i++)
            {
                CareerPositionDefinition position = positions[i];
                IEnumerable<string> nextIds = position.Next ?? (i + 1 < positions.Count ? new List<string> { positions[i + 1].Id } : new List<string>());
                var next = new List<CareerPositionDefinition>();
                foreach (string nextId in nextIds)
                {
                    if (!byId.TryGetValue(nextId, out CareerPositionDefinition? target))
                    {
                        _errors.Add(new ContentError($"{where}, {position.Id}", $"siguientes: el cargo '{nextId}' no está en esta escalera."));
                        continue;
                    }

                    if (target.ByBoard)
                    {
                        _errors.Add(new ContentError($"{where}, {position.Id}", $"siguientes: al cargo '{nextId}' no se asciende, lo nombra el directorio (usa \"desde\" en ese cargo)."));
                        continue;
                    }

                    if (target == positions[0] || (target.Previous != null && target.Previous != position))
                    {
                        _errors.Add(new ContentError($"{where}, {position.Id}", $"siguientes: al cargo '{nextId}' ya se llega desde otro; cada cargo tiene un solo anterior."));
                        continue;
                    }

                    target.Previous = position;
                    next.Add(target);
                }

                position.NextPositions = next;
            }

            // Profundidad desde el inicial; un cargo sin profundidad no se alcanza nunca.
            var reached = new HashSet<CareerPositionDefinition>();
            var pending = new Queue<CareerPositionDefinition>();
            if (positions.Count > 0)
            {
                positions[0].Depth = 0;
                reached.Add(positions[0]);
                pending.Enqueue(positions[0]);
            }

            while (pending.Count > 0)
            {
                CareerPositionDefinition current = pending.Dequeue();
                foreach (CareerPositionDefinition next in current.NextPositions.Where(n => reached.Add(n)))
                {
                    next.Depth = current.Depth + 1;
                    pending.Enqueue(next);
                }
            }

            foreach (CareerPositionDefinition position in positions.Where(p => !reached.Contains(p)))
            {
                _errors.Add(new ContentError($"{where}, {position.Id}", "no se llega a este cargo desde el primero de la escalera."));
            }

            foreach (CareerPositionDefinition position in boardPositions)
            {
                position.NextPositions = new List<CareerPositionDefinition>();
                if (position.From == null || !byId.TryGetValue(position.From, out CareerPositionDefinition? from) || from.ByBoard)
                {
                    _errors.Add(new ContentError($"{where}, {position.Id}", "un cargo \"directorio\" necesita \"desde\": el cargo de esta escalera desde el que el directorio elige."));
                    continue;
                }

                position.Previous = from;
                position.Depth = from.Depth + 1;
            }

            return positions;
        }

        /// <summary>
        /// Agrega a un evento con "opciones_carreras" una opción por cada nivel de cada
        /// carrera, antes de sus opciones propias. El orden es fijo (por id de carrera y
        /// orden de niveles) para que las partidas se puedan repetir.
        /// </summary>
        private void AddCareerOptions(EventDefinition ev)
        {
            var careerOptions = new List<EventOptionDefinition>();
            foreach (CareerDefinition career in _careers.Values)
            {
                foreach (CareerLevelDefinition level in career.Levels)
                {
                    careerOptions.Add(new EventOptionDefinition
                    {
                        TextKey = level.Id,
                        Conditions = level.Conditions,
                        Tendency = level.Tendency,
                        Effects = new List<string> { $"{EventScope.StudyFunction}('{level.Id}')" },
                    });
                }
            }

            ev.Options.InsertRange(0, careerOptions);
        }

        /// <summary>Todas las claves de texto que el contenido usa, con dónde se usan.</summary>
        public IEnumerable<KeyValuePair<string, string>> UsedTextKeys()
        {
            foreach (string key in CoreTextKeys)
            {
                yield return new KeyValuePair<string, string>(key, "núcleo");
            }

            foreach (AppDefinition app in _apps.Values)
            {
                yield return new KeyValuePair<string, string>(app.Id, $"app {app.Id}");
            }

            if (_apps.ContainsKey(Devices.AppStoreRules.AppId))
            {
                // Vitrina parte 3: la respuesta de tu mamá al pedirle permiso la anota el núcleo.
                yield return new KeyValuePair<string, string>(Devices.AppStoreRules.PermissionYesJournal, "núcleo (Vitrina)");
                yield return new KeyValuePair<string, string>(Devices.AppStoreRules.PermissionNoJournal, "núcleo (Vitrina)");
                yield return new KeyValuePair<string, string>(Devices.AppStoreRules.FakeStolenJournal, "núcleo (Vitrina)");
                yield return new KeyValuePair<string, string>(Devices.AppStoreRules.FakeWarnedJournal, "núcleo (Vitrina)");
            }

            foreach (FertilityCareDefinition care in _fertilityCare)
            {
                // Fertilidad 5b: los exámenes, los caminos (con su detalle) y los intentos.
                foreach (string key in Health.FertilityTreatmentRules.TextKeys.Concat(care.Paths.SelectMany(p => p.When == null ? new[] { p.Id, p.Id + ".detalle" } : new[] { p.Id, p.Id + ".detalle", p.Id + ".pide" })))
                {
                    yield return new KeyValuePair<string, string>(key, "núcleo (tratamiento de fertilidad)");
                }
            }

            if (Fertility != null)
            {
                // Fertilidad 5a: el núcleo anota la noticia, la pérdida, la decisión y el parto.
                foreach (string key in Health.FertilityRules.JournalKeys.Concat(Health.ChildNameRules.JournalKeys))
                {
                    yield return new KeyValuePair<string, string>(key, "núcleo (embarazo)");
                }
            }

            if (_diagnoses.Values.Any(d => d.Untreated != null))
            {
                yield return new KeyValuePair<string, string>(Health.UntreatedRules.StillSickJournal, "núcleo (enfermedad sin tratar)");
            }

            foreach (DiagnosisDefinition diagnosis in _diagnoses.Values)
            {
                if (diagnosis.Untreated != null)
                {
                    yield return new KeyValuePair<string, string>(diagnosis.Id + Health.UntreatedRules.SymptomSuffix, $"diagnóstico {diagnosis.Id}");
                }

                foreach (DiagnosisCauseDefinition cause in diagnosis.Causes)
                {
                    yield return new KeyValuePair<string, string>(cause.Id, $"diagnóstico {diagnosis.Id}");
                    if (!cause.Protects)
                    {
                        yield return new KeyValuePair<string, string>(cause.Id + ".bien", $"diagnóstico {diagnosis.Id}");
                    }
                }
            }

            foreach (QuestionSetDefinition set in _questionSets)
            {
                foreach (QuestionUnitDefinition unit in set.Units)
                {
                    yield return new KeyValuePair<string, string>(unit.Id, $"unidad {unit.Id}");
                    yield return new KeyValuePair<string, string>(unit.ReadingKey, $"unidad {unit.Id}");
                    foreach (QuestionDefinition question in unit.Questions)
                    {
                        string where = $"pregunta {question.Id}";
                        yield return new KeyValuePair<string, string>(question.Id, where);
                        yield return new KeyValuePair<string, string>(question.WhyKey, where);
                        for (int i = 0; i < Math.Min(question.Options, QuestionDefinition.Letters.Length); i++)
                        {
                            yield return new KeyValuePair<string, string>(question.OptionKey(i), where);
                        }
                    }
                }
            }

            foreach (ChapterTitleDefinition chapter in _chapterTitles.Values)
            {
                // La línea del diario también tiene que existir: si no, el título nunca saldría.
                yield return new KeyValuePair<string, string>(chapter.TitleKey, $"capítulo {chapter.JournalKey}");
                yield return new KeyValuePair<string, string>(chapter.JournalKey, $"capítulo {chapter.JournalKey}");
            }

            foreach (ChildhoodMemoryDefinition memory in _childhoodMemories.Values)
            {
                string where = $"infancia {memory.Source}";
                if (!memory.IsSeed)
                {
                    yield return new KeyValuePair<string, string>(memory.Source, where);
                }

                foreach (string? key in new[] { memory.TitleKey, memory.LineKey, memory.BackTitleKey, memory.BackLineKey })
                {
                    if (key != null)
                    {
                        yield return new KeyValuePair<string, string>(key, where);
                    }
                }
            }

            foreach (MailDefinition mail in _mails.Values)
            {
                yield return new KeyValuePair<string, string>(mail.Id, $"correo {mail.Id}");
                yield return new KeyValuePair<string, string>(mail.SubjectKey, $"correo {mail.Id}");
                yield return new KeyValuePair<string, string>(mail.Sender, $"correo {mail.Id}");
                foreach (string key in mail.OnJournal)
                {
                    yield return new KeyValuePair<string, string>(key, $"correo {mail.Id}, al_anotar");
                }
            }

            foreach (ChatDefinition chat in _chats.Values)
            {
                yield return new KeyValuePair<string, string>(chat.Id, $"mensaje {chat.Id}");
                if (chat.Receipt != null)
                {
                    yield return new KeyValuePair<string, string>(chat.Id + ".comprobante", $"mensaje {chat.Id}, comprobante");
                }
                foreach (ChatReplyDefinition reply in chat.Replies)
                {
                    yield return new KeyValuePair<string, string>(reply.Id, $"mensaje {chat.Id}, respuesta");
                }

                foreach (string key in chat.OnJournal)
                {
                    yield return new KeyValuePair<string, string>(key, $"mensaje {chat.Id}, al_anotar");
                }
            }

            if (_flechazoInterests.Count > 0)
            {
                // Lo que escribe el código de Flechazo: el saludo, las reacciones, las invitaciones y sus respuestas.
                var flechazo = new List<string> { Devices.FlechazoRules.MetJournal, "flechazo.saludo", "flechazo.reaccion.buena", "flechazo.reaccion.neutra",
                    "flechazo.reaccion.mala", "flechazo.cita.no", "flechazo.cita.no_alcanzo" };
                flechazo.AddRange(Devices.FlechazoRules.LookingForKeys);
                foreach (string place in Devices.FlechazoRules.DatePlaces.Select(Devices.FlechazoRules.PlaceName))
                {
                    flechazo.AddRange(new[] { "flechazo.invitar." + place, "flechazo.cita.si." + place, "flechazo.lugar." + place, "flechazo.lugar." + place + ".nota" });
                }

                foreach (string key in flechazo)
                {
                    yield return new KeyValuePair<string, string>(key, "app Flechazo");
                }
            }

            foreach (CountryDefinition country in _countries.Values.Where(c => c.Economy?.StockMarket != null))
            {
                // Lo que escribe la bolsa (Mercado): sus movimientos de la cartola, el diario y los nombres.
                StockMarketDefinition market = country.Economy!.StockMarket!;
                var keys = new List<string> { Economy.StockMarketRules.BuyMovement, Economy.StockMarketRules.SellMovement, Economy.StockMarketRules.DividendMovement, Economy.StockMarketRules.DividendJournal };
                keys.AddRange(Economy.StockMarketRules.OrderJournals);
                keys.Add(Economy.StockMarketRules.EventJournal);
                keys.AddRange(Economy.StockMarketRules.CrashJournals);
                if (market.Tips != null)
                {
                    keys.AddRange(Economy.StockTipRules.TipJournals);
                    keys.Add(Economy.StockTipRules.QuestionJournal);
                    keys.Add(Economy.StockTipRules.FineJournal);
                    keys.Add(Economy.StockTipRules.FineMovement);
                }

                if (market.Meeting != null)
                {
                    keys.AddRange(Economy.StockMeetingRules.Journals);
                    keys.Add(Economy.StockMeetingRules.MeetingEvent);
                    keys.Add(Economy.StockMeetingRules.MeetingEvent + ".noticia");
                }

                if (market.GeneralManager != null)
                {
                    keys.AddRange(Economy.ManagerSuccessionRules.Journals);
                }

                foreach (string happening in market.Events.Select(e => e.Id).Concat(new[] { Economy.StockMarketRules.DividendEvent, Economy.StockMarketRules.ManagerEvent, Economy.StockMarketRules.CrashEvent }))
                {
                    keys.Add(happening);
                    keys.Add(happening + ".noticia");
                }

                keys.AddRange(market.Sectors.Select(r => r.Id));
                keys.AddRange(market.Instruments.Select(i => i.Id));
                keys.AddRange(market.Instruments.Where(i => i.CompanyNameId != null).Select(i => i.CompanyNameId!));
                foreach (string key in keys)
                {
                    yield return new KeyValuePair<string, string>(key, $"bolsa de {country.Id}");
                }
            }

            foreach (FlechazoInterestDefinition interest in _flechazoInterests.Values)
            {
                yield return new KeyValuePair<string, string>(interest.Id, $"gusto {interest.Id}");
                yield return new KeyValuePair<string, string>(interest.Question, $"gusto {interest.Id}, pregunta");
                foreach (FlechazoReplyDefinition answer in interest.Answers)
                {
                    yield return new KeyValuePair<string, string>(answer.Text, $"gusto {interest.Id}, respuesta");
                }
            }

            foreach (CallQuestionDefinition question in _callQuestions.Values)
            {
                yield return new KeyValuePair<string, string>(question.Id, $"pregunta de llamada {question.Id}");
                foreach (CallAnswerDefinition answer in question.Answers)
                {
                    yield return new KeyValuePair<string, string>(answer.Id, $"pregunta de llamada {question.Id}");
                    foreach (string key in answer.OnJournal)
                    {
                        yield return new KeyValuePair<string, string>(key, $"pregunta de llamada {question.Id}, al_anotar");
                    }
                }
            }

            foreach (MiTuboCategoryDefinition category in _miTuboCategories.Values)
            {
                yield return new KeyValuePair<string, string>(category.Id, $"categoría de MiTubo {category.Id}");
            }

            foreach (MiTuboChannelDefinition channel in _miTuboChannels.Values)
            {
                yield return new KeyValuePair<string, string>(channel.Id, $"canal de MiTubo {channel.Id}");
                foreach (MiTuboVideoDefinition video in channel.Videos)
                {
                    yield return new KeyValuePair<string, string>(video.Id, $"canal de MiTubo {channel.Id}, video");
                }
            }

            foreach (MiTuboPeopleVideoDefinition video in _miTuboPeopleVideos.Values)
            {
                yield return new KeyValuePair<string, string>(video.Id, $"video de MiTubo {video.Id}");
            }

            foreach (MiTuboIdeaDefinition idea in _miTuboIdeas.Values)
            {
                string where = $"idea de MiTubo {idea.Id}";
                yield return new KeyValuePair<string, string>(idea.Id, where);
                yield return new KeyValuePair<string, string>(idea.Id + ".detalle", where);
                for (int i = 0; i < Devices.MiTuboStudioRules.TitleStyles; i++)
                {
                    yield return new KeyValuePair<string, string>(idea.Id + ".titulo." + i, where);
                }
            }

            foreach (MiTuboCategoryDefinition category in _miTuboCategories.Values)
            {
                if (category.OpenTextKey != null)
                {
                    yield return new KeyValuePair<string, string>(category.OpenTextKey, $"categoría de MiTubo {category.Id}, abrir");
                }
            }

            foreach (MiTuboCommentDefinition comment in _miTuboComments.Values)
            {
                yield return new KeyValuePair<string, string>(comment.Id, $"comentario de MiTubo {comment.Id}");
            }

            foreach (InstantPhotoDefinition photo in _instantPhotos.Values)
            {
                yield return new KeyValuePair<string, string>(photo.Id, $"foto {photo.Id}");
                foreach (string key in photo.CaptionKeys)
                {
                    yield return new KeyValuePair<string, string>(key, $"foto {photo.Id}, texto");
                }

                foreach (string key in photo.OnJournal)
                {
                    yield return new KeyValuePair<string, string>(key, $"foto {photo.Id}, al_anotar");
                }
            }

            foreach (ActivityDefinition activity in _activities.Values)
            {
                yield return new KeyValuePair<string, string>(activity.Id, $"actividad {activity.Id}");
            }

            foreach (MapPlaceDefinition place in _mapPlaces)
            {
                yield return new KeyValuePair<string, string>(place.Id, $"lugar del barrio {place.Id}");
                yield return new KeyValuePair<string, string>(place.DescriptionKey, $"lugar del barrio {place.Id}");
            }

            foreach (ActionDefinition action in _actions.Values)
            {
                if (!string.IsNullOrWhiteSpace(action.Likes))
                {
                    yield return new KeyValuePair<string, string>(action.LikesKey, $"acción {action.Id}");
                }

                if (action.Alone)
                {
                    yield return new KeyValuePair<string, string>(action.AloneResultKey, $"acción {action.Id}");
                }

                yield return new KeyValuePair<string, string>(action.Id, $"acción {action.Id}");
                yield return new KeyValuePair<string, string>(action.WhyKey, $"acción {action.Id}");
                yield return new KeyValuePair<string, string>(action.ResultKey, $"acción {action.Id}");
                if (!string.IsNullOrWhiteSpace(action.Accepts))
                {
                    yield return new KeyValuePair<string, string>(action.DeclinedKey, $"acción {action.Id}");
                }
            }

            foreach (WishDefinition wish in _wishes.Values)
            {
                yield return new KeyValuePair<string, string>(wish.Id, $"deseo {wish.Id}");
                yield return new KeyValuePair<string, string>(wish.FulfilledJournalKey, $"deseo {wish.Id}");
                yield return new KeyValuePair<string, string>(wish.LostJournalKey, $"deseo {wish.Id}");
            }

            foreach (GroupMessageDefinition message in _groupMessages.Values)
            {
                yield return new KeyValuePair<string, string>(message.Id, $"grupo {message.Id}");
                if (message.Pinned)
                {
                    yield return new KeyValuePair<string, string>(message.ChangedKey, $"grupo {message.Id}, cambiado");
                }

                if (message.PhotoAfter)
                {
                    yield return new KeyValuePair<string, string>(message.PhotoKey, $"grupo {message.Id}, foto");
                }

                foreach (GroupReplyDefinition reply in message.Replies)
                {
                    yield return new KeyValuePair<string, string>(reply.Id, $"grupo {message.Id}, respuesta");
                    if (reply.Answers)
                    {
                        yield return new KeyValuePair<string, string>(reply.AnswerKey, $"grupo {message.Id}, contesta");
                    }
                }

                foreach (string key in message.OnJournal)
                {
                    yield return new KeyValuePair<string, string>(key, $"grupo {message.Id}, al_anotar");
                }
            }

            foreach (GroupRequestDefinition request in _groupRequests.Values)
            {
                yield return new KeyValuePair<string, string>(request.Id, $"grupo_pedir {request.Id}");
                yield return new KeyValuePair<string, string>(request.ShortKey, $"grupo_pedir {request.Id}, botón");
                foreach (GroupAnswerDefinition answer in request.Answers)
                {
                    yield return new KeyValuePair<string, string>(answer.Id, $"grupo_pedir {request.Id}, respuesta");
                }
            }

            foreach (ChatOpenerDefinition opener in _chatOpeners.Values)
            {
                yield return new KeyValuePair<string, string>(opener.Id, $"escribir {opener.Id}");
                foreach (ChatAnswerDefinition answer in opener.Answers)
                {
                    yield return new KeyValuePair<string, string>(answer.Id, $"escribir {opener.Id}, respuesta");
                }
            }

            foreach (CountryDefinition country in _countries.Values)
            {
                foreach (AdmissionTestDefinition test in country.Admission?.Tests ?? new List<AdmissionTestDefinition>())
                {
                    yield return new KeyValuePair<string, string>(test.TextKey, $"país {country.Id}, admision");
                }

                foreach (EducationStageDefinition stage in country.EducationStages)
                {
                    yield return new KeyValuePair<string, string>("diario." + stage.Id, $"país {country.Id}");
                    yield return new KeyValuePair<string, string>(stage.Id, $"país {country.Id}");
                    if (stage.HasClass)
                    {
                        yield return new KeyValuePair<string, string>("curso." + stage.Id, $"país {country.Id}");
                    }

                    foreach (SubjectDefinition subject in stage.Subjects)
                    {
                        yield return new KeyValuePair<string, string>(subject.Id, $"país {country.Id}");
                    }
                }

                foreach (CityDefinition city in country.Cities)
                {
                    yield return new KeyValuePair<string, string>(city.Id, $"país {country.Id}");
                    foreach (CommuneDefinition commune in city.Communes)
                    {
                        yield return new KeyValuePair<string, string>(commune.Id, $"país {country.Id}");
                    }
                }

                yield return new KeyValuePair<string, string>(country.Id, $"país {country.Id}");
                foreach (InflationRegimeDefinition regime in country.Economy?.Inflation.Regimes ?? new List<InflationRegimeDefinition>())
                {
                    yield return new KeyValuePair<string, string>("diario." + regime.Id, $"país {country.Id}");
                }

                foreach (EconomicPhaseDefinition phase in country.Economy?.Cycle?.Phases ?? new List<EconomicPhaseDefinition>())
                {
                    yield return new KeyValuePair<string, string>("diario." + phase.Id, $"país {country.Id}");
                }

                PayrollDefinition? payroll = country.Economy?.Payroll;
                if (payroll != null)
                {
                    foreach (DeductionDefinition deduction in payroll.Employee.Concat(payroll.Freelance))
                    {
                        yield return new KeyValuePair<string, string>(deduction.Id, $"país {country.Id}");
                    }

                    if (payroll.MonthlyTax.Count > 0)
                    {
                        yield return new KeyValuePair<string, string>(Economy.Payslip.IncomeTaxId, $"país {country.Id}");
                    }
                }

                HealthCareDefinition? health = country.Economy?.HealthCare;
                if (health != null)
                {
                    foreach (string id in new[] { health.PublicId, health.NoIncomeTierId, health.ExtraDeductionId }
                        .Concat(health.Tiers.Select(t => t.Id)).Concat(health.Plans.Select(p => p.Id)).Concat(health.Services.Select(a => a.Id)))
                    {
                        yield return new KeyValuePair<string, string>(id, $"país {country.Id}");
                    }
                }

                foreach (ExpenseDefinition expense in country.Economy?.Expenses?.Categories ?? new List<ExpenseDefinition>())
                {
                    yield return new KeyValuePair<string, string>(expense.Id, $"país {country.Id}");
                }

                foreach (HousingTypeDefinition housingType in country.Economy?.Housing?.Types ?? new List<HousingTypeDefinition>())
                {
                    yield return new KeyValuePair<string, string>(housingType.Id, $"país {country.Id}");
                }

                foreach (ServiceOptionDefinition option in (country.Economy?.Services ?? new List<ServiceDefinition>()).SelectMany(s => s.Options))
                {
                    yield return new KeyValuePair<string, string>(option.Id, $"país {country.Id}");
                }

                // Las líneas del diario que deja cambiar un gasto del presupuesto (Economy.BudgetRules).
                foreach (ServiceDefinition service in (country.Economy?.Services ?? new List<ServiceDefinition>()).Where(s => s.BudgetGroup != null))
                {
                    yield return new KeyValuePair<string, string>(Economy.BudgetRules.JournalOf(service.Id), $"país {country.Id}");
                }

                if (country.Economy?.Groceries != null)
                {
                    yield return new KeyValuePair<string, string>(Economy.BudgetRules.JournalOf(Economy.BudgetRules.GroceryItem), $"país {country.Id}");
                }

                foreach (GroceryBasketDefinition basket in country.Economy?.Groceries?.Baskets ?? new List<GroceryBasketDefinition>())
                {
                    yield return new KeyValuePair<string, string>(basket.Id, $"país {country.Id}");
                }

                foreach (DebtTypeDefinition debt in country.Economy?.Debts?.Types ?? new List<DebtTypeDefinition>())
                {
                    yield return new KeyValuePair<string, string>(debt.Id, $"país {country.Id}");
                }

                if (country.Economy?.Expenses?.DeficitDebt != null)
                {
                    yield return new KeyValuePair<string, string>(Economy.ExpenseSystem.DeficitJournal, $"país {country.Id}");
                }

                if (country.Economy?.Expenses?.LateSurcharge != null)
                {
                    yield return new KeyValuePair<string, string>(Economy.ExpenseSystem.LateBillsJournal, $"país {country.Id}");
                }

                BanksDefinition? banks = country.Economy?.Banks;
                if (banks != null)
                {
                    // Las líneas del diario que escribe el banco: los correos del país las escuchan.
                    string?[] bankJournals =
                    {
                        banks.OpenedJournal, banks.RefusedContractJournal, banks.RefusedIncomeJournal, banks.RefusedAgeJournal,
                        banks.Loan?.ApprovedJournal, banks.Cards?.ApprovedJournal, banks.Cards?.MinimumJournal,
                        banks.Savings?.GoalMetJournal, banks.Savings?.DepositPaidJournal,
                    };
                    foreach (string? key in bankJournals)
                    {
                        if (key != null)
                        {
                            yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                        }
                    }
                }

                if (country.Economy?.Debts != null)
                {
                    foreach (string key in new[] { Economy.DebtSystem.PaidOffJournal, Economy.DebtSystem.DelinquentJournal, Economy.DebtSystem.ClearedJournal, Economy.DebtSystem.PrescribedJournal, Economy.DebtSystem.WrittenOffJournal })
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                foreach (CompanySizeDefinition size in country.Economy?.Companies?.Sizes ?? new List<CompanySizeDefinition>())
                {
                    yield return new KeyValuePair<string, string>(size.Id, $"país {country.Id}");
                }

                if (country.Economy?.Companies != null)
                {
                    foreach (string key in new[] { Economy.CompanySystem.BankruptcyJournal, Economy.CompanySystem.GrowthJournal, Economy.CompanySystem.ShrinkJournal })
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                if (SickLeaveRules(country.Id) is SickLeaveRulesDefinition leaveRules)
                {
                    foreach (string key in Health.SickLeaveRules.TextKeys.Concat(leaveRules.EmployerPays ? Health.SickLeaveRules.EmployerTextKeys : Health.SickLeaveRules.ReviewTextKeys))
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                if (TherapyRules(country.Id) is TherapyRulesDefinition therapyRules)
                {
                    foreach (string key in Health.TherapyRules.TextKeys.Concat(therapyRules.Forms.SelectMany(f => new[] { f.Id, f.Id + ".detalle", f.Id + ".estilo", f.Id + ".etiqueta" }.Concat(f.When == null ? Array.Empty<string>() : new[] { f.Id + ".pide" }))))
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                if (DisabilityRules(country.Id) is DisabilityRulesDefinition disabilityRules)
                {
                    foreach (string key in Health.DisabilityRules.TextKeys.Concat(disabilityRules.Causes.Select(c => c.SequelId))
                        .Concat(disabilityRules.Aids.Count > 0 ? Health.DisabilityAidRules.TextKeys : Array.Empty<string>())
                        .Concat(disabilityRules.Aids.SelectMany(a => new[] { a.Id, a.Id + ".detalle" }))
                        .Concat(disabilityRules.Sequels.SelectMany(q => q.Can.Concat(q.Cannot)))
                        .Concat(disabilityRules.StateAid == null ? Array.Empty<string>() : new[] { disabilityRules.StateAid.Id }))
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                if (country.FreeTime != null)
                {
                    // El tiempo libre (12-12-2026): el nombre y la explicación de cada causa.
                    foreach (string key in country.FreeTime.Causes.SelectMany(c => new[] { c.Id, c.Id + ".detalle" }))
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                if (country.Night != null)
                {
                    // La noche (D8-E2): el nombre de cada vuelta y el movimiento al pagarla.
                    foreach (string key in Night.NightRules.TextKeys.Concat(country.Night.Fraud == null ? new string[0] : Night.FraudRules.TextKeys).Concat(country.Night.Rides.Select(r => r.Id)).Concat(country.Night.Rides.SelectMany(r => r.Pros.Concat(r.Cons))))
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                List<MedicineDefinition> medicines = _medicines.Where(m => m.CountryId == country.Id).ToList();
                if (medicines.Count > 0)
                {
                    // Remedios con precio (D8-E1c): la caja de cada remedio y el nombre de cada forma.
                    foreach (string key in Health.MedicineRules.TextKeys.Concat(medicines.Select(m => m.Id + ".caja"))
                        .Concat(medicines.SelectMany(m => m.Forms.Select(f => f.Id))).Distinct())
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                if (country.Economy?.JobSearch != null)
                {
                    foreach (JobSearchMethodDefinition method in country.Economy.JobSearch.Methods)
                    {
                        yield return new KeyValuePair<string, string>(method.Id, $"país {country.Id}");
                    }

                    foreach (string company in country.Economy.JobSearch.Companies)
                    {
                        yield return new KeyValuePair<string, string>(company, $"país {country.Id}");
                    }

                    foreach (string key in new[] { Economy.JobSearchRules.RejectionJournal, Economy.JobSearchRules.WithdrawnJournal, Economy.JobSearchRules.HiredJournal, Economy.JobSearchRules.InterviewJournal })
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }

                    if (country.Economy.JobSearch.Portal != null)
                    {
                        // D15-3d: el nombre de la app del portal y el descarte que llega como correo.
                        yield return new KeyValuePair<string, string>(country.Economy.JobSearch.Portal.AppId, $"país {country.Id}");
                        yield return new KeyValuePair<string, string>(Economy.JobPortalRules.RejectionJournal, $"país {country.Id}");

                        // D15-3e: la llamada perdida y la que no devolviste a tiempo (llegan como correo).
                        yield return new KeyValuePair<string, string>(Economy.JobCallRules.MissedJournal, $"país {country.Id}");
                        yield return new KeyValuePair<string, string>(Economy.JobCallRules.ExpiredJournal, $"país {country.Id}");

                        // D15-3f: la citación, la cita a la que no fuiste, la carta oferta y su respuesta (llegan como correo).
                        foreach (string key in Economy.JobMeetingRules.Journals.Concat(new[] { Economy.JobMeetingRules.MeetingPlace, MailDefinition.OfferLetterAttachment }))
                        {
                            yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                        }
                    }
                }

                if (country.Economy != null)
                {
                    foreach (string key in Work.RaiseRules.Journals.Concat(Work.ReferralRules.Journals).Concat(Work.VentureRules.Journals).Concat(Work.WorkTaskRules.Journals))
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }

                    if (country.Economy.Housing != null)
                    {
                        yield return new KeyValuePair<string, string>(Economy.ListingRules.MovedJournal, $"país {country.Id}");
                    }

                    if (country.Economy.Housing?.Purchase != null)
                    {
                        // D7b-1b: la visita a una casa en venta y la respuesta del dueño a tu oferta.
                        foreach (string key in new[] { Economy.HomeVisitRules.ScheduledJournal, Economy.HomeVisitRules.OfferAcceptedJournal, Economy.HomeVisitRules.OfferRejectedJournal, Economy.HomeVisitRules.VisitPlace })
                        {
                            yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                        }

                        // D7b-1c: lo que contesta cada banco a la preaprobación del crédito.
                        foreach (MortgageBankDefinition bank in country.Economy.Housing.Purchase.Banks)
                        {
                            yield return new KeyValuePair<string, string>(bank.BankId, $"país {country.Id}");
                            foreach (string result in Economy.MortgageRules.Refusals.Append(Economy.MortgageRules.Approved))
                            {
                                yield return new KeyValuePair<string, string>(Economy.MortgageRules.Journal(bank.BankId, result), $"país {country.Id}");
                            }
                        }

                        // D7b-1d-4: pedir el crédito entre los dos, con tu pareja.
                        if (country.Economy.Housing.Purchase.Partner != null)
                        {
                            yield return new KeyValuePair<string, string>(Economy.PartnerLoanRules.AgreedJournal, $"país {country.Id}");
                            yield return new KeyValuePair<string, string>(Economy.PartnerLoanRules.RefusedJournal, $"país {country.Id}");
                            foreach (string key in new[] { "ui.mitecho.pareja.sumar", "ui.mitecho.pareja.sumado", "ui.mitecho.pareja.acepto", "ui.mitecho.pareja.esperando", "ui.mitecho.pareja.no", "ui.mitecho.pareja.no_ahora",
                                "ui.mitecho.pareja.preguntar", "ui.mitecho.pareja.volver_a_preguntar", "ui.mitecho.pareja.boton", "ui.mitecho.pareja.quitar", "ui.mitecho.pareja.sin_union", "ui.mitecho.pide.renta_pareja" })
                            {
                                yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                            }

                            foreach (string check in Economy.PartnerLoanRules.Checks)
                            {
                                yield return new KeyValuePair<string, string>("ui.mitecho.pareja.revisa." + check, $"país {country.Id}");
                            }
                        }

                        // D7b-2: los papeles (promesa, tasación, títulos) y "Mis trámites".
                        if (country.Economy.Housing.Purchase.Paperwork != null)
                        {
                            foreach (string key in Economy.PaperworkRules.Journals(country.Economy.Housing.Purchase.Banks.Select(b => b.BankId))
                                .Concat(Economy.PaperworkRules.TextKeys)
                                .Concat(Economy.SigningRules.Journals)
                                .Concat(Economy.SigningRules.TextKeys)
                                .Concat(Economy.HomeKeysRules.Journals)
                                .Concat(Economy.HomeKeysRules.TextKeys)
                                .Concat(country.Economy.Housing.Purchase.Paperwork.Costs.Select(c => Economy.SigningRules.CostText(c.Id))))
                            {
                                yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                            }
                        }

                        // D7b-3a: la sección Casa y los impuestos del dueño (su línea del gasto y lo que se anota cada año).
                        if (country.Economy.Housing.Purchase.HomeValue != null || country.Economy.Housing.Purchase.PropertyTaxes.Count > 0)
                        {
                            foreach (string key in Economy.HomeValueRules.TextKeys)
                            {
                                yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                            }
                        }

                        foreach (PropertyTaxDefinition tax in country.Economy.Housing.Purchase.PropertyTaxes)
                        {
                            yield return new KeyValuePair<string, string>(tax.Id, $"país {country.Id}");
                            yield return new KeyValuePair<string, string>(Economy.PropertyTaxRules.Journal(tax, true), $"país {country.Id}");
                            yield return new KeyValuePair<string, string>(Economy.PropertyTaxRules.Journal(tax, false), $"país {country.Id}");
                            if (tax.AppraisalShare < 1)
                            {
                                yield return new KeyValuePair<string, string>("ui.casa.avaluo." + country.Id.Replace("pais.", string.Empty), $"país {country.Id}");
                            }
                        }

                        // D7b-3b: arrendar tu casa (lo que se anota, los movimientos y las pantallas).
                        if (country.Economy.Housing.Purchase.Rental != null)
                        {
                            foreach (string key in Economy.HomeRentalRules.Journals.Concat(Economy.RentTroubleRules.Journals).Concat(Economy.CopiedListingRules.Journals).Concat(Economy.RentAdjustmentRules.Journals).Concat(Economy.TenantReviewRules.Journals).Concat(Economy.HomeRentalRules.TextKeys))
                            {
                                yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                            }
                        }

                        // D7b-3c: vender tu casa (lo que se anota, los movimientos, los pasos, los gastos y las pantallas).
                        if (country.Economy.Housing.Purchase.Sale is HomeSaleDefinition sale)
                        {
                            foreach (string key in Economy.HomeSaleRules.Journals.Concat(Economy.HomeSaleRules.Movements).Concat(Economy.HomeSaleRules.TextKeys))
                            {
                                yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                            }

                            foreach (HomeSaleStepDefinition step in sale.Steps)
                            {
                                yield return new KeyValuePair<string, string>("ui.vender.paso." + step.Id, $"país {country.Id}");
                                yield return new KeyValuePair<string, string>("ui.vender.paso." + step.Id + "_nota", $"país {country.Id}");
                            }

                            foreach (HomeSaleCostDefinition cost in sale.Costs)
                            {
                                yield return new KeyValuePair<string, string>("ui.vender.gasto." + cost.Id, $"país {country.Id}");
                            }
                        }

                        // D7b-3d: si dejas de pagar el dividendo (lo que se anota, los movimientos y la ley de la demanda).
                        if (country.Economy.Housing.Purchase.Foreclosure is HomeForeclosureDefinition foreclosure)
                        {
                            foreach (string key in Economy.HomeForeclosureRules.Journals.Concat(Economy.HomeForeclosureRules.Movements))
                            {
                                yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                            }

                            if (foreclosure.Law != null)
                            {
                                yield return new KeyValuePair<string, string>(foreclosure.Law, $"país {country.Id}");
                            }

                            // D7b-3d-3: las salidas (repactar, el seguro de cesantía y la plata de tu gente).
                            var exits = new List<string>();
                            if (foreclosure.Reschedule != null)
                            {
                                exits.AddRange(new[] { Economy.MortgageRescheduleRules.RescheduledJournal, Economy.MortgageRescheduleRules.RefusedJournal });
                            }

                            if (foreclosure.Insurance != null)
                            {
                                exits.AddRange(new[]
                                {
                                    Economy.MortgageInsuranceRules.ContractedJournal, Economy.MortgageInsuranceRules.PaysJournal, Economy.MortgageInsuranceRules.LapsedJournal,
                                    Economy.MortgageInsuranceRules.PremiumMovement, Economy.MortgageInsuranceRules.PaysMovement,
                                });
                            }

                            if (foreclosure.PartnerShare > 0)
                            {
                                exits.AddRange(new[] { Economy.HomePartnerPayRules.PaysJournal, Economy.HomePartnerPayRules.StopsJournal, Economy.HomePartnerPayRules.PaysMovement });
                            }

                            if (foreclosure.AskPeople != null)
                            {
                                exits.AddRange(new[] { Economy.HomeLoanRules.LentJournal, Economy.HomeLoanRules.LoanMovement, Economy.HomeLoanRules.RepayMovement });
                            }

                            foreach (string key in exits)
                            {
                                yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                            }
                        }

                        // D7b-1c2: lo que contesta tu familia cuando le pides ayuda para el pie.
                        if (country.Economy.Housing.Purchase.DownPaymentHelp is DownPaymentHelpDefinition help)
                        {
                            yield return new KeyValuePair<string, string>(Economy.DownPaymentHelpRules.GiftMovement, $"país {country.Id}");
                            foreach (string role in help.Roles)
                            {
                                yield return new KeyValuePair<string, string>("ui.mitecho.ayuda." + role, $"país {country.Id}");
                                foreach (string result in Economy.DownPaymentHelpRules.Results)
                                {
                                    yield return new KeyValuePair<string, string>(Economy.DownPaymentHelpRules.Journal(role, result), $"país {country.Id}");
                                }
                            }
                        }
                    }
                }

                if (country.Economy?.UnemploymentInsurance is UnemploymentInsuranceDefinition insurance)
                {
                    foreach (string key in new[] { insurance.FirstPaymentJournal, insurance.LastPaymentJournal, insurance.NoRightJournal, insurance.RetirementJournal })
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }

                if (country.Economy?.Inheritance != null)
                {
                    yield return new KeyValuePair<string, string>(Economy.InheritanceSettlement.ReceivedJournal, $"país {country.Id}");
                    yield return new KeyValuePair<string, string>(Economy.InheritanceSettlement.DebtsJournal, $"país {country.Id}");
                    foreach (string key in new[] { Economy.InheritanceSettlement.HeldJournal, Economy.InheritanceSettlement.AdultJournal, Economy.InheritanceSettlement.WillJournal, Economy.InheritanceSettlement.EmptyJournal })
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }

                    foreach (string choice in Economy.InheritedHomeRules.Choices)
                    {
                        yield return new KeyValuePair<string, string>(Economy.InheritedHomeRules.JournalOf(choice), $"país {country.Id}");
                    }

                    if (country.Economy.Inheritance.Will is WillDefinition will)
                    {
                        // Tu testamento (idea 18): la línea del diario, el movimiento de la cuenta, cómo se firma y las fundaciones.
                        yield return new KeyValuePair<string, string>(Economy.WillRules.SignedJournal, $"país {country.Id}");
                        yield return new KeyValuePair<string, string>(Economy.WillRules.PaymentMove, $"país {country.Id}");
                        yield return new KeyValuePair<string, string>(Economy.WillRules.SharedMove, $"país {country.Id}");
                        foreach (WillFormDefinition form in will.Forms)
                        {
                            yield return new KeyValuePair<string, string>(Economy.WillRules.FormKey(form.Id), $"país {country.Id}");
                            yield return new KeyValuePair<string, string>(Economy.WillRules.FormKey(form.Id) + ".nota", $"país {country.Id}");
                        }

                        foreach (string foundation in will.Foundations)
                        {
                            yield return new KeyValuePair<string, string>(foundation, $"país {country.Id}");
                            yield return new KeyValuePair<string, string>(foundation + ".ayuda", $"país {country.Id}");
                        }
                    }
                }

                if (country.Economy?.AnnualTax != null)
                {
                    foreach (string key in new[] { Economy.TaxSystem.RefundJournal, Economy.TaxSystem.PaymentJournal, Economy.TaxSystem.PenaltyJournal, Economy.TaxSystem.LostRefundJournal })
                    {
                        yield return new KeyValuePair<string, string>(key, $"país {country.Id}");
                    }
                }
            }

            foreach (CareerDefinition career in _careers.Values)
            {
                yield return new KeyValuePair<string, string>(career.Id, $"carrera {career.Id}");
                foreach (CareerTaskDefinition task in career.Tasks)
                {
                    yield return new KeyValuePair<string, string>(task.Id, $"carrera {career.Id}, tareas");
                }

                foreach (CareerLevelDefinition level in career.Levels)
                {
                    yield return new KeyValuePair<string, string>(level.Id, $"carrera {career.Id}");
                    yield return new KeyValuePair<string, string>(level.TitleTextKey, $"carrera {career.Id}");
                }

                foreach (CareerAreaDefinition area in career.Areas)
                {
                    yield return new KeyValuePair<string, string>(area.Id, $"carrera {career.Id}");
                }

                if (career.Occupation?.BossKey is string bossKey)
                {
                    foreach (string suffix in new[] { ".f", ".m", ".momento.f", ".momento.m" })
                    {
                        yield return new KeyValuePair<string, string>(bossKey + suffix, $"oficio {career.Id}");
                    }
                }

                foreach (CourseDefinition course in career.Courses)
                {
                    yield return new KeyValuePair<string, string>(course.Id, $"carrera {career.Id}");
                }

                foreach (string name in career.CompanyNames)
                {
                    yield return new KeyValuePair<string, string>(name, $"carrera {career.Id}");
                }

                foreach (CareerPositionDefinition position in career.Positions.Concat(career.Areas.SelectMany(a => a.Positions ?? new List<CareerPositionDefinition>())))
                {
                    yield return new KeyValuePair<string, string>(position.Id, $"carrera {career.Id}");
                }
            }

            foreach (CountryDefinition country in _countries.Values)
            {
                foreach (string union in country.CivilUnions)
                {
                    yield return new KeyValuePair<string, string>(union, $"país {country.Id}");
                }
            }

            foreach (CourtCaseDefinition courtCase in _courtCases.Values)
            {
                yield return new KeyValuePair<string, string>(courtCase.Id, $"causa {courtCase.Id}");
                yield return new KeyValuePair<string, string>(courtCase.CourtKey, $"causa {courtCase.Id}");
                foreach (CourtStageDefinition stage in courtCase.Stages)
                {
                    yield return new KeyValuePair<string, string>(stage.TextKey(courtCase.Id), $"causa {courtCase.Id}");
                }

                foreach (string outcome in courtCase.Outcomes)
                {
                    yield return new KeyValuePair<string, string>(courtCase.OutcomeTextKey(outcome), $"causa {courtCase.Id}");
                }
            }

            foreach (NewsDefinition news in _news.Values)
            {
                foreach (string key in news.AllTextKeys)
                {
                    yield return new KeyValuePair<string, string>(key, $"noticia {news.Id}");
                }
            }

            foreach (EventDefinition ev in _events.Values)
            {
                string where = $"evento {ev.Id}";
                foreach (string key in ev.AllTextKeys)
                {
                    yield return new KeyValuePair<string, string>(key, where);
                }

                if (ev.Place != null)
                {
                    yield return new KeyValuePair<string, string>(ev.Place, where);
                }

                if (ev.RuleGroup != null)
                {
                    yield return new KeyValuePair<string, string>(ev.RuleGroup, where);
                }

                if (ev.OnRequest != null)
                {
                    yield return new KeyValuePair<string, string>(ev.OnRequest.TextKey, where);
                }
                foreach (EventOptionDefinition option in ev.Options)
                {
                    yield return new KeyValuePair<string, string>(option.TextKey, where);
                }

                IEnumerable<Effect> effects = ev.CompiledEffects.Concat(ev.Options.SelectMany(o => o.CompiledEffects));
                foreach (ScriptReference reference in effects.SelectMany(e => e.References()))
                {
                    if (reference.Function == EventScope.JournalFunction)
                    {
                        yield return new KeyValuePair<string, string>(reference.Argument, where);
                    }
                }
            }
        }

        private void ValidateTexts()
        {
            Dictionary<string, string> table = _texts[BaseLanguage];
            foreach (var used in UsedTextKeys().GroupBy(k => k.Key))
            {
                if (!table.ContainsKey(used.Key))
                {
                    _errors.Add(new ContentError(used.First().Value, $"falta el texto '{used.Key}' en el idioma '{BaseLanguage}'."));
                }
            }

            // Una variante solo cambia la forma de decir un texto que ya existe en su idioma general.
            foreach (KeyValuePair<string, Dictionary<string, string>> variant in _texts.Where(t => GeneralLanguage(t.Key) != t.Key))
            {
                string general = GeneralLanguage(variant.Key);
                _texts.TryGetValue(general, out Dictionary<string, string>? generalTable);
                foreach (string key in variant.Value.Keys.Where(k => generalTable == null || !generalTable.ContainsKey(k)))
                {
                    _errors.Add(new ContentError($"idioma {variant.Key}", $"el texto '{key}' no existe en '{general}': una variante solo cambia textos que ya existen."));
                }
            }

            foreach (CountryDefinition country in _countries.Values)
            {
                foreach (KeyValuePair<string, string> variant in country.LanguageVariants)
                {
                    if (GeneralLanguage(variant.Value) != variant.Key || variant.Value == variant.Key)
                    {
                        _errors.Add(new ContentError($"país {country.Id}", $"variantes_idioma: '{variant.Value}' no es una variante de '{variant.Key}' (por ejemplo, \"es\": \"es-CL\")."));
                    }
                }
            }
        }

        /// <summary>Los países contra los que se revisa lo que se está leyendo (ver <see cref="_checkedCountry"/>).</summary>
        private IEnumerable<CountryDefinition> CheckedCountries() =>
            _checkedCountry == null ? _countries.Values : new[] { _checkedCountry };

        private void CheckUnique(string where, string id, HashSet<string> seen)
        {
            if (!seen.Add(id))
            {
                _errors.Add(new ContentError(where, "id repetido dentro del país."));
            }
        }

        private Expression? CompileCondition(string where, string? source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return null;
            }

            try
            {
                Expression expression = Expression.Parse(source!);
                CheckNames(where, expression.Names(), isEffect: false);
                CheckReferences(where, expression.References());
                return expression;
            }
            catch (ScriptException ex)
            {
                _errors.Add(new ContentError(where, $"condición \"{source}\": {ex.Message}"));
                return null;
            }
        }

        private void CompileEffects(string where, List<string> sources, List<Effect> compiled)
        {
            foreach (string source in sources)
            {
                try
                {
                    Effect effect = Effect.Parse(source);
                    CheckNames(where, effect.Names(), isEffect: true);
                    CheckReferences(where, effect.References());
                    compiled.Add(effect);
                }
                catch (ScriptException ex)
                {
                    _errors.Add(new ContentError(where, $"efecto \"{source}\": {ex.Message}"));
                }
            }
        }

        private void CheckNames(string where, IEnumerable<string> names, bool isEffect)
        {
            foreach (string name in names.Distinct())
            {
                if (EventScope.SalaryNames.Contains(name))
                {
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.Salaries == null))
                    {
                        _errors.Add(new ContentError(where, $"{name}: el país {country.Id} no define sus sueldos (economia.sueldos). Todo país debe tenerlos si un evento los usa."));
                    }
                }

                if (!EventScope.KnownNames.Contains(name))
                {
                    _errors.Add(new ContentError(where, $"'{name}' no existe en el lenguaje. Disponibles: {string.Join(", ", EventScope.KnownNames)}."));
                }
                else if (!isEffect && EventScope.EffectOnlyNames.Contains(name))
                {
                    _errors.Add(new ContentError(where, $"'{name}' cambia el mundo y solo puede usarse en efectos, no en condiciones."));
                }
            }
        }

        private void CheckReferences(string where, IEnumerable<ScriptReference> references)
        {
            foreach (ScriptReference reference in references)
            {
                if ((reference.Function == EventScope.SeedFunction || reference.Function == EventScope.PlantFunction) && !_seedTypes.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}'): esa semilla no existe."));
                }

                if (reference.Function == EventScope.LawFunction || reference.Function == EventScope.ChangeLawFunction)
                {
                    foreach (CountryDefinition country in CheckedCountries().Where(c => !c.LawsJson.ContainsKey(reference.Argument)))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}'): el país {country.Id} no define esa ley. Todo país debe definir las leyes que usan los eventos."));
                    }
                }

                if (reference.Function == EventScope.ChangeCycleFunction)
                {
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.Cycle?.Phase(reference.Argument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}'): el país {country.Id} no tiene esa fase del ciclo económico. Todo país debe definir las fases que usan los eventos."));
                    }
                }

                if (reference.Function == EventScope.ChangeInflationFunction)
                {
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.Inflation.Regime(reference.Argument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}'): el país {country.Id} no tiene ese régimen de inflación. Todo país debe definir los regímenes que usan los eventos."));
                    }
                }

                if ((reference.Function == "." + CharacterObject.MeetMethod || reference.Function == "." + CharacterObject.BondMethod)
                    && !Life.RelationshipRules.BondKeys.Contains(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): ese lazo no existe; usa 'amistad', 'colega' o 'rival'."));
                }

                if (reference.Function == "." + CharacterObject.RentMethod || reference.Function == EventScope.RentFunction)
                {
                    string name = reference.Function.TrimStart('.');
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.Housing?.Type(reference.Argument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{name}('{reference.Argument}'): el país {country.Id} no tiene ese tipo de vivienda. Todo país debe definir en economia.vivienda los tipos que usan los eventos."));
                    }
                }

                if (reference.Function == "." + CharacterObject.ContractMethod || reference.Function == EventScope.FeeFunction)
                {
                    string name = reference.Function.TrimStart('.');
                    foreach (CountryDefinition country in CheckedCountries().Where(c => (c.Economy?.Services ?? new List<ServiceDefinition>()).All(s => s.Option(reference.Argument) == null)))
                    {
                        _errors.Add(new ContentError(where, $"{name}('{reference.Argument}'): el país {country.Id} no tiene esa opción en economia.servicios. Todo país debe definir los servicios que usan los eventos."));
                    }
                }

                if (reference.Function == "." + CharacterObject.JoinHealthMethod || reference.Function == EventScope.HealthPlanFunction)
                {
                    string name = reference.Function.TrimStart('.');
                    bool needsPlan = reference.Function == EventScope.HealthPlanFunction;
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.HealthCare == null
                        || (c.Economy.HealthCare.Plan(reference.Argument) == null && (needsPlan || c.Economy.HealthCare.PublicId != reference.Argument))))
                    {
                        _errors.Add(new ContentError(where, $"{name}('{reference.Argument}'): el país {country.Id} no tiene esa previsión en economia.salud. Todo país debe definir las previsiones que usan los eventos."));
                    }
                }

                if (reference.Function == "." + CharacterObject.AttendMethod || reference.Function == "." + CharacterObject.CanAttendMethod || reference.Function == EventScope.CopayFunction)
                {
                    string name = reference.Function.TrimStart('.');
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.HealthCare?.Service(reference.Argument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{name}('{reference.Argument}'): el país {country.Id} no tiene esa atención en economia.salud.atenciones. Todo país debe definir las atenciones que usan los eventos."));
                    }
                }

                if ((reference.Function == "." + CharacterObject.ServiceMethod || reference.Function == "." + CharacterObject.CancelServiceMethod)
                    && CheckedCountries().Any(c => (c.Economy?.Services ?? new List<ServiceDefinition>()).All(s => s.Id != reference.Argument)))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.TrimStart('.')}('{reference.Argument}'): ese servicio no está en economia.servicios de todos los países."));
                }

                if (reference.Function == "." + CharacterObject.ChooseGroceriesMethod || reference.Function == EventScope.GroceriesFunction)
                {
                    string name = reference.Function.TrimStart('.');
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.Groceries?.Basket(reference.Argument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{name}('{reference.Argument}'): el país {country.Id} no tiene esa compra. Todo país debe definir en economia.supermercado las compras que usan los eventos."));
                    }
                }

                if (reference.Function == "." + CharacterObject.OpenAccountMethod || reference.Function == "." + CharacterObject.CanOpenAccountMethod)
                {
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.Banks?.Bank(reference.Argument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): el país {country.Id} no tiene ese banco en economia.bancos."));
                    }
                }

                if (reference.Function == "." + CharacterObject.BorrowMethod || reference.Function == "." + CharacterObject.DebtOfMethod)
                {
                    foreach (CountryDefinition country in CheckedCountries().Where(c => c.Economy?.Debts?.Type(reference.Argument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): el país {country.Id} no tiene esa deuda. Todo país debe definir las deudas que usan los eventos."));
                    }
                }

                if ((reference.Function == "." + CharacterObject.WorkInAreaMethod || reference.Function == "." + CharacterObject.CanWorkInAreaMethod)
                    && !_careerAreas.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): esa área de carrera no existe."));
                }

                if (reference.Function == "." + CharacterObject.PostulateMethod
                    && reference.Argument != Economy.JobSearch.AnyJob && !_careerAreas.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): esa área de carrera no existe (o usa '{Economy.JobSearch.AnyJob}')."));
                }

                if ((reference.Function == "." + CharacterObject.SearchJobMethod || reference.Function == "." + CharacterObject.CanSearchWithMethod)
                    && !_countries.Values.Any(c => c.Economy?.JobSearch?.Method(reference.Argument) != null))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): ningún país tiene esa forma de buscar trabajo (economia.busqueda_trabajo.formas)."));
                }

                if ((reference.Function == "." + CharacterObject.PromoteMethod || reference.Function == "." + CharacterObject.CanPromoteToMethod)
                    && !_careerPositions.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): ese cargo no existe."));
                }

                if ((reference.Function == "." + CharacterObject.InstallAppMethod || reference.Function == "." + CharacterObject.UninstallAppMethod
                        || reference.Function == "." + CharacterObject.HasAppMethod || reference.Function == "." + CharacterObject.LieDownloadMethod
                        || reference.Function == "." + CharacterObject.CanLieMethod)
                    && !_apps.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): esa app no existe (packs/*/apps/)."));
                }

                if ((reference.Function == ".riesgo_enfermedad" || reference.Function == ".dejar_pasar" || reference.Function == ".riesgo_edad" || reference.Function == ".semanas_desde_diagnostico" || reference.Function == ".retirar_remedio") && !_diagnoses.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): ese diagnóstico no existe (packs/*/salud/)."));
                }

                if (reference.Function == "." + CharacterObject.NoteRecordMethod)
                {
                    if (!_diagnoses.ContainsKey(reference.Argument))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): ese diagnóstico no existe (packs/*/salud/)."));
                    }

                    if (reference.SecondArgument != null && Array.IndexOf(Health.MedicalEntry.States, reference.SecondArgument) < 0)
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}', '{reference.SecondArgument}'): ese estado no existe (usa {string.Join(", ", Health.MedicalEntry.States)})."));
                    }
                }

                if (reference.Function == "." + CharacterObject.ReceiveMailMethod && !_mails.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function.Substring(1)}('{reference.Argument}'): ese correo no existe (packs/*/mail/)."));
                }

                if (reference.Function == EventScope.OpenCaseFunction || reference.Function == EventScope.CaseFunction || reference.Function == EventScope.CaseAtFunction)
                {
                    if (!_courtCases.TryGetValue(reference.Argument, out CourtCaseDefinition? courtCase))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}'): esa causa no existe (packs/*/courts/)."));
                    }
                    else if (reference.Function == EventScope.CaseAtFunction && (reference.SecondArgument == null || courtCase.Stage(reference.SecondArgument) == null))
                    {
                        _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}', '{reference.SecondArgument}'): esa causa no tiene esa etapa."));
                    }
                }

                if (reference.Function == "." + CharacterObject.UniteMethod && !_countries.Values.Any(c => c.CivilUnions.Contains(reference.Argument)))
                {
                    _errors.Add(new ContentError(where, $"unirse('{reference.Argument}'): ningún país tiene esa unión (uniones_civiles)."));
                }

                if (reference.Function == ".cerrar" && _courtCases.Count > 0 && !_courtCases.Values.Any(c => c.Outcomes.Contains(reference.Argument)))
                {
                    _errors.Add(new ContentError(where, $"cerrar('{reference.Argument}'): ninguna causa tiene ese resultado."));
                }

                if (reference.Function == ".ir_a" && !_courtCases.Values.Any(c => c.Stage(reference.Argument) != null))
                {
                    _errors.Add(new ContentError(where, $"ir_a('{reference.Argument}'): ninguna causa tiene esa etapa."));
                }

                if (reference.Function == EventScope.RecentNewsFunction && !_news.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}'): esa noticia no existe."));
                }

                if (reference.Function == EventScope.StudyFunction && !_careerLevels.ContainsKey(reference.Argument))
                {
                    _errors.Add(new ContentError(where, $"{reference.Function}('{reference.Argument}'): ese nivel de carrera no existe."));
                }
            }
        }

        /// <summary>Revisa un lugar de salud: id, país, atención que existe, médicos y espera.</summary>
        private void ValidateSickLeaveRules(SickLeaveRulesDefinition rules)
        {
            string where = "licencias médicas del paquete " + rules.PackId;
            if (rules.CountryId == null)
            {
                _errors.Add(new ContentError(where, "las licencias van en el paquete de un país."));
            }

            foreach (double chance in new[] { rules.PublicRejection, rules.PrivateRejection, rules.AppealWin, rules.AppealWinWithReport })
            {
                if (chance < 0 || chance > 1)
                {
                    _errors.Add(new ContentError(where, "las probabilidades van entre 0 y 1."));
                }
            }

            if (rules.EmployerPays)
            {
                // Argentina (D8-2d): sin trámite; hacen falta los meses que paga el empleador.
                if (rules.PaidMonths < 1 || rules.PaidMonthsSenior < rules.PaidMonths || rules.SeniorityYears < 0 || rules.FamilyFactor < 1)
                {
                    _errors.Add(new ContentError(where, "si paga el empleador, meses_pagados es al menos 1, meses_pagados_antiguedad no es menor y por_cargas_de_familia es al menos 1."));
                }
            }
            else if (rules.ResponseWeeks < 1 || rules.AppealWindowWeeks < 1 || rules.AppealResponseWeeks < 1 || rules.MonthsContributed < 0
                || rules.UnpaidDays < 0 || rules.UnpaidUpToDays < 0)
            {
                _errors.Add(new ContentError(where, "las semanas de respuesta y de reclamo son al menos 1, y los días y meses no son negativos."));
            }
        }

        /// <summary>Revisa las reglas de invalidez: país, tramos, porcentajes, semanas y causas que existen.</summary>
        private void ValidateDisabilityRules(DisabilityRulesDefinition rules)
        {
            string where = "invalidez del paquete " + rules.PackId;
            if (rules.CountryId == null)
            {
                _errors.Add(new ContentError(where, "la invalidez va en el paquete de un país."));
            }
            else if (SickLeaveRules(rules.CountryId) == null)
            {
                _errors.Add(new ContentError(where, "un país con invalidez necesita licencias médicas: la invalidez nace de una licencia."));
            }

            double[] chances =
            {
                rules.PartialFrom, rules.TotalFrom, rules.TotalShare, rules.PartialShare, rules.UninsuredPartialShare, rules.Approval,
                rules.ApprovalDownplayed, rules.ApprovalExaggerated, rules.TotalAmongApproved, rules.AppealWin, rules.AppealWinWithExam,
            };
            if (chances.Any(c => c < 0 || c > 1))
            {
                _errors.Add(new ContentError(where, "los tramos, los porcentajes y las probabilidades van entre 0 y 1."));
            }

            if (rules.PartialFrom <= 0.2 || rules.TotalFrom < rules.PartialFrom || rules.TotalFrom > 0.9)
            {
                _errors.Add(new ContentError(where, "parcial_desde va sobre 0,2 y total_desde entre parcial_desde y 0,9."));
            }

            if (rules.HearingWeeks < 1 || rules.RulingWeeks < 1 || rules.AppealWindowWeeks < 1 || rules.AppealResponseWeeks < 1
                || rules.RenewalDays < 1 || rules.IncomeBaseYears < 1 || rules.MaximumAge < 18 || rules.ExamPrice < 0 || rules.SolidarityPension < 0)
            {
                _errors.Add(new ContentError(where, "las semanas, los días de licencia y los años son al menos 1; los montos no son negativos."));
            }

            foreach (DisabilityCauseDefinition cause in rules.Causes)
            {
                if (Diagnosis(cause.DiagnosisId) == null)
                {
                    _errors.Add(new ContentError(where, $"la causa '{cause.DiagnosisId}' no es un diagnóstico de salud/."));
                }

                CheckId(where, cause.SequelId, "secuela.");
                if (cause.Chance < 0 || cause.Chance > 1)
                {
                    _errors.Add(new ContentError(where, $"la probabilidad de '{cause.DiagnosisId}' va entre 0 y 1."));
                }
            }

            if (rules.Causes.GroupBy(c => c.DiagnosisId).Any(g => g.Count() > 1))
            {
                _errors.Add(new ContentError(where, "cada diagnóstico va una sola vez en causas."));
            }

            ValidateDisabilityAids(where, rules);
        }

        /// <summary>Las secuelas, las ayudas técnicas y la ayuda del Estado de la invalidez (D8-3b parte 3).</summary>
        private void ValidateDisabilityAids(string where, DisabilityRulesDefinition rules)
        {
            var sequels = new HashSet<string>(rules.Causes.Select(c => c.SequelId));
            foreach (DisabilitySequelDefinition sequel in rules.Sequels)
            {
                if (!sequels.Contains(sequel.Id))
                {
                    _errors.Add(new ContentError(where, $"la secuela '{sequel.Id}' no sale de ninguna causa."));
                }

                if (sequel.YearlyFallRisk < 0 || sequel.YearlyFallRisk > 1)
                {
                    _errors.Add(new ContentError(where, $"caidas_al_ano de '{sequel.Id}' va entre 0 y 1."));
                }

                foreach (string chip in sequel.Can.Concat(sequel.Cannot))
                {
                    CheckId(where, chip, "ficha.");
                }
            }

            if (rules.Sequels.GroupBy(s => s.Id).Any(g => g.Count() > 1) || rules.Aids.GroupBy(a => a.Id).Any(g => g.Count() > 1))
            {
                _errors.Add(new ContentError(where, "cada secuela y cada ayuda van una sola vez."));
            }

            foreach (DisabilityAidDefinition aid in rules.Aids)
            {
                CheckId(where, aid.Id, "ayuda.");
                if (aid.SequelIds.Count == 0 || aid.SequelIds.Any(s => !sequels.Contains(s)))
                {
                    _errors.Add(new ContentError(where, $"la ayuda '{aid.Id}' necesita secuelas que salgan de las causas."));
                }

                if (aid.Degree.Length > 0 && aid.Degree != "total" && aid.Degree != "parcial")
                {
                    _errors.Add(new ContentError(where, $"el grado de '{aid.Id}' es 'total', 'parcial' o vacío."));
                }

                if (aid.Price <= 0 || aid.UsedPrice < 0 || aid.UsedPrice >= aid.Price || aid.WorkPenalty < 0 || aid.FallReduction < 0 || aid.FallReduction > 1)
                {
                    _errors.Add(new ContentError(where, $"'{aid.Id}': el precio va sobre 0, la usada más barata que la nueva, y baja_caidas entre 0 y 1."));
                }

                if (aid.Restores.Length > 0 && !rules.Sequels.Any(s => aid.SequelIds.Contains(s.Id) && s.Cannot.Contains(aid.Restores)))
                {
                    _errors.Add(new ContentError(where, $"'{aid.Id}' devuelve '{aid.Restores}', que no está en lo que no puedes de su secuela."));
                }

                if (aid.StateFunded && rules.StateAid == null)
                {
                    _errors.Add(new ContentError(where, $"'{aid.Id}' la financia el Estado, pero el país no tiene ayuda_estado."));
                }
            }

            if (rules.StateAid is StateAidProgramDefinition program)
            {
                CheckId(where, program.Id, "programa.");
                if (program.ApplicationMonths.Count == 0 || program.ApplicationMonths.Any(m => m < 1 || m > 12) || program.AnswerMonth < 1 || program.AnswerMonth > 12
                    || program.ApplicationMonths.Contains(program.AnswerMonth) || program.AnswerMonth < program.ApplicationMonths.Max()
                    || program.IncomeShare <= 0 || program.IncomeShare > 1 || program.Approval < 0 || program.Approval > 1)
                {
                    _errors.Add(new ContentError(where, "ayuda_estado: meses de 1 a 12, la respuesta el mismo año después de postular, tramo y aprobación entre 0 y 1."));
                }
            }
        }

        private void ValidateHealthPlace(HealthPlaceDefinition place)
        {
            string where = $"lugar de salud {place.Id}";
            CheckId(where, place.Id, "lugar.salud.");
            if (place.CountryId == null || !_countries.TryGetValue(place.CountryId, out CountryDefinition? country))
            {
                _errors.Add(new ContentError(where, "un lugar de salud va en el paquete de un país."));
                return;
            }

            if (country.Economy?.HealthCare?.Service(place.Service) == null)
            {
                _errors.Add(new ContentError(where, $"atención '{place.Service}' no existe en economia.salud.atenciones de {country.Id}."));
            }

            if (place.Doctors.Count == 0)
            {
                _errors.Add(new ContentError(where, "necesita al menos un médico."));
            }

            if (place.WaitWeeks < 0)
            {
                _errors.Add(new ContentError(where, "espera_semanas no puede ser negativa."));
            }
        }

        private void ValidateFertility(FertilityDefinition rules)
        {
            const string where = "fertilidad (salud/)";
            foreach (var table in new[] { ("por_mes", rules.MonthlyChance), ("perdida", rules.LossChance) })
            {
                if (table.Item2.Count == 0)
                {
                    _errors.Add(new ContentError(where, table.Item1 + " necesita al menos una edad."));
                }

                for (int i = 0; i < table.Item2.Count; i++)
                {
                    FertilityAgeRate rate = table.Item2[i];
                    if (rate.Value < 0 || rate.Value > 1 || (i > 0 && rate.UpToAge <= table.Item2[i - 1].UpToAge))
                    {
                        _errors.Add(new ContentError(where, $"{table.Item1}: cada edad va de menor a mayor y su valor entre 0 y 1."));
                    }
                }
            }

            if (rules.Infertile < 0 || rules.Infertile > 1 || rules.MethodFailurePerYear < 0 || rules.MethodFailurePerYear > 1 || rules.OneNightShare < 0 || rules.OneNightShare > 1
                || rules.InfertileFactor < 0 || rules.InfertileFactor > 1)
            {
                _errors.Add(new ContentError(where, "infertil, factor_infertil y falla_metodo_anual van entre 0 y 1."));
            }

            if (rules.NewsWeeks <= 0 || rules.LossWeeks <= rules.NewsWeeks || rules.BirthWeeks <= rules.LossWeeks)
            {
                _errors.Add(new ContentError(where, "semanas_noticia < semanas_perdida < semanas_parto."));
            }
        }

        private void ValidateFertilityCare(FertilityCareDefinition care)
        {
            string where = "tratamiento_fertilidad del paquete " + care.PackId;
            if (care.CountryId == null)
            {
                _errors.Add(new ContentError(where, "los tratamientos de fertilidad van en el paquete de un país."));
            }

            if (care.Paths.Count == 0 || care.InseminationSuccess.Count == 0 || care.InVitroSuccess.Count == 0)
            {
                _errors.Add(new ContentError(where, "faltan caminos o las tablas exito_inseminacion y exito_in_vitro."));
            }

            foreach (FertilityAgeRate rate in care.InseminationSuccess.Concat(care.InVitroSuccess).Where(r => r.Value < 0 || r.Value > 1))
            {
                _errors.Add(new ContentError(where, $"la probabilidad hasta los {rate.UpToAge} años va entre 0 y 1."));
            }

            foreach (FertilityPathDefinition path in care.Paths)
            {
                string pathWhere = $"{where} [{path.Id}]";
                CheckId(pathWhere, path.Id, "tratamiento.");
                if (path.Price < 0 || path.WaitMonths < 1)
                {
                    _errors.Add(new ContentError(pathWhere, "el precio no es negativo y espera_meses es al menos 1."));
                }

                if (path.Technique != Health.FertilityTreatmentRules.Insemination && path.Technique != Health.FertilityTreatmentRules.InVitro)
                {
                    _errors.Add(new ContentError(pathWhere, $"tecnica es '{Health.FertilityTreatmentRules.Insemination}' o '{Health.FertilityTreatmentRules.InVitro}'."));
                }

                if (!string.IsNullOrWhiteSpace(path.When))
                {
                    path.CompiledWhen = CompileCondition(pathWhere, path.When!);
                }
            }

            if (care.FreezeEggsPrice < 0)
            {
                _errors.Add(new ContentError(where, "precio_congelar_ovulos no puede ser negativo."));
            }

            if (care.FrozenUpkeep != null && care.CountryId != null && _countries.TryGetValue(care.CountryId, out CountryDefinition? careCountry)
                && !(careCountry.Economy?.Services ?? new List<ServiceDefinition>()).SelectMany(s => s.Options).Any(o => o.Id == care.FrozenUpkeep))
            {
                _errors.Add(new ContentError(where, $"mantencion_congelados '{care.FrozenUpkeep}' no es una opción de servicio del país."));
            }
        }

        private void ValidateTherapyRules(TherapyRulesDefinition rules)
        {
            string where = "terapia del paquete " + rules.PackId;
            if (rules.CountryId == null)
            {
                _errors.Add(new ContentError(where, "la terapia va en el paquete de un país."));
            }

            if (rules.Forms.Count == 0 || rules.Diagnoses.Count == 0)
            {
                _errors.Add(new ContentError(where, "faltan formas o diagnósticos que derivan a psicóloga."));
            }

            if (rules.ProgressPerSession < 1 || rules.BrakePerCause < 0 || rules.Support < 0 || rules.TherapistAges.Count != 2)
            {
                _errors.Add(new ContentError(where, "avance_por_sesion es al menos 1, freno_por_causa y apoyo no son negativos y edad_psicologa es [desde, hasta]."));
            }

            foreach (string diagnosis in rules.Diagnoses.Where(d => Diagnosis(d) == null))
            {
                _errors.Add(new ContentError(where, $"el diagnóstico {diagnosis} no existe."));
            }

            foreach (TherapyFormDefinition form in rules.Forms)
            {
                string formWhere = $"{where} [{form.Id}]";
                CheckId(formWhere, form.Id, "terapia.");
                if (form.SessionsPerMonth < 1 || form.MonthPrice < 0 || form.SessionPrice < 0)
                {
                    _errors.Add(new ContentError(formWhere, "sesiones_mes es al menos 1 y los precios no son negativos."));
                }

                if (!string.IsNullOrWhiteSpace(form.When))
                {
                    form.CompiledWhen = CompileCondition(formWhere, form.When!);
                }
            }
        }

        private void ValidateMedicine(MedicineDefinition medicine)
        {
            string where = $"remedio {medicine.Id}";
            CheckId(where, medicine.Id, "remedio.");
            if (medicine.CountryId == null)
            {
                _errors.Add(new ContentError(where, "los remedios con precio van en el paquete de un país."));
            }

            if (medicine.Forms.Count == 0)
            {
                _errors.Add(new ContentError(where, "falta al menos una forma de comprarlo."));
            }

            foreach (MedicineFormDefinition form in medicine.Forms)
            {
                CheckId(where, form.Id, "forma.");
                if (form.Price <= 0)
                {
                    _errors.Add(new ContentError($"{where}, {form.Id}", "el precio tiene que ser mayor que 0."));
                }
            }

            if (medicine.Forms.GroupBy(f => f.Id).Any(g => g.Count() > 1))
            {
                _errors.Add(new ContentError(where, "una forma está repetida."));
            }

            if (!_diagnoses.Values.Any(d => d.Medicine == medicine.Id))
            {
                _errors.Add(new ContentError(where, "ningún diagnóstico receta este remedio."));
            }
        }

        private void ValidateHealth()
        {
            foreach (DiagnosisDefinition diagnosis in _diagnoses.Values)
            {
                string where = $"diagnóstico {diagnosis.Id}";
                CheckId(where, diagnosis.Id, "diagnostico.");
                if (string.IsNullOrWhiteSpace(diagnosis.Flag))
                {
                    _errors.Add(new ContentError(where, "falta la marca."));
                }

                if (diagnosis.Medicine != null)
                {
                    CheckId(where, diagnosis.Medicine, "remedio.");
                }

                if (diagnosis.AgeRisk is AgeRiskDefinition age && (age.FromAge < 1 || age.UntilAge <= age.FromAge || age.AverageCauses < 1
                    || age.ByCountry.Values.Any(share => share <= 0 || share >= 1)))
                {
                    _errors.Add(new ContentError(where, "riesgo_edad: por_pais va entre 0 y 1, hasta es mayor que desde y promedio_causas es 1 o más."));
                }

                if (diagnosis.Untreated is UntreatedDefinition untreated && (untreated.Heals < 0 || untreated.Heals > 1 || untreated.HealthPerMonth < 0
                    || untreated.Complications.Any(r => r.Chance < 0 || r.Chance > 1)
                    || untreated.Complications.Zip(untreated.Complications.Skip(1), (a, b) => a.FromAge >= b.FromAge).Any(bad => bad)))
                {
                    _errors.Add(new ContentError(where, "sin_tratar: se_pasa y prob van de 0 a 1, salud_mes no es negativa y las edades van de menor a mayor."));
                }

                foreach (DiagnosisCauseDefinition cause in diagnosis.Causes)
                {
                    string causeWhere = $"{where}, causa {cause.Id}";
                    CheckId(causeWhere, cause.Id, "causa.");
                    cause.CompiledWhen = CompileCondition(causeWhere, cause.When);
                    if (cause.Factor <= 0)
                    {
                        _errors.Add(new ContentError(causeWhere, "por tiene que ser mayor que 0."));
                    }
                }

                if (diagnosis.Causes.GroupBy(c => c.Id).Any(g => g.Count() > 1))
                {
                    _errors.Add(new ContentError(where, "una causa está repetida."));
                }
            }

            if (_diagnoses.Values.GroupBy(d => d.Flag).Any(g => g.Count() > 1))
            {
                _errors.Add(new ContentError("salud/", "dos diagnósticos usan la misma marca."));
            }

            foreach (HealthRiskDefinition risk in _healthRisks)
            {
                string where = $"riesgo {risk.Id}";
                CheckId(where, risk.Id, "riesgo.");
                risk.CompiledHigh = CompileCondition(where, risk.High);
                if (risk.CompiledHigh == null && string.IsNullOrWhiteSpace(risk.High))
                {
                    _errors.Add(new ContentError(where, "falta la condición de riesgo alto."));
                }
            }
        }

        /// <summary>Revisa los correos y arma la lista de qué correo llega con cada línea del diario.</summary>
        private void ValidateMails()
        {
            foreach (MailDefinition mail in _mails.Values)
            {
                string where = $"correo {mail.Id}";
                CheckId(where, mail.Id, "correo.");
                CheckId(where, mail.Sender, "remitente.");
                if (Array.IndexOf(MailDefinition.Topics, mail.Topic) < 0)
                {
                    _errors.Add(new ContentError(where, $"tema '{mail.Topic}' no existe (usa {string.Join(", ", MailDefinition.Topics)})."));
                }

                mail.CompiledConditions = string.IsNullOrWhiteSpace(mail.Conditions) ? null : CompileCondition(where, mail.Conditions);
                if (mail.Attachment != null && Array.IndexOf(MailDefinition.Attachments, mail.Attachment) < 0)
                {
                    _errors.Add(new ContentError(where, $"adjunto '{mail.Attachment}' no existe (usa {string.Join(", ", MailDefinition.Attachments)})."));
                }

                if (mail.Every != null)
                {
                    if (Array.IndexOf(MailDefinition.Periods, mail.Every) < 0)
                    {
                        _errors.Add(new ContentError(where, $"cada '{mail.Every}' no existe (usa {string.Join(", ", MailDefinition.Periods)})."));
                    }

                    if (string.IsNullOrWhiteSpace(mail.Conditions))
                    {
                        _errors.Add(new ContentError(where, "un correo con 'cada' necesita condiciones: tiene que venir de algo que el personaje tiene (nada se inventa)."));
                    }

                    if (mail.OnJournal.Count > 0)
                    {
                        _errors.Add(new ContentError(where, "usa 'cada' o 'al_anotar', no los dos."));
                    }

                    _periodicMails.Add(mail);
                }

                if (mail.InMonth.HasValue && (mail.Every != "anio" || mail.InMonth < 1 || mail.InMonth > 12))
                {
                    _errors.Add(new ContentError(where, "en_mes va de 1 a 12 y solo sirve con \"cada\": \"anio\"."));
                }

                if (mail.OnJournal.Count != mail.OnJournal.Distinct().Count())
                {
                    _errors.Add(new ContentError(where, "al_anotar repite una línea del diario."));
                }

                foreach (string key in mail.OnJournal)
                {
                    if (!key.StartsWith("diario.", StringComparison.Ordinal))
                    {
                        _errors.Add(new ContentError(where, $"al_anotar: '{key}' no es una línea del diario (empiezan con 'diario.')."));
                        continue;
                    }

                    if (!_mailsByJournal.TryGetValue(key, out List<MailDefinition>? list))
                    {
                        list = new List<MailDefinition>();
                        _mailsByJournal.Add(key, list);
                    }

                    list.Add(mail);
                }
            }
        }

        /// <summary>Revisa los mensajes de Mensajito y arma la lista de qué mensaje llega con cada línea del diario.</summary>
        private void ValidateChats()
        {
            foreach (ChatDefinition chat in _chats.Values)
            {
                string where = $"mensaje {chat.Id}";
                CheckId(where, chat.Id, "chat.");
                if (Array.IndexOf(ChatDefinition.Senders, chat.From) < 0)
                {
                    _errors.Add(new ContentError(where, $"de '{chat.From}' no existe (usa {string.Join(", ", ChatDefinition.Senders)})."));
                }

                chat.CompiledConditions = CompileCondition(where, chat.Conditions);
                if (chat.Chance.HasValue == (chat.OnJournal.Count > 0))
                {
                    _errors.Add(new ContentError(where, "usa 'al_anotar' o 'probabilidad' (uno de los dos): un mensaje llega por algo que pasó o porque la persona se acordó."));
                }

                if (chat.Chance.HasValue)
                {
                    if (chat.Chance <= 0 || chat.Chance > 1)
                    {
                        _errors.Add(new ContentError(where, "probabilidad va entre 0 y 1."));
                    }

                    _randomChats.Add(chat);
                }

                if (chat.MinAffection > chat.MaxAffection || chat.MinResentment > chat.MaxResentment || chat.MinAge > chat.MaxAge)
                {
                    _errors.Add(new ContentError(where, "el mínimo no puede ser mayor que el máximo (carino, rencor o edad)."));
                }

                if (chat.IfIgnored != null && chat.Replies.Count == 0)
                {
                    _errors.Add(new ContentError(where, "si_no_respondes solo sirve si hay respuestas."));
                }

                if (chat.Format != ChatDefinition.FormatText && chat.Format != ChatDefinition.FormatVoice && chat.Format != ChatDefinition.FormatPhoto)
                {
                    _errors.Add(new ContentError(where, $"formato '{chat.Format}' no existe (usa texto, voz o foto)."));
                }

                if ((chat.Format == ChatDefinition.FormatPhoto) != (chat.Photo != null))
                {
                    _errors.Add(new ContentError(where, "'foto' va solo con \"formato\": \"foto\", y ese formato lo necesita."));
                }
                else if (chat.Photo != null && MapPlace(chat.Photo) == null)
                {
                    _errors.Add(new ContentError(where, $"foto '{chat.Photo}' no es un lugar del barrio."));
                }

                chat.CompiledPersonConditions = CompileCondition(where + " (condiciones_persona)", chat.PersonConditions);
                chat.CompiledReceipt = CompileCondition(where + " (comprobante)", chat.Receipt);
                if (chat.MaxPerPerson.HasValue && chat.MaxPerPerson < 1)
                {
                    _errors.Add(new ContentError(where, "veces_por_persona tiene que ser 1 o más."));
                }

                foreach (ChatReplyDefinition reply in chat.Replies)
                {
                    CheckId(where, reply.Id, "chat.");
                    CompileEffects(where + $" (respuesta {reply.Id})", reply.Scripts, reply.CompiledScripts);
                }

                if (chat.Replies.Select(r => r.Id).Distinct().Count() != chat.Replies.Count)
                {
                    _errors.Add(new ContentError(where, "dos respuestas con el mismo id."));
                }

                if (chat.OnJournal.Count != chat.OnJournal.Distinct().Count())
                {
                    _errors.Add(new ContentError(where, "al_anotar repite una línea del diario."));
                }

                foreach (string key in chat.OnJournal)
                {
                    if (!key.StartsWith("diario.", StringComparison.Ordinal))
                    {
                        _errors.Add(new ContentError(where, $"al_anotar: '{key}' no es una línea del diario (empiezan con 'diario.')."));
                        continue;
                    }

                    if (!_chatsByJournal.TryGetValue(key, out List<ChatDefinition>? list))
                    {
                        list = new List<ChatDefinition>();
                        _chatsByJournal.Add(key, list);
                    }

                    list.Add(chat);
                }
            }
        }

        /// <summary>Revisa los mensajes del grupo de la familia y los motivos para cambiar el fin de semana.</summary>
        private void ValidateFamilyGroup()
        {
            foreach (GroupMessageDefinition message in _groupMessages.Values)
            {
                string where = $"grupo {message.Id}";
                CheckId(where, message.Id, "grupo.");
                if (Array.IndexOf(GroupMessageDefinition.Senders, message.From) < 0)
                {
                    _errors.Add(new ContentError(where, $"de '{message.From}' no existe (usa {string.Join(", ", GroupMessageDefinition.Senders)})."));
                }

                if (new[] { message.Chance.HasValue, message.OnJournal.Count > 0, message.Pinned }.Count(x => x) != 1)
                {
                    _errors.Add(new ContentError(where, "usa 'al_anotar', 'probabilidad' o 'fijar' (uno de los tres)."));
                }

                if (message.Chance <= 0 || message.Chance > 1 || message.MaxTimes < 1)
                {
                    _errors.Add(new ContentError(where, "probabilidad va entre 0 y 1, y veces es 1 o más."));
                }

                if (message.Pinned && message.Replies.Count > 0)
                {
                    _errors.Add(new ContentError(where, "un mensaje fijado no pide respuesta."));
                }

                if (message.IfIgnored != null && message.Replies.Count == 0)
                {
                    _errors.Add(new ContentError(where, "si_no_respondes solo sirve si hay respuestas."));
                }

                bool votes = message.Replies.Any(r => r.Vote == GroupReplyDefinition.VoteYes) && message.Replies.Any(r => r.Vote == GroupReplyDefinition.VoteNo);
                if (message.Poll != votes || message.Replies.Any(r => r.Vote.Length > 0 && r.Vote != GroupReplyDefinition.VoteYes && r.Vote != GroupReplyDefinition.VoteNo))
                {
                    _errors.Add(new ContentError(where, "una encuesta tiene al menos una respuesta con voto 'si' y otra con voto 'no', y solo una encuesta tiene votos."));
                }

                if (message.PhotoAfter && !message.Poll)
                {
                    _errors.Add(new ContentError(where, "foto_despues solo sirve en una encuesta."));
                }

                if (message.Replies.Select(r => r.Id).Distinct().Count() != message.Replies.Count)
                {
                    _errors.Add(new ContentError(where, "dos respuestas con el mismo id."));
                }

                foreach (GroupReplyDefinition reply in message.Replies)
                {
                    CheckId(where, reply.Id, "grupo.");
                }

                foreach (string key in message.OnJournal.Where(k => !k.StartsWith("diario.", StringComparison.Ordinal)))
                {
                    _errors.Add(new ContentError(where, $"al_anotar: '{key}' no es una línea del diario (empiezan con 'diario.')."));
                }

                message.CompiledConditions = CompileCondition(where, message.Conditions);
                message.CompiledPersonConditions = CompileCondition(where + " (condiciones_persona)", message.PersonConditions);
            }

            foreach (GroupRequestDefinition request in _groupRequests.Values)
            {
                string where = $"grupo_pedir {request.Id}";
                CheckId(where, request.Id, "grupo.pedir.");
                request.CompiledConditions = CompileCondition(where, request.Conditions);
                foreach (GroupAnswerDefinition answer in request.Answers)
                {
                    CheckId(where, answer.Id, "grupo.");
                }

                GroupAnswerDefinition? last = request.Answers.LastOrDefault();
                if (last == null || last.Accepts || last.MinAffection > 0 || last.MinResentment > 0 || last.WeeksSinceSwap > 0
                    || last.MaxAffection < Characters.Relationship.Max || last.MaxResentment < Characters.Relationship.Max)
                {
                    _errors.Add(new ContentError(where, "la última respuesta es el 'no' que calza siempre: sin 'acepta' ni mínimos o máximos."));
                }
            }
        }

        /// <summary>Revisa los gustos de Flechazo: su id, su actividad y sus tres respuestas.</summary>
        private void ValidateFlechazoInterests()
        {
            foreach (FlechazoInterestDefinition interest in _flechazoInterests.Values)
            {
                string where = $"gusto {interest.Id}";
                if (!interest.Id.StartsWith("gusto.", StringComparison.Ordinal))
                {
                    _errors.Add(new ContentError(where, "el id de un gusto empieza con 'gusto.'."));
                }

                if (interest.Activity != null && !_activities.ContainsKey(interest.Activity))
                {
                    _errors.Add(new ContentError(where, $"actividad '{interest.Activity}' no existe."));
                }

                if (interest.Answers.Count != FlechazoInterestDefinition.Replies || interest.Answers.Select(a => a.Text).Distinct().Count() != interest.Answers.Count)
                {
                    _errors.Add(new ContentError(where, $"respuestas: cada pregunta tiene {FlechazoInterestDefinition.Replies} respuestas distintas."));
                }
            }
        }

        /// <summary>
        /// Revisa la bolsa de cada país ("economia.bolsa"): sus fases son del ciclo del país, cada
        /// instrumento tiene rubro y precio, y cada acción es de una empresa del mundo con carreras
        /// que existen (la primera es la de su gerente general) y nombre con texto.
        /// </summary>
        private void ValidateStockMarkets()
        {
            string[] kinds = { StockInstrumentDefinition.Share, StockInstrumentDefinition.Fund, StockInstrumentDefinition.Dollar };
            foreach (CountryDefinition country in _countries.Values)
            {
                StockMarketDefinition? market = country.Economy?.StockMarket;
                if (market == null)
                {
                    continue;
                }

                string where = $"país {country.Id}, economia.bolsa";
                if (market.Commission < 0 || market.Commission > 0.1 || market.CommissionVat < 0 || market.ListedShare < 0 || market.ListedShare > 1)
                {
                    _errors.Add(new ContentError(where, "comision va de 0 a 0.1, y iva_comision y parte_en_bolsa de 0 a 1."));
                }

                if (market.DividendWeek < 1 || market.DividendWeek > Time.GameDate.WeeksPerYear || market.OpensMinute >= market.ClosesMinute)
                {
                    _errors.Add(new ContentError(where, "semana_dividendo va de 1 a 52 y abre_minuto es antes de cierra_minuto."));
                }

                if ((market.IndexFund != null && market.Instrument(market.IndexFund) == null) || market.CrashBuyShare < 0 || market.CrashBuyShare > 1)
                {
                    _errors.Add(new ContentError(where, "fondo_indice es un instrumento de la bolsa y compra_en_desplome va de 0 a 1."));
                }

                StockTipDefinition? tips = market.Tips;
                if (tips != null && (new[] { tips.Inside, tips.RumorPerWeek, tips.RumorTrue, tips.WatchdogChance }.Any(p => p < 0 || p > 1)
                    || tips.MinAffection < 0 || tips.MinAffection > 100 || tips.QuestionWeeks < 1 || tips.FineWeeks <= tips.QuestionWeeks || tips.FineTimesGain <= 0))
                {
                    _errors.Add(new ContentError(where, "datos: adentro, rumor_semana, rumor_cierto y cmf_probabilidad van de 0 a 1; carino_minimo de 0 a 100; la multa llega después del oficio y es más que 0 veces lo ganado."));
                }

                StockMeetingDefinition? meeting = market.Meeting;
                if (meeting != null && (meeting.NoticeWeeks < 1 || meeting.Week - meeting.NoticeWeeks < 1 || meeting.Week >= market.DividendWeek
                    || meeting.Controller < 0 || meeting.Funds < 0 || meeting.Controller + meeting.Funds > 1 || meeting.MaxAgainst < 0 || meeting.MaxAgainst > 1 || meeting.Seats < 3))
                {
                    _errors.Add(new ContentError(where, "junta: la citación llega al menos una semana antes y dentro del año, la junta va antes del dividendo, controlador + fondos no pasa de 1, en_contra_max va de 0 a 1 y el directorio tiene al menos 3 sillas."));
                }

                GeneralManagerDefinition? manager = market.GeneralManager;
                if (manager != null)
                {
                    if (manager.LeavePerYear < 0 || manager.LeavePerYear > 1 || manager.Internal < 0 || manager.Internal > 1 || manager.ByContacts < 0 || manager.ByContacts > 1
                        || manager.ContactsWeight < 0 || manager.ContactsWeight > 1 || manager.Salary <= 0 || manager.MinMonths < 0 || manager.MinPerformance < 0 || manager.MinPerformance > 100
                        || manager.MinTrust < 0 || manager.MinTrust > 100 || manager.InterviewWeeks < 1 || manager.DecisionWeeks < 1 || manager.ResultsMonths.Any(m => m < 1 || m > 12))
                    {
                        _errors.Add(new ContentError(where, "gerencia: salida_anual, internos, por_conocidos y peso_conocidos van de 0 a 1; sueldo mayor que 0; desempeno_minimo y confianza_minima de 0 a 100; las semanas al menos 1; meses_resultados de 1 a 12."));
                    }
                }

                if (market.Instruments.Any(i => i.SharesOutstanding < 0))
                {
                    _errors.Add(new ContentError(where, "acciones_emitidas no es negativo."));
                }

                if (market.OrderWeeks < 1 || market.OrderWeeks > Time.GameDate.WeeksPerYear)
                {
                    _errors.Add(new ContentError(where, "vigencia_orden_semanas va de 1 a 52."));
                }

                var eventIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (StockEventDefinition happening in market.Events)
                {
                    string at = $"{where}, hecho {happening.Id}";
                    if (!happening.Id.StartsWith("bolsa.hecho.", StringComparison.Ordinal) || !eventIds.Add(happening.Id)
                        || happening.Id == Economy.StockMarketRules.DividendEvent || happening.Id == Economy.StockMarketRules.ManagerEvent || happening.Id == Economy.StockMeetingRules.MeetingEvent)
                    {
                        _errors.Add(new ContentError(at, "el id empieza con bolsa.hecho., no se repite y no es el del dividendo ni el del gerente."));
                    }

                    if (happening.Probability < 0 || happening.Probability > 1 || happening.PhaseProbability.Values.Any(p => p < 0 || p > 1)
                        || happening.MinEffect > happening.MaxEffect || happening.MinEffect <= -1 || happening.MaxEffect > 1
                        || happening.Weeks.Any(w => w < 1 || w > Time.GameDate.WeeksPerYear))
                    {
                        _errors.Add(new ContentError(at, "probabilidad de 0 a 1, efecto_min hasta efecto_max entre -1 y 1, y semanas de 1 a 52."));
                    }

                    foreach (string phase in happening.PhaseProbability.Keys.Where(k => country.Economy?.Cycle?.Phases.All(f => f.Id != k) ?? true))
                    {
                        _errors.Add(new ContentError(at, $"probabilidad_fases nombra la fase {phase}, que el país no tiene."));
                    }
                }

                foreach (StockMarketPhaseDefinition phase in market.Phases)
                {
                    if (country.Economy?.Cycle?.Phase(phase.PhaseId) == null)
                    {
                        _errors.Add(new ContentError(where, $"fase '{phase.PhaseId}' no es del ciclo económico del país."));
                    }

                    if (phase.RealReturn <= -1 || phase.Volatility < 0 || phase.EntryDrop < 0 || phase.EntryDrop >= 1)
                    {
                        _errors.Add(new ContentError(where, $"fase '{phase.PhaseId}': retorno_real mayor que -1, volatilidad positiva y caida_al_entrar de 0 a menos de 1."));
                    }
                }

                var tickers = new HashSet<string>();
                var ids = new HashSet<string>();
                foreach (StockInstrumentDefinition instrument in market.Instruments)
                {
                    string at = $"{where}, {instrument.Id}";
                    if (!ids.Add(instrument.Id) || !tickers.Add(instrument.Ticker))
                    {
                        _errors.Add(new ContentError(at, "id o nemotecnico repetido."));
                    }

                    if (!kinds.Contains(instrument.Kind))
                    {
                        _errors.Add(new ContentError(at, $"tipo '{instrument.Kind}': es 'accion', 'fondo' o 'dolar'."));
                    }

                    if (market.Sectors.All(r => r.Id != instrument.SectorId))
                    {
                        _errors.Add(new ContentError(at, $"rubro '{instrument.SectorId}' no está en rubros."));
                    }

                    if (instrument.InitialPrice <= 0 || instrument.Volatility < 0 || instrument.DividendYield < 0 || instrument.DividendYield >= 1 || instrument.OwnRealReturn <= -1)
                    {
                        _errors.Add(new ContentError(at, "precio_inicial mayor que 0, volatilidad positiva, dividendo de 0 a menos de 1 y retorno_real_propio mayor que -1."));
                    }

                    if (instrument.IsShare && (instrument.CompanyNameId == null || instrument.Careers.Count == 0))
                    {
                        _errors.Add(new ContentError(at, "una acción dice de qué empresa es (empresa) y qué carreras trabajan ahí (carreras)."));
                    }

                    foreach (string career in instrument.Careers.Where(c => !_careers.ContainsKey(c)))
                    {
                        _errors.Add(new ContentError(at, $"carrera '{career}' no existe."));
                    }

                    if (_texts.ContainsKey(BaseLanguage))
                    {
                        foreach (string? key in new[] { instrument.Id, instrument.CompanyNameId }.Where(k => k != null && !HasText(k!)))
                        {
                            _errors.Add(new ContentError(at, $"falta el texto '{key}'."));
                        }
                    }
                }

                if (_texts.ContainsKey(BaseLanguage))
                {
                    foreach (StockSectorDefinition sector in market.Sectors.Where(r => !HasText(r.Id)))
                    {
                        _errors.Add(new ContentError(where, $"falta el texto '{sector.Id}'."));
                    }
                }
            }
        }

        /// <summary>Revisa las fotos de Instante: de qué línea del diario nacen y sus textos.</summary>
        private void ValidateCallQuestions()
        {
            string[] kinds = { CallQuestionDefinition.Motive, CallQuestionDefinition.Mistake, CallQuestionDefinition.General, CallQuestionDefinition.InPerson, CallQuestionDefinition.Salary };
            string[] traits = { "apertura", "responsabilidad", "extraversion", "amabilidad", "neuroticismo" };
            foreach (CallQuestionDefinition question in _callQuestions.Values)
            {
                string where = $"pregunta de llamada {question.Id}";
                CheckId(where, question.Id, "llamada.pregunta.");
                if (!kinds.Contains(question.Kind))
                {
                    _errors.Add(new ContentError(where, $"tipo '{question.Kind}': es 'motivo', 'error', 'general', 'presencial' o 'renta'."));
                }

                // En una pregunta de errores se ofrecen los errores reales (hasta dos) y las que no
                // necesitan diario: esas son de 2 a 4 menos los dos errores.
                int always = question.Answers.Count(a => a.OnJournal.Count == 0);
                int maxAlways = question.Kind == CallQuestionDefinition.Mistake ? 4 - Economy.JobCallRules.MaxMistakes : 4;
                if (always < 2 || always > maxAlways)
                {
                    _errors.Add(new ContentError(where, $"tiene de 2 a {maxAlways} respuestas que se ofrecen siempre (sin al_anotar)."));
                }

                if (question.Kind != CallQuestionDefinition.Mistake && question.Answers.Any(a => a.OnJournal.Count > 0))
                {
                    _errors.Add(new ContentError(where, "al_anotar solo va en las respuestas de una pregunta de errores."));
                }

                foreach (CallAnswerDefinition answer in question.Answers)
                {
                    CheckId($"{where}, respuesta {answer.Id}", answer.Id, "llamada.respuesta.");
                    if (answer.Trait != null && !traits.Contains(answer.Trait))
                    {
                        _errors.Add(new ContentError(where, $"respuesta {answer.Id}: el rasgo '{answer.Trait}' no existe."));
                    }

                    if (answer.Spread < 0)
                    {
                        _errors.Add(new ContentError(where, $"respuesta {answer.Id}: azar no puede ser negativo."));
                    }

                    // D15-3f: en la pretensión de renta cada respuesta dice cuánto pide; en las demás, nada.
                    if (question.Kind == CallQuestionDefinition.Salary && (!answer.Raise.HasValue || answer.Raise <= -1 || answer.Raise > 1))
                    {
                        _errors.Add(new ContentError(where, $"respuesta {answer.Id}: falta alza (cuánto pide sobre el sueldo del aviso, entre -1 y 1)."));
                    }
                    else if (question.Kind != CallQuestionDefinition.Salary && answer.Raise.HasValue)
                    {
                        _errors.Add(new ContentError(where, $"respuesta {answer.Id}: alza solo va en una pregunta de renta."));
                    }

                    foreach (string key in answer.OnJournal.Where(k => !k.StartsWith("diario.", StringComparison.Ordinal)))
                    {
                        _errors.Add(new ContentError(where, $"respuesta {answer.Id}: al_anotar '{key}' no es una línea del diario."));
                    }
                }
            }

            if (_callQuestions.Count > 0)
            {
                foreach (string kind in kinds.Where(k => !_callQuestions.Values.Any(q => q.Kind == k)))
                {
                    _errors.Add(new ContentError("llamadas/", $"falta una pregunta de tipo '{kind}'."));
                }
            }
        }

        /// <summary>Revisa MiTubo: ids, que cada canal y video sea de una categoría que existe, y que toda categoría tenga videos de tu gente y comentarios.</summary>
        private void ValidateMiTubo()
        {
            foreach (MiTuboCategoryDefinition category in _miTuboCategories.Values)
            {
                string where = $"categoría de MiTubo {category.Id}";
                if (!category.Id.StartsWith("mitubo.cat.", StringComparison.Ordinal))
                {
                    _errors.Add(new ContentError(where, "el id de una categoría empieza con 'mitubo.cat.'."));
                }

                if (category.Trait != null && !Devices.MiTuboRules.Traits.Contains(category.Trait))
                {
                    _errors.Add(new ContentError(where, $"rasgo '{category.Trait}' no existe (usa {string.Join(", ", Devices.MiTuboRules.Traits)})."));
                }

                if (!_miTuboPeopleVideos.Values.Any(v => v.Category == category.Id))
                {
                    _errors.Add(new ContentError(where, "falta al menos un video de tu gente (videos_gente) de esta categoría."));
                }

                if (!_miTuboComments.Values.Any(c => c.Category == category.Id && !c.IsRude))
                {
                    _errors.Add(new ContentError(where, "falta al menos un comentario amable de desconocidos de esta categoría."));
                }

                if (!_miTuboIdeas.Values.Any(i => i.Category == category.Id && i.With == null))
                {
                    _errors.Add(new ContentError(where, "falta al menos una idea para grabar (ideas) de esta categoría que no pida a nadie."));
                }

                if ((category.OpenCondition == null) != (category.OpenTextKey == null))
                {
                    _errors.Add(new ContentError(where, "'abrir' y 'abrir_texto' van juntos."));
                }

                category.CompiledOpenCondition = CompileCondition(where + ", abrir", category.OpenCondition);
            }

            foreach (MiTuboIdeaDefinition idea in _miTuboIdeas.Values)
            {
                string where = $"idea de MiTubo {idea.Id}";
                if (!idea.Id.StartsWith("mitubo.idea.", StringComparison.Ordinal))
                {
                    _errors.Add(new ContentError(where, "el id de una idea empieza con 'mitubo.idea.'."));
                }

                if (!_miTuboCategories.ContainsKey(idea.Category))
                {
                    _errors.Add(new ContentError(where, $"categoría '{idea.Category}' no existe."));
                }

                if (idea.With != null && !Devices.MiTuboStudioRules.Partners.Contains(idea.With))
                {
                    _errors.Add(new ContentError(where, $"'con' '{idea.With}' no existe (usa {string.Join(", ", Devices.MiTuboStudioRules.Partners)})."));
                }

                if (idea.Risk != null && !Devices.MiTuboStudioRules.Risks.Contains(idea.Risk))
                {
                    _errors.Add(new ContentError(where, $"riesgo '{idea.Risk}' no existe (usa {string.Join(", ", Devices.MiTuboStudioRules.Risks)})."));
                }

                if (idea.Demand < 1 || idea.Demand > 5 || idea.Competition < 1 || idea.Competition > 5)
                {
                    _errors.Add(new ContentError(where, "'se_busca' y 'competencia' van de 1 a 5."));
                }
            }

            foreach (MiTuboChannelDefinition channel in _miTuboChannels.Values)
            {
                string where = $"canal de MiTubo {channel.Id}";
                if (!channel.Id.StartsWith("mitubo.canal.", StringComparison.Ordinal))
                {
                    _errors.Add(new ContentError(where, "el id de un canal empieza con 'mitubo.canal.'."));
                }

                if (!_miTuboCategories.ContainsKey(channel.Category))
                {
                    _errors.Add(new ContentError(where, $"categoría '{channel.Category}' no existe."));
                }

                if (channel.Videos.Count == 0 || channel.Subscribers <= 0)
                {
                    _errors.Add(new ContentError(where, "un canal tiene suscriptores y al menos un video."));
                }

                foreach (MiTuboVideoDefinition video in channel.Videos)
                {
                    if (!video.Id.StartsWith("mitubo.video.", StringComparison.Ordinal) || video.Views <= 0 || video.Minutes <= 0)
                    {
                        _errors.Add(new ContentError($"{where} [{video.Id}]", "un video empieza con 'mitubo.video.' y tiene vistas y minutos."));
                    }
                }
            }

            foreach (MiTuboPeopleVideoDefinition video in _miTuboPeopleVideos.Values)
            {
                string where = $"video de MiTubo {video.Id}";
                if (!video.Id.StartsWith("mitubo.gente.", StringComparison.Ordinal) || video.Minutes <= 0)
                {
                    _errors.Add(new ContentError(where, "un video de tu gente empieza con 'mitubo.gente.' y dura al menos un minuto."));
                }

                if (!_miTuboCategories.ContainsKey(video.Category))
                {
                    _errors.Add(new ContentError(where, $"categoría '{video.Category}' no existe."));
                }
            }

            foreach (MiTuboCommentDefinition comment in _miTuboComments.Values)
            {
                string where = $"comentario de MiTubo {comment.Id}";
                if (!comment.Id.StartsWith("mitubo.comentario.", StringComparison.Ordinal))
                {
                    _errors.Add(new ContentError(where, "el id de un comentario empieza con 'mitubo.comentario.'."));
                }

                if (comment.Category != null && !_miTuboCategories.ContainsKey(comment.Category))
                {
                    _errors.Add(new ContentError(where, $"categoría '{comment.Category}' no existe."));
                }
            }
        }

        private void ValidateInstantPhotos()
        {
            _instantPhotosByJournal.Clear();
            foreach (InstantPhotoDefinition photo in _instantPhotos.Values)
            {
                string where = $"foto {photo.Id}";
                if (!photo.Id.StartsWith("foto.", StringComparison.Ordinal))
                {
                    _errors.Add(new ContentError(where, "el id de una foto empieza con 'foto.'."));
                }

                // La foto de la noche (D8-E2d-2) nace en su propio momento: no necesita línea del diario.
                bool nightPhoto = _countries.Values.Any(c => c.Night?.Photo == photo.Id);
                if (photo.OnJournal.Count == 0 && !nightPhoto)
                {
                    _errors.Add(new ContentError(where, "falta al_anotar: una foto nace de algo que le pasó al jugador."));
                }

                if (photo.CaptionKeys.Count != InstantPhotoDefinition.Captions || photo.CaptionKeys.Distinct().Count() != photo.CaptionKeys.Count)
                {
                    _errors.Add(new ContentError(where, $"textos: cada foto tiene {InstantPhotoDefinition.Captions} textos distintos para elegir."));
                }

                foreach (string key in photo.OnJournal.Distinct())
                {
                    if (!key.StartsWith("diario.", StringComparison.Ordinal))
                    {
                        _errors.Add(new ContentError(where, $"al_anotar: '{key}' no es una línea del diario (empiezan con 'diario.')."));
                        continue;
                    }

                    if (!_instantPhotosByJournal.TryGetValue(key, out List<InstantPhotoDefinition>? list))
                    {
                        list = new List<InstantPhotoDefinition>();
                        _instantPhotosByJournal.Add(key, list);
                    }

                    list.Add(photo);
                }
            }
        }

        /// <summary>Revisa lo que el jugador puede escribir primero.</summary>
        /// <summary>
        /// Revisa con quién, dónde y cuándo pasa un momento. Regla del rediseño: un momento
        /// que nace del horario o del calendario detiene el tiempo, así que necesita una
        /// persona o un lugar con nombre.
        /// </summary>
        private void ValidateMoment(string where, EventDefinition ev)
        {
            if (ev.With == EventDefinition.WitnessRole)
            {
                if (ev.SeedType == null)
                {
                    _errors.Add(new ContentError(where, $"con '{EventDefinition.WitnessRole}' solo sirve en un evento de semilla."));
                }
            }
            else if (ev.With != null && ev.SeedType != null && !EventDefinition.IsNewPersonRole(ev.With))
            {
                // Al despertar una semilla, el evento pasa con su testigo o sin nadie: con otro "con"
                // la persona quedaría vacía y sus efectos con persona fallarían.
                _errors.Add(new ContentError(where, $"un evento de semilla pasa con '{EventDefinition.WitnessRole}' o sin \"con\"; '{ev.With}' no sirve ahí."));
            }
            else if (EventDefinition.IsNewPersonRole(ev.With))
            {
                if (ev.OnRequest != null || ev.SeedType != null || ev.OnBirthday)
                {
                    _errors.Add(new ContentError(where, $"con '{ev.With}' es alguien que conoces ahí mismo: no sirve a_pedido, en un evento de semilla ni en un cumpleaños."));
                }

                if (ev.Conditions != null && System.Text.RegularExpressions.Regex.IsMatch(ev.Conditions, @"\bpersona\b"))
                {
                    _errors.Add(new ContentError(where, $"con '{ev.With}' las condiciones no pueden usar persona: se revisan antes de conocerla."));
                }
            }
            else if (ev.With != null && ev.With != EventDefinition.DeceasedRole && Array.IndexOf(ChatDefinition.Senders, ev.With) < 0 && Array.IndexOf(ActionDefinition.ExtraRoles, ev.With) < 0)
            {
                _errors.Add(new ContentError(where, $"con '{ev.With}' no existe (usa {string.Join(", ", ChatDefinition.Senders.Concat(ActionDefinition.ExtraRoles))}, {EventDefinition.NewPersonRole} o, en un evento de semilla, {EventDefinition.WitnessRole})."));
            }

            if (ev.Place != null && !ev.Place.StartsWith("lugar.", StringComparison.Ordinal))
            {
                _errors.Add(new ContentError(where, $"lugar '{ev.Place}' debe empezar con 'lugar.'."));
            }

            if (ev.App != null && !_apps.ContainsKey(ev.App))
            {
                _errors.Add(new ContentError(where, $"la app '{ev.App}' no existe."));
            }

            if (ev.Activity != null && !_activities.ContainsKey(ev.Activity))
            {
                _errors.Add(new ContentError(where, $"la actividad '{ev.Activity}' no existe."));
            }

            if (ev.OnRequest != null && (ev.Activity != null || ev.Date != null || ev.AnnualProbability.HasValue || ev.SeedType != null))
            {
                _errors.Add(new ContentError(where, "un momento a_pedido lo empieza el jugador: no lleva actividad, fecha, probabilidad_anual ni semilla."));
            }

            if (ev.OnRequest != null && !ev.OnRequest.TextKey.StartsWith("accion.", StringComparison.Ordinal))
            {
                _errors.Add(new ContentError(where, $"el texto del botón '{ev.OnRequest.TextKey}' debe empezar con 'accion.'."));
            }

            if (ev.Activity != null && ev.Date != null)
            {
                _errors.Add(new ContentError(where, "un momento nace del horario (actividad) o de una fecha, no de las dos."));
            }

            if (ev.Activity != null && !ev.AnnualProbability.HasValue)
            {
                _errors.Add(new ContentError(where, "un momento del horario necesita probabilidad_anual (en un año, haciendo la actividad una vez por semana)."));
            }

            if (ev.IsScheduled && ev.SeedType != null)
            {
                _errors.Add(new ContentError(where, "un evento de semilla no lleva actividad ni fecha: ocurre cuando la semilla despierta."));
            }

            if (ev.IsScheduled && ev.With == null && ev.Place == null)
            {
                _errors.Add(new ContentError(where, "un momento con actividad, fecha o a_pedido necesita con quién (con) o dónde (lugar): sin persona ni lugar con nombre, no detiene el tiempo."));
            }

            if (ev.Date != null && !ev.OnBirthday && !ev.OnPlayerDate && !ev.OnStockCrash && !ev.OnStockEmployerEvent && !ev.OnStockMeeting && !ev.OnBoardInterview)
            {
                int? day = ParseDayMonth(ev.Date);
                if (day == null)
                {
                    _errors.Add(new ContentError(where, $"fecha '{ev.Date}' no se entiende: usa día-mes, por ejemplo \"24-12\", o \"{EventDefinition.BirthdayDate}\", \"{EventDefinition.AppointmentDate}\", \"{EventDefinition.HouseVisitDate}\", \"{EventDefinition.MortgageDate}\", \"{EventDefinition.PaperworkDate}\", \"{EventDefinition.SickLeaveRejectedDate}\", \"{EventDefinition.DisabilityDate}\", \"{EventDefinition.NightDate}\", \"{EventDefinition.FlechazoDate}\", \"{EventDefinition.JobMeetingDate}\", \"{EventDefinition.WillDate}\", \"{EventDefinition.PregnancyDate}\" o \"{EventDefinition.TreatmentDate}\"."));
                }

                ev.FixedDayOfYear = day;
            }

            if (ev.OnBirthday && ev.With == null)
            {
                _errors.Add(new ContentError(where, "fecha 'cumpleanos' necesita con quién (con): es el cumpleaños de esa persona."));
            }

            if (ev.RuleGroup != null && !ev.RuleGroup.StartsWith("regla.", StringComparison.Ordinal))
            {
                _errors.Add(new ContentError(where, $"regla '{ev.RuleGroup}' debe empezar con 'regla.'."));
            }

            if (ev.RuleGroup == null && ev.Options.Any(o => o.RuleChoice != null))
            {
                _errors.Add(new ContentError(where, "una opción dice regla, pero el evento no dice a qué grupo de reglas pertenece (regla)."));
            }

            if (ev.With == null && MentionsPerson(ev))
            {
                _errors.Add(new ContentError(where, "usa 'persona' pero no dice con quién pasa (con)."));
            }
        }

        /// <summary>Lee una fecha "día-mes" ("24-12") como día del año desde 0; null si no se entiende.</summary>
        private static int? ParseDayMonth(string text)
        {
            string[] parts = text.Split('-');
            return parts.Length == 2 && int.TryParse(parts[0], out int day) && int.TryParse(parts[1], out int month)
                ? GameDate.DayOfYearOf(day, month)
                : null;
        }

        /// <summary>
        /// La costumbre que vuelve de una opción (idea 42): se arma como un "plantar" más, con la persona del
        /// momento de testigo si el momento pasa con alguien, para que se revise igual que cualquier efecto.
        /// </summary>
        private void CompileHabitReturn(string where, EventDefinition ev, EventOptionDefinition option)
        {
            HabitReturnDefinition? habit = option.HabitReturn;
            if (habit == null)
            {
                return;
            }

            if (habit.Times < 2)
            {
                _errors.Add(new ContentError(where, "costumbre_vuelve: veces debe ser 2 o más (una costumbre es algo que se repite)."));
            }

            string source = ev.With == null ? $"plantar('{habit.SeedId}')" : $"plantar('{habit.SeedId}', persona)";
            var compiled = new List<Effect>();
            CompileEffects(where + ", costumbre_vuelve", new List<string> { source }, compiled);
            habit.CompiledPlant = compiled.FirstOrDefault();
        }

        private static readonly System.Text.RegularExpressions.Regex PersonWord =
            new System.Text.RegularExpressions.Regex(@"(?<![\w.'])persona\b");

        private static bool MentionsPerson(EventDefinition ev)
        {
            IEnumerable<string?> expressions = new[] { ev.Conditions }
                .Concat(ev.Effects)
                .Concat(ev.Options.SelectMany(o => new[] { o.Conditions, o.Tendency }.Concat(o.Effects)));
            return expressions.Any(e => e != null && PersonWord.IsMatch(e));
        }

        private void ValidateWishes()
        {
            foreach (WishDefinition wish in _wishes.Values)
            {
                string where = $"deseo {wish.Id}";
                CheckId(where, wish.Id, "deseo.");
                wish.CompiledConditions = CompileCondition(where, wish.Conditions);
                wish.CompiledFulfilled = CompileCondition(where, wish.Fulfilled);
                if (string.IsNullOrWhiteSpace(wish.Fulfilled))
                {
                    _errors.Add(new ContentError(where, "falta cumplido: cuándo se cumple."));
                }

                if (wish.MinAge > wish.MaxAge)
                {
                    _errors.Add(new ContentError(where, "edad_minima no puede ser mayor que edad_maxima."));
                }

                if (wish.Weight <= 0)
                {
                    _errors.Add(new ContentError(where, "el peso debe ser mayor que 0."));
                }

                if (wish.With != null && Array.IndexOf(ChatDefinition.Senders, wish.With) < 0)
                {
                    _errors.Add(new ContentError(where, $"con '{wish.With}' no existe (usa {string.Join(", ", ChatDefinition.Senders)})."));
                }

                if (wish.Activity != null && !_activities.ContainsKey(wish.Activity))
                {
                    _errors.Add(new ContentError(where, $"la actividad '{wish.Activity}' no existe."));
                }

                bool mentions = new[] { wish.Conditions, wish.Fulfilled }.Any(e => e != null && PersonWord.IsMatch(e));
                if (wish.With == null && mentions)
                {
                    _errors.Add(new ContentError(where, "usa 'persona' pero no dice con quién es (con)."));
                }
            }
        }

        private void ValidateActivities()
        {
            foreach (ActivityDefinition activity in _activities.Values)
            {
                string where = $"actividad {activity.Id}";
                CheckId(where, activity.Id, "actividad.");
                activity.CompiledConditions = CompileCondition(where, activity.Conditions);
                activity.CompiledTendency = CompileCondition(where, activity.Tendency);
                if (activity.MinAge > activity.MaxAge)
                {
                    _errors.Add(new ContentError(where, "edad_minima no puede ser mayor que edad_maxima."));
                }

                if (activity.With != null && Array.IndexOf(ChatDefinition.Senders, activity.With) < 0)
                {
                    _errors.Add(new ContentError(where, $"con '{activity.With}' no existe (usa {string.Join(", ", ChatDefinition.Senders)})."));
                }

                if (activity.AllowedBlocks.Any(b => Array.IndexOf(ActivityDefinition.Blocks, b) < 0))
                {
                    _errors.Add(new ContentError(where, $"franjas solo puede tener: {string.Join(", ", ActivityDefinition.Blocks)}."));
                }

                foreach (KeyValuePair<string, int> pair in activity.Contributes)
                {
                    if (Array.IndexOf(ActivityDefinition.Contributions, pair.Key) < 0)
                    {
                        _errors.Add(new ContentError(where, $"aporta '{pair.Key}' no existe (usa {string.Join(", ", ActivityDefinition.Contributions)})."));
                    }
                    else if (Math.Abs(pair.Value) > ActivityDefinition.MaxContribution)
                    {
                        _errors.Add(new ContentError(where, $"aporta {pair.Key}: va de -{ActivityDefinition.MaxContribution} a {ActivityDefinition.MaxContribution} por bloque."));
                    }
                }

                if (activity.Contribution("carino") != 0 && activity.With == null)
                {
                    _errors.Add(new ContentError(where, "aporta carino solo tiene sentido si dice con quién (con)."));
                }
            }
        }

        private void ValidateQuestions()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (QuestionSetDefinition set in _questionSets)
            {
                string where = $"preguntas de {set.SubjectId}, curso {set.Level}";
                if (_careers.TryGetValue(set.StageId, out CareerDefinition? career))
                {
                    // Un ramo de una carrera (D5a2b): "etapa" es la carrera y "curso" el semestre del plan.
                    CourseDefinition? course = career.Courses.Find(c => c.Id == set.SubjectId);
                    if (course == null || course.Last || set.Level < course.FromSemester || set.Level > course.LastSemester)
                    {
                        _errors.Add(new ContentError(where, $"el ramo '{set.SubjectId}' no se tiene en el semestre {set.Level} de {set.StageId}."));
                    }
                    else if (!course.WrittenTests)
                    {
                        _errors.Add(new ContentError(where, "ese ramo no tiene pruebas escritas: no se estudia con preguntas."));
                    }
                }
                else
                {
                    CountryDefinition? country = _countries.Values.FirstOrDefault(c => c.EducationStages.Any(e => e.Id == set.StageId));
                    EducationStageDefinition? stage = country?.EducationStages.Find(e => e.Id == set.StageId);
                    SubjectDefinition? subject = stage?.Subjects.Find(r => r.Id == set.SubjectId);
                    if (stage == null)
                    {
                        _errors.Add(new ContentError(where, $"la etapa '{set.StageId}' no existe en ningún país."));
                    }
                    else if (subject == null || !subject.InLevel(set.Level))
                    {
                        _errors.Add(new ContentError(where, $"el ramo '{set.SubjectId}' no se tiene en ese curso de {set.StageId}."));
                    }
                    else if (!subject.WrittenTests)
                    {
                        _errors.Add(new ContentError(where, "ese ramo no tiene pruebas escritas: no se estudia con preguntas."));
                    }
                }

                if (string.IsNullOrWhiteSpace(set.Source))
                {
                    _errors.Add(new ContentError(where, "falta la fuente (el programa oficial de donde salen las preguntas)."));
                }

                if (set.Units.Count == 0)
                {
                    _errors.Add(new ContentError(where, "no tiene unidades."));
                }

                foreach (QuestionUnitDefinition unit in set.Units)
                {
                    CheckId($"{where}, unidad {unit.Id}", unit.Id, "tema.");
                    if (!ids.Add(unit.Id))
                    {
                        _errors.Add(new ContentError(where, $"id de unidad repetido: {unit.Id}."));
                    }

                    if (unit.Questions.Count < Education.StudyRules.QuestionsPerSession)
                    {
                        _errors.Add(new ContentError($"{where}, unidad {unit.Id}", $"necesita al menos {Education.StudyRules.QuestionsPerSession} preguntas (una tarde)."));
                    }

                    foreach (QuestionDefinition question in unit.Questions)
                    {
                        string qWhere = $"pregunta {question.Id}";
                        CheckId(qWhere, question.Id, "pregunta.");
                        if (!ids.Add(question.Id))
                        {
                            _errors.Add(new ContentError(qWhere, "id de pregunta repetido."));
                        }

                        if (question.Options < 3 || question.Options > QuestionDefinition.Letters.Length)
                        {
                            _errors.Add(new ContentError(qWhere, "alternativas va de 3 a 4."));
                        }
                        else if (question.CorrectIndex < 0 || question.CorrectIndex >= question.Options)
                        {
                            _errors.Add(new ContentError(qWhere, $"correcta tiene que ser una de sus alternativas ({string.Join(", ", QuestionDefinition.Letters.Take(question.Options))})."));
                        }
                    }
                }
            }
        }

        private void ValidateActions()
        {
            foreach (ActionDefinition action in _actions.Values)
            {
                string where = $"acción {action.Id}";
                CheckId(where, action.Id, "accion.");
                action.CompiledConditions = CompileCondition(where, action.Conditions);
                if (Array.IndexOf(ActionDefinition.Groups, action.Group) < 0)
                {
                    _errors.Add(new ContentError(where, $"grupo '{action.Group}' no existe (usa {string.Join(", ", ActionDefinition.Groups)})."));
                }

                if (Array.IndexOf(ActionDefinition.Icons, action.Icon) < 0)
                {
                    _errors.Add(new ContentError(where, $"icono '{action.Icon}' no existe (usa {string.Join(", ", ActionDefinition.Icons)})."));
                }

                if (action.Leisure != null && Array.IndexOf(LeisureDefinition.Groups, action.Leisure.Group) < 0)
                {
                    _errors.Add(new ContentError(where, $"tiempo_libre: el grupo '{action.Leisure.Group}' no existe (usa {string.Join(", ", LeisureDefinition.Groups)})."));
                }

                if (action.Leisure != null && action.With != null && action.Place == null)
                {
                    _errors.Add(new ContentError(where, "tiempo_libre: una acción con alguien necesita lugar, para elegir ahí con quién."));
                }

                if (action.MinAge > action.MaxAge)
                {
                    _errors.Add(new ContentError(where, "edad_minima no puede ser mayor que edad_maxima."));
                }

                if (action.With != null && Array.IndexOf(ChatDefinition.Senders, action.With) < 0 && Array.IndexOf(ActionDefinition.ExtraRoles, action.With) < 0)
                {
                    _errors.Add(new ContentError(where, $"con '{action.With}' no existe (usa {string.Join(", ", ChatDefinition.Senders.Concat(ActionDefinition.ExtraRoles))})."));
                }

                if (action.With != null && Array.IndexOf(ActionDefinition.ExtraRoles, action.With) >= 0 && !action.CardOnly && action.Place == null)
                {
                    _errors.Add(new ContentError(where, $"con '{action.With}' va solo en la ficha de cada persona: pon \"solo_en_ficha\": true."));
                }

                action.CompiledPersonConditions = CompileCondition(where + " (condiciones_persona)", action.PersonConditions);
                action.CompiledAccepts = CompileCondition(where + " (acepta)", action.Accepts);
                CompileEffects(where, action.Scripts, action.CompiledScripts);
                if (action.With == null && (!string.IsNullOrWhiteSpace(action.PersonConditions) || !string.IsNullOrWhiteSpace(action.Accepts)))
                {
                    _errors.Add(new ContentError(where, "condiciones_persona y acepta hablan de la persona: necesitan con quién (con)."));
                }

                if (action.With == null && action.CompiledScripts.Any(e => e.Names().Contains(EventScope.PersonRoot)))
                {
                    _errors.Add(new ContentError(where, "un efecto usa persona: la acción necesita con quién (con)."));
                }

                if (action.IfDeclined.Count > 0 && string.IsNullOrWhiteSpace(action.Accepts))
                {
                    _errors.Add(new ContentError(where, "si_no_acepta necesita acepta (cuándo dice que sí)."));
                }

                foreach (KeyValuePair<string, int> pair in action.IfDeclined)
                {
                    if (Array.IndexOf(ActionDefinition.Changes, pair.Key) < 0 || pair.Key == "preparar_prueba")
                    {
                        _errors.Add(new ContentError(where, $"si_no_acepta '{pair.Key}' no existe (usa {string.Join(", ", ActionDefinition.Changes.Where(c => c != "preparar_prueba"))})."));
                    }
                    else if (pair.Value == 0 || Math.Abs(pair.Value) > ActionDefinition.MaxChange)
                    {
                        _errors.Add(new ContentError(where, $"si_no_acepta {pair.Key}: va de -{ActionDefinition.MaxChange} a {ActionDefinition.MaxChange}, sin 0."));
                    }
                }

                if (action.Afternoons < 1 || action.Afternoons > 3)
                {
                    _errors.Add(new ContentError(where, "tardes va de 1 a 3."));
                }

                if (action.PerMonth < 1)
                {
                    _errors.Add(new ContentError(where, "veces_al_mes tiene que ser 1 o más."));
                }

                if (action.Effects.Count == 0)
                {
                    _errors.Add(new ContentError(where, "una acción tiene que cambiar algo (cambia): si no, no da resultado al tiro."));
                }

                foreach (KeyValuePair<string, int> pair in action.Effects)
                {
                    if (Array.IndexOf(ActionDefinition.Changes, pair.Key) < 0)
                    {
                        _errors.Add(new ContentError(where, $"cambia '{pair.Key}' no existe (usa {string.Join(", ", ActionDefinition.Changes)})."));
                    }
                    else if (pair.Value == 0 || Math.Abs(pair.Value) > ActionDefinition.MaxChange)
                    {
                        _errors.Add(new ContentError(where, $"cambia {pair.Key}: va de -{ActionDefinition.MaxChange} a {ActionDefinition.MaxChange}, sin 0."));
                    }
                }

                if (action.Change("carino") != 0 && action.With == null)
                {
                    _errors.Add(new ContentError(where, "cambia carino solo tiene sentido si dice con quién (con)."));
                }

                if (action.Change("preparar_prueba") != 0 && !action.Conditions.Contains("jugador.prueba_anunciada"))
                {
                    _errors.Add(new ContentError(where, "cambia preparar_prueba necesita la condición jugador.prueba_anunciada."));
                }

                ValidateActionPlace(where, action);
            }
        }

        /// <summary>Lo del mapa de tu barrio en una acción (D5c2): su lugar, si se puede ir solo, su precio y a quién le gusta.</summary>
        private void ValidateActionPlace(string where, ActionDefinition action)
        {
            if (action.Place != null)
            {
                MapPlaceDefinition? place = MapPlace(action.Place);
                if (place == null)
                {
                    _errors.Add(new ContentError(where, $"lugar '{action.Place}' no existe en barrio/."));
                }
                else if (place.Open != null)
                {
                    _errors.Add(new ContentError(where, $"lugar '{action.Place}' abre {place.Open}: ahí no van acciones."));
                }

                if (action.CardOnly)
                {
                    _errors.Add(new ContentError(where, "una acción con lugar se elige en el mapa: no lleva solo_en_ficha."));
                }
            }

            if (action.Alone && action.With == null)
            {
                _errors.Add(new ContentError(where, "solo dice que también se puede ir sin nadie: necesita con quién (con)."));
            }

            foreach (KeyValuePair<string, int> price in action.Price)
            {
                if (!_countries.ContainsKey(price.Key))
                {
                    _errors.Add(new ContentError(where, $"precio en '{price.Key}': ese país no existe."));
                }
                else if (price.Value <= 0)
                {
                    _errors.Add(new ContentError(where, $"precio en '{price.Key}' tiene que ser mayor que 0."));
                }
            }

            if (action.Price.Count > 0)
            {
                foreach (string country in _countries.Keys.Where(c => !action.Price.ContainsKey(c) && (action.CountryId == null || action.CountryId == c)))
                {
                    _errors.Add(new ContentError(where, $"precio: falta lo que cuesta en '{country}'."));
                }
            }

            action.CompiledLikes = CompileCondition(where + " (le_gusta)", action.Likes);
            if (action.CompiledLikes != null && action.With == null)
            {
                _errors.Add(new ContentError(where, "le_gusta habla de la persona: necesita con quién (con)."));
            }
        }

        private void ValidateMapPlaces()
        {
            foreach (MapPlaceDefinition place in _mapPlaces)
            {
                string where = $"lugar del barrio {place.Id}";
                CheckId(where, place.Id, "lugar.");
                place.CompiledConditions = CompileCondition(where, place.Conditions);
                if (place.MinAge > place.MaxAge)
                {
                    _errors.Add(new ContentError(where, "edad_minima no puede ser mayor que edad_maxima."));
                }

                if (string.IsNullOrWhiteSpace(place.Shape))
                {
                    _errors.Add(new ContentError(where, "forma no puede estar vacía."));
                }

                if (place.Open != null && Array.IndexOf(MapPlaceDefinition.Opens, place.Open) < 0)
                {
                    _errors.Add(new ContentError(where, $"abre '{place.Open}' no existe (usa {string.Join(", ", MapPlaceDefinition.Opens)})."));
                }

                if (place.Open == MapPlaceDefinition.OpensHealth && !_healthPlaces.Any(h => h.Id == place.Id))
                {
                    _errors.Add(new ContentError(where, "abre 'salud' necesita un lugar de salud (salud/) con el mismo id."));
                }

                foreach (string actionId in place.ActionIds)
                {
                    if (!_actions.ContainsKey(actionId))
                    {
                        _errors.Add(new ContentError(where, $"acciones: '{actionId}' no existe."));
                    }
                }

                if (place.Open == null && place.ActionIds.Count == 0 && !_actions.Values.Any(a => a.Place == place.Id))
                {
                    _errors.Add(new ContentError(where, "un lugar sin abre necesita algo que hacer: una acción con \"lugar\" o \"acciones\"."));
                }

                foreach (string moment in place.MomentPlaces)
                {
                    if (string.IsNullOrWhiteSpace(moment) || !moment.StartsWith("lugar.", StringComparison.Ordinal))
                    {
                        _errors.Add(new ContentError(where, $"momentos: '{moment}' debe ser un lugar de momentos (lugar.<nombre>)."));
                    }

                    MapPlaceDefinition? other = _mapPlaces.FirstOrDefault(p => p != place && (p.Id == moment || p.MomentPlaces.Contains(moment)));
                    if (other != null)
                    {
                        _errors.Add(new ContentError(where, $"momentos: '{moment}' ya es de {other.Id}; un momento pasa en un solo lugar."));
                    }
                }
            }
        }

        /// <summary>
        /// El lugar del barrio donde pasa un momento con ese <c>"lugar"</c> (D5c3): el que lo nombra
        /// en <see cref="MapPlaceDefinition.MomentPlaces"/>, o el que tiene ese id. Null si ninguno.
        /// </summary>
        public MapPlaceDefinition? MapPlaceOfMoment(string momentPlace) =>
            _mapPlaces.FirstOrDefault(p => p.Id == momentPlace) ?? _mapPlaces.FirstOrDefault(p => p.MomentPlaces.Contains(momentPlace));

        private void ValidateChatOpeners()
        {
            foreach (ChatOpenerDefinition opener in _chatOpeners.Values)
            {
                string where = $"escribir {opener.Id}";
                CheckId(where, opener.Id, "escribir.");
                if (Array.IndexOf(ChatDefinition.Senders, opener.To) < 0)
                {
                    _errors.Add(new ContentError(where, $"para '{opener.To}' no existe (usa {string.Join(", ", ChatDefinition.Senders)})."));
                }

                opener.CompiledConditions = CompileCondition(where, opener.Conditions);
                if (opener.MinAffection > opener.MaxAffection || opener.MinResentment > opener.MaxResentment || opener.MinAge > opener.MaxAge)
                {
                    _errors.Add(new ContentError(where, "el mínimo no puede ser mayor que el máximo (carino, rencor o edad)."));
                }

                if (opener.Answers.Count == 0)
                {
                    _errors.Add(new ContentError(where, "necesita al menos una respuesta (si ninguna calza con lo que siente la otra persona, te deja en visto)."));
                }

                foreach (ChatAnswerDefinition answer in opener.Answers)
                {
                    CheckId(where, answer.Id, "escribir.");
                    if (answer.MinAffection > answer.MaxAffection || answer.MinResentment > answer.MaxResentment)
                    {
                        _errors.Add(new ContentError(where, $"respuesta {answer.Id}: el mínimo no puede ser mayor que el máximo."));
                    }
                }

                if (opener.Answers.Select(a => a.Id).Distinct().Count() != opener.Answers.Count)
                {
                    _errors.Add(new ContentError(where, "dos respuestas con el mismo id."));
                }
            }
        }

        private void CheckWeights(string where, Dictionary<string, int> weights, IReadOnlyList<string> allowed)
        {
            foreach (string key in weights.Keys.Where(k => !allowed.Contains(k)))
            {
                _errors.Add(new ContentError(where, $"'{key}' no existe. Usa: {string.Join(", ", allowed)}."));
            }

            if (weights.Values.Any(w => w < 0) || (weights.Count > 0 && weights.Values.Sum() <= 0))
            {
                _errors.Add(new ContentError(where, "los pesos no pueden ser negativos y deben sumar más que 0."));
            }
        }

        private void CheckFaceWeights(string where, List<int> weights, int count)
        {
            if (weights.Count != count || weights.Any(w => w < 0) || weights.Sum() <= 0)
            {
                _errors.Add(new ContentError(where, $"deben ser {count} pesos, ninguno negativo, que sumen más que 0."));
            }
        }

        private void CheckId(string where, string id, string prefix)
        {
            if (!id.StartsWith(prefix, StringComparison.Ordinal) || id.Any(c => char.IsUpper(c) || char.IsWhiteSpace(c)))
            {
                _errors.Add(new ContentError(where, $"el id debe empezar con '{prefix}' y estar en minúsculas sin espacios."));
            }
        }

        private IEnumerable<T> Deserialize<T>(string sourceName, string json)
        {
            List<T>? items;
            try
            {
                items = JsonConvert.DeserializeObject<List<T>>(json, new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
            }
            catch (JsonException ex)
            {
                _errors.Add(new ContentError(sourceName, "JSON no válido: " + ex.Message));
                return Array.Empty<T>();
            }

            return items ?? new List<T>();
        }
    }
}
