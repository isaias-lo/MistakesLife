using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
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
            for (int year = player.BirthDate.Year; year <= world.Date.Year; year++)
            {
                ChapterTitleDefinition? title = BestTitle(year, used, out JournalEntry? best, out Character? person);
                if (title == null || best == null)
                {
                    continue;
                }

                used.Add(T(title.TitleKey));
                int age = Math.Max(0, player.AgeInYears(best.Date));
                entries.Add((best.Date.TotalWeeks, new LifeLineEntryView(year, age, age.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    WithPerson(T(title.TitleKey), person?.FirstName), LineMilestone, string.Empty, string.Empty)));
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

            // La línea siempre parte en tu nacimiento, aunque ese año no tenga título.
            if (!entries.Any(e => e.Entry.Age == 0 && e.Entry.Kind == LineMilestone))
            {
                entries.Add((player.BirthDate.TotalWeeks - 1, new LifeLineEntryView(player.BirthDate.Year, 0, "0", T("ui.vida_linea.naciste"), LineMilestone, string.Empty, string.Empty)));
            }

            int now = player.AgeInYears(world.Date);
            return new LifeLineView(T("ui.vida_linea.titulo"), Text("ui.vida_linea.rango", Math.Max(0, now)),
                entries.OrderBy(e => e.Week).Select(e => e.Entry).ToList(), T("ui.vida_linea.toca"));
        }
    }
}
