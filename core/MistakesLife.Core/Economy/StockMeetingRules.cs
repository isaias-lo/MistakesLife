using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La junta ordinaria de accionistas (Mercado parte 4a). Cada año, en la misma semana, todas
    /// las empresas de la bolsa hacen su junta: aprueban el balance, el dividendo que después
    /// llega a tu cuenta y eligen su directorio. Si tienes acciones, te citan por correo unas
    /// semanas antes con la tabla, y puedes votar desde Mercado (cada acción es un voto, Ley
    /// 18.046 art. 21) o no votar. Tus votos cuentan de verdad, aunque sean pocos: el resultado
    /// del acta los suma. En la junta manda el accionista controlador; las AFP y los fondos suelen
    /// elegir a la persona independiente del directorio con voto acumulativo.
    /// </summary>
    public static class StockMeetingRules
    {
        /// <summary>Línea del diario cuando te citan a la junta (llega el correo de la citación).</summary>
        public const string CallJournal = "diario.bolsa.junta.citacion";

        /// <summary>Línea del diario cuando se hizo la junta (llega el acta por correo).</summary>
        public const string MinutesJournal = "diario.bolsa.junta.acta";

        public static readonly IReadOnlyList<string> Journals = new[] { CallJournal, MinutesJournal };

        /// <summary>El hecho esencial de la junta, que queda marcado en el gráfico de cada empresa.</summary>
        public const string MeetingEvent = "bolsa.hecho.junta";

        /// <summary>
        /// Las semanas de la citación: a quien tiene acciones de una empresa le llega la citación
        /// a su junta (una línea del diario aunque tenga acciones de varias). Solo al jugador,
        /// porque solo el jugador decide cómo votar.
        /// </summary>
        public static void Call(World world, ContentDatabase content, StockMarket market, StockMarketDefinition definition, GameDate week)
        {
            StockMeetingDefinition? rules = definition.Meeting;
            Character player = world.Player;
            if (rules == null || week.WeekOfYear != rules.Week - rules.NoticeWeeks || !player.IsAlive || player.Portfolio == null
                || player.Residence?.CountryId != market.CountryId || !StockMarketRules.HasApp(world, content, player))
            {
                return;
            }

            GameDate date = week.AddWeeks(rules.NoticeWeeks);
            bool called = false;
            foreach (StockHolding holding in player.Portfolio.Holdings.Where(h => h.Units > 0).OrderBy(h => h.InstrumentId, StringComparer.Ordinal))
            {
                StockInstrumentDefinition? instrument = definition.Instrument(holding.InstrumentId);
                StockQuote? quote = market.Quote(holding.InstrumentId);
                if (instrument == null || !instrument.IsShare || quote == null
                    || market.Meetings.Any(m => m.CharacterId == player.Id && m.InstrumentId == holding.InstrumentId && m.Date == date))
                {
                    continue;
                }

                decimal dividend = Math.Round(quote.Price * (decimal)instrument.DividendYield, 2, MidpointRounding.AwayFromZero);
                market.AddMeeting(new StockMeeting(player.Id, holding.InstrumentId, date, dividend));
                called = true;
            }

            if (called)
            {
                world.WriteJournal(player.Id, CallJournal);
            }
        }

        /// <summary>La junta que viene de esa empresa a la que citaron a esa persona, o null.</summary>
        public static StockMeeting? Pending(World world, Character character, string instrumentId) =>
            MarketOf(world, character)?.Meetings.FirstOrDefault(m => m.CharacterId == character.Id && m.InstrumentId == instrumentId && !m.Held);

        /// <summary>Las juntas a las que citaron a esa persona en el último año, de la más nueva a la más antigua.</summary>
        public static IReadOnlyList<StockMeeting> Of(World world, Character character) =>
            MarketOf(world, character)?.Meetings.Where(m => m.CharacterId == character.Id).OrderByDescending(m => m.Date.TotalWeeks).ThenBy(m => m.InstrumentId, StringComparer.Ordinal).ToList()
            ?? (IReadOnlyList<StockMeeting>)Array.Empty<StockMeeting>();

        /// <summary>
        /// Vota desde el celular en la junta que viene (se puede cambiar hasta el día de la junta).
        /// False si no hay junta pendiente o ya no tienes acciones de esa empresa.
        /// </summary>
        public static bool Vote(World world, Character character, string instrumentId, StockMeetingVote vote, StockMeetingDirector director)
        {
            StockMeeting? meeting = Pending(world, character, instrumentId);
            if (meeting == null || (character.Portfolio?.Holding(instrumentId)?.Units ?? 0) <= 0)
            {
                return false;
            }

            meeting.Vote = vote;
            meeting.Director = director;
            return true;
        }

        /// <summary>
        /// La semana de la junta: todas las empresas la hacen (queda el hecho esencial en su
        /// gráfico) y, a quien citaron, se le cuentan sus votos con las acciones que tiene ese día y
        /// le llega el acta. El resto de los accionistas vota casi todo a favor: en contra va una
        /// parte sorteada hasta "en_contra_max".
        /// </summary>
        public static void Hold(World world, StockMarket market, StockMarketDefinition definition, GameDate week, GameRandom random)
        {
            StockMeetingDefinition? rules = definition.Meeting;
            if (rules == null)
            {
                return;
            }

            market.ForgetOldMeetings(week);
            if (week.WeekOfYear != rules.Week)
            {
                return;
            }

            foreach (StockInstrumentDefinition instrument in definition.Instruments.Where(i => i.IsShare && market.Quote(i.Id) != null))
            {
                market.AddEvent(new StockMarketEvent(week, Math.Max(0, market.DaysClosed - 1), instrument.Id, MeetingEvent, 0));
            }

            var told = new SortedSet<int>();
            foreach (StockMeeting meeting in market.Meetings.Where(m => !m.Held && m.Date.TotalWeeks <= week.TotalWeeks).OrderBy(m => m.CharacterId).ThenBy(m => m.InstrumentId, StringComparer.Ordinal).ToList())
            {
                int units = world.TryGetCharacter(meeting.CharacterId, out Character? holder) && holder.IsAlive
                    ? holder.Portfolio?.Holding(meeting.InstrumentId)?.Units ?? 0
                    : 0;
                meeting.Units = units;
                if (units <= 0)
                {
                    meeting.Vote = StockMeetingVote.None;
                    meeting.Director = StockMeetingDirector.None;
                }

                double mine = Share(definition, meeting.InstrumentId, units);
                double against = random.NextDouble() * rules.MaxAgainst;
                double abstain = 0;
                if (meeting.Vote == StockMeetingVote.Against)
                {
                    against += mine;
                }
                else if (meeting.Vote == StockMeetingVote.Abstain)
                {
                    abstain = mine;
                }

                meeting.InFavor = Math.Max(0, Math.Min(1, 1 - against - abstain));
                meeting.Held = true;
                if (holder != null && holder.IsAlive)
                {
                    told.Add(holder.Id);
                }
            }

            foreach (int id in told)
            {
                world.WriteJournal(id, MinutesJournal);
            }
        }

        /// <summary>Qué parte de los votos de la empresa son esas acciones (0 si no se sabe cuántas tiene).</summary>
        public static double Share(StockMarketDefinition definition, string instrumentId, int units)
        {
            long outstanding = definition.Instrument(instrumentId)?.SharesOutstanding ?? 0;
            return outstanding <= 0 || units <= 0 ? 0 : units / (double)outstanding;
        }

        /// <summary>
        /// Con voto acumulativo, la parte de los votos que asegura una silla del directorio: más
        /// de 1 de cada (sillas + 1). Es aritmética: con 7 sillas, más de 1 de cada 8.
        /// </summary>
        public static double SeatShare(StockMeetingDefinition rules) => 1.0 / (rules.Seats + 1);

        private static StockMarket? MarketOf(World world, Character character) =>
            character.Residence?.CountryId is string country ? world.StockMarketOf(country) : null;
    }
}
