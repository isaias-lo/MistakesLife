using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu plata tiene historia" (herencia F2c-2b, boceto C aprobado por Isaias el 06-12-2026). Ver
    /// <see cref="MoneyStoryView"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Lo que anota el diario cuando tus papás se separan (familias F2a).</summary>
        public const string ParentsSplitJournal = "diario.familia.separacion_papas";

        /// <summary>
        /// La historia de la plata que heredaste siendo menor de edad, o null si no heredaste nada antes de los 18
        /// (entonces tu vida empieza en cero y no hay nada que explicar).
        /// </summary>
        public MoneyStoryView? MoneyStory()
        {
            World world = Session.World;
            Character player = world.Player;
            List<int> held = Enumerable.Range(0, player.Inheritances.Count)
                .Where(i => player.Inheritances[i].HeldUntilAdult && player.Inheritances[i].YourShare > 0)
                .ToList();
            if (held.Count == 0)
            {
                return null;
            }

            GameDate adult = player.BirthDate.AddWeeks(InheritanceSettlement.AdultAge * GameDate.WeeksPerYear);
            bool delivered = player.HeldInheritance <= 0 && world.Date >= adult;
            double nowIndex = player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            decimal amount = held.Select(i => player.Inheritances[i])
                .Sum(r => r.PriceIndex > 0 ? r.YourShare * (decimal)(nowIndex / r.PriceIndex) : r.YourShare);

            var stops = new List<(GameDate Date, MoneyStoryLineView Line)>();

            // La separación de tus papás, si pasó antes de los 18: explica con quién creciste y quién administró lo tuyo.
            JournalEntry? split = world.Journal.FirstOrDefault(j => j.CharacterId == player.Id && j.TextKey == ParentsSplitJournal && j.Date < adult);
            if (split != null)
            {
                stops.Add((split.Date, Stop(player, split.Date, T("ui.plata_historia.separacion"), null)));
            }

            foreach (int index in held)
            {
                InheritanceRecord record = player.Inheritances[index];
                Character? deceased = Find(record.DeceasedId);
                string who = deceased == null ? string.Empty : KinAndName(player, deceased);
                bool chosen = record.ChosenId == player.Id || record.Will?.FreeToId == player.Id;

                // El testamento firmado en vida (idea 18), si te eligió a ti: el momento en que se decidió tu plata.
                if (chosen && record.Will != null && record.Will.Date < record.Date && record.Will.Date >= player.BirthDate)
                {
                    string place = T("ui.plata_historia.testamento." + (record.Will.Form.Length > 0 ? record.Will.Form : "notaria"));
                    stops.Add((record.Will.Date, Stop(player, record.Will.Date, Capitalize(Text("ui.plata_historia.testamento", who, place)), record.DeceasedId)));
                }

                string death = Capitalize(Text(chosen ? "ui.plata_historia.muere_te_eligio" : "ui.plata_historia.muere", who));
                string guard = Text("ui.plata_historia.administra", Capitalize(Guardian(player, record.DeceasedId)));
                stops.Add((record.Date, Stop(player, record.Date, death + " " + guard, record.DeceasedId)));
            }

            MoneyStoryLineView last = Stop(player, adult, T(delivered ? "ui.plata_historia.cumples" : "ui.plata_historia.cumpliras"), null);
            last.Yours = true;
            stops.Add((adult, last));

            InheritanceRecord biggest = held.Select(i => player.Inheritances[i]).OrderByDescending(r => r.YourShare).First();
            Character? from = Find(biggest.DeceasedId);
            string source = from == null ? string.Empty : KinAndName(player, from);
            return new MoneyStoryView
            {
                Title = T("ui.plata_historia.titulo"),
                Lead = Text(delivered ? "ui.plata_historia.empiezas" : "ui.plata_historia.tendras", MoneyLabel(amount)),
                Note = T("ui.plata_historia.nota"),
                Lines = stops.OrderBy(s => s.Date).Select(s => s.Line).ToList(),
                YoursLabel = T(delivered && world.Date.Year == adult.Year ? "ui.plata_historia.tu_cuenta" : "ui.plata_historia.plata_de_hoy"),
                Amount = MoneyLabel(amount),
                Source = Text(held.Count > 1 ? "ui.plata_historia.de_varios" : "ui.plata_historia.de", source),
                Delivered = delivered,
                InheritanceIndex = player.Inheritances.IndexOf(biggest),
            };
        }

        private MoneyStoryLineView Stop(Character player, GameDate date, string text, int? personId) => new MoneyStoryLineView
        {
            Age = player.AgeInYears(date).ToString(System.Globalization.CultureInfo.InvariantCulture),
            Text = text,
            PersonId = personId,
        };
    }
}
