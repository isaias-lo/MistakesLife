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
    /// Tu año en cifras y tú hace cinco años (ideas 25 y 27, aprobadas por Isaias el 06-12-2026).
    /// La plata sale del libro de años que cierra <see cref="YearBookSystem"/>; lo demás, de los
    /// momentos con tu gente, los capítulos y las semillas que despertaron ese año.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos años atrás mira "Tú hace cinco años".</summary>
        public const int PastYears = 5;

        /// <summary>El año que terminó, en cifras; null si no hay nada que contar o si no es enero.</summary>
        public YearInNumbersView? YearInNumbers()
        {
            GameDate today = Session.World.Date;
            return today.Month == 1 ? YearInNumbers(today.Year - 1) : null;
        }

        /// <summary>Ese año en cifras; null si ese año no tiene nada que contar.</summary>
        public YearInNumbersView? YearInNumbers(int year)
        {
            World world = Session.World;
            Character player = world.Player;
            if (year < player.BirthDate.Year || year >= world.Date.Year)
            {
                return null;
            }

            var money = new List<YearLineView>();
            YearRecord? record = player.YearBook.LastOrDefault(r => r.Year == year);
            if (record == null && year == world.Date.Year - 1 && world.Date.WeekOfYear == 1)
            {
                // La primera semana de enero se ve antes de que el libro de años cierre el año (eso
                // pasa al jugar esa semana): lo que llevas contado es justo el año que terminó.
                record = new YearRecord(year, player.YearEarned, player.YearSpent, 0, 1);
            }

            if (record != null && (record.Earned > 0 || record.Spent > 0))
            {
                money.Add(new YearLineView(T("ui.ano.ganaste"), MoneyLabel(record.Earned), 0));
                money.Add(new YearLineView(T("ui.ano.gastaste"), MoneyLabel(record.Spent), 0));
                decimal left = record.Earned - record.Spent;
                money.Add(left >= 0
                    ? new YearLineView(T("ui.ano.te_quedo"), MoneyLabel(left), 1)
                    : new YearLineView(T("ui.ano.de_mas"), MoneyLabel(-left), -1));
            }

            // Tu casa en tu año en cifras (idea 8 del rediseño de Arrendarla, 07-12-2026): el arriendo que te
            // pagaron ese año, de la cartola de tu cuenta (guarda dos años).
            decimal rent = player.Account?.Movements.Where(m => m.Id == HomeRentalRules.RentMovement && m.Date.Year == year).Sum(m => m.Amount) ?? 0;
            if (rent > 0)
            {
                money.Add(new YearLineView(T("ui.ano.tu_casa"), MoneyLabel(rent), 1));
            }

            var life = new List<YearLineView>();
            (Character Person, int Times)? seen = MostSeen(year);
            if (seen != null)
            {
                life.Add(new YearLineView(T("ui.ano.viste_mas"),
                    Text(seen.Value.Times == 1 ? "ui.ano.un_momento" : "ui.ano.momentos", seen.Value.Person.FirstName, seen.Value.Times), 0));
            }

            ChapterTitleDefinition? title = BestTitle(year, new HashSet<string>(StringComparer.Ordinal), out JournalEntry? best, out Character? person);
            if (title != null && best != null)
            {
                life.Add(new YearLineView(T("ui.ano.titulo_del_ano"), WithPerson(T(title.TitleKey), person?.FirstName), 0));
            }

            // Lo que volvió de tu pasado ese año: un error y algo bueno, si los hubo.
            foreach (SeedPolarity polarity in new[] { SeedPolarity.Positive, SeedPolarity.Negative })
            {
                Seed? seed = world.Seeds.All.FirstOrDefault(s => s.OwnerId == player.Id && s.Origin != null && s.Polarity == polarity
                    && s.AwakenedDate != null && s.AwakenedDate.Value.Year == year && s.PlantedDate >= player.BirthDate);
                SeedOriginView? origin = seed == null ? null : OriginOf(seed);
                if (origin != null)
                {
                    bool good = polarity == SeedPolarity.Positive;
                    life.Add(new YearLineView(T(good ? "ui.ano.volvio_bueno" : "ui.ano.volvio_error"), origin.Choice ?? origin.Moment, good ? 1 : -1));
                }
            }

            if (money.Count == 0 && life.Count == 0)
            {
                return null;
            }

            int age = Math.Max(0, player.AgeInYears(new GameDate((year * GameDate.WeeksPerYear) - 1)));
            return new YearInNumbersView(year, T("ui.ano.titulo"), Text("ui.ano.kicker", year, age), money, life);
        }

        /// <summary>La persona con que más momentos viviste ese año y cuántos; null si ninguna.</summary>
        private (Character Person, int Times)? MostSeen(int year)
        {
            World world = Session.World;
            int playerId = world.PlayerId;
            var best = world.EventHistory
                .Where(r => r.CharacterId == playerId && r.PersonId.HasValue && r.PersonId.Value != playerId && r.Date.Year == year)
                .GroupBy(r => r.PersonId!.Value)
                .Select(g => (Id: g.Key, Times: g.Count(), Last: g.Max(r => r.Date.TotalWeeks)))
                .OrderByDescending(g => g.Times)
                .ThenByDescending(g => g.Last)
                .FirstOrDefault();
            return best.Times > 0 && world.TryGetCharacter(best.Id, out Character? person) ? (person, best.Times) : ((Character, int)?)null;
        }

        /// <summary>
        /// Tú hace cinco años (idea 27): tu sueldo líquido de entonces junto al de hoy, y cuánto
        /// cambió de verdad, ya descontada la inflación con el índice de precios de tu país.
        /// </summary>
        private void CompareWithPast(PayslipView view, decimal net)
        {
            World world = Session.World;
            Character player = world.Player;
            YearRecord? then = player.YearBook.LastOrDefault(r => r.Year == world.Date.Year - PastYears);
            double index = player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            if (then == null || then.MonthlyPay <= 0 || then.PriceIndex <= 0 || net <= 0)
            {
                return;
            }

            decimal today = Math.Round(then.MonthlyPay * (decimal)(index / then.PriceIndex), MidpointRounding.AwayFromZero);
            int percent = (int)Math.Round((net - today) * 100 / today, MidpointRounding.AwayFromZero);
            view.PastDirection = Math.Sign(percent);
            view.PastLabel = Text("ui.liquidacion.antes", PastYears, MoneyLabel(then.MonthlyPay), MoneyLabel(net));
            view.PastNote = percent == 0 ? Text("ui.liquidacion.antes.igual", MoneyLabel(today))
                : Text(percent > 0 ? "ui.liquidacion.antes.mas" : "ui.liquidacion.antes.menos", MoneyLabel(today), Math.Abs(percent));
        }
    }
}
