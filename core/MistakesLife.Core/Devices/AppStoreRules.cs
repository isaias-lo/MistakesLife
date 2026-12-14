using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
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
            content.Apps.Where(a => a.Listed && !a.Preinstalled);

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

        /// <summary>Si puede mentir su edad para bajarla: le falta edad y la app no la revisa.</summary>
        public static bool CanLie(World world, Character character, AppDefinition app) =>
            !app.VerifiesAge && Status(world, character, app) == AppStoreStatus.TooYoung;

        /// <summary>Baja la app, si se puede.</summary>
        public static void Download(World world, ContentDatabase content, Character character, string appId)
        {
            AppDefinition app = Find(content, appId);
            AppStoreStatus status = Status(world, character, app);
            if (status != AppStoreStatus.Available)
            {
                throw new InvalidOperationException($"No se puede bajar {appId}: {status}.");
            }

            character.Phone!.Install(app.Id);
        }

        /// <summary>Baja la app poniendo que nació antes. Deja la marca <see cref="LiedFlag"/>.</summary>
        public static void DownloadLying(World world, ContentDatabase content, Character character, string appId)
        {
            AppDefinition app = Find(content, appId);
            if (!CanLie(world, character, app))
            {
                throw new InvalidOperationException($"No hace falta o no se puede mentir la edad en {appId}.");
            }

            character.Phone!.Install(app.Id);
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
                    suggestions.Add(new AppSuggestion(appId, reason, fromLife));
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
        public static string? AskedApp(Character character) =>
            character.Flags.Where(f => f.StartsWith(AskedFlagPrefix, StringComparison.Ordinal)).Select(f => f.Substring(AskedFlagPrefix.Length)).OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault();

        /// <summary>Anota la app que quiere bajar sin la edad (borra cualquier otra pedida antes).</summary>
        public static void Ask(World world, ContentDatabase content, Character character, string appId)
        {
            if (!CanLie(world, character, Find(content, appId)))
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
