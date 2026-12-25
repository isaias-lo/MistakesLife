using System;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Fase de personajes: al empezar cada mes, la pareja de quien se juega quizás queda embarazada (D8-5a,
    /// ver <see cref="FertilityRules.Month"/>): si lo buscan, si dejaron de cuidarse o si el método falló.
    /// </summary>
    public sealed class FertilitySystem : IWeeklySystem
    {
        public const string SystemId = "sistema.fertilidad";

        private readonly ContentDatabase _content;

        public FertilitySystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            if (context.Date.IsFirstWeekOfMonth && world.Player.IsAlive)
            {
                FertilityTreatmentRules.Month(world, _content, world.Player);
                FertilityRules.Month(world, _content, world.Player);
            }
        }
    }
}
