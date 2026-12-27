using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Embarazo y fertilidad (D8-5a). Un hijo nunca aparece de la nada (regla de Isaias del 21-12-2026): llega
    /// porque la pareja lo busca (<see cref="StartTrying"/>, después de hablarlo) o, en una pareja estable, porque
    /// el método falló. La edad de quien se embaraza pesa como en la vida real, una de cada seis parejas tiene
    /// dificultad, a veces el embarazo se pierde, y con uno que no buscaban la pareja decide qué hacer según la
    /// ley del país. Cada paso (la noticia, la pérdida, el parto) es un momento con <c>"fecha": "embarazo"</c>.
    /// </summary>
    public static class FertilityRules
    {
        /// <summary>La marca de quien busca un hijo con su pareja.</summary>
        public const string TryingFlag = "buscando_hijo";

        /// <summary>La marca de una pareja con dificultad para embarazarse (se decide al empezar a buscar).</summary>
        public const string HardFlag = "fertilidad.dificil";

        /// <summary>La marca de que ya se decidió si la pareja tiene dificultad.</summary>
        public const string DecidedFlag = "fertilidad.decidida";

        /// <summary>La marca de quien dejó de cuidarse con su pareja estable (el método ya no protege).</summary>
        public const string NotCarefulFlag = "no_se_cuidan";

        /// <summary>La marca de quien no quiere tener hijos.</summary>
        public const string NoChildrenFlag = "no_quiere_hijos";

        /// <summary>La marca de quien ya recibió el aviso de un año buscando (vuelve a 0 al embarazarse).</summary>
        public const string WarnedFlag = "fertilidad.aviso_un_ano";

        public const string NewsStep = "noticia";
        public const string LossStep = "perdida";
        public const string BirthStep = "parto";

        /// <summary>Qué tanto la pareja quiere hijos al hablarlo: ahora, más adelante o nunca.</summary>
        public const string WantNow = "ahora";
        public const string WantLater = "despues";
        public const string WantNever = "nunca";

        /// <summary>Lo que se decide con un embarazo que no buscaban.</summary>
        public const string KeepDecision = "tener";
        public const string AdoptionDecision = "adopcion";
        public const string EndDecision = "interrumpir";
        public const string PartnerDecides = "ella";

        /// <summary>Formas de responder "¿Te cuidas?": con condón, bajar a comprarlo o sin cuidarse.</summary>
        public const string CondomCare = "condon";
        public const string ShopCare = "almacen";
        public const string NoCare = "natural";

        /// <summary>Qué apellido va primero al inscribir a los hijos (Ley 21.334 en Chile; CCyC art. 64 en Argentina).</summary>
        public const string MotherFirst = "mama";
        public const string FatherFirst = "papa";

        /// <summary>Hasta qué edad (en semanas) se le puede cambiar el nombre a una guagua recién inscrita.</summary>
        public const int NamingWeeks = 4;

        /// <summary>Las líneas del diario que anota el núcleo del embarazo (los mensajes de tu gente las escuchan).</summary>
        public static readonly string[] JournalKeys =
        {
            "diario.hijos.pareja." + WantNow, "diario.hijos.pareja." + WantLater, "diario.hijos.pareja." + WantNever,
            "diario.embarazo." + KeepDecision, "diario.embarazo." + AdoptionDecision, "diario.embarazo.interrumpido",
            "diario.embarazo.positivo", "diario.embarazo.no_buscado", "diario.embarazo.perdida",
            "diario.embarazo.dio_en_adopcion", "diario.nace_hija", "diario.nace_hijo",
        };

        /// <summary>Las reglas del embarazo (packs/base/salud/), o null si los paquetes no las traen.</summary>
        public static FertilityDefinition? Rules(ContentDatabase content) => content.Fertility;

        /// <summary>La pareja viva del jugador, o null.</summary>
        public static Character? Partner(World world, Character player) =>
            player.PartnerId.HasValue && world.TryGetCharacter(player.PartnerId.Value, out Character? partner) && partner.IsAlive ? partner : null;

        /// <summary>
        /// Quién se embarazaría en la pareja: la mujer, si la pareja es de un hombre y una mujer; null si no hay
        /// pareja o es del mismo sexo (sin un tratamiento con donante no hay embarazo: ver <see cref="TreatmentCarrier"/>).
        /// </summary>
        public static Character? Carrier(World world, Character player)
        {
            Character? partner = Partner(world, player);
            if (partner == null || partner.Sex == player.Sex)
            {
                return null;
            }

            return player.Sex == Sex.Female ? player : partner;
        }

        /// <summary>Con dos mamás (D8-5b-2): lleva el embarazo quien lo pidió en esa pareja ('yo' o 'pareja').</summary>
        public const string CarrierSelf = "yo";
        public const string CarrierPartner = "pareja";

        /// <summary>La marca de quién lleva el embarazo con esa pareja de dos mujeres.</summary>
        public static string CarrierFlag(string who, int partnerId) =>
            "fertilidad.gestante." + who + "." + partnerId.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Si el jugador y su pareja son dos mujeres.</summary>
        public static bool TwoMothers(World world, Character player) =>
            player.Sex == Sex.Female && Partner(world, player)?.Sex == Sex.Female;

        /// <summary>Si el jugador y su pareja son dos hombres.</summary>
        public static bool TwoFathers(World world, Character player) =>
            player.Sex == Sex.Male && Partner(world, player)?.Sex == Sex.Male;

        /// <summary>
        /// Con dos mamás: eligen quién lleva el embarazo (con semen de donante, en un tratamiento). La elección vale
        /// para esa pareja.
        /// </summary>
        public static void ChooseCarrier(World world, Character player, string who)
        {
            if (who != CarrierSelf && who != CarrierPartner)
            {
                throw new ArgumentException($"¿Quién lo lleva?: '{who}' no se entiende (usa '{CarrierSelf}' o '{CarrierPartner}').", nameof(who));
            }

            Character partner = Partner(world, player) ?? throw new InvalidOperationException("Elegir quién lleva el embarazo necesita una pareja.");
            if (!TwoMothers(world, player))
            {
                throw new InvalidOperationException("Elegir quién lleva el embarazo es para dos mujeres.");
            }

            player.ClearFlag(CarrierFlag(CarrierSelf, partner.Id));
            player.ClearFlag(CarrierFlag(CarrierPartner, partner.Id));
            player.SetFlag(CarrierFlag(who, partner.Id));
        }

        /// <summary>Con dos mamás: quién eligieron que lleve el embarazo, o null si todavía no lo eligen.</summary>
        public static Character? ChosenCarrier(World world, Character player)
        {
            Character? partner = Partner(world, player);
            if (partner == null || !TwoMothers(world, player))
            {
                return null;
            }

            if (player.HasFlag(CarrierFlag(CarrierSelf, partner.Id)))
            {
                return player;
            }

            return player.HasFlag(CarrierFlag(CarrierPartner, partner.Id)) ? partner : null;
        }

        /// <summary>
        /// Quién se embaraza con un tratamiento: la mujer de una pareja de hombre y mujer, o, con dos mamás, la que
        /// eligieron (con semen de donante). Null si no hay nadie que se pueda embarazar.
        /// </summary>
        public static Character? TreatmentCarrier(World world, Character player) => Carrier(world, player) ?? ChosenCarrier(world, player);

        /// <summary>Si la pareja ya está estable: viven juntos, o pololean hace un año o más.</summary>
        public static bool StableCouple(World world, Character player) =>
            CoupleRules.LivesWithPartner(world, player)
            || (CoupleRules.Stage(player) == CoupleStage.Steady && CoupleRules.WeeksInStage(world, player) >= GameDate.WeeksPerYear);

        /// <summary>Las semanas que lleva el embarazo, o null si no hay.</summary>
        public static int? WeeksPregnant(World world, Character player) =>
            player.Pregnancy == null ? (int?)null : world.Date.WeeksSince(player.Pregnancy.Conceived);

        /// <summary>Los meses que dura un embarazo, como se cuentan en la vida real.</summary>
        public const int PregnancyMonths = 9;

        /// <summary>En qué mes va el embarazo que ya se sabe, de 1 a 9; 0 si no hay o todavía no llega la noticia.</summary>
        public static int PregnancyMonth(World world, ContentDatabase content, Character player)
        {
            FertilityDefinition? rules = Rules(content);
            if (player.Pregnancy == null || !player.Pregnancy.Told || rules == null || rules.BirthWeeks <= 0)
            {
                return 0;
            }

            int weeks = Math.Max(0, world.Date.WeeksSince(player.Pregnancy.Conceived));
            return Math.Min(PregnancyMonths, 1 + (weeks * PregnancyMonths / rules.BirthWeeks));
        }

        /// <summary>El paso del embarazo que toca esta semana (<see cref="NewsStep"/>, <see cref="LossStep"/> o <see cref="BirthStep"/>), o null.</summary>
        public static string? Step(World world, ContentDatabase content, Character player)
        {
            Pregnancy? pregnancy = player.Pregnancy;
            FertilityDefinition? rules = Rules(content);
            if (pregnancy == null || rules == null)
            {
                return null;
            }

            int weeks = world.Date.WeeksSince(pregnancy.Conceived);
            if (!pregnancy.Told)
            {
                return weeks >= rules.NewsWeeks ? NewsStep : null;
            }

            if (pregnancy.Loss.HasValue)
            {
                return pregnancy.Loss.Value.TotalWeeks <= world.Date.TotalWeeks ? LossStep : null;
            }

            return weeks >= rules.BirthWeeks ? BirthStep : null;
        }

        /// <summary>Si esta semana toca un momento del embarazo.</summary>
        public static bool IsDue(World world, ContentDatabase content, Character player) => Step(world, content, player) != null;

        /// <summary>Probabilidad de embarazo en un mes buscando, según la edad de quien se embaraza y si la pareja tiene dificultad.</summary>
        public static double MonthlyChance(World world, FertilityDefinition rules, Character player, Character carrier)
        {
            int age = carrier.AgeInYears(world.Date);
            if (age < rules.MinimumAge)
            {
                return 0;
            }

            double chance = FertilityDefinition.ForAge(rules.MonthlyChance, age);
            return player.HasFlag(HardFlag) ? chance * rules.InfertileFactor : chance;
        }

        /// <summary>Probabilidad en un mes de que el método falle en una pareja estable que se cuida.</summary>
        public static double MethodFailurePerMonth(FertilityDefinition rules) => 1 - Math.Pow(1 - rules.MethodFailurePerYear, 1.0 / 12);

        /// <summary>
        /// Una vez al mes: si la pareja busca, o es estable (y el método puede fallar o no se cuidan), quizás
        /// queda embarazada. Devuelve true si empezó un embarazo.
        /// </summary>
        public static bool Month(World world, ContentDatabase content, Character player)
        {
            FertilityDefinition? rules = Rules(content);
            if (player.HasFlag(TryingFlag) && !player.TryingSince.HasValue)
            {
                // Guardados de antes de D8-5a: buscaban sin fecha; empiezan a contar desde hoy.
                player.TryingSince = world.Date;
            }

            Character? carrier = Carrier(world, player);
            if (rules == null || carrier == null || player.Pregnancy != null)
            {
                return false;
            }

            double chance;
            if (player.HasFlag(TryingFlag) || (player.HasFlag(NotCarefulFlag) && StableCouple(world, player)))
            {
                chance = MonthlyChance(world, rules, player, carrier);
            }
            else if (StableCouple(world, player) && carrier.AgeInYears(world.Date) >= rules.MinimumAge
                && FertilityDefinition.ForAge(rules.MonthlyChance, carrier.AgeInYears(world.Date)) > 0)
            {
                chance = MethodFailurePerMonth(rules);
            }
            else
            {
                return false;
            }

            GameRandom random = world.Random.Fork("fertilidad." + player.Id + "." + world.Date.TotalWeeks);
            if (chance <= 0 || !random.Chance(chance))
            {
                return false;
            }

            Conceive(world, content, player, carrier, random);
            return true;
        }

        /// <summary>Empieza un embarazo: decide con el azar de la partida si se perderá, según la edad.</summary>
        public static void Conceive(World world, ContentDatabase content, Character player, Character carrier, GameRandom random)
        {
            FertilityDefinition rules = Rules(content) ?? throw new InvalidOperationException("Los paquetes no traen las reglas del embarazo (salud/fertilidad).");
            Character? partner = Partner(world, player);
            bool lost = random.Chance(FertilityDefinition.ForAge(rules.LossChance, carrier.AgeInYears(world.Date)));
            int? other = carrier.Id == player.Id ? partner?.Id : player.Id;
            player.Pregnancy = new Pregnancy(carrier.Id, other, world.Date, player.HasFlag(TryingFlag), lost ? world.Date.AddWeeks(rules.LossWeeks) : (GameDate?)null);
            player.ClearFlag(WarnedFlag);
        }

        /// <summary>La marca que dice que con esa pareja ya respondieron "¿Te cuidas?".</summary>
        public static string AskedFlag(int partnerId) => "cuidado.preguntado." + partnerId.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Si con su pareja de hoy ya respondieron "¿Te cuidas?".</summary>
        public static bool AskedToCare(World world, Character player)
        {
            Character? partner = Partner(world, player);
            return partner != null && player.HasFlag(AskedFlag(partner.Id));
        }

        /// <summary>
        /// La primera noche con su pareja: con condón (o bajando a comprarlo) se cuidan; sin cuidarse cuenta para
        /// los contagios (las causas leen LastUnprotected) y esa noche puede haber embarazo según la edad. Es una
        /// sola noche: después, como la mayoría de las parejas, se cuidan con algún método (falla_metodo_anual).
        /// </summary>
        public static void Care(World world, ContentDatabase content, Character player, string how)
        {
            Character partner = Partner(world, player) ?? throw new InvalidOperationException("¿Te cuidas? necesita una pareja.");
            if (how != CondomCare && how != ShopCare && how != NoCare)
            {
                throw new ArgumentException($"Forma de cuidarse desconocida: '{how}' (usa '{CondomCare}', '{ShopCare}' o '{NoCare}').", nameof(how));
            }

            player.SetFlag(AskedFlag(partner.Id));
            if (how != NoCare)
            {
                return;
            }

            player.LastUnprotected = world.Date;
            Character? carrier = Carrier(world, player);
            FertilityDefinition? rules = Rules(content);
            if (rules == null || carrier == null || player.Pregnancy != null || carrier.AgeInYears(world.Date) < rules.MinimumAge)
            {
                return;
            }

            GameRandom random = world.Random.Fork("fertilidad.noche." + player.Id + "." + world.Date.TotalWeeks);
            if (random.Chance(MonthlyChance(world, rules, player, carrier) * rules.OneNightShare))
            {
                Conceive(world, content, player, carrier, random);
            }
        }

        /// <summary>Las semanas desde la última vez sin condón con alguien nuevo, o null si nunca.</summary>
        public static int? WeeksSinceUnprotected(World world, Character player) =>
            player.LastUnprotected.HasValue ? world.Date.WeeksSince(player.LastUnprotected.Value) : (int?)null;

        /// <summary>La marca del orden de apellidos elegido con ese papá o esa mamá (vale para todos sus hijos).</summary>
        public static string SurnameFlag(string order, int otherParentId) =>
            "apellido." + order + "_primero." + otherParentId.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>El otro papá o mamá de la guagua del embarazo en curso, o null.</summary>
        public static Character? OtherParent(World world, Character player)
        {
            Pregnancy? pregnancy = player.Pregnancy;
            if (pregnancy == null)
            {
                return null;
            }

            int? id = pregnancy.CarrierId == player.Id ? pregnancy.OtherParentId : pregnancy.CarrierId;
            return id.HasValue ? Find(world, id.Value) : null;
        }

        /// <summary>
        /// El orden de apellidos que ya eligieron con el otro papá o mamá del embarazo ('mama' o 'papa'), o null si
        /// todavía no lo eligen (o no hay otro papá o mamá conocido: entonces no hay nada que elegir).
        /// </summary>
        public static string? SurnameOrder(World world, Character player)
        {
            Character? other = OtherParent(world, player);
            if (other == null)
            {
                return null;
            }

            if (player.HasFlag(SurnameFlag(MotherFirst, other.Id)))
            {
                return MotherFirst;
            }

            return player.HasFlag(SurnameFlag(FatherFirst, other.Id)) ? FatherFirst : null;
        }

        /// <summary>
        /// Cambia el nombre de la guagua recién nacida (como BitLife: escribes el nombre o tiras el dado). Solo su
        /// papá o su mamá, y solo en sus primeras semanas.
        /// </summary>
        public static void NameChild(World world, Character player, Character child, string firstName)
        {
            if (!child.IsChildOf(player.Id))
            {
                throw new InvalidOperationException("Solo el papá o la mamá le ponen nombre a su guagua.");
            }

            if (child.AgeInWeeks(world.Date) > NamingWeeks)
            {
                throw new InvalidOperationException("El nombre se elige al inscribirla, en sus primeras semanas.");
            }

            string trimmed = (firstName ?? string.Empty).Trim();
            if (!IsValidName(trimmed))
            {
                throw new ArgumentException("El nombre debe tener entre 1 y 30 letras (también espacios, guion o apóstrofo).", nameof(firstName));
            }

            child.ChangeFirstName(trimmed);
        }

        /// <summary>Si es un nombre que se puede inscribir: de 1 a 30 letras, con espacios, guion o apóstrofo entre medio.</summary>
        public static bool IsValidName(string name) =>
            name.Length > 0 && name.Length <= 30 && char.IsLetter(name[0]) && name.All(c => char.IsLetter(c) || c == ' ' || c == '-' || c == '\'');

        /// <summary>Empiezan a buscar un hijo: la primera vez se decide, con el azar de la partida, si la pareja tiene dificultad.</summary>
        public static void StartTrying(World world, ContentDatabase content, Character player)
        {
            player.SetFlag(TryingFlag);
            player.ClearFlag(NoChildrenFlag);
            if (!player.TryingSince.HasValue)
            {
                player.TryingSince = world.Date;
            }

            FertilityDefinition? rules = Rules(content);
            if (rules != null && !player.HasFlag(DecidedFlag))
            {
                player.SetFlag(DecidedFlag);
                if (world.Random.Fork("fertilidad.dificil." + player.Id).Chance(rules.Infertile))
                {
                    player.SetFlag(HardFlag);
                }
            }
        }

        /// <summary>Dejan de buscar (terminan, deciden esperar).</summary>
        public static void StopTrying(Character player)
        {
            player.ClearFlag(TryingFlag);
            player.TryingSince = null;
            // Si dejan de buscar, el tratamiento también se acaba (D8-5b).
            player.FertilityTreatment = null;
        }

        /// <summary>Los meses que llevan buscando sin embarazo, o 0.</summary>
        public static int MonthsTrying(World world, Character player) =>
            player.TryingSince.HasValue && player.Pregnancy == null ? world.Date.WeeksSince(player.TryingSince.Value) * 12 / GameDate.WeeksPerYear : 0;

        /// <summary>
        /// Lo que siente tu pareja sobre tener hijos, según quién es (amable y extrovertida, más ganas; con
        /// hijos o mayor, menos) y un poco de azar propio de esa persona, siempre igual en la misma partida.
        /// </summary>
        public static string PartnerWish(World world, Character player, Character partner)
        {
            Personality p = partner.Personality;
            double score = 40 + (p.Agreeableness / 4.0) + (p.Extraversion / 8.0) - (p.Neuroticism / 8.0)
                - (12 * world.ChildrenOf(partner.Id).Count(c => c.IsAlive)) - Math.Max(0, partner.AgeInYears(world.Date) - 38) * 3
                + world.Random.Fork("fertilidad.ganas." + partner.Id + "." + (world.Date.TotalWeeks / GameDate.WeeksPerYear)).NextInt(-15, 16);
            if (!StableCouple(world, player))
            {
                score -= 20;
            }

            return score >= 60 ? WantNow : score >= 30 ? WantLater : WantNever;
        }

        /// <summary>
        /// Hablar de tener hijos (idea J): tú dices lo que quieres y tu pareja contesta lo que siente. Si los dos
        /// quieren ahora, empiezan a buscar. Si tú no quieres, queda la marca de que no quieres hijos (y no buscan).
        /// Anota en el diario lo que dijo tu pareja. Devuelve lo que contestó.
        /// </summary>
        public static string Talk(World world, ContentDatabase content, Character player, string wish)
        {
            if (wish != WantNow && wish != WantLater && wish != WantNever)
            {
                throw new ArgumentException($"Hablar de tener hijos: '{wish}' no se entiende (usa 'ahora', 'despues' o 'nunca').", nameof(wish));
            }

            Character partner = Partner(world, player) ?? throw new InvalidOperationException("Para hablar de tener hijos hace falta una pareja.");
            string answer = PartnerWish(world, player, partner);
            if (wish == WantNow && answer == WantNow)
            {
                StartTrying(world, content, player);
            }
            else if (wish == WantNever)
            {
                player.SetFlag(NoChildrenFlag);
                StopTrying(player);
            }
            else
            {
                StopTrying(player);
            }

            world.WriteJournal(player.Id, "diario.hijos.pareja." + answer);
            return answer;
        }

        /// <summary>
        /// Qué hacen con un embarazo que no buscaban (idea I): tenerlo, tenerlo y darlo en adopción o, donde la
        /// ley lo permite a pedido, interrumpirlo. Con <see cref="PartnerDecides"/> decide quien está embarazada,
        /// según quién es. Devuelve lo que quedó decidido.
        /// </summary>
        public static string Decide(World world, ContentDatabase content, Character player, string decision, bool endAllowed)
        {
            Pregnancy pregnancy = player.Pregnancy ?? throw new InvalidOperationException("No hay ningún embarazo que decidir.");
            if (decision == PartnerDecides)
            {
                world.TryGetCharacter(pregnancy.CarrierId, out Character? carrier);
                double keep = carrier == null ? 0.8 : 0.55 + (carrier.Personality.Agreeableness / 400.0) + (StableCouple(world, player) ? 0.1 : 0);
                GameRandom random = world.Random.Fork("fertilidad.decide." + player.Id + "." + world.Date.TotalWeeks);
                decision = random.Chance(Math.Min(0.95, keep)) ? KeepDecision : endAllowed ? EndDecision : AdoptionDecision;
            }

            switch (decision)
            {
                case KeepDecision:
                case AdoptionDecision:
                    pregnancy.Decision = decision;
                    world.WriteJournal(player.Id, "diario.embarazo." + decision);
                    return decision;
                case EndDecision:
                    if (!endAllowed)
                    {
                        throw new InvalidOperationException("La ley de este país no permite interrumpir el embarazo a pedido.");
                    }

                    player.Pregnancy = null;
                    world.WriteJournal(player.Id, "diario.embarazo.interrumpido");
                    return decision;
                default:
                    throw new ArgumentException($"Decidir el embarazo: '{decision}' no se entiende.", nameof(decision));
            }
        }

        /// <summary>Pasa la noticia: el test sale positivo. Si lo buscaban, se anota en el diario.</summary>
        public static void Tell(World world, Character player)
        {
            Pregnancy pregnancy = player.Pregnancy ?? throw new InvalidOperationException("No hay ningún embarazo.");
            pregnancy.Told = true;
            world.WriteJournal(player.Id, pregnancy.Planned ? "diario.embarazo.positivo" : "diario.embarazo.no_buscado");
        }

        /// <summary>Se pierde el embarazo (idea 87): sin culpa, con duelo. Si lo buscaban, siguen buscando.</summary>
        public static void Lose(World world, Character player)
        {
            if (player.Pregnancy == null)
            {
                return;
            }

            player.Pregnancy = null;
            player.LastPregnancyLoss = world.Date;
            world.WriteJournal(player.Id, "diario.embarazo.perdida");
        }

        /// <summary>
        /// Nace la guagua. Si la dieron en adopción, otra familia la cría y no entra a la tuya. Después dejan de
        /// buscar hasta que lo vuelvan a hablar. Devuelve el hijo o la hija, o null si la dieron en adopción.
        /// </summary>
        public static Character? GiveBirth(World world, ContentDatabase content, Character player, string? order = null)
        {
            if (order != null && order != MotherFirst && order != FatherFirst)
            {
                throw new ArgumentException($"Orden de apellidos desconocido: '{order}' (usa '{MotherFirst}' o '{FatherFirst}').", nameof(order));
            }

            Character? otherParent = OtherParent(world, player);
            if (otherParent != null)
            {
                // El orden que eligen la primera vez vale para todos sus hijos (Ley 21.334 / CCyC art. 64).
                order = SurnameOrder(world, player) ?? order ?? FatherFirst;
                player.SetFlag(SurnameFlag(order, otherParent.Id));
            }

            Pregnancy pregnancy = player.Pregnancy ?? throw new InvalidOperationException("No hay ningún embarazo.");
            player.Pregnancy = null;
            StopTrying(player);
            if (pregnancy.Decision == AdoptionDecision)
            {
                world.WriteJournal(player.Id, "diario.embarazo.dio_en_adopcion");
                return null;
            }

            Character? other = pregnancy.OtherParentId.HasValue && pregnancy.CarrierId == player.Id
                ? Find(world, pregnancy.OtherParentId.Value)
                : Find(world, pregnancy.CarrierId);
            Character child;
            if (other != null && other.Sex == player.Sex)
            {
                // Dos mamás (con donante): las dos son mamás de la guagua (Ley 21.400). Con "mama" va primero el
                // apellido de quien la tuvo; con "papa", el de la otra mamá.
                Character carrier = Find(world, pregnancy.CarrierId) ?? player;
                Character second = carrier.Id == player.Id ? other : player;
                child = FamilyFactory.CreateChild(world, content, carrier, second, order == MotherFirst);
            }
            else
            {
                child = FamilyFactory.CreateChild(world, content, player, other, order == MotherFirst);
            }

            world.WriteJournal(player.Id, child.Sex == Sex.Female ? "diario.nace_hija" : "diario.nace_hijo");
            return child;
        }

        /// <summary>Las semanas desde la última pérdida de un embarazo, o null si nunca.</summary>
        public static int? WeeksSinceLoss(World world, Character player) =>
            player.LastPregnancyLoss.HasValue ? world.Date.WeeksSince(player.LastPregnancyLoss.Value) : (int?)null;

        private static Character? Find(World world, int id) => world.TryGetCharacter(id, out Character? person) ? person : null;
    }
}
