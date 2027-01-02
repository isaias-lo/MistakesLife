using System;
using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// Un personaje del mundo: el jugador o cualquier otra persona.
    /// </summary>
    public sealed class Character
    {
        public Character(int id, string firstName, string lastName, Sex sex, GameDate birthDate, Personality personality, Stats stats)
        {
            Id = id;
            FirstName = firstName ?? throw new ArgumentNullException(nameof(firstName));
            Gender = sex == Sex.Female ? Gender.Female : Gender.Male;
            GenderIdentity = Gender;
            LastName = lastName ?? throw new ArgumentNullException(nameof(lastName));
            Sex = sex;
            BirthDate = birthDate;
            Personality = personality ?? throw new ArgumentNullException(nameof(personality));
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
        }

        /// <summary>Número único dentro del mundo. Nunca se reutiliza.</summary>
        public int Id { get; }

        public string FirstName { get; private set; }

        /// <summary>Cambia el nombre de pila (por ejemplo, al cambiar el nombre registral).</summary>
        public void ChangeFirstName(string firstName) => FirstName = firstName ?? throw new ArgumentNullException(nameof(firstName));

        public string LastName { get; }

        /// <summary>Sexo asignado al nacer. Decide lo biológico (por ejemplo, el embarazo).</summary>
        public Sex Sex { get; }

        /// <summary>Género con que vive y figura en su registro. Al nacer, el que corresponde a su sexo.</summary>
        public Gender Gender { get; set; }

        /// <summary>
        /// Género que siente (oculto). Si no coincide con <see cref="Gender"/>, el
        /// personaje puede descubrirlo y vivir ese camino con los eventos.
        /// </summary>
        public Gender GenderIdentity { get; set; }

        /// <summary>Orientación sexual (oculta).</summary>
        public Orientation Orientation { get; set; } = Orientation.Heterosexual;

        public GameDate BirthDate { get; }

        /// <summary>Su forma de ser. Solo las pruebas la cambian (para no depender de la semilla).</summary>
        public Personality Personality { get; internal set; }

        public Stats Stats { get; }

        /// <summary>Id de la madre, si existe en el mundo.</summary>
        public int? MotherId { get; set; }

        /// <summary>Id del padre, si existe en el mundo.</summary>
        public int? FatherId { get; set; }

        /// <summary>
        /// La otra madre o el otro padre, en familias de dos madres o dos padres
        /// (por ahora, por adopción). Si no hay, null.
        /// </summary>
        public int? SecondParentId { get; set; }

        /// <summary>Si llegó a su familia por adopción.</summary>
        public bool Adopted { get; set; }

        /// <summary>Si <paramref name="id"/> es su madre o su padre (biológico o por adopción).</summary>
        public bool IsChildOf(int id) => MotherId == id || FatherId == id || SecondParentId == id;

        /// <summary>
        /// Id de su pareja actual, o null si no tiene. Siempre va en ambos sentidos:
        /// si A tiene pareja B, B tiene pareja A.
        /// </summary>
        public int? PartnerId { get; set; }

        /// <summary>
        /// En qué etapa va con su pareja (ver <see cref="Characters.CoupleStage"/>), igual en los
        /// dos. Null con pareja: viven juntos (así quedan las parejas de antes de D4d1 y las de la
        /// gente que nadie juega). Ver <see cref="Life.CoupleRules"/>.
        /// </summary>
        public CoupleStage? CoupleStage { get; set; }

        /// <summary>Desde cuándo va en esa etapa con su pareja, o null si no se sabe (parejas de antes de D4d1).</summary>
        public GameDate? CoupleSince { get; set; }

        /// <summary>
        /// La pareja que se le murió siendo su pareja (la última), o null: su viudez. Queda aunque
        /// después tenga otra pareja, para recordarla en su gente.
        /// </summary>
        public int? LatePartnerId { get; set; }

        /// <summary>
        /// Con quién está unido ante la ley (casado o con unión civil), o null. Sigue
        /// aunque se separen de hecho: la unión solo se termina con lo que diga la ley
        /// (un divorcio, un aviso de término). Ver <see cref="UnionTypeId"/>.
        /// </summary>
        public int? SpouseId { get; set; }

        /// <summary>Qué unión tiene ("union.chile.matrimonio"...), o null si no tiene.</summary>
        public string? UnionTypeId { get; set; }

        /// <summary>El día que tienen hora para casarse o firmar la unión civil (JD2a), o null si no han pedido hora.</summary>
        public GameDate? WeddingDate { get; set; }

        /// <summary>El régimen de bienes de su unión ("separacion"...), o null si no eligió (ver <see cref="Life.PropertyRegimeRules"/>).</summary>
        public string? PropertyRegime { get; set; }

        /// <summary>La plata que tenía el día que se unieron, en dinero del inicio: lo de antes no se reparte.</summary>
        public decimal MoneyAtUnion { get; set; }

        /// <summary>
        /// Con cuál de sus papás vive este hijo después de que ellos se separaron (el
        /// cuidado personal), o null si todavía no se decidió o sus papás siguen juntos.
        /// Ver <see cref="Life.CustodyRules"/>.
        /// </summary>
        public int? LivesWithId { get; set; }

        /// <summary>
        /// La apariencia que heredó al nacer, de su mamá y su papá (oculta). Sus hábitos, su
        /// salud y su edad la mueven desde ahí. Null mientras no se ha calculado (ver <see cref="Life.LooksRules"/>).
        /// </summary>
        public int? InheritedLooks { get; set; }

        /// <summary>
        /// Su cara: lo heredado de sus papás y lo que eligió (peinado, barba, lentes). Null
        /// mientras no se ha calculado (ver <see cref="Life.FaceRules.Ensure"/>).
        /// </summary>
        public Face? Face { get; set; }

        /// <summary>Si sus papás separados acordaron el cuidado compartido: vive con los dos.</summary>
        public bool SharedCustody { get; set; }

        /// <summary>
        /// Con quién se cría de niño: con sus papás, con ellos en la casa de los abuelos, con su
        /// familia sin sus papás o en una residencia (ver <see cref="Characters.Upbringing"/>).
        /// </summary>
        public Upbringing Upbringing { get; set; }

        private readonly SortedDictionary<int, Relationship> _relationships = new SortedDictionary<int, Relationship>();

        /// <summary>
        /// Lo que siente por otras personas (cariño, confianza, respeto y rencor) y
        /// qué son (amigos, colegas, rivales, ex), ordenado por id. Solo están las
        /// personas con quienes ya pasó algo: para el resto vale lo que diga
        /// <see cref="Life.RelationshipRules.Feelings"/> según el lazo familiar.
        /// </summary>
        public IReadOnlyCollection<Relationship> Relationships => _relationships.Values;

        /// <summary>Lo que siente por esa persona, o null si todavía no pasó nada entre ellos.</summary>
        public Relationship? RelationshipWith(int otherId) =>
            _relationships.TryGetValue(otherId, out Relationship? relationship) ? relationship : null;

        /// <summary>Guarda lo que siente por otra persona (reemplaza lo anterior).</summary>
        public void SetRelationship(Relationship relationship)
        {
            if (relationship == null)
            {
                throw new ArgumentNullException(nameof(relationship));
            }

            if (relationship.OtherId == Id)
            {
                throw new InvalidOperationException($"{this} no puede tener una relación consigo mismo.");
            }

            _relationships[relationship.OtherId] = relationship;
        }

        /// <summary>Dónde vive: país, ciudad y comuna (ids de los paquetes).</summary>
        public Residence? Residence { get; set; }

        /// <summary>
        /// Nivel socioeconómico del hogar donde creció, de 0 a 100.
        /// Influye en colegio, oportunidades y eventos.
        /// </summary>
        public int HouseholdLevel { get; set; } = 50;

        /// <summary>
        /// Dinero disponible (su saldo), en la moneda del país donde vive. Puede
        /// quedar negativo: eso es estar en deuda.
        /// </summary>
        public decimal Money { get; set; }

        /// <summary>Su cuenta en el banco, o null si todavía maneja efectivo.</summary>
        public Economy.BankAccount? Account { get; set; }

        /// <summary>
        /// Mueve plata de su saldo: positivo si entra, negativo si sale. Si tiene cuenta,
        /// queda anotado en la cartola con su causa (<paramref name="id"/>, una clave de idioma)
        /// y de quién o de qué (<paramref name="detail"/>, un id de contenido).
        /// Todo cambio de dinero pasa por aquí, para que la cartola cuadre con el saldo.
        /// </summary>
        public void Move(Time.GameDate date, string id, decimal amount, string detail = "")
        {
            if (amount == 0)
            {
                return;
            }

            Money += amount;
            Account?.Add(new Economy.BankMovement(date, id, amount, detail));
            Ledger?.Record(new Economy.BankMovement(date, id, amount, detail));
            if (!Economy.MoneyFlows.IsTransfer(id))
            {
                // Para tu año en cifras: lo que entra es ganar y lo que sale es gastar.
                if (amount > 0)
                {
                    YearEarned += amount;
                }
                else
                {
                    YearSpent -= amount;
                }
            }
        }

        /// <summary>Lo que ganaste en lo que va del año (ideas 25 y 27); se anota en <see cref="YearBook"/> al cerrar el año.</summary>
        public decimal YearEarned { get; set; }

        /// <summary>Lo que gastaste en lo que va del año (ideas 25 y 27).</summary>
        public decimal YearSpent { get; set; }

        /// <summary>Cómo te fue con la plata en cada año que ya cerró, del más viejo al más nuevo.</summary>
        public List<Economy.YearRecord> YearBook { get; } = new List<Economy.YearRecord>();

        private Economy.Job? _job;

        /// <summary>
        /// Su trabajo actual (tipo y sueldo), o null si no trabaja. Al dejar un trabajo de su
        /// carrera se recuerda el cargo (<see cref="LastPosition"/>): con esa experiencia
        /// vuelve a buscar.
        /// </summary>
        public Economy.Job? Job
        {
            get => _job;
            set
            {
                if (_job?.Position != null && value?.Position == null)
                {
                    LastPosition = _job.Position;
                }

                if (_job != null && value == null)
                {
                    LastJob = _job;
                }

                _job = value;
            }
        }

        /// <summary>
        /// El último cargo que tuvo en su carrera y ya no tiene (porque dejó ese trabajo), o
        /// null. Sirve para volver a trabajar sin partir de cero.
        /// </summary>
        public Economy.CareerPosition? LastPosition { get; internal set; }

        /// <summary>
        /// El último trabajo que dejó (su tipo, su sueldo y su antigüedad), o null. Sirve para
        /// lo que viene después de un despido: el finiquito o una demanda.
        /// </summary>
        public Economy.Job? LastJob { get; internal set; }

        /// <summary>
        /// Una herencia que todavía no puede usar, en dinero de los paquetes: en países
        /// donde hay que tramitarla (la posesión efectiva de Chile), queda aquí hasta que un
        /// evento la entregue con jugador.recibir_herencia().
        /// </summary>
        public decimal PendingInheritance { get; set; }

        /// <summary>
        /// Lo que heredó siendo menor de edad, en dinero de los paquetes: lo administra quien lo cría y
        /// se le entrega al cumplir 18 (herencia F2c).
        /// </summary>
        public decimal HeldInheritance { get; set; }

        /// <summary>
        /// Tu parte de una casa heredada en comunidad con otros herederos (F2c-3), en dinero de los paquetes:
        /// mientras no decides en la notaría, o si decidiste no venderla. Ver <see cref="Economy.InheritedHomeRules"/>.
        /// </summary>
        public decimal InheritedHomeShare { get; set; }

        /// <summary>Su testamento firmado (idea 18), o null si no tiene: al morir lo reparte <see cref="Economy.InheritanceSettlement"/>.</summary>
        public Economy.Will? Will { get; set; }

        /// <summary>El testamento que dejó listo para firmar (en la notaría, la escribanía o en su casa), o null.</summary>
        public Economy.Will? WillDraft { get; set; }

        /// <summary>Las herencias que le tocaron, la más antigua primero (herencia F2c, ficha "Lo que heredaste").</summary>
        public List<Economy.InheritanceRecord> Inheritances { get; } = new List<Economy.InheritanceRecord>();

        /// <summary>La foto familiar de cada año que cumplió (ver <see cref="Life.FamilyPhotoSystem"/>), de la más vieja a la más nueva.</summary>
        public List<FamilyPhoto> FamilyPhotos { get; } = new List<FamilyPhoto>();

        /// <summary>
        /// Su búsqueda de trabajo (qué busca, cómo y cómo le va), o null si no está
        /// buscando. Ver <see cref="Economy.JobSearchRules"/>.
        /// </summary>
        public Economy.JobSearch? JobSearch { get; set; }

        /// <summary>Su negocio con un socio, o null si no tiene. Ver <see cref="Work.VentureRules"/>.</summary>
        public Economy.Venture? Venture { get; set; }

        /// <summary>Su celular, o null si no tiene. Ver <see cref="Devices.PhoneRules"/>.</summary>
        public Devices.Phone? Phone { get; set; }

        /// <summary>Su cuenta de correo, o null si no tiene. Ver <see cref="Devices.MailSystem"/>.</summary>
        public Devices.MailAccount? Mail { get; set; }

        /// <summary>Sus conversaciones de Mensajito, o null si nunca tuvo la app. Ver <see cref="Devices.ChatSystem"/>.</summary>
        public Devices.ChatInbox? Chats { get; set; }

        /// <summary>Su cuenta de Flechazo (perfiles y matches), o null si nunca tuvo la app. Ver <see cref="Devices.FlechazoRules"/>.</summary>
        public Devices.FlechazoAccount? Flechazo { get; set; }

        /// <summary>Su cuenta en la corredora (lo que tiene en la bolsa), o null si nunca compró. Ver <see cref="Economy.StockMarketRules"/>.</summary>
        public Economy.Portfolio? Portfolio { get; set; }

        /// <summary>Su cuenta de Instante (fotos que subió y sus me gusta), o null si nunca tuvo la app. Ver <see cref="Devices.InstanteSystem"/>.</summary>
        public Devices.InstantAccount? Instante { get; set; }

        /// <summary>Lo que hace en MiTubo como espectador (suscripciones, me gusta, comentarios), o null si nunca la abrió. Ver <see cref="Devices.MiTuboRules"/>.</summary>
        public Devices.MiTuboAccount? MiTubo { get; set; }

        /// <summary>Su canal de MiTubo, si es alguien de la vida del jugador que sube videos. Ver <see cref="Devices.MiTuboSystem"/>.</summary>
        public Devices.MiTuboChannel? MiTuboChannel { get; set; }

        /// <summary>Su última liquidación de sueldo, o null si nunca ha recibido sueldo.</summary>
        public Economy.Payslip? LastPayslip { get; set; }

        private readonly List<Economy.AnnualIncome> _incomes = new List<Economy.AnnualIncome>();

        /// <summary>Lo ganado en un año (para la declaración de impuestos), o null si no ganó nada.</summary>
        public Economy.AnnualIncome? IncomeOf(int year) => _incomes.Find(i => i.Year == year);

        /// <summary>Lo ganado en ese año, creándolo si todavía no ganó nada.</summary>
        public Economy.AnnualIncome IncomeFor(int year)
        {
            Economy.AnnualIncome? income = IncomeOf(year);
            if (income == null)
            {
                income = new Economy.AnnualIncome(year);
                _incomes.Add(income);
            }

            return income;
        }

        /// <summary>Suma una liquidación a lo ganado en ese año.</summary>
        public void AddIncome(int year, Economy.Payslip payslip)
        {
            if (payslip.Kind == Economy.JobKind.Informal)
            {
                // Lo ganado sin contrato no queda registrado: no entra en la declaración.
                return;
            }

            Economy.AnnualIncome? income = IncomeOf(year);
            if (income == null)
            {
                income = new Economy.AnnualIncome(year);
                _incomes.Add(income);
            }

            income.Add(payslip);
        }

        /// <summary>Todos los años con ingresos que aún no se declaran (para guardar la partida).</summary>
        internal IReadOnlyList<Economy.AnnualIncome> Incomes => _incomes;

        /// <summary>Repone un año de ingresos al cargar una partida.</summary>
        internal void RestoreIncome(Economy.AnnualIncome income) => _incomes.Add(income);

        /// <summary>Olvida los ingresos de ese año y de los anteriores (ya se declararon).</summary>
        public void ForgetIncomeUntil(int year) => _incomes.RemoveAll(i => i.Year <= year);

        /// <summary>Lo que pagó en gastos el último mes, línea por línea.</summary>
        public IReadOnlyList<Economy.PayslipLine> LastExpenses { get; set; } = Array.Empty<Economy.PayslipLine>();

        /// <summary>El contrato de arriendo que firmó, o null si no arrienda (vive con su familia o en casa propia).</summary>
        public Economy.Lease? Lease { get; set; }

        /// <summary>
        /// La compra de comida que eligió el jugador (id de "economia.supermercado"), o
        /// null si todavía no la decide. Se cobra cada mes mientras vive por su cuenta.
        /// </summary>
        public string? GroceryBasketId { get; set; }

        /// <summary>
        /// Los servicios que contrató: id del servicio → opción elegida
        /// ("servicio.celular" → "servicio.celular.prepago"). Se cobran cada mes.
        /// </summary>
        public SortedDictionary<string, string> Services { get; } = new SortedDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Los cambios de su presupuesto que pidió y todavía no rigen (D15-3h2): id del gasto
        /// (el servicio, o "compra" para el súper) → la opción que empieza el mes que viene.
        /// Mientras un gasto está aquí no se puede volver a cambiar: un cambio al mes.
        /// </summary>
        public SortedDictionary<string, string> PendingBudget { get; } = new SortedDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Desde cuándo vive con cada gasto de su presupuesto como lo tiene (D15-3h2): id del
        /// gasto → semana total en que empezó a regir. Sin dato si lo eligió antes de que se anotara.
        /// </summary>
        public SortedDictionary<string, int> BudgetSince { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Su carpeta de papeles (D15-5c): contratos, finiquitos, títulos, escrituras y licencias, del más viejo al más nuevo.</summary>
        public List<Paper> Papers { get; } = new List<Paper>();

        /// <summary>Lo que la carpeta ya anotó, o null si todavía no la empieza (ver <see cref="Life.PaperSystem"/>).</summary>
        public PaperTrail? PaperTrail { get; set; }

        /// <summary>
        /// Tu firma (idea 34): null si todavía no firmas; vacía si firmaste tocando "Firmar" (va tu
        /// nombre escrito a mano); si no, los trazos que dibujaste (ver <see cref="Life.SignatureRules"/>).
        /// </summary>
        public string? Signature { get; set; }

        /// <summary>
        /// Desde cuándo tiene cada estado que le mueve las barras (D15-5, ver <see cref="Life.StatusRules"/>):
        /// id del estado → semana total del mes en que se vio por primera vez. Los que ya no tiene se olvidan.
        /// </summary>
        public SortedDictionary<string, int> StatusSince { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// Cómo estaban sus barras al empezar este mes (D15-5, idea 18): id de la barra → valor.
        /// Vacío hasta el primer mes que se anota (ver <see cref="Life.StatusSystem"/>).
        /// </summary>
        public SortedDictionary<string, int> BarsLastMonth { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// Lo que te pasó desde la última vez que avanzaste: qué movió tus barras y tu plata. Null si no eres el
        /// jugador o todavía no avanzas.
        /// </summary>
        public LifeLedger? Ledger
        {
            get => Stats.Ledger;
            set => Stats.Ledger = value;
        }

        /// <summary>Empieza a contar de nuevo desde hoy (al vivir otra semana, mes o año).</summary>
        public void StartLedger(Time.GameDate today)
        {
            var ledger = new LifeLedger(today);
            ledger.Before["felicidad"] = Stats.Happiness;
            ledger.Before["salud"] = Stats.Health;
            ledger.Before["inteligencia"] = Stats.Smarts;
            ledger.Before["apariencia"] = Stats.Looks;
            ledger.Before["energia"] = Stats.Energy;
            Ledger = ledger;
        }

        /// <summary>Lo que cambie hasta cerrar el <c>using</c> es por esta causa. Si no llevas la cuenta, no hace nada.</summary>
        public System.IDisposable? Because(string kind, string subject = "", string choice = "", int? personId = null) =>
            Ledger?.Because(new StatCause(kind, subject, choice, personId));

        /// <summary>
        /// Cómo estaba contigo cada persona de tu vida al empezar este mes (idea 28): id de la persona →
        /// su cariño menos su rencor hacia ti. Vacío hasta el primer mes que se anota.
        /// </summary>
        public SortedDictionary<int, int> FeelingsLastMonth { get; } = new SortedDictionary<int, int>();

        /// <summary>
        /// El plan de salud privado que contrató (una isapre en Chile, id de
        /// "economia.salud.planes"), o null si está en la previsión pública (Fonasa),
        /// que es la de todos mientras no contrate otra cosa.
        /// </summary>
        public string? HealthPlanId { get; set; }

        /// <summary>La última vez que se atendió de su salud pagando (consulta, urgencia), o null.</summary>
        public Time.GameDate? LastHealthCareDate { get; set; }

        /// <summary>
        /// Su ficha médica (D8-1): los diagnósticos que le dieron, en el orden en que llegaron. Solo
        /// crece (ver <see cref="Health.MedicalRecordRules"/>).
        /// </summary>
        public System.Collections.Generic.List<Health.MedicalEntry> MedicalRecord { get; } = new System.Collections.Generic.List<Health.MedicalEntry>();

        /// <summary>La hora médica que pidió y todavía no se atiende (D8-1b), o null.</summary>
        public Health.MedicalVisit? Appointment { get; set; }

        /// <summary>La casa que está viendo para comprar (D7b-1b), o null.</summary>
        public Economy.HomePurchase? HomePurchase { get; set; }

        /// <summary>La casa que es suya, desde que le entregan las llaves (D7b-2a-3), o null.</summary>
        public Economy.OwnedHome? Home { get; set; }

        /// <summary>Las consultas a las que fue (D8-1b), de la más antigua a la más nueva.</summary>
        public System.Collections.Generic.List<Health.MedicalVisit> MedicalVisits { get; } = new System.Collections.Generic.List<Health.MedicalVisit>();

        /// <summary>Sus licencias médicas (D8-2a), de la más antigua a la más nueva. La última puede estar en curso.</summary>
        public System.Collections.Generic.List<Health.SickLeave> SickLeaves { get; } = new System.Collections.Generic.List<Health.SickLeave>();

        /// <summary>Sus terapias con psicóloga (D8-4a), de la más antigua a la más nueva. Ver <see cref="Health.TherapyRules"/>.</summary>
        public System.Collections.Generic.List<Health.Therapy> Therapies { get; } = new System.Collections.Generic.List<Health.Therapy>();

        /// <summary>Su invalidez (D8-3a): la secuela, el trámite de la pensión y lo que recibe; null si no tiene.</summary>
        public Health.Disability? Disability { get; set; }

        /// <summary>
        /// Lo que espera de su última noche afuera (D8-E2): <c>vuelta</c> (elegir cómo vuelve) o lo
        /// que le pasó de vuelta (<c>hurto</c>, <c>asalto</c>, <c>caida</c>, <c>choque</c>); vacío si nada.
        /// </summary>
        public string NightStep { get; set; } = string.Empty;

        /// <summary>Cómo suele volver de noche (<c>vuelta.x</c>), o vacío si nunca eligió (D8-E2).</summary>
        public string NightRide { get; set; } = string.Empty;

        /// <summary>Noches que salió en cada mes (clave: año × 12 + mes − 1), para "Tus noches" (D8-E2).</summary>
        public System.Collections.Generic.Dictionary<int, int> NightsByMonth { get; } = new System.Collections.Generic.Dictionary<int, int>();

        /// <summary>Las denuncias que puso o dejó pasar (D8-E2), de la más antigua a la más nueva.</summary>
        public System.Collections.Generic.List<Night.PoliceReport> PoliceReports { get; } = new System.Collections.Generic.List<Night.PoliceReport>();

        /// <summary>
        /// Lo que dijo de esta persona quien le arrendó su casa en el juego (D7b-3b-2, idea 8: "Good", "Late" o
        /// "Bad"), o vacío si nadie dejó referencia. Ver <see cref="Economy.TenantReviewRules"/>.
        /// </summary>
        public string LandlordReview { get; set; } = string.Empty;

        /// <summary>La última casa que vendió, con su liquidación (D7b-3c), o null si nunca vendió una.</summary>
        public Economy.HomeSaleRecord? SoldHome { get; set; }

        /// <summary>La última casa que te remataron por no pagar el dividendo (D7b-3d), con su liquidación, o null.</summary>
        public Economy.HomeForeclosureRecord? ForeclosedHome { get; set; }

        /// <summary>La plata que te prestó tu gente para ponerte al día con el dividendo (D7b-3d-3), o null si no debes.</summary>
        public Economy.HomeLoan? HomeLoan { get; set; }

        /// <summary>Lo que hicieron con su último celular robado (D8-E2b), o null si nunca entraron a sus apps.</summary>
        public Night.FraudCase? Fraud { get; set; }

        /// <summary>Meses seguidos que terminó con el dinero en negativo (estrés financiero).</summary>
        public int MonthsInRed { get; set; }

        /// <summary>
        /// Meses seguidos que empezó con la felicidad bajo <see cref="Life.StatusSystem.SadHappiness"/> (D8-4,
        /// pedido de Isaias del 22-12-2026): la tristeza que nace de lo que elige y que, si dura, trae la depresión.
        /// </summary>
        public int SadMonths { get; set; }

        /// <summary>
        /// Meses seguidos que empezó con la salud bajo <see cref="Life.StatusSystem.WeakHealth"/> (B3, 27-12-2026): una
        /// mala semana no enferma; andar meses con la salud baja, sí.
        /// </summary>
        public int WeakMonths { get; set; }

        /// <summary>Su último chequeo de salud (examen preventivo), o null si nunca (B3, idea 27).</summary>
        public Time.GameDate? LastCheckup { get; set; }

        /// <summary>La enfermedad que dejó pasar sin ver a un médico (B3), o null. Ver <see cref="Health.UntreatedRules"/>.</summary>
        public Health.UntreatedIllness? Untreated { get; set; }

        /// <summary>El embarazo de la pareja en curso (D8-5a), aunque se embarace la pareja, o null. Ver <see cref="Health.FertilityRules"/>.</summary>
        public Pregnancy? Pregnancy { get; set; }

        /// <summary>Desde cuándo busca un hijo con su pareja sin embarazo (D8-5a), o null si no busca.</summary>
        public GameDate? TryingSince { get; set; }

        /// <summary>Cuándo perdió su último embarazo (D8-5a, idea 87), o null si nunca.</summary>
        public GameDate? LastPregnancyLoss { get; set; }

        /// <summary>
        /// La última vez que estuvo sin condón con alguien nuevo (D8-5a, "¿Te cuidas?"), o null.
        /// Las causas de los contagios la leen para que la médica diga por qué.
        /// </summary>
        public GameDate? LastUnprotected { get; set; }

        /// <summary>El tratamiento de fertilidad en curso (D8-5b), o null.</summary>
        public FertilityTreatment? FertilityTreatment { get; set; }

        /// <summary>
        /// Cuentas del mes que no alcanzó a pagar y que no cubrió una línea de crédito (D6-2d), en
        /// dinero de hoy: se pagan al empezar el mes siguiente, con su recargo.
        /// </summary>
        public decimal UnpaidBills { get; set; }

        /// <summary>Declaración anual calculada que el jugador todavía no acepta, o null.</summary>
        public Economy.TaxReturn? PendingTaxReturn { get; set; }

        /// <summary>
        /// Lo ahorrado en su cuenta de pensión (por ejemplo en la AFP), en dinero
        /// de los paquetes: así la inflación no lo achica.
        /// </summary>
        public decimal PensionFund { get; set; }

        /// <summary>
        /// Meses en que cotizó para su pensión (con contrato). Los meses sin
        /// trabajo o con trabajo informal son "lagunas" y no suman.
        /// </summary>
        public int ContributedMonths { get; set; }

        /// <summary>
        /// Lo ahorrado en su cuenta del seguro de desempleo (la Cuenta Individual de
        /// Cesantía en Chile), en dinero de los paquetes. Ver <see cref="Economy.UnemploymentInsuranceSystem"/>.
        /// </summary>
        public decimal UnemploymentFund { get; set; }

        /// <summary>Cotizaciones al seguro de desempleo desde su último cobro (para tener derecho a cobrar).</summary>
        public int UnemploymentContributions { get; set; }

        /// <summary>Su sueldo bruto promedio de los últimos meses con contrato, en dinero de los paquetes: con él se calculan los pagos del seguro.</summary>
        public decimal UnemploymentSalaryBase { get; set; }

        /// <summary>El cobro del seguro de desempleo por el último trabajo que perdió, o null si trabaja o nunca perdió uno con contrato.</summary>
        public Economy.UnemploymentClaim? UnemploymentClaim { get; set; }

        /// <summary>Sus duelos por gente de su vida que murió (solo del jugador). Ver <see cref="Life.GriefRules"/>.</summary>
        public List<Grief> Griefs { get; } = new List<Grief>();

        /// <summary>
        /// En los países con jubilación de reparto: el sueldo bruto promedio de sus
        /// últimos años con aportes, en dinero de los paquetes. Con él se calcula
        /// la pensión. Se actualiza cada mes con aporte (promedio móvil).
        /// </summary>
        public decimal PensionSalaryBase { get; set; }

        /// <summary>Su pensión mensual, en dinero de los paquetes, o null si no se ha jubilado.</summary>
        public decimal? Pension { get; set; }

        /// <summary>Si pidió la pensión del Estado para personas mayores (en Chile, la PGU).</summary>
        public bool ReceivesUniversalPension { get; set; }

        /// <summary>Lo que recibió de pensiones el último mes, a precios de ese mes.</summary>
        public decimal LastPensionPayment { get; set; }

        private readonly List<Economy.Debt> _debts = new List<Economy.Debt>();

        /// <summary>Sus deudas (una por tipo).</summary>
        public IReadOnlyList<Economy.Debt> Debts => _debts;

        public void AddDebt(Economy.Debt debt) => _debts.Add(debt);

        public void RemoveDebt(Economy.Debt debt) => _debts.Remove(debt);

        /// <summary>Lo que pagó en cuotas de deudas el último mes.</summary>
        public decimal LastDebtPayment { get; set; }

        /// <summary>Si está en el registro de morosos de su país (en Chile, DICOM).</summary>
        public bool Delinquent { get; set; }

        /// <summary>Etapa educativa actual (id del paquete del país), o null si no estudia.</summary>
        public string? EducationStageId { get; set; }

        private readonly SortedSet<string> _flags = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Marcas simples sobre el personaje, como "postulando" o "fumador".
        /// Las ponen y quitan los efectos de los eventos.
        /// </summary>
        public IReadOnlyCollection<string> Flags => _flags;

        public bool HasFlag(string flag) => _flags.Contains(flag);

        public void SetFlag(string flag) => _flags.Add(flag);

        public void ClearFlag(string flag) => _flags.Remove(flag);

        /// <summary>La carrera que estudia ahora, o null si no estudia.</summary>
        public CareerStudies? Studies { get; set; }

        /// <summary>
        /// En qué anda, si nadie lo juega: trabaja, busca pega, estudia o está jubilado (ver
        /// <see cref="Life.PeopleWorkSystem"/>). Null si todavía no se ha mirado (o si es el
        /// jugador, cuya vida la deciden sus decisiones).
        /// </summary>
        public WorkStatus? WorkStatus { get; set; }

        /// <summary>Su curso del colegio (compañeros con nombre y profe jefe), mientras va al colegio.</summary>
        public Education.SchoolClass? SchoolClass { get; set; }

        /// <summary>Su equipo del trabajo (jefe y colegas con nombre), mientras trabaja con equipo.</summary>
        public Work.WorkTeam? Team { get; set; }

        /// <summary>
        /// La gente interesante de su horario que el juego le mostró (D4b2), en el orden en que
        /// apareció; quedan también los que ya conoció o le cerraron la puerta. Ver
        /// <see cref="Life.InterestingPeopleRules"/>.
        /// </summary>
        public List<InterestingPerson> InterestingPeople { get; } = new List<InterestingPerson>();

        /// <summary>Sus notas del colegio: las del año, los promedios de cada año y cuántos años repitió.</summary>
        public Education.SchoolRecord? SchoolRecord { get; set; }

        /// <summary>El horario del jugador (qué hace cada tarde y noche); null antes de los 6 años o para quien no es jugador.</summary>
        public Life.Routine? Routine { get; set; }

        /// <summary>Las tardes libres que el jugador usó este mes en acciones con el tiempo parado (null si no ha usado ninguna).</summary>
        public Life.FreeTime? FreeTime { get; set; }

        /// <summary>Las reglas propias del jugador ("si hay prueba, estudio"): lo ya decidido no se vuelve a preguntar.</summary>
        public System.Collections.Generic.List<Life.OwnRule> OwnRules { get; } = new System.Collections.Generic.List<Life.OwnRule>();

        /// <summary>Lo que quiere en esta etapa y lo que quiso antes (cumplido, perdido o que pasó).</summary>
        public System.Collections.Generic.List<Life.Wish> Wishes { get; } = new System.Collections.Generic.List<Life.Wish>();

        private readonly List<string> _degrees = new List<string>();

        /// <summary>Niveles de carrera en que se tituló (ids de nivel), en orden.</summary>
        public IReadOnlyList<string> Degrees => _degrees;

        /// <summary>Termina los estudios actuales con su título.</summary>
        public void Graduate()
        {
            if (Studies == null)
            {
                throw new InvalidOperationException($"{this} no está estudiando.");
            }

            _degrees.Add(Studies.LevelId);
            Studies = null;
        }

        /// <summary>Repone un título al cargar una partida.</summary>
        internal void RestoreDegree(string levelId) => _degrees.Add(levelId);

        /// <summary>
        /// Le da un título que obtuvo antes de que el juego lo conociera (alguien que nadie
        /// juega y que trabaja en una carrera que pide título).
        /// </summary>
        internal void AddDegree(string levelId) => _degrees.Add(levelId);

        public bool IsAlive { get; private set; } = true;

        public GameDate? DeathDate { get; private set; }

        /// <summary>
        /// Por qué murió (id de causa, por ejemplo "causa.natural"), o null si sigue vivo.
        /// </summary>
        public string? DeathCauseId { get; private set; }

        /// <summary>Edad en semanas en la fecha indicada.</summary>
        public int AgeInWeeks(GameDate date) => Math.Max(0, date.WeeksSince(BirthDate));

        /// <summary>Edad en años cumplidos en la fecha indicada.</summary>
        public int AgeInYears(GameDate date) => AgeInWeeks(date) / GameDate.WeeksPerYear;

        public void Die(GameDate date) => Die(date, CauseNatural);

        /// <summary>Muere en esa fecha por esa causa. Si ya estaba muerto, no cambia nada.</summary>
        public void Die(GameDate date, string causeId)
        {
            if (!IsAlive)
            {
                return;
            }

            IsAlive = false;
            DeathDate = date;
            DeathCauseId = causeId ?? throw new ArgumentNullException(nameof(causeId));
        }

        /// <summary>Repone la muerte tal como se guardó (al cargar una partida).</summary>
        internal void RestoreDeath(GameDate date, string causeId)
        {
            IsAlive = false;
            DeathDate = date;
            DeathCauseId = causeId ?? throw new ArgumentNullException(nameof(causeId));
        }

        /// <summary>Causa de muerte por edad y salud (la que usa la tabla de mortalidad).</summary>
        public const string CauseNatural = "causa.natural";

        public override string ToString() => $"{FirstName} {LastName} (#{Id})";
    }
}
