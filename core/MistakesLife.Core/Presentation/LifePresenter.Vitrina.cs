using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Vitrina, la tienda de apps del celular (parte 2, 13-12-2026): solo lee lo que dice
    /// <see cref="AppStoreRules"/> y le pasa las descargas al núcleo.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas caras de tu gente salen en una app ("Lo que usa tu gente": 2 o 3, en círculo).</summary>
        public const int VitrinaFaces = 3;

        /// <summary>Vitrina: "Para ti" y todas las apps con su ficha. Null si no tienes celular.</summary>
        public VitrinaView? Vitrina()
        {
            World world = Session.World;
            Character player = world.Player;
            if (player.Phone == null)
            {
                return null;
            }

            IReadOnlyList<AppSuggestion> suggestions = AppStoreRules.Suggestions(world, Session.Content, player);
            var forYou = suggestions.Select(s => VitrinaApp(Session.Content.App(s.AppId)!, T(s.ReasonKey), s.FromLife)).ToList();
            var all = AppStoreRules.Catalog(Session.Content)
                .Select(a => suggestions.FirstOrDefault(s => s.AppId == a.Id) is AppSuggestion s ? VitrinaApp(a, T(s.ReasonKey), s.FromLife) : VitrinaApp(a, string.Empty, false))
                .OrderBy(a => a.Status == AppStoreStatus.Available ? 0 : a.Status == AppStoreStatus.Installed ? 1 : 2)
                .ToList();
            return new VitrinaView(
                player.AgeInYears(world.Date),
                forYou,
                all);
        }

        /// <summary>Baja una app de Vitrina. Ver <see cref="VitrinaAppView.CanDownload"/>.</summary>
        public void DownloadApp(string appId) => Session.DownloadApp(appId);

        /// <summary>
        /// Quieres bajar una app sin tener la edad (<see cref="VitrinaAppView.CanLie"/>): se abre la carta al
        /// centro para decidir si pones que naciste antes. Devuelve si se abrió.
        /// </summary>
        public bool AskToLieForApp(string appId) => Session.AskToLieForApp(appId);

        private VitrinaAppView VitrinaApp(AppDefinition app, string reason, bool fromLife)
        {
            World world = Session.World;
            Character player = world.Player;
            int age = player.AgeInYears(world.Date);
            AppStoreStatus status = AppStoreRules.Status(world, player, app);

            var requirements = new List<VitrinaRequirementView> { new VitrinaRequirementView(T("vitrina.pide.celular"), player.Phone != null) };
            if (app.MinAge > 0)
            {
                requirements.Add(new VitrinaRequirementView(
                    age >= app.MinAge ? Text("vitrina.pide.edad", app.MinAge) : Text("vitrina.pide.edad_faltan", app.MinAge, age),
                    age >= app.MinAge));
            }

            if (app.Requirement == AppStoreRules.AccountRequirement)
            {
                requirements.Add(new VitrinaRequirementView(T(app.Id == AppStoreRules.BankAppId ? "vitrina.pide.cuenta_banco" : "vitrina.pide.cuenta"), player.Account != null));
            }

            string statusLabel = status switch
            {
                AppStoreStatus.Installed => T("vitrina.estado.la_tienes"),
                AppStoreStatus.TooYoung => Text("vitrina.estado.desde", app.MinAge),
                AppStoreStatus.NeedsAccount => T("vitrina.estado.pide_cuenta"),
                AppStoreStatus.NoPhone => T("vitrina.estado.sin_celular"),
                _ => T("vitrina.estado.bajar"),
            };

            // Lo que usa tu gente: solo 2 o 3 caras de quienes tienen edad para usarla (pedido de Isaias, 12-12-2026).
            var people = new List<HomeMemberView>();
            if (app.Social)
            {
                people = ChatSystem.Contacts(world, player)
                    .Where(c => c.AgeInYears(world.Date) >= app.MinAge)
                    .OrderByDescending(c => RelationshipRules.Feelings(world, c, player).Affection)
                    .ThenBy(c => c.Id)
                    .Take(VitrinaFaces)
                    .Select(c => Member(c, ContactRelation(player, c), isPlayer: false))
                    .ToList();
            }

            JobPortalDefinition? portal = JobPortalRules.Definition(Session.Content, player);
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            string brand = app.Id == AppStoreRules.BankAppId ? player.Account?.BankId ?? string.Empty
                : portal != null && app.Id == portal.AppId ? portal.Brand
                : terms != null && app.Id == terms.AppId ? terms.Brand
                : string.Empty;
            string name = app.Id == AppStoreRules.BankAppId && brand.Length > 0 ? T(brand) : T(app.Id);
            return new VitrinaAppView(app.Id, name, brand, T(app.Id + ".vitrina"), status, statusLabel, reason, requirements, people, AppStoreRules.CanLie(world, player, app), fromLife);
        }
    }
}
