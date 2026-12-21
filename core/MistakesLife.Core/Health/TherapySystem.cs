using System;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Fase de personajes: al empezar cada mes, quien se juega va a sus sesiones de terapia y las paga
    /// (D8-4a, ver <see cref="TherapyRules.Month"/>).
    /// </summary>
    public sealed class TherapySystem : IWeeklySystem
    {
        public const string SystemId = "sistema.terapia";

        private readonly ContentDatabase _content;

        public TherapySystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            if (context.Date.IsFirstWeekOfMonth && world.Player.IsAlive)
            {
                TherapyRules.Month(world, _content, world.Player);
            }
        }
    }
}
