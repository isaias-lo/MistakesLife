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

        /// <summary>Bajo esta felicidad el mes cuenta como triste (<see cref="Character.SadMonths"/>).</summary>
        public const int SadHappiness = 35;

        /// <summary>Bajo esta salud el mes cuenta como débil (<see cref="Character.WeakMonths"/>).</summary>
        public const int WeakHealth = 40;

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

            TrackSadness(player);
            TrackWeakness(player);
            Remember(player);
            RememberFeelings(world, player);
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

        /// <summary>Anota cómo está contigo hoy cada persona de tu vida, para la flecha del mes que viene (idea 28).</summary>
        public static void RememberFeelings(World world, Character player)
        {
            player.FeelingsLastMonth.Clear();
            foreach (Character other in world.Characters)
            {
                // Cada persona que te conoce o que conoces: tu familia (aunque nunca haya cambiado lo
                // que siente por ti, y por eso no tenga nada guardado), tus amigos, tu pareja, tus colegas.
                if (other.IsAlive && other.Id != player.Id && (other.RelationshipWith(player.Id) != null || player.RelationshipWith(other.Id) != null
                    || RelationshipRules.IsFamily(world, other, player)))
                {
                    player.FeelingsLastMonth[other.Id] = FeelingScore(RelationshipRules.Feelings(world, other, player));
                }
            }
        }

        /// <summary>Lo que mide la flecha de una relación: el cariño menos el rencor.</summary>
        public static int FeelingScore(Relationship towardPlayer) => towardPlayer.Affection - towardPlayer.Resentment;

        /// <summary>Suma un mes triste si empieza el mes con la felicidad baja; si no, la cuenta vuelve a 0.</summary>
        public static void TrackSadness(Character player)
        {
            player.SadMonths = player.Stats.Happiness < SadHappiness ? player.SadMonths + 1 : 0;
        }

        /// <summary>Suma un mes débil si empieza el mes con la salud baja; si no, la cuenta vuelve a 0.</summary>
        public static void TrackWeakness(Character player)
        {
            player.WeakMonths = player.Stats.Health < WeakHealth ? player.WeakMonths + 1 : 0;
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
