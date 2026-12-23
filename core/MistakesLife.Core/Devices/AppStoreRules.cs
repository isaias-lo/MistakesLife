using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Vitrina, la tienda de apps del celular (acordada con Isaias el 10 y 12-12-2026,
    /// ver docs/publicacion.md 7.8). Funciona como una tienda real: las apps se bajan
    /// gratis si cumples lo que piden (celular, edad y, en algunas, cuenta en el banco).
    /// Lo que se paga con plata real nunca se compra aquí. Un menor puede mentir su edad
    /// en las apps que no la revisan; los riesgos los cuentan los momentos de
    /// <c>packs/base/events/vitrina.json</c>.
    /// </summary>
    public static class AppStoreRules
    {
        /// <summary>El id de la app Vitrina.</summary>
        public const string AppId = "app.vitrina";

        /// <summary>El id de la app del banco (una sola app: lleva el nombre de tu banco).</summary>
        public const string BankAppId = "app.banco";

        /// <summary>El requisito de tener cuenta en el banco.</summary>
        public const string AccountRequirement = "cuenta";

        /// <summary>La marca que queda al bajar una app mintiendo la edad (alguna vez).</summary>
        public const string LiedFlag = "vitrina.edad_falsa";

        /// <summary>La marca de cada app bajada mintiendo: <c>vitrina.edad_falsa.app.instante</c>.</summary>
        public static string LiedAppFlag(string appId) => LiedFlag + "." + appId;

        /// <summary>Las apps que se ven en Vitrina.</summary>
        public static IEnumerable<AppDefinition> Catalog(ContentDatabase content) =>
            content.Apps.Where(a => a.Listed && !a.Preinstalled && a.Imitates.Length == 0);

        /// <summary>Qué dice Vitrina de esa app para este personaje.</summary>
        public static AppStoreStatus Status(World world, Character character, AppDefinition app)
        {
            if (character.Phone == null)
            {
                return AppStoreStatus.NoPhone;
            }

            if (character.Phone.Has(app.Id))
            {
                return AppStoreStatus.Installed;
            }

            if (character.AgeInYears(world.Date) < app.MinAge)
            {
                return AppStoreStatus.TooYoung;
            }

            return app.Requirement == AccountRequirement && character.Account == null
                ? AppStoreStatus.NeedsAccount
                : AppStoreStatus.Available;
        }

        /// <summary>Cuántos años le faltan para la edad que pide la app (0 si ya la tiene).</summary>
        public static int YearsLeft(World world, Character character, AppDefinition app) =>
            Math.Max(0, app.MinAge - character.AgeInYears(world.Date));

        /// <summary>
        /// Si puede mentir su edad para bajarla: le falta edad, la app no la revisa y nadie lo
        /// supervisa (con el control parental, la cuenta ya sabe su edad de verdad).
        /// </summary>
        public static bool CanLie(World world, ContentDatabase content, Character character, AppDefinition app) =>
            !app.VerifiesAge && Status(world, character, app) == AppStoreStatus.TooYoung && Supervisor(world, content, character) == null;

        /// <summary>Baja la app, si se puede (y si nadie tiene que darle permiso).</summary>
        public static void Download(World world, ContentDatabase content, Character character, string appId)
        {
            AppDefinition app = Find(content, appId);
            AppStoreStatus status = Status(world, character, app);
            if (status != AppStoreStatus.Available)
            {
                throw new InvalidOperationException($"No se puede bajar {appId}: {status}.");
            }

            if (Supervisor(world, content, character) != null)
            {
                throw new InvalidOperationException($"No se puede bajar {appId} sin permiso: tiene control parental (revisa NeedsPermission).");
            }

            Install(content, character, app);
        }

        /// <summary>Instala la app: ya no cuenta como borrada y, si es una red, se acaba la desconexión.</summary>
        private static void Install(ContentDatabase content, Character character, AppDefinition app)
        {
            character.Phone!.Install(app.Id);
            character.ClearFlag(DeletedFlag(app.Id));
            if (app.Disconnects)
            {
                foreach (string flag in character.Flags.Where(f => f == DisconnectedFlag || f.StartsWith(DisconnectedFlag + ".", StringComparison.Ordinal)).ToList())
                {
                    character.ClearFlag(flag);
                }
            }
        }

        // ---- Idea 10: desinstalar también cuenta ----

        /// <summary>La marca de una app que borró: <c>vitrina.borrada.app.flechazo</c>. Se va al volver a bajarla.</summary>
        public static string DeletedFlag(string appId) => "vitrina.borrada." + appId;

        /// <summary>
        /// Borró una red (Instante, MiTubo) y no ha bajado otra: más ánimo y un tiempo libre al mes
        /// (<c>tiempo.sin_redes</c> en el tiempo libre del país). Con <c>.app.x</c>, cuál borró.
        /// </summary>
        public const string DisconnectedFlag = "vitrina.desconectado";

        /// <summary>La semilla del momento "un mes sin la app", que despierta cuatro semanas después.</summary>
        public const string MonthWithoutSeedId = "semilla.vitrina.un_mes_sin";

        /// <summary>Si puede borrar la app: la tiene y no es de fábrica (el correo y las llamadas no se borran).</summary>
        public static bool CanUninstall(ContentDatabase content, Character character, string appId) =>
            character.Phone != null && character.Phone.Has(appId) && content.App(appId) is AppDefinition app && !app.Preinstalled;

        /// <summary>
        /// Borra la app del celular. Queda la marca <see cref="DeletedFlag"/>; si era una red, empieza
        /// la desconexión y, cuatro semanas después, el momento de cómo te fue sin ella.
        /// </summary>
        public static void Uninstall(World world, ContentDatabase content, Character character, string appId)
        {
            if (!CanUninstall(content, character, appId))
            {
                throw new InvalidOperationException($"No se puede borrar {appId}: no la tiene o es de fábrica.");
            }

            AppDefinition app = Find(content, appId);
            character.Phone!.Uninstall(appId);
            character.ClearFlag(LiedAppFlag(appId));
            character.SetFlag(DeletedFlag(appId));
            if (!app.Disconnects)
            {
                return;
            }

            character.SetFlag(DisconnectedFlag);
            character.SetFlag(DisconnectedFlag + "." + appId);
            if (!world.Seeds.OpenFor(character.Id).Any(s => s.TypeId == MonthWithoutSeedId))
            {
                world.Seeds.Plant(content.GetSeedType(MonthWithoutSeedId).ToSeedDefinition(content), character.Id, world.Date, character.AgeInYears(world.Date), null);
            }
        }

        /// <summary>La red que borró y de la que habla el momento "un mes sin", o null.</summary>
        public static string? DisconnectedApp(Character character) =>
            FirstWithPrefix(character, DisconnectedFlag + ".");

        /// <summary>Vuelve a bajar la red que borró (si todavía cumple lo que pide). Devuelve si la bajó.</summary>
        public static bool Reinstall(World world, ContentDatabase content, Character character)
        {
            string? appId = DisconnectedApp(character);
            if (appId == null || content.App(appId) is not AppDefinition app || Status(world, character, app) != AppStoreStatus.Available)
            {
                return false;
            }

            Install(content, character, app);
            return true;
        }

        // ---- Idea 7: control parental ----

        /// <summary>La ley del país con la edad desde la que uno da su consentimiento para sus datos (Chile 14, Ley 21.719).</summary>
        public const string ConsentLaw = "ley.edad_consentimiento_datos";

        /// <summary>
        /// Desde qué responsabilidad (0 a 100) una mamá o un papá activa "pedir permiso para
        /// descargar" en el control parental. Estimación: no hay cifras de cuántos lo activan.
        /// </summary>
        public const int StrictParent = 60;

        /// <summary>Línea del diario cuando tu mamá o tu papá aprueba la descarga.</summary>
        public const string PermissionYesJournal = "diario.vitrina.permiso_si";

        /// <summary>Línea del diario cuando tu mamá o tu papá dice que no.</summary>
        public const string PermissionNoJournal = "diario.vitrina.permiso_no";

        /// <summary>El momento de pedirle permiso a tu mamá (o tu papá) para bajar una app.</summary>
        public const string PermissionEventId = "evento.vitrina.pedir_permiso";

        /// <summary>La app que pidió con permiso, mientras decide cómo pedirlo: "vitrina.permiso.pide.app.instante".</summary>
        public const string PermissionFlagPrefix = "vitrina.permiso.pide.";

        /// <summary>La mamá (si está viva) o el papá: quien maneja el control parental.</summary>
        public static Character? Guardian(World world, Character character)
        {
            foreach (int? id in new[] { character.MotherId, character.FatherId })
            {
                if (id.HasValue && world.TryGetCharacter(id.Value, out Character? parent) && parent.IsAlive)
                {
                    return parent;
                }
            }

            return null;
        }

        /// <summary>
        /// Quien le revisa las descargas: su mamá o su papá, si es estricto y el jugador todavía no
        /// tiene la edad de la ley para manejar su propia cuenta (como Family Link). Null si nadie.
        /// </summary>
        public static Character? Supervisor(World world, ContentDatabase content, Character character)
        {
            if (character.Residence == null
                || !content.GetCountry(character.Residence.CountryId).TryGetLaw(ConsentLaw, out Scripting.Value law)
                || character.AgeInYears(world.Date) >= (int)law.AsNumber(ConsentLaw))
            {
                return null;
            }

            Character? guardian = Guardian(world, character);
            return guardian != null && guardian.Personality.Conscientiousness >= StrictParent ? guardian : null;
        }

        /// <summary>Si la app se puede bajar pero su mamá o su papá tiene que dar permiso.</summary>
        public static bool NeedsPermission(World world, ContentDatabase content, Character character, AppDefinition app) =>
            Status(world, character, app) == AppStoreStatus.Available && Supervisor(world, content, character) != null;

        private static string RefusedFlag(World world, Character character, string appId) =>
            "vitrina.permiso_no." + appId + "." + character.AgeInYears(world.Date);

        /// <summary>Si su mamá o su papá ya le dijo que no este año (puede volver a pedirla al cumplir otro).</summary>
        public static bool Refused(World world, Character character, string appId) =>
            character.HasFlag(RefusedFlag(world, character, appId));

        /// <summary>Anota la app para la que va a pedir permiso (se abre la carta).</summary>
        public static void AskPermission(World world, ContentDatabase content, Character character, string appId)
        {
            if (!NeedsPermission(world, content, character, Find(content, appId)) || Refused(world, character, appId))
            {
                throw new InvalidOperationException($"No hace falta o ya le dijeron que no a {appId} este año.");
            }

            ForgetPermission(character);
            character.SetFlag(PermissionFlagPrefix + appId);
        }

        /// <summary>La app para la que está pidiendo permiso, o null.</summary>
        public static string? PermissionApp(Character character) => FirstWithPrefix(character, PermissionFlagPrefix);

        /// <summary>Olvida el permiso pedido (respondió la carta o no se pudo abrir).</summary>
        public static void ForgetPermission(Character character)
        {
            foreach (string flag in character.Flags.Where(f => f.StartsWith(PermissionFlagPrefix, StringComparison.Ordinal)).ToList())
            {
                character.ClearFlag(flag);
            }
        }

        /// <summary>
        /// Su mamá o su papá decide: dice que sí con más probabilidad mientras más amable es
        /// (amabilidad / 200 sobre 0,3) y según cómo se lo pidió (<paramref name="points"/>: 10 = 10 %
        /// más). Estimación. Si dice que sí, se baja; si no, no se puede volver a pedir hasta otro
        /// cumpleaños. Queda en el diario (y su mensaje por Mensajito). Devuelve si dijo que sí.
        /// </summary>
        public static bool ResolvePermission(World world, ContentDatabase content, Character character, int points)
        {
            string? appId = PermissionApp(character);
            ForgetPermission(character);
            Character? parent = Supervisor(world, content, character);
            if (appId == null || parent == null || content.App(appId) is not AppDefinition app || Status(world, character, app) != AppStoreStatus.Available)
            {
                return false;
            }

            double chance = Math.Max(0.05, Math.Min(0.95, 0.3 + parent.Personality.Agreeableness / 200.0 + points / 100.0));
            GameRandom random = world.Random.Fork("vitrina.permiso." + character.Id + "." + world.Date.TotalWeeks);
            if (random.Chance(chance))
            {
                Install(content, character, app);
                world.WriteJournal(character.Id, PermissionYesJournal);
                return true;
            }

            character.SetFlag(RefusedFlag(world, character, appId));
            world.WriteJournal(character.Id, PermissionNoJournal);
            return false;
        }

        // ---- Idea 2: reseñas con cara de tu gente ----

        /// <summary>
        /// Las estrellas que le pone una persona de tu gente a la app, según cómo es (estimación del
        /// juego, sin cifras): a quien es sociable le gustan las redes y a quien es más ordenado, las
        /// apps de plata; a quien se angustia fácil, las citas y la bolsa le gustan menos; y las redes
        /// les gustan menos a los mayores de 35.
        /// </summary>
        public static int ReviewStars(World world, Character person, AppDefinition app)
        {
            Personality p = person.Personality;
            int age = person.AgeInYears(world.Date);
            double stars = 3;
            if (app.Disconnects || (app.Social && app.Id != ChatSystem.AppId))
            {
                stars += (p.Extraversion - 50) / 25.0 + (p.Openness - 50) / 50.0 - Math.Max(0, age - 35) / 15.0;
            }
            else if (app.Social)
            {
                stars += 0.5 + (p.Extraversion - 50) / 40.0 - Math.Max(0, age - 50) / 25.0;
            }
            else if (app.MinAge >= 18 && app.Requirement.Length == 0)
            {
                stars += (p.Extraversion - 50) / 25.0 - (p.Neuroticism - 50) / 25.0;
            }
            else if (app.Requirement == AccountRequirement)
            {
                stars += (p.Conscientiousness - 50) / 25.0 - (p.Neuroticism - 50) / 40.0 + (app.MinAge >= 18 ? (p.Openness - 50) / 25.0 : 0);
            }
            else
            {
                stars += (p.Conscientiousness - 50) / 30.0 - (p.Neuroticism - 50) / 30.0;
            }

            return (int)Math.Max(1, Math.Min(5, Math.Round(stars, MidpointRounding.AwayFromZero)));
        }

        // ---- Idea 4: la app falsa casi igual ----

        /// <summary>El momento de abrir la app falsa que acabas de bajar (te pide tu RUT y tu clave).</summary>
        public const string FakeEventId = "evento.vitrina.app_falsa";

        /// <summary>La app falsa que bajó, mientras decide en la carta: "vitrina.falsa.pide.app.banco_falso".</summary>
        public const string FakeAskedPrefix = "vitrina.falsa.pide.";

        /// <summary>Ya pasó por esa app falsa (la borró, la denunció o cayó): no vuelve a aparecer.</summary>
        public static string FakeSeenFlag(string appId) => "vitrina.falsa_vista." + appId;

        /// <summary>Marca de víctima: le dio su clave a una app falsa (para el módulo de Justicia).</summary>
        public const string FakeVictimFlag = "victima.app_falsa";

        /// <summary>Línea del diario cuando la app falsa le vacía la cuenta (llega el correo del banco).</summary>
        public const string FakeStolenJournal = "diario.vitrina.app_falsa_robo";

        /// <summary>Línea del diario cuando revisa quién la publicó y avisa al banco.</summary>
        public const string FakeWarnedJournal = "diario.vitrina.app_falsa_aviso";

        /// <summary>La semilla del momento de la denuncia, la semana después del robo.</summary>
        public const string FakeSeedId = "semilla.vitrina.app_falsa";

        /// <summary>El detalle del movimiento en la cartola.</summary>
        public const string FakeMovementDetail = "fraude.app_falsa";

        /// <summary>
        /// La app falsa que aparece hoy en Vitrina, o null. Aparece si cumples lo que pide la real (la cuenta en
        /// el banco), no tienes la real y no la has visto antes, con su probabilidad de cada año (el mismo azar
        /// todo el año, sin gastar el de la partida).
        /// </summary>
        public static AppDefinition? VisibleFake(World world, ContentDatabase content, Character character)
        {
            if (character.Phone == null || !character.IsAlive)
            {
                return null;
            }

            foreach (AppDefinition fake in content.Apps.Where(a => a.Imitates.Length > 0).OrderBy(a => a.Id, StringComparer.Ordinal))
            {
                AppDefinition? real = content.App(fake.Imitates);
                if (real == null || character.Phone.Has(real.Id) || character.HasFlag(FakeSeenFlag(fake.Id))
                    || (real.Requirement == AccountRequirement && character.Account == null)
                    || character.AgeInYears(world.Date) < real.MinAge)
                {
                    continue;
                }

                if (FakeApp(character) == fake.Id
                    || world.Random.Fork("vitrina.falsa." + character.Id + "." + fake.Id + "." + world.Date.Year).Chance(fake.FakeYearlyChance))
                {
                    return fake;
                }
            }

            return null;
        }

        /// <summary>
        /// El nombre casi igual: la última "l" pasa a "i" ("Banco Nacional" → "Banco Nacionai"); si no tiene,
        /// la última "o" pasa a cero. Así se engaña de verdad: a la pasada se lee igual.
        /// </summary>
        public static string FakeName(string realName)
        {
            int l = realName.LastIndexOf('l');
            if (l >= 0)
            {
                return realName.Substring(0, l) + "i" + realName.Substring(l + 1);
            }

            int o = realName.LastIndexOf('o');
            return o >= 0 ? realName.Substring(0, o) + "0" + realName.Substring(o + 1) : realName + ".";
        }

        /// <summary>La app falsa que bajó y que está por abrir (la carta), o null.</summary>
        public static string? FakeApp(Character character) => FirstWithPrefix(character, FakeAskedPrefix);

        /// <summary>Baja la app falsa: no se instala como las demás, se abre al tiro y pide tu clave (la carta).</summary>
        public static void DownloadFake(World world, ContentDatabase content, Character character, string appId)
        {
            if (VisibleFake(world, content, character)?.Id != appId)
            {
                throw new InvalidOperationException($"La app falsa {appId} no está en Vitrina.");
            }

            ForgetFake(character);
            character.SetFlag(FakeAskedPrefix + appId);
        }

        /// <summary>Olvida la app falsa pedida (la carta no se pudo abrir).</summary>
        public static void ForgetFake(Character character)
        {
            foreach (string flag in character.Flags.Where(f => f.StartsWith(FakeAskedPrefix, StringComparison.Ordinal)).ToList())
            {
                character.ClearFlag(flag);
            }
        }

        /// <summary>
        /// Lo que pasa con la app falsa: 'clave' (le das tu RUT y tu clave: transfieren lo que alcanzan, como en
        /// el robo de la noche, y la semana siguiente decides si denuncias), 'revisar' (ves que no es de tu banco,
        /// la borras, avisas y bajas la verdadera) o 'borrar' (la borras sin más). Después ya no aparece.
        /// </summary>
        public static void ResolveFake(World world, ContentDatabase content, Character character, string how)
        {
            string? appId = FakeApp(character);
            ForgetFake(character);
            if (appId == null || content.App(appId) is not AppDefinition fake)
            {
                return;
            }

            character.SetFlag(FakeSeenFlag(appId));
            if (how == "clave")
            {
                Content.FraudDefinition? fraud = Night.FraudRules.Of(content, character);
                if (fraud != null && character.Account != null && character.Money > 0)
                {
                    decimal amount = Math.Min(character.Money, Night.FraudRules.Today(world, character, fraud.Transfer));
                    character.Move(world.Date, Night.FraudRules.TransferMovement, -amount, FakeMovementDetail);
                }

                character.SetFlag(FakeVictimFlag);
                world.WriteJournal(character.Id, FakeStolenJournal);
                if (!world.Seeds.OpenFor(character.Id).Any(s => s.TypeId == FakeSeedId))
                {
                    world.Seeds.Plant(content.GetSeedType(FakeSeedId).ToSeedDefinition(content), character.Id, world.Date, character.AgeInYears(world.Date), null);
                }
            }
            else if (how == "revisar")
            {
                world.WriteJournal(character.Id, FakeWarnedJournal);
                if (content.App(fake.Imitates) is AppDefinition real && Status(world, character, real) == AppStoreStatus.Available
                    && Supervisor(world, content, character) == null)
                {
                    Install(content, character, real);
                }
            }
        }

        // ---- Idea 5: la app pide permisos ----

        /// <summary>El momento de los permisos al abrir la app por primera vez.</summary>
        public const string PermissionsEventId = "evento.vitrina.permisos";

        /// <summary>La app que está pidiendo permisos, mientras decide: "vitrina.permisos.pide.app.instante".</summary>
        public const string PermissionsAskedPrefix = "vitrina.permisos.pide.";

        /// <summary>Ya respondió los permisos de esa app.</summary>
        public static string PermissionsAnsweredFlag(string appId) => "vitrina.permisos." + appId;

        /// <summary>Le dio su ubicación a una app: si publica las vacaciones, se sabe que su casa está sola.</summary>
        public const string LocationFlag = "permiso.ubicacion";

        /// <summary>Le dio sus contactos a una app.</summary>
        public const string ContactsFlag = "permiso.contactos";

        /// <summary>Le negó las fotos a esa app: no puede subir ninguna.</summary>
        public static string NoPhotosFlag(string appId) => "permiso.sin_fotos." + appId;

        /// <summary>Si la app tiene que pedir permisos al abrirla (la tiene, pide algo y todavía no respondió).</summary>
        public static bool NeedsAppPermissions(ContentDatabase content, Character character, string appId) =>
            character.Phone != null && character.Phone.Has(appId) && content.App(appId) is AppDefinition app
            && app.Permissions.Count > 0 && !character.HasFlag(PermissionsAnsweredFlag(appId));

        /// <summary>Anota la app que pide permisos (se abre la carta).</summary>
        public static void AskAppPermissions(ContentDatabase content, Character character, string appId)
        {
            if (!NeedsAppPermissions(content, character, appId))
            {
                throw new InvalidOperationException($"{appId} no tiene permisos que pedir.");
            }

            ForgetAppPermissions(character);
            character.SetFlag(PermissionsAskedPrefix + appId);
        }

        /// <summary>La app que está pidiendo permisos, o null.</summary>
        public static string? PermissionsApp(Character character) => FirstWithPrefix(character, PermissionsAskedPrefix);

        /// <summary>Olvida la app que pedía permisos (la carta no se pudo abrir).</summary>
        public static void ForgetAppPermissions(Character character)
        {
            foreach (string flag in character.Flags.Where(f => f.StartsWith(PermissionsAskedPrefix, StringComparison.Ordinal)).ToList())
            {
                character.ClearFlag(flag);
            }
        }

        /// <summary>
        /// Responde los permisos: 'todo' (ubicación, contactos y fotos), 'fotos' (solo fotos) o 'nada' (sin
        /// fotos no puede subir ninguna a esa app). No se vuelve a preguntar.
        /// </summary>
        public static void AnswerAppPermissions(ContentDatabase content, Character character, string how)
        {
            string? appId = PermissionsApp(character);
            ForgetAppPermissions(character);
            if (appId == null || content.App(appId) is not AppDefinition app)
            {
                return;
            }

            character.SetFlag(PermissionsAnsweredFlag(appId));
            if (how == "todo")
            {
                if (app.Permissions.Contains("ubicacion"))
                {
                    character.SetFlag(LocationFlag);
                }

                if (app.Permissions.Contains("contactos"))
                {
                    character.SetFlag(ContactsFlag);
                }
            }
            else if (how == "nada" && app.Permissions.Contains("fotos"))
            {
                character.SetFlag(NoPhotosFlag(appId));
            }
        }

        /// <summary>
        /// Borra lo que respondiste en los permisos de esa app (desde su ficha): la próxima vez que la abras
        /// te los vuelve a pedir. La ubicación y los contactos que le habías dado se le quitan.
        /// </summary>
        public static void ResetAppPermissions(ContentDatabase content, Character character, string appId)
        {
            if (!character.HasFlag(PermissionsAnsweredFlag(appId)) || content.App(appId) is not AppDefinition app)
            {
                return;
            }

            character.ClearFlag(PermissionsAnsweredFlag(appId));
            character.ClearFlag(NoPhotosFlag(appId));
            if (app.Permissions.Contains("ubicacion"))
            {
                character.ClearFlag(LocationFlag);
            }

            if (app.Permissions.Contains("contactos"))
            {
                character.ClearFlag(ContactsFlag);
            }
        }

        private static string? FirstWithPrefix(Character character, string prefix) =>
            character.Flags.Where(f => f.StartsWith(prefix, StringComparison.Ordinal)).Select(f => f.Substring(prefix.Length)).OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault();

        /// <summary>Baja la app poniendo que nació antes. Deja la marca <see cref="LiedFlag"/>.</summary>
        public static void DownloadLying(World world, ContentDatabase content, Character character, string appId)
        {
            AppDefinition app = Find(content, appId);
            if (!CanLie(world, content, character, app))
            {
                throw new InvalidOperationException($"No hace falta o no se puede mentir la edad en {appId}.");
            }

            Install(content, character, app);
            character.SetFlag(LiedFlag);
            character.SetFlag(LiedAppFlag(app.Id));
        }

        /// <summary>
        /// Las apps que bajó mintiendo y que todavía tiene sin la edad que piden. Las que le
        /// instalaron sus papás (Mensajito con su primer celular) no cuentan.
        /// </summary>
        public static IReadOnlyList<string> UnderageApps(World world, ContentDatabase content, Character character)
        {
            if (character.Phone == null)
            {
                return Array.Empty<string>();
            }

            int age = character.AgeInYears(world.Date);
            return character.Phone.Apps
                .Where(id => character.HasFlag(LiedAppFlag(id)) && content.App(id) is AppDefinition app && age < app.MinAge)
                .ToList();
        }

        /// <summary>Borra las apps que tiene sin la edad (te cierran la cuenta o tus papás te la hacen borrar).</summary>
        public static void RemoveUnderageApps(World world, ContentDatabase content, Character character)
        {
            foreach (string appId in UnderageApps(world, content, character))
            {
                character.Phone!.Uninstall(appId);
                character.ClearFlag(LiedAppFlag(appId));
            }
        }

        /// <summary>Motivo: tu banco te pidió bajar su app al abrir la cuenta.</summary>
        public const string BankReason = "vitrina.motivo.banco";

        /// <summary>Motivo: estás buscando trabajo y los avisos están en el portal.</summary>
        public const string JobPortalReason = "vitrina.motivo.portal";

        /// <summary>Motivo: ya tienes edad para buscar casa en la app de casas.</summary>
        public const string HomesReason = "vitrina.motivo.casas";

        /// <summary>Motivo: tienes cuenta y edad para invertir en la bolsa.</summary>
        public const string MarketReason = "vitrina.motivo.mercado";

        /// <summary>Motivo: tu gente ya la usa.</summary>
        public const string PeopleReason = "vitrina.motivo.tu_gente";

        /// <summary>
        /// "Para ti" (la vida te avisa y tú la bajas, 12-12-2026): las apps que se pueden bajar ya y
        /// que tu vida te pide. Las de tu vida (banco, portal, casas, Mercado) aparecían solas en el
        /// celular antes de Vitrina; ahora te avisan y tú las bajas. Fuera de las de fábrica, nada se
        /// instala solo.
        /// </summary>
        public static IReadOnlyList<AppSuggestion> Suggestions(World world, ContentDatabase content, Character character)
        {
            var suggestions = new List<AppSuggestion>();
            if (character.Phone == null || !character.IsAlive)
            {
                return suggestions;
            }

            void Add(string appId, string reason, bool fromLife)
            {
                AppDefinition? app = content.App(appId);
                if (app != null && suggestions.All(s => s.AppId != appId) && Status(world, character, app) == AppStoreStatus.Available)
                {
                    // La que borraste no vuelve a pedirte que la bajes: sigue en "Para ti", pero sin aviso.
                    suggestions.Add(new AppSuggestion(appId, reason, fromLife && !character.HasFlag(DeletedFlag(appId))));
                }
            }

            if (character.Account != null)
            {
                Add(BankAppId, BankReason, true);
            }

            JobPortalDefinition? jobPortal = Economy.JobPortalRules.Definition(content, character);
            if (jobPortal != null && character.HasFlag(Economy.JobSearchRules.SearchingFlag))
            {
                Add(jobPortal.AppId, JobPortalReason, true);
            }

            int age = character.AgeInYears(world.Date);
            PurchaseTermsDefinition? terms = Economy.PurchaseRules.Terms(content, character);
            if (terms != null && age >= terms.AppAge)
            {
                Add(terms.AppId, HomesReason, true);
            }

            StockMarketDefinition? market = Economy.StockMarketRules.For(content, character);
            if (market != null && age >= market.MinAge)
            {
                Add(Economy.StockMarketRules.AppId, MarketReason, true);
            }

            foreach (AppDefinition app in Catalog(content).Where(a => a.Social))
            {
                Add(app.Id, PeopleReason, false);
            }

            return suggestions;
        }

        /// <summary>El momento de crear la cuenta mintiendo la edad (la carta al centro).</summary>
        public const string LieEventId = "evento.vitrina.mentir_edad";

        /// <summary>
        /// La marca de la app que el jugador quiere bajar sin tener la edad, mientras decide en la
        /// carta: "vitrina.pide.app.instante". Se borra al responder.
        /// </summary>
        public const string AskedFlagPrefix = "vitrina.pide.";

        /// <summary>La app que pidió bajar sin tener la edad (mientras decide), o null.</summary>
        public static string? AskedApp(Character character) => FirstWithPrefix(character, AskedFlagPrefix);

        /// <summary>
        /// La app de la que habla la carta de Vitrina que está abierta (mentir la edad, pedir permiso o
        /// un mes sin ella): su nombre va en {app} y su logo arriba de la carta. Null si ninguna.
        /// </summary>
        public static string? CardApp(Character character) =>
            AskedApp(character) ?? PermissionApp(character) ?? FakeApp(character) ?? PermissionsApp(character) ?? DisconnectedApp(character);

        /// <summary>Anota la app que quiere bajar sin la edad (borra cualquier otra pedida antes).</summary>
        public static void Ask(World world, ContentDatabase content, Character character, string appId)
        {
            if (!CanLie(world, content, character, Find(content, appId)))
            {
                throw new InvalidOperationException($"No hace falta o no se puede mentir la edad en {appId}.");
            }

            ForgetAsked(character);
            character.SetFlag(AskedFlagPrefix + appId);
        }

        /// <summary>Olvida la app pedida (respondió la carta o no se pudo abrir).</summary>
        public static void ForgetAsked(Character character)
        {
            foreach (string flag in character.Flags.Where(f => f.StartsWith(AskedFlagPrefix, StringComparison.Ordinal)).ToList())
            {
                character.ClearFlag(flag);
            }
        }

        private static AppDefinition Find(ContentDatabase content, string appId) =>
            content.App(appId) ?? throw new ArgumentException($"La app {appId} no existe.", nameof(appId));
    }
}
