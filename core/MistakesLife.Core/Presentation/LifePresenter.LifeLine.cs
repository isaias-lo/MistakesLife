using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La línea de tu vida (D15-5d, idea 15 aprobada por Isaias el 05-12-2026): tus hitos
    /// ordenados por edad. Cada hito es el título de un año de tu diario (lo que más pesó ese
    /// año, ver <see cref="Chapter"/>), y aparece también cuando vuelve algo que hiciste antes
    /// (una semilla que despierta), con su palabra: "Vuelve un error". Nada se inventa: todo sale
    /// de tu diario y de tus decisiones. Se mide por edad y año, nunca por día.
    /// </summary>
    public sealed partial class LifePresenter
    {
        public const string LineMilestone = "hito";
        public const string LineError = "error";
        public const string LineGood = "bueno";
        public const string LineBack = "vuelve";

        /// <summary>La línea de tu vida, del nacimiento a hoy.</summary>
        public LifeLineView LifeLine()
        {
            World world = Session.World;
            Character player = world.Player;
            var entries = new List<(int Week, LifeLineEntryView Entry)>();

            // Un hito por año: el título de su capítulo, si ese año tuvo uno.
            var used = new HashSet<string>(StringComparer.Ordinal);
            string? lastPhoto = null;
            for (int year = player.BirthDate.Year; year <= world.Date.Year; year++)
            {
                ChapterTitleDefinition? title = BestTitle(year, used, out JournalEntry? best, out Character? person);
                if (title == null || best == null)
                {
                    continue;
                }

                used.Add(T(title.TitleKey));

                // La foto de ese año (idea 26). Si es el mismo lugar con la misma persona que la foto
                // anterior, no se repite: la línea no se llena de fotos iguales.
                YearPhotoView? photo = YearPhoto(year);
                string? place = photo == null ? null : photo.Scene == null ? photo.Key
                    : photo.Scene.Shape + "|" + (photo.Scene.Companion?.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-");
                if (place != null && place == lastPhoto)
                {
                    photo = null;
                }
                else if (place != null)
                {
                    lastPhoto = place;
                }
                int age = Math.Max(0, player.AgeInYears(best.Date));
                entries.Add((best.Date.TotalWeeks, new LifeLineEntryView(year, age, age.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    WithPerson(T(title.TitleKey), person?.FirstName), LineMilestone, string.Empty, string.Empty, photo) { App = AppMark(best.TextKey) }));
            }

            // Lo que volvió de tu pasado: cada semilla tuya que despertó, con la decisión de donde viene.
            foreach (Seed seed in world.Seeds.All.Where(s => s.OwnerId == player.Id && s.AwakenedDate != null && s.Origin != null
                && s.PlantedDate >= player.BirthDate))
            {
                SeedOriginView? origin = OriginOf(seed);
                if (origin == null)
                {
                    continue;
                }

                GameDate woke = seed.AwakenedDate!.Value;
                int age = Math.Max(0, player.AgeInYears(woke));
                string kind = seed.Polarity == SeedPolarity.Negative ? LineError : seed.Polarity == SeedPolarity.Positive ? LineGood : LineBack;
                int plantedAge = Math.Max(0, player.AgeInYears(seed.PlantedDate));
                string detail = plantedAge == age ? T("ui.vida_linea.de_este_ano") : Text("ui.vida_linea.de_cuando", plantedAge);
                entries.Add((woke.TotalWeeks, new LifeLineEntryView(woke.Year, age, age.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    origin.Choice ?? origin.Moment, kind, T("ui.vida_linea.etiqueta." + kind), detail)));
            }

            entries.AddRange(NightStops(world, player));

            // La línea siempre parte en tu nacimiento, aunque ese año no tenga título.
            if (!entries.Any(e => e.Entry.Age == 0 && e.Entry.Kind == LineMilestone))
            {
                entries.Add((player.BirthDate.TotalWeeks - 1, new LifeLineEntryView(player.BirthDate.Year, 0, "0", T("ui.vida_linea.naciste"), LineMilestone, string.Empty, string.Empty)));
            }

            int now = player.AgeInYears(world.Date);
            return new LifeLineView(T("ui.vida_linea.titulo"), Text("ui.vida_linea.rango", Math.Max(0, now)),
                entries.OrderBy(e => e.Week).Select(e => e.Entry).ToList(), T("ui.vida_linea.toca"));
        }
    
        /// <summary>
        /// El sello de Tu vida (idea 14 de los logos): la app donde pasó esa línea del diario, según los
        /// comienzos de clave de cada app en sus paquetes (<see cref="AppDefinition.JournalPrefixes"/>). La
        /// del banco lleva la marca de tu banco. Null si no pasó en una app.
        /// </summary>
        public AppMarkView? AppMark(string journalKey)
        {
            AppDefinition? app = null;
            int longest = 0;
            foreach (AppDefinition candidate in Session.Content.Apps)
            {
                foreach (string prefix in candidate.JournalPrefixes)
                {
                    if (prefix.Length > longest && journalKey.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        app = candidate;
                        longest = prefix.Length;
                    }
                }
            }

            if (app == null)
            {
                return null;
            }

            string brand = app.Id == AppView.BankAppId ? Session.World.Player.Account?.BankId ?? string.Empty : string.Empty;
            return new AppMarkView(app.Id, brand);
        }

        /// <summary>La causa de la consulta que viene de salir mucho de noche (salud/ficha.json de base).</summary>
        public const string NightsCause = "causa.noches_afuera";

        /// <summary>
        /// Las noches que marcaron algo (pedido de Isaias del 11-12-2026, en vez de la página "Tus
        /// noches"): el robo, la caída, el fraude, el seguro, el juicio y lo que dijo tu médica de tus
        /// salidas, como paradas de tu vida con su mes. Las salidas comunes quedan solo en el capítulo del año.
        /// </summary>
        private IEnumerable<(int Week, LifeLineEntryView Entry)> NightStops(World world, Character player)
        {
            string tag = T("ui.vida_linea.etiqueta.noche");

            // Una parada por año: la noche que lo empezó (el robo, la caída) y, debajo, cómo terminó
            // (el banco devolvió, el seguro no pagó). Así un robo con su fraude y su reclamo es una
            // sola parada, no cuatro.
            foreach (IGrouping<int, JournalEntry> year in world.Journal.Where(j => j.CharacterId == player.Id && IsNightStop(j.TextKey)).GroupBy(j => j.Date.Year))
            {
                JournalEntry first = year.First();
                JournalEntry last = year.Last();
                string kind = KindOf(last.TextKey);
                bool good = year.All(j => GoodNight(KindOf(j.TextKey)));
                int age = Math.Max(0, player.AgeInYears(first.Date));
                string detail = last == first ? MonthLabel(first.Date) : MonthLabel(first.Date) + " · " + T(last.TextKey);
                yield return (first.Date.TotalWeeks, new LifeLineEntryView(first.Date.Year, age, age.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    T(first.TextKey), good ? LineGood : (GoodNight(kind) ? LineBack : LineError), tag, detail));
            }

            // Lo que dijo tu médica de tus salidas: la primera vez de cada año, no cada consulta.
            var years = new HashSet<int>();
            foreach (Health.MedicalEntry medical in player.MedicalRecord.Where(m => m.Causes.Contains(NightsCause)))
            {
                if (!years.Add(medical.Date.Year))
                {
                    continue;
                }

                int age = Math.Max(0, player.AgeInYears(medical.Date));
                yield return (medical.Date.TotalWeeks, new LifeLineEntryView(medical.Date.Year, age, age.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Text("ui.vida_linea.medica", T(NightsCause)), LineError, tag, MonthLabel(medical.Date)));
            }
        }

        private static string KindOf(string key) => key.Substring(key.LastIndexOf('.') + 1);

        /// <summary>Lo que terminó bien después de una noche: el seguro pagó o el banco devolvió.</summary>
        private static bool GoodNight(string kind) => kind == "seguro_cubre" || kind == "fraude_devuelto" || kind == "fraude_ganado";

        /// <summary>Si una línea del diario es de una noche que marcó algo (no una salida común).</summary>
        private static bool IsNightStop(string key) =>
            key.StartsWith("diario.", StringComparison.Ordinal) && key.Contains(".noche.") && !key.EndsWith(".cierre", StringComparison.Ordinal);

        /// <summary>
        /// La foto de un año (D15-6g, idea 26): el lugar del momento que más lo marcó, en 3D, contigo
        /// y su persona con la edad que tenían ese año. Null si ese año no pasó nada con lugar, o si
        /// pasó en tu sala de clases (que no tiene un modelo del lugar entero): no se inventa una foto.
        /// Un año en la pega se ve en la sala de reuniones de la empresa.
        /// </summary>
        public YearPhotoView? YearPhoto(int year)
        {
            MomentSceneView? scene = LivedScene(Chapter(year));
            World world = Session.World;

            // El año que pusiste tu casa en arriendo (idea 9 de D7b-3b-2): tu casa con el letrero de la app,
            // si ese año no hubo un momento con alguien fuera de casa.
            if ((scene == null || scene.Scene == MomentSceneView.Home) && SignPhoto(world, year) is YearPhotoView sign)
            {
                return sign;
            }

            return scene == null ? null : PhotoOfScene(scene, year);
        }

        /// <summary>
        /// La foto de una escena de ese año: el lugar con tu figura y la de tu persona con la edad que
        /// tenían. Null si el lugar no tiene un modelo entero (la sala de clases).
        /// </summary>
        private YearPhotoView? PhotoOfScene(MomentSceneView scene, int year)
        {
            World world = Session.World;
            string? shape = scene.Scene == MomentSceneView.Out && scene.Outing != null ? scene.Outing.Shape
                : scene.Scene == MomentSceneView.Home || scene.Scene == MomentSceneView.Visit ? HomePhotoShape
                : scene.Scene == MomentSceneView.Section && scene.Place?.Workplace != null ? WorkPhotoShape
                : null;
            if (shape == null)
            {
                return null;
            }

            int yearsAgo = Math.Max(0, world.Date.Year - year);
            Character? companion = scene.PersonId.HasValue && world.TryGetCharacter(scene.PersonId.Value, out Character? found) ? found : null;
            var outing = new OutingView(scene.Outing?.PlaceId ?? HomePhotoShape, shape, scene.Caption,
                MemberYearsAgo(world.Player, true, yearsAgo), companion == null ? null : MemberYearsAgo(companion, false, yearsAgo));
            return new YearPhotoView(outing, scene.Caption);
        }

        /// <summary>Tu casa con el letrero del arriendo, si ese año la publicaste (y todavía es tuya).</summary>
        private YearPhotoView? SignPhoto(World world, int year)
        {
            Character player = world.Player;
            OwnedHome? home = player.Home;
            if (home == null || !world.Journal.Any(e => e.CharacterId == player.Id && e.Date.Year == year && e.TextKey == HomeRentalRules.ApplicantsJournal))
            {
                return null;
            }

            CountryDefinition? country = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId);
            string brand = country?.Economy?.Housing?.Purchase?.Brand ?? "mitecho";
            var house = new HousePhotoView(home.TypeId, HousingRules.FormOf(Session.Content, player, home.TypeId), HousingClass(player, home.TypeId), "letrero." + brand);
            return new YearPhotoView(house, Text("ui.vida_linea.foto_letrero", T(home.CommuneId)));
        }

        /// <summary>La forma de una casa por dentro ("salida.casa"), para la foto de un año que pasó en casa.</summary>
        public const string HomePhotoShape = "casa";

        /// <summary>La forma de la pega para la foto ("salida.sala_reuniones": la sala de la empresa).</summary>
        public const string WorkPhotoShape = "sala_reuniones";

        /// <summary>Una figura con la edad que tenía hace unos años (en la foto de ese año).</summary>
        private HomeMemberView MemberYearsAgo(Character character, bool isPlayer, int yearsAgo, string relation = "")
        {
            HomeMemberView now = Member(character, relation, isPlayer);
            int age = Math.Max(0, now.AgeInYears - yearsAgo);
            return new HomeMemberView(now.Id, now.Name, now.Relation, age, StageOf(age), now.IsFemale, isPlayer, now.Happiness) { Face = now.Face };
        }
    }
}
