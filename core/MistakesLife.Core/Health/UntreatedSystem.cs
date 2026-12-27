using System;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>Fase de personajes: al empezar cada mes, lo que hace una enfermedad que dejaste pasar (<see cref="UntreatedRules.Month"/>).</summary>
    public sealed class UntreatedSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.sin_tratar";

        private readonly ContentDatabase _content;

        public UntreatedSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            if (context.Date.IsFirstWeekOfMonth && world.Player.IsAlive && world.Player.Untreated != null)
            {
                UntreatedRules.Month(world, _content, world.Player);
            }
        }
    }
}
