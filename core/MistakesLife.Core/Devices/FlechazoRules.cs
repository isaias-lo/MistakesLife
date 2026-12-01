using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Flechazo, la app de citas (bocetos aprobados por Isaias el 01-12-2026, identidad A "Vino").
    /// Como en una app de verdad:
    /// <list type="bullet">
    /// <item>cada semana llegan <see cref="ProfilesPerWeek"/> perfiles de gente de tu ciudad, del
    /// género y las edades que quieres ver. Muestran lo que muestra una app: nombre, edad, en qué
    /// anda (con los datos reales de empleo del país), su comuna, qué busca, sus gustos y su foto.
    /// Su carácter, su salud y su plata no se ven: se descubren en persona;</item>
    /// <item>le das me gusta o no. Si le gustas también, hay match: recién ahí nace como persona
    /// del mundo, con esos mismos datos (antes no ocupa lugar en la partida);</item>
    /// <item>conversan en la app sobre sus gustos: lo que contestas le suma o le resta cariño. Si
    /// nadie escribe en una semana, el match se enfría;</item>
    /// <item>la invitas a una cita (un café, unas cervezas o caminar por un parque). Contesta la
    /// semana siguiente, según cuánto le gustas; si dice que sí, la cita es la semana después, en
    /// ese lugar y con esa persona: un momento en 3D. Después sigue en Tu gente y en Mensajito.</item>
    /// </list>
    /// </summary>
    public static class FlechazoRules
    {
        /// <summary>La app que hay que tener en el celular.</summary>
        public const string AppId = "app.flechazo";

        /// <summary>Las apps de citas son para mayores de edad (sus condiciones piden 18 años).</summary>
        public const int MinAge = 18;

        /// <summary>
        /// Perfiles por semana. Las apps gratis limitan los me gusta por día; aquí, como el juego
        /// avanza de a semanas, son unos pocos perfiles por semana para que cada uno se mire.
        /// </summary>
        public const int ProfilesPerWeek = 7;

        /// <summary>Cuántos gustos muestra cada perfil.</summary>
        public const int InterestsPerProfile = 3;

        /// <summary>
        /// Cuántos me gusta da cada uno a los perfiles que ve: los hombres al 43 % y las mujeres al
        /// 14 % (Universidad de Michigan, "Who's picky and when?", 2025, con usuarios de Tinder). Es
        /// la base de la probabilidad de que la otra persona te dé me gusta de vuelta.
        /// </summary>
        public const double MenLikeRate = 0.43;

        public const double WomenLikeRate = 0.14;

        /// <summary>
        /// Quién escribe primero después del match: los hombres empiezan el 79 % de las conversaciones
        /// entre hombre y mujer (Zhang y Yasseri, 2016, 400.000 usuarios). Entre dos personas del mismo
        /// sexo no hay dato: la mitad.
        /// </summary>
        public const double ManWritesFirst = 0.79;

        /// <summary>
        /// Si contestan el primer mensaje: las mujeres contestan al 53 % de los hombres que les
        /// escriben primero y los hombres al 42 % de las mujeres (Zhang y Yasseri, 2016). Entre dos
        /// personas del mismo sexo, la mitad de los primeros mensajes tiene respuesta (el mismo estudio).
        /// </summary>
        public const double WomanAnswers = 0.53;

        public const double ManAnswers = 0.42;

        public const double SameSexAnswers = 0.5;

        /// <summary>
        /// Cuánto pesa la apariencia: por cada punto que te ves mejor (o peor) que la otra persona, su
        /// probabilidad de darte me gusta sube (o baja) un 2 %. La gente escribe a quien se ve más
        /// deseable que ella (Bruch y Newman, Science Advances 2018) y contesta menos mientras más
        /// distancia hay; el 2 % por punto es una estimación (sin fuente).
        /// </summary>
        public const double LooksPerPoint = 0.02;

        /// <summary>
        /// Cuánto pesa en qué andas (tener título y tener pega; estar sin pega resta): por cada cosa,
        /// 10 % en los hombres y 4 % en las mujeres. Que el estudio y la plata pesen 2,5 veces más en
        /// los hombres es un dato (1,8 millones de usuarios de 24 países, Universidad de Padua); el 10 %
        /// es una estimación (sin fuente).
        /// </summary>
        public const double WorkWeightMen = 0.10;

        public const double WorkWeightWomen = 0.04;

        /// <summary>
        /// Las fotos: con 3 o más fotos subidas a Instante, a una mujer le dan un 37 % más de me gusta
        /// (un experimento en Tinder pasó de 1 a 3 fotos); en los hombres casi no cambia (PsyPost, con
        /// datos de un sitio de citas). Fuente débil: los dos estudios no se pudieron revisar completos.
        /// </summary>
        public const int PhotosForBonus = 3;

        public const double PhotosBonusWomen = 0.37;

        /// <summary>Cuánto suma cada gusto en común a la probabilidad de match (un 10 %, estimación sin fuente).</summary>
        public const double SharedInterestBonus = 0.10;

        /// <summary>La probabilidad de match nunca baja de esto ni sube de <see cref="MaxMatchChance"/>.</summary>
        public const double MinMatchChance = 0.01;

        public const double MaxMatchChance = 0.9;

        /// <summary>Lo que siente por ti quien hizo match: le gustaste, pero todavía no te conoce.</summary>
        public const int MatchAffection = 40;

        /// <summary>Semanas sin que nadie escriba para que el match se enfríe.</summary>
        public const int CoolWeeks = 1;

        /// <summary>De cuántos gustos te pregunta antes de esperar que la invites.</summary>
        public const int MaxQuestions = 2;

        /// <summary>Si la cita no alcanza a pasar en estas semanas (pasó otro momento), se pierde.</summary>
        public const int MissedWeeks = 3;

        /// <summary>Con este cariño, la mitad de la gente dice que sí a una cita; cada punto más, más probable.</summary>
        public const int HalfYesAffection = 45;

        /// <summary>Los lugares a los que se puede invitar a una primera cita (lugares del barrio, con su 3D).</summary>
        public static readonly string[] DatePlaces = { "lugar.barrio.cafe", "lugar.barrio.bar", "lugar.barrio.parque" };

        /// <summary>Lo que puede buscar alguien en la app (claves de su texto).</summary>
        public static readonly string[] LookingForKeys = { "flechazo.busca.serio", "flechazo.busca.casual", "flechazo.busca.ver" };

        /// <summary>La línea del diario al conocerse en persona (quien te escribe después por Mensajito).</summary>
        public const string MetJournal = "diario.flechazo.primera_cita";

        /// <summary>La marca de quien conociste por Flechazo (para Tu gente).</summary>
        public static string MetFlag(Character player) => "flechazo_de." + player.Id.ToString(CultureInfo.InvariantCulture);

        /// <summary>Si ese personaje tiene la app y la edad para usarla.</summary>
        public static bool CanUse(World world, Character character) =>
            character.Phone != null && character.Phone.Has(AppId) && character.AgeInYears(world.Date) >= MinAge;

        /// <summary>A quién quiere ver alguien al crear su cuenta: según su orientación (después lo cambia en la app).</summary>
        public static FlechazoShow DefaultShow(Character player)
        {
            if (player.GenderIdentity == Gender.NonBinary || player.Orientation == Orientation.Bisexual)
            {
                return FlechazoShow.Everyone;
            }

            bool women = player.Orientation == Orientation.Homosexual
                ? player.GenderIdentity == Gender.Female
                : player.GenderIdentity != Gender.Female;
            return women ? FlechazoShow.Women : FlechazoShow.Men;
        }

        /// <summary>Crea la cuenta: a quién ve según su orientación, y edades de 4 años menos a 4 más que él.</summary>
        public static FlechazoAccount NewAccount(World world, Character player)
        {
            int age = player.AgeInYears(world.Date);
            return new FlechazoAccount(DefaultShow(player), Math.Max(MinAge, age - 4), Math.Max(MinAge, age + 4));
        }

        /// <summary>Los perfiles de esta semana, de gente de la ciudad del jugador que calza con lo que quiere ver.</summary>
        public static IReadOnlyList<FlechazoProfile> Profiles(World world, ContentDatabase content, Character player, FlechazoAccount account)
        {
            var profiles = new List<FlechazoProfile>();
            if (player.Residence == null)
            {
                return profiles;
            }

            for (int i = 0; i < ProfilesPerWeek; i++)
            {
                profiles.Add(Profile(world, content, player, account, i));
            }

            return profiles;
        }

        /// <summary>Un perfil, siempre igual para el mismo jugador, la misma semana y el mismo número.</summary>
        private static FlechazoProfile Profile(World world, ContentDatabase content, Character player, FlechazoAccount account, int index)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "flechazo.{0}.{1}.{2}", player.Id, world.Date.TotalWeeks, index);
            GameRandom random = new GameRandom(world.Seed).Fork(key);
            CountryDefinition country = content.GetCountry(player.Residence!.CountryId);
            Gender gender = account.Show == FlechazoShow.Women ? Gender.Female
                : account.Show == FlechazoShow.Men ? Gender.Male
                : random.Chance(0.5) ? Gender.Female : Gender.Male;
            Sex sex = gender == Gender.Female ? Sex.Female : Sex.Male;
            int age = random.NextInt(account.MinAge, account.MaxAge + 1);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            string communeId = Commune(country, player, random);
            (WorkStatus work, string? careerId) = country.PeopleWork == null
                ? (WorkStatus.Working, null)
                : PeopleWorkSystem.Guess(country.PeopleWork, sex, age, random.Fork("pega"));
            List<string> pool = content.FlechazoInterests.Select(i => i.Id).ToList();
            var interests = new List<string>();
            while (interests.Count < InterestsPerProfile && pool.Count > 0)
            {
                int pick = random.NextInt(pool.Count);
                interests.Add(pool[pick]);
                pool.RemoveAt(pick);
            }

            string lookingFor = random.Pick(LookingForKeys);
            int looks = (random.NextInt(LooksRules.MinInherited, LooksRules.MaxInherited + 1) + random.NextInt(LooksRules.MinInherited, LooksRules.MaxInherited + 1)) / 2;
            return new FlechazoProfile(key, firstName, lastName, sex, gender, age, communeId, work, careerId, interests, lookingFor, looks);
        }

        /// <summary>Una comuna de la ciudad del jugador, más seguido las que tienen más gente.</summary>
        private static string Commune(CountryDefinition country, Character player, GameRandom random)
        {
            CityDefinition? city = country.Cities.FirstOrDefault(c => c.Id == player.Residence!.CityId);
            if (city == null || city.Communes.Count == 0)
            {
                return player.Residence!.CommuneId;
            }

            return city.Communes[random.PickWeightedIndex(city.Communes.Select(c => Math.Max(1, c.BirthWeight)).ToList())].Id;
        }

        /// <summary>Los gustos del jugador: los que tienen una actividad que hace en su horario.</summary>
        public static IReadOnlyList<string> PlayerInterests(ContentDatabase content, Character player) =>
            content.FlechazoInterests
                .Where(i => i.Activity != null && player.Routine != null && player.Routine.Count(i.Activity) > 0)
                .Select(i => i.Id)
                .ToList();

        /// <summary>Los gustos que el perfil tiene en común con el jugador.</summary>
        public static IReadOnlyList<string> SharedInterests(ContentDatabase content, Character player, FlechazoProfile profile)
        {
            IReadOnlyList<string> mine = PlayerInterests(content, player);
            return profile.Interests.Where(i => mine.Contains(i)).ToList();
        }

        /// <summary>
        /// Probabilidad de que a esa persona le gustes de vuelta: cuántos me gusta da la gente de su
        /// sexo (<see cref="MenLikeRate"/>, <see cref="WomenLikeRate"/>), por lo que muestra tu perfil:
        /// tu apariencia comparada con la suya, tu edad (<see cref="AgeAppeal"/>), en qué andas (título
        /// y pega), tus fotos de Instante y los gustos en común. Tu salud y tu plata no salen en el
        /// perfil, como en una app de verdad: se notan en la cita.
        /// </summary>
        public static double MatchChance(ContentDatabase content, Character player, FlechazoProfile profile, GameDate today)
        {
            double chance = (profile.Sex == Sex.Male ? MenLikeRate : WomenLikeRate)
                * Math.Max(0.25, Math.Min(2.0, 1 + LooksPerPoint * (player.Stats.Looks - profile.Looks)))
                * AgeAppeal(player.Sex, player.AgeInYears(today))
                * (1 + (player.Sex == Sex.Male ? WorkWeightMen : WorkWeightWomen) * WorkPoints(player))
                * (1 + (player.Sex == Sex.Female && (player.Instante?.Posts.Count ?? 0) >= PhotosForBonus ? PhotosBonusWomen : 0))
                * (1 + SharedInterestBonus * SharedInterests(content, player, profile).Count);
            return Math.Max(MinMatchChance, Math.Min(MaxMatchChance, chance));
        }

        /// <summary>
        /// Cuánto pesa tu edad en una app, comparada con alguien de 30 (que vale 1). Bruch y Newman
        /// (Science Advances 2018, con datos de un sitio de citas de EE. UU.) vieron que las mujeres
        /// reciben más interés a los 18 y va bajando hasta los 60, y los hombres van subiendo hasta los
        /// 50 y después bajan. La forma es del estudio; la pendiente (1,2 % por año, o 0,8 % subiendo
        /// en los hombres) es una estimación (sin fuente).
        /// </summary>
        public static double AgeAppeal(Sex sex, int age)
        {
            static double Curve(Sex s, int a) => s == Sex.Female
                ? Math.Max(0.5, 1 - (0.012 * (a - 18)))
                : a <= 50 ? 0.75 + (0.25 * (Math.Max(18, a) - 18) / 32.0) : Math.Max(0.5, 1 - (0.012 * (a - 50)));
            return Curve(sex, age) / Curve(sex, 30);
        }

        /// <summary>Lo que dice tu perfil de en qué andas: +1 si tienes título, +1 si tienes pega, −1 si estás buscando pega.</summary>
        private static int WorkPoints(Character player) =>
            (player.Degrees.Count > 0 ? 1 : 0)
            + (player.Job != null ? 1 : 0)
            - (player.Job == null && player.HasFlag(Economy.JobSearchRules.SearchingFlag) ? 1 : 0);

        /// <summary>Probabilidad de que la otra persona escriba primero: un hombre a una mujer, 79 %; al revés, 21 %; del mismo sexo, la mitad.</summary>
        public static double WritesFirstChance(Sex other, Sex player) =>
            other == player ? 0.5 : other == Sex.Male ? ManWritesFirst : 1 - ManWritesFirst;

        /// <summary>Probabilidad de que la otra persona conteste tu primer mensaje (ver <see cref="WomanAnswers"/>).</summary>
        public static double AnswersChance(Sex other, Sex player) =>
            other == player ? SameSexAnswers : other == Sex.Female ? WomanAnswers : ManAnswers;

        /// <summary>
        /// El jugador le da me gusta al perfil número <paramref name="profileIndex"/> de esta semana.
        /// Si le gusta de vuelta, nace la persona y devuelve el match; si no, null.
        /// </summary>
        public static FlechazoMatch? Like(World world, ContentDatabase content, Character player, int profileIndex)
        {
            FlechazoAccount account = Account(player);
            FlechazoProfile profile = NewProfile(account, profileIndex);
            GameRandom random = new GameRandom(world.Seed).Fork(profile.Key + ".le_gustas");
            if (!random.Chance(MatchChance(content, player, profile, world.Date)))
            {
                profile.State = FlechazoProfileState.Liked;
                return null;
            }

            Character person = BeBorn(world, content, player, profile);
            profile.State = FlechazoProfileState.Matched;
            profile.PersonId = person.Id;
            var match = new FlechazoMatch(person.Id, world.Date, profile.Interests);
            account.Add(match);
            return match;
        }

        /// <summary>El jugador le dice que no al perfil número <paramref name="profileIndex"/>.</summary>
        public static void Pass(Character player, int profileIndex) =>
            NewProfile(Account(player), profileIndex).State = FlechazoProfileState.Passed;

        /// <summary>
        /// Nace la persona del perfil, con sus mismos datos: nombre, edad, comuna, pega, apariencia y
        /// cara. Le gustan las personas del género del jugador, queda como conocida (sin lazo) y siente
        /// lo de alguien a quien le gustó tu perfil.
        /// </summary>
        private static Character BeBorn(World world, ContentDatabase content, Character player, FlechazoProfile profile)
        {
            CountryDefinition country = content.GetCountry(player.Residence!.CountryId);
            GameRandom random = new GameRandom(world.Seed).Fork(profile.Key + ".persona");
            Character person = WorldFactory.NewPerson(world, random, profile.FirstName, profile.LastName, profile.Sex,
                WorldFactory.BirthDateForAge(world.Date, profile.Age, random));
            person.Residence = new Residence(player.Residence.CountryId, player.Residence.CityId, profile.CommuneId);
            CommuneDefinition? commune = country.Cities.SelectMany(c => c.Communes).FirstOrDefault(c => c.Id == profile.CommuneId);
            int min = commune?.HouseholdLevelMin ?? 0;
            int max = Math.Max(min, commune?.HouseholdLevelMax ?? 100);
            person.HouseholdLevel = Math.Max(0, Math.Min(100, random.NextInt(min, max + 1)));
            person.Gender = profile.Gender;
            person.GenderIdentity = profile.Gender;
            Diversity.AssignToPartner(person, player, country, random);
            person.InheritedLooks = profile.Looks;
            person.Stats.Looks = profile.Looks;
            person.Face = FaceRules.Stranger(world, content, country.Id, profile.Key, profile.Gender);
            person.SetFlag(MetFlag(player));
            world.AddCharacter(person);
            PeopleWorkSystem.StartAs(world, content, person, profile.Work, profile.CareerId, random.Fork("pega"));
            RelationshipRules.SetBond(world, player, person, RelationshipBond.None);
            RelationshipRules.Edit(world, person, player).Affection = MatchAffection;
            return person;
        }

        /// <summary>
        /// El jugador le escribe primero: un saludo. Si contesta (<see cref="AnswersChance"/>), le
        /// pregunta por uno de sus gustos (primero uno que tengan en común); si no, lo deja en visto.
        /// </summary>
        public static void Write(World world, ContentDatabase content, Character player, int matchIndex)
        {
            FlechazoMatch match = MatchAt(player, matchIndex);
            if (match.Stage != FlechazoMatchStage.New)
            {
                throw new InvalidOperationException("Ya están conversando.");
            }

            match.Add(new FlechazoLine(true, "flechazo.saludo"));
            Character person = Person(world, match);
            GameRandom random = new GameRandom(world.Seed).Fork("flechazo.contesta." + match.PersonId.ToString(CultureInfo.InvariantCulture));
            if (random.Chance(AnswersChance(person.Sex, player.Sex)))
            {
                Ask(world, content, player, match);
                return;
            }

            // No contesta (te deja en visto): la conversación queda abierta sin pregunta y se enfría en una semana.
            match.Stage = FlechazoMatchStage.Talking;
            match.LastActivity = world.Date;
        }

        /// <summary>El jugador contesta la pregunta que le hizo ese match con la respuesta número <paramref name="replyIndex"/>.</summary>
        public static void Reply(World world, ContentDatabase content, Character player, int matchIndex, int replyIndex)
        {
            FlechazoMatch match = MatchAt(player, matchIndex);
            FlechazoInterestDefinition interest = (match.PendingInterest == null ? null : content.FlechazoInterest(match.PendingInterest))
                ?? throw new InvalidOperationException("No le han preguntado nada.");
            if (replyIndex < 0 || replyIndex >= interest.Answers.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(replyIndex), $"La pregunta tiene {interest.Answers.Count} respuestas.");
            }

            FlechazoReplyDefinition answer = interest.Answers[replyIndex];
            match.Add(new FlechazoLine(true, answer.Text));
            Character person = Person(world, match);
            RelationshipRules.Edit(world, person, player).Affection += answer.Affection;
            match.Add(new FlechazoLine(false, answer.Affection > 0 ? "flechazo.reaccion.buena" : answer.Affection < 0 ? "flechazo.reaccion.mala" : "flechazo.reaccion.neutra"));
            match.Talked(interest.Id);
            match.PendingInterest = null;
            match.LastActivity = world.Date;
            match.Seen = true;
            if (match.TalkedAbout.Count < MaxQuestions)
            {
                Ask(world, content, player, match);
            }
        }

        /// <summary>Si ya puede invitar a ese match a una cita: ya hablaron, nadie espera respuesta y no tiene otra cita pendiente.</summary>
        public static bool CanInvite(Character player, FlechazoMatch match) =>
            match.Stage == FlechazoMatchStage.Talking && match.PendingInterest == null && match.TalkedAbout.Count > 0
            && player.Flechazo != null
            && !player.Flechazo.Matches.Any(m => m.Stage == FlechazoMatchStage.Invited || m.Stage == FlechazoMatchStage.DateSet);

        /// <summary>
        /// El jugador invita a ese match a una cita en el lugar número <paramref name="placeIndex"/> de
        /// <see cref="DatePlaces"/>. Contesta en unos días (al pasar esta semana); si dice que sí, la cita es la semana siguiente.
        /// </summary>
        public static void Invite(World world, Character player, int matchIndex, int placeIndex)
        {
            FlechazoMatch match = MatchAt(player, matchIndex);
            if (!CanInvite(player, match))
            {
                throw new InvalidOperationException("Todavía no puede invitarla: primero conversan, y una cita a la vez.");
            }

            if (placeIndex < 0 || placeIndex >= DatePlaces.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(placeIndex), $"Hay {DatePlaces.Length} lugares para una cita.");
            }

            match.PlaceId = DatePlaces[placeIndex];
            match.Add(new FlechazoLine(true, "flechazo.invitar." + PlaceName(match.PlaceId)));
            match.Stage = FlechazoMatchStage.Invited;
            match.When = world.Date;
            match.LastActivity = world.Date;
        }

        /// <summary>El jugador vio ese match (ya no es aviso nuevo).</summary>
        public static void See(Character player, int matchIndex) => MatchAt(player, matchIndex).Seen = true;

        /// <summary>El jugador cambia a quién quiere ver; los perfiles nuevos llegan la semana que viene.</summary>
        public static void SetShow(Character player, FlechazoShow show) => Account(player).Show = show;

        /// <summary>El jugador cambia las edades que quiere ver (desde 18); los perfiles nuevos llegan la semana que viene.</summary>
        public static void SetAges(Character player, int minAge, int maxAge) => Account(player).SetAges(minAge, maxAge);

        /// <summary>Probabilidad de que diga que sí a una cita, según cuánto le gustas.</summary>
        public static double YesChance(int affection) =>
            Math.Max(0.05, Math.Min(0.95, 0.5 + (affection - HalfYesAffection) / 40.0));

        /// <summary>
        /// Lo que pasa en una semana con los matches: quien nadie le escribió puede escribir primero,
        /// la invitada contesta, el match sin conversación se enfría y la cita que no alcanzó a pasar se pierde.
        /// </summary>
        internal static void Week(World world, ContentDatabase content, Character player, GameRandom random)
        {
            foreach (FlechazoMatch match in player.Flechazo!.Matches)
            {
                switch (match.Stage)
                {
                    case FlechazoMatchStage.New:
                        if (world.Date.WeeksSince(match.Since) > CoolWeeks)
                        {
                            Cool(match);
                        }
                        else if (world.Date > match.Since && random.Chance(WritesFirstChance(Person(world, match).Sex, player.Sex)))
                        {
                            Ask(world, content, player, match);
                            match.Seen = false;
                        }

                        break;
                    case FlechazoMatchStage.Talking:
                        if (world.Date.WeeksSince(match.LastActivity) > CoolWeeks)
                        {
                            Cool(match);
                        }

                        break;
                    case FlechazoMatchStage.Invited:
                        if (match.When.HasValue && match.When.Value <= world.Date)
                        {
                            Answer(world, player, match, random);
                        }

                        break;
                    case FlechazoMatchStage.DateSet:
                        if (match.When.HasValue && world.Date.WeeksSince(match.When.Value) >= MissedWeeks)
                        {
                            match.Add(new FlechazoLine(false, "flechazo.cita.no_alcanzo"));
                            Cool(match);
                        }

                        break;
                }
            }
        }

        /// <summary>Si tiene una cita de Flechazo esta semana (o ya pasó su semana y todavía no se juntan).</summary>
        public static bool IsDue(World world, Character player) => Due(world, player) != null;

        /// <summary>El lugar de su cita de esta semana, o null.</summary>
        public static string? DuePlace(World world, Character player) => Due(world, player)?.PlaceId;

        /// <summary>
        /// Se conocieron en persona (el momento de la cita lo llama: jugador.terminar_cita_flechazo()).
        /// Desde aquí sigue en Tu gente y le escribe por Mensajito.
        /// </summary>
        public static void Meet(World world, Character player)
        {
            FlechazoMatch match = Due(world, player) ?? throw new InvalidOperationException("No tiene una cita de Flechazo esta semana.");
            match.Stage = FlechazoMatchStage.Met;
            match.LastActivity = world.Date;
            player.Flechazo!.LastDatePersonId = match.PersonId;
            world.WriteJournal(player.Id, MetJournal);
        }

        /// <summary>
        /// Con quién es el momento "con": "flechazo": la persona de la cita de esta semana; si no hay
        /// cita, la última persona que conoció por Flechazo (la que le escribe después).
        /// </summary>
        public static IReadOnlyList<Character> DatePeople(World world, Character player)
        {
            int? id = Due(world, player)?.PersonId ?? player.Flechazo?.LastDatePersonId;
            return id.HasValue && world.TryGetCharacter(id.Value, out Character? person) && person.IsAlive
                ? new[] { person }
                : Array.Empty<Character>();
        }

        /// <summary>El nombre corto de un lugar de cita (cafe, bar, parque), para las claves de texto.</summary>
        public static string PlaceName(string placeId) => placeId.Substring(placeId.LastIndexOf('.') + 1);

        private static FlechazoMatch? Due(World world, Character player) =>
            player.Flechazo?.Matches.FirstOrDefault(m => m.Stage == FlechazoMatchStage.DateSet && m.When.HasValue && m.When.Value <= world.Date);

        /// <summary>Le pregunta por uno de sus gustos del que no han hablado: primero los que tienen en común.</summary>
        private static void Ask(World world, ContentDatabase content, Character player, FlechazoMatch match)
        {
            IReadOnlyList<string> mine = PlayerInterests(content, player);
            string? next = match.Interests
                .Where(i => !match.TalkedAbout.Contains(i) && content.FlechazoInterest(i) != null)
                .OrderBy(i => mine.Contains(i) ? 0 : 1)
                .FirstOrDefault();
            match.Stage = FlechazoMatchStage.Talking;
            match.LastActivity = world.Date;
            if (next == null)
            {
                return;
            }

            match.PendingInterest = next;
            match.Add(new FlechazoLine(false, content.FlechazoInterest(next)!.Question));
        }

        private static void Answer(World world, Character player, FlechazoMatch match, GameRandom random)
        {
            Character person = Person(world, match);
            int affection = RelationshipRules.Feelings(world, person, player).Affection;
            match.LastActivity = world.Date;
            match.Seen = false;
            if (person.IsAlive && !person.PartnerId.HasValue && random.Chance(YesChance(affection)))
            {
                match.Add(new FlechazoLine(false, "flechazo.cita.si." + PlaceName(match.PlaceId!)));
                match.Stage = FlechazoMatchStage.DateSet;
                match.When = world.Date.AddWeeks(1);
                return;
            }

            match.Add(new FlechazoLine(false, "flechazo.cita.no"));
            match.Stage = FlechazoMatchStage.Declined;
            match.When = null;
        }

        private static void Cool(FlechazoMatch match)
        {
            match.Stage = FlechazoMatchStage.Cooled;
            match.PendingInterest = null;
            match.When = null;
        }

        private static FlechazoAccount Account(Character player) =>
            player.Flechazo ?? throw new InvalidOperationException("El jugador no tiene Flechazo.");

        private static FlechazoProfile NewProfile(FlechazoAccount account, int profileIndex)
        {
            if (profileIndex < 0 || profileIndex >= account.Profiles.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(profileIndex), $"No hay perfil número {profileIndex}.");
            }

            FlechazoProfile profile = account.Profiles[profileIndex];
            if (profile.State != FlechazoProfileState.New)
            {
                throw new InvalidOperationException("Ese perfil ya lo miró.");
            }

            return profile;
        }

        private static FlechazoMatch MatchAt(Character player, int matchIndex)
        {
            FlechazoAccount account = Account(player);
            if (matchIndex < 0 || matchIndex >= account.Matches.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(matchIndex), $"No hay match número {matchIndex}.");
            }

            return account.Matches[matchIndex];
        }

        private static Character Person(World world, FlechazoMatch match) =>
            world.TryGetCharacter(match.PersonId, out Character? person)
                ? person
                : throw new InvalidOperationException($"No existe la persona {match.PersonId}.");
    }
}
