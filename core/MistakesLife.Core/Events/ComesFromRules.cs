using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// "Viene de" (tanda 3 de cartas, ley de Isaias del 11-12-2026): un momento con
    /// <see cref="EventDefinition.ComesFrom"/> nace de algo que el jugador hizo en un módulo. Aquí se
    /// busca eso: lo más reciente que calce, dentro de su ventana de meses y después de la última vez
    /// que pasó el momento (así cada cosa que haces trae su momento una sola vez).
    /// </summary>
    public static class ComesFromRules
    {
        /// <summary>
        /// Lo que hizo el jugador de donde nace el momento, o null si no hizo nada de eso. Con
        /// <paramref name="newerThanLastTime"/> en false (para mostrarlo después) no mira si el momento ya pasó.
        /// </summary>
        public static ComesFromSource? Source(World world, EventDefinition definition, Character player, bool newerThanLastTime = true)
        {
            ComesFromDefinition? from = definition.ComesFrom;
            if (from == null)
            {
                return null;
            }

            GameDate? last = newerThanLastTime ? LastTime(world, definition.Id, player.Id) : null;
            ComesFromSource? best = null;
            foreach (string key in from.Sources)
            {
                ComesFromSource? found = key == ComesFromDefinition.FlechazoMatch ? Match(world, player, from, last)
                    : key.StartsWith(ComesFromDefinition.PhotoPrefix, System.StringComparison.Ordinal) ? Photo(world, player, key, from, last)
                    : Journal(world, player, key, from, last);
                if (found != null && (best == null || found.Date.TotalWeeks > best.Date.TotalWeeks))
                {
                    best = found;
                }
            }

            return best;
        }

        /// <summary>Semanas de una cantidad de meses (52 semanas son 12 meses).</summary>
        public static int Weeks(int months) => (months * GameDate.WeeksPerYear + 6) / 12;

        private static bool InWindow(World world, GameDate date, ComesFromDefinition from, GameDate? last)
        {
            int since = world.Date.WeeksSince(date);
            return since >= Weeks(from.FromMonths) && since <= Weeks(from.ToMonths)
                && (last == null || date.TotalWeeks > last.Value.TotalWeeks);
        }

        private static ComesFromSource? Journal(World world, Character player, string key, ComesFromDefinition from, GameDate? last)
        {
            int oldest = world.Date.TotalWeeks - Weeks(from.ToMonths);
            for (int i = world.Journal.Count - 1; i >= 0; i--)
            {
                JournalEntry entry = world.Journal[i];
                if (entry.Date.TotalWeeks < oldest)
                {
                    break;
                }

                if (entry.CharacterId == player.Id && entry.TextKey == key && InWindow(world, entry.Date, from, last))
                {
                    return new ComesFromSource(key, entry.Date, null);
                }
            }

            return null;
        }

        private static ComesFromSource? Photo(World world, Character player, string key, ComesFromDefinition from, GameDate? last)
        {
            InstantPost? post = player.Instante?.Posts
                .Where(p => p.PhotoId == key && p.IsPublic && !p.Archived && InWindow(world, p.Date, from, last))
                .OrderByDescending(p => p.Date.TotalWeeks)
                .FirstOrDefault();
            return post == null ? null : new ComesFromSource(key, post.Date, null);
        }

        private static ComesFromSource? Match(World world, Character player, ComesFromDefinition from, GameDate? last)
        {
            FlechazoMatch? match = player.Flechazo?.Matches
                .Where(m => m.Stage == FlechazoMatchStage.Talking && InWindow(world, m.Since, from, last)
                    && world.TryGetCharacter(m.PersonId, out Character? person) && person.IsAlive)
                .OrderByDescending(m => m.Since.TotalWeeks)
                .FirstOrDefault();
            return match == null ? null : new ComesFromSource(ComesFromDefinition.FlechazoMatch, match.Since, match.PersonId);
        }

        private static GameDate? LastTime(World world, string eventId, int characterId)
        {
            for (int i = world.EventHistory.Count - 1; i >= 0; i--)
            {
                EventRecord record = world.EventHistory[i];
                if (record.EventId == eventId && record.CharacterId == characterId)
                {
                    return record.Date;
                }
            }

            return null;
        }
    }
}
