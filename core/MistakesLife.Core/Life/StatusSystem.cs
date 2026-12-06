using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Fase de decisiones, lo primero de la primera semana de cada mes (D15-5, ideas 11 y 18):
    /// <list type="bullet">
    /// <item>Anota cómo terminaron las barras el mes pasado, para mostrar cuánto cambiaron desde
    /// entonces ("▲ 4 desde el mes pasado").</item>
    /// <item>Anota desde qué mes tiene cada estado (ver <see cref="StatusRules"/>), para decir
    /// "lleva 3 meses", y olvida los que ya no tiene.</item>
    /// </list>
    /// </summary>
    public sealed class StatusSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.estados";

        private readonly ContentDatabase _content;

        public StatusSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Decisions;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive || !context.Date.IsFirstWeekOfMonth)
            {
                return;
            }

            Remember(player);
            var now = new HashSet<string>(StringComparer.Ordinal);
            foreach (LifeStatus status in StatusRules.Current(world, _content, player))
            {
                now.Add(status.Id);
                if (!player.StatusSince.ContainsKey(status.Id))
                {
                    player.StatusSince[status.Id] = context.Date.TotalWeeks;
                }
            }

            foreach (string gone in player.StatusSince.Keys.Where(k => !now.Contains(k)).ToList())
            {
                player.StatusSince.Remove(gone);
            }
        }

        /// <summary>Anota las barras de hoy como las del mes pasado.</summary>
        public static void Remember(Character player)
        {
            Stats stats = player.Stats;
            player.BarsLastMonth["felicidad"] = stats.Happiness;
            player.BarsLastMonth["salud"] = stats.Health;
            player.BarsLastMonth["inteligencia"] = stats.Smarts;
            player.BarsLastMonth["apariencia"] = stats.Looks;
            player.BarsLastMonth["energia"] = stats.Energy;
        }
    }
}
