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

            // La app falsa casi igual (idea 4): sale justo al lado de la de tu banco, como en una tienda real.
            if (AppStoreRules.VisibleFake(world, Session.Content, player) is AppDefinition fake)
            {
                int real = all.FindIndex(a => a.AppId == fake.Imitates);
                all.Insert(real < 0 ? 0 : real + 1, FakeVitrinaApp(fake));
            }

            // Las pastillas de Categorías (apps del celular, PR 1): solo las que tienen alguna app.
            var categories = all.Where(a => a.Category.Length > 0).Select(a => a.Category).Distinct()
                .Select(c => new VitrinaCategoryView(c, T(CategoryKey(c)))).ToList();
            return new VitrinaView(
                player.AgeInYears(world.Date),
                forYou,
                all)
            {
                Categories = categories,
            };
        }

        /// <summary>
        /// La ficha de la app falsa: el nombre de tu banco con una letra cambiada, el logo casi igual,
        /// y solo pide celular (la de verdad pide la cuenta). Sin caras ni reseñas de tu gente.
        /// </summary>
        private VitrinaAppView FakeVitrinaApp(AppDefinition fake)
        {
            Character player = Session.World.Player;
            string brand = fake.Imitates == AppStoreRules.BankAppId ? player.Account?.BankId ?? string.Empty : string.Empty;
            string realName = brand.Length > 0 ? T(brand) : T(fake.Imitates);
            var requirements = new List<VitrinaRequirementView> { new VitrinaRequirementView(T("vitrina.pide.celular"), true) };
            return new VitrinaAppView(fake.Id, AppStoreRules.FakeName(realName), brand, T(fake.Id + ".vitrina"), AppStoreStatus.Available,
                T("vitrina.estado.bajar"), string.Empty, requirements, new List<HomeMemberView>(), false, false)
            {
                Imitates = fake.Imitates,
                // Se esconde entre las de su categoría, como la de verdad (idea 15 del 27-12: casi igual).
                Category = Session.Content.App(fake.Imitates)?.Category ?? string.Empty,
                CategoryLabel = Session.Content.App(fake.Imitates)?.Category is string category && category.Length > 0 ? T(CategoryKey(category)) : string.Empty,
            };
        }

        /// <summary>
        /// Baja la app falsa (<see cref="VitrinaAppView.IsFake"/>): no se instala, se abre al tiro y la carta
        /// al centro te pide tu clave. Devuelve si se abrió la carta.
        /// </summary>
        public bool DownloadFakeApp(string appId) => Session.DownloadFakeApp(appId);

        /// <summary>
        /// Antes de abrir una app por primera vez (idea 5): si pide permisos, se abre la carta al centro y
        /// devuelve true (cierra el celular); si no, false y la app se abre como siempre.
        /// </summary>
        public bool AskAppPermissions(string appId) => Session.AskAppPermissions(appId);

        /// <summary>Vuelve a preguntar los permisos de una app la próxima vez que la abras (desde su ficha).</summary>
        public void ResetAppPermissions(string appId) => AppStoreRules.ResetAppPermissions(Session.Content, Session.World.Player, appId);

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
            Character? supervisor = AppStoreRules.Supervisor(world, Session.Content, player);
            bool needsPermission = AppStoreRules.NeedsPermission(world, Session.Content, player, app);
            bool refused = needsPermission && AppStoreRules.Refused(world, player, app.Id);
            if (refused)
            {
                statusLabel = Text("vitrina.estado.dijo_que_no", T(supervisor!.Sex == Sex.Female ? "ui.momento.madre" : "ui.momento.padre"));
            }

            return new VitrinaAppView(app.Id, name, brand, T(app.Id + ".vitrina"), status, statusLabel, reason, requirements, people, AppStoreRules.CanLie(world, Session.Content, player, app), fromLife)
            {
                CanUninstall = AppStoreRules.CanUninstall(Session.Content, player, app.Id),
                NeedsPermission = needsPermission,
                Refused = refused,
                Parent = supervisor == null ? string.Empty : T(supervisor.Sex == Sex.Female ? "ui.momento.madre" : "ui.momento.padre"),
                ParentNote = supervisor == null ? string.Empty
                    : refused ? Text("ui.vitrina.dijo_que_no", age + 1)
                    : Text("ui.vitrina.control_parental", T(supervisor.Sex == Sex.Female ? "ui.momento.madre" : "ui.momento.padre"), ConsentAge(player)),
                UninstallNote = app.Disconnects ? T("ui.vitrina.borrar_red") : T("ui.vitrina.borrar_otra"),
                Reviews = Reviews(app),
                PermissionsNote = PermissionsNote(app),
                MinAge = app.MinAge,
                Category = app.Category,
                CategoryLabel = app.Category.Length > 0 ? T(CategoryKey(app.Category)) : string.Empty,
            };
        }

        /// <summary>La clave del nombre de una categoría de Vitrina ("vitrina.categoria.plata").</summary>
        public static string CategoryKey(string category) => "vitrina.categoria." + category;

        /// <summary>Qué permisos le diste a la app (idea 5), para su ficha; vacío si no pide o no has respondido.</summary>
        private string PermissionsNote(AppDefinition app)
        {
            Character player = Session.World.Player;
            if (app.Permissions.Count == 0 || !player.HasFlag(AppStoreRules.PermissionsAnsweredFlag(app.Id)))
            {
                return string.Empty;
            }

            string given = player.HasFlag(AppStoreRules.NoPhotosFlag(app.Id)) ? "nada"
                : app.Permissions.Contains("ubicacion") && player.HasFlag(AppStoreRules.LocationFlag) ? "todo"
                : "fotos";
            return T("ui.vitrina.permisos." + given);
        }

        private int ConsentAge(Character player) =>
            player.Residence != null && Session.Content.GetCountry(player.Residence.CountryId).TryGetLaw(AppStoreRules.ConsentLaw, out Scripting.Value law)
                ? (int)law.AsNumber(AppStoreRules.ConsentLaw)
                : 0;

        /// <summary>Cuántas reseñas de tu gente salen en la ficha de una app.</summary>
        public const int VitrinaReviews = 2;

        /// <summary>
        /// Reseñas con cara de tu gente (idea 2): la persona que más te quiere y, al lado, la que
        /// opina más distinto de ella (tu prima le pone 5 y tu mamá 2). Solo quienes tienen edad
        /// para usarla. Las estrellas salen de cómo es cada uno (<see cref="AppStoreRules.ReviewStars"/>).
        /// </summary>
        private IReadOnlyList<VitrinaReviewView> Reviews(AppDefinition app)
        {
            World world = Session.World;
            Character player = world.Player;
            int minAge = System.Math.Max(13, app.MinAge);
            var people = ChatSystem.Contacts(world, player)
                .Where(c => c.AgeInYears(world.Date) >= minAge)
                .OrderByDescending(c => RelationshipRules.Feelings(world, c, player).Affection)
                .ThenBy(c => c.Id)
                .Take(6)
                .Select(c => (Person: c, Stars: AppStoreRules.ReviewStars(world, c, app)))
                .ToList();
            if (people.Count == 0)
            {
                return new List<VitrinaReviewView>();
            }

            var chosen = new List<(Character Person, int Stars)> { people[0] };
            var other = people.Skip(1).OrderByDescending(p => System.Math.Abs(p.Stars - people[0].Stars)).FirstOrDefault();
            if (other.Person != null && VitrinaReviews > 1)
            {
                chosen.Add(other);
            }

            string key = "vitrina.resena." + app.Id.Substring("app.".Length) + ".";
            return chosen
                .Select(p => new VitrinaReviewView(
                    Member(p.Person, ContactRelation(player, p.Person), isPlayer: false),
                    p.Stars,
                    T(key + (p.Stars >= 4 ? "alta" : p.Stars == 3 ? "media" : "baja"))))
                .ToList();
        }

        /// <summary>Borra una app desde su ficha en Vitrina (<see cref="VitrinaAppView.CanUninstall"/>).</summary>
        public void UninstallApp(string appId) => Session.UninstallApp(appId);

        /// <summary>
        /// Con control parental (<see cref="VitrinaAppView.NeedsPermission"/>): se abre la carta para
        /// pedirle permiso a tu mamá o tu papá. Devuelve si se abrió.
        /// </summary>
        public bool AskParentForApp(string appId) => Session.AskParentForApp(appId);
    }
}
