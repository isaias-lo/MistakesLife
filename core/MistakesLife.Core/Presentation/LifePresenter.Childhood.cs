using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Education;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Desde los 18 (P4d): "Tu infancia en un minuto". Ver <see cref="ChildhoodView"/>.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Lo que el simulador vivió por ti antes de que tomaras tu vida, o null si la vives desde que naces.
        /// Solo cuenta lo que pasó de verdad en la simulación: los títulos de tus capítulos, lo que volvió de tu
        /// pasado y tu libreta.
        /// </summary>
        public ChildhoodView? Childhood()
        {
            World world = Session.World;
            if (!world.TookOverDate.HasValue)
            {
                return null;
            }

            Character player = world.Player;
            GameDate tookOver = world.TookOverDate.Value;
            int age = Math.Max(0, player.AgeInYears(tookOver));
            List<LifeLineEntryView> memories = LifeLine().Entries
                .Where(e => e.Year < tookOver.Year || e.Age < age)
                .ToList();
            string country = player.Residence?.CountryId ?? string.Empty;
            return new ChildhoodView(T("ui.infancia.titulo"), Text("ui.infancia.rango", age), memories,
                T("ui.infancia.llegas." + country), Arrival(world, player), T("ui.infancia.empezar"), player.IsAlive);
        }

        /// <summary>Lo que viene al tomar tu vida, para la ficha de Nueva vida: "En marzo de 4° medio, con la PAES en noviembre".</summary>
        public string TakeOverMoment() => T("ui.nacer.empieza_18." + (Session.World.Player.Residence?.CountryId ?? string.Empty));

        /// <summary>Con qué llegas al último año del colegio: solo lo que hay de verdad en tu vida.</summary>
        private List<string> Arrival(World world, Character player)
        {
            var lines = new List<string>();
            SchoolRecord? record = player.SchoolRecord;
            int done = player.SchoolClass == null ? 0 : player.SchoolClass.Level - 1;
            if (record != null && record.YearAverages.Count > 0)
            {
                // Tu promedio de la enseñanza media que ya cursaste (o el del último año, si recién empieza).
                List<double> stage = record.YearAverages.Skip(Math.Max(0, record.YearAverages.Count - Math.Max(1, done))).ToList();
                lines.Add(Text("ui.infancia.promedio", MarkText(Math.Round(stage.Average(), 1))));
            }

            string country = player.Residence?.CountryId ?? string.Empty;
            if (HasText("ui.infancia.proximo." + country))
            {
                lines.Add(T("ui.infancia.proximo." + country));
            }

            lines.Add(LivingWith(world, player));
            Character? friend = SchoolRules.ChildhoodFriendship(world, player);
            if (friend != null)
            {
                lines.Add(Text("ui.infancia.amistad", friend.FirstName));
            }

            int errors = world.Seeds.All.Count(s => s.OwnerId == player.Id && s.State == SeedState.Dormant && s.Origin != null && s.Polarity == SeedPolarity.Negative);
            if (errors > 0)
            {
                lines.Add(errors == 1 ? T("ui.infancia.error") : Text("ui.infancia.errores", errors));
            }

            return lines;
        }

        /// <summary>Con quién vives hoy y cuántos hermanos tienes.</summary>
        private string LivingWith(World world, Character player)
        {
            Character? mother = player.MotherId.HasValue && world.TryGetCharacter(player.MotherId.Value, out Character? m) && m.IsAlive ? m : null;
            Character? father = player.FatherId.HasValue && world.TryGetCharacter(player.FatherId.Value, out Character? f) && f.IsAlive ? f : null;
            string who;
            if (player.Upbringing == Upbringing.Residence)
            {
                who = T("ui.infancia.vive.residencia");
            }
            else if (player.Upbringing == Upbringing.Relatives)
            {
                who = T("ui.infancia.vive.abuela");
            }
            else if (mother != null && father != null && mother.PartnerId == father.Id)
            {
                who = T("ui.infancia.vive.ambos");
            }
            else if (father != null && (player.LivesWithId == father.Id || mother == null))
            {
                who = T("ui.infancia.vive.papa");
            }
            else if (mother != null)
            {
                who = T("ui.infancia.vive.mama");
            }
            else
            {
                who = T("ui.infancia.vive.familia");
            }

            List<Character> siblings = world.Characters.Where(c => c.Id != player.Id && c.IsAlive
                && ((player.MotherId.HasValue && c.MotherId == player.MotherId) || (player.FatherId.HasValue && c.FatherId == player.FatherId))).ToList();
            return siblings.Count == 0 ? who
                : siblings.Count == 1 ? Text(siblings[0].Sex == Sex.Female ? "ui.infancia.una_hermana" : "ui.infancia.un_hermano", who)
                : Text("ui.infancia.hermanos", who, siblings.Count);
        }
    }
}
