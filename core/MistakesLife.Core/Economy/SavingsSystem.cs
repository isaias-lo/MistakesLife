using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de sistemas, después de los sueldos y antes de los gastos (D6-3c): lo ahorrado gana lo
    /// de su producto cada mes, se aparta lo elegido del sueldo antes de que se gaste y los
    /// depósitos a plazo vencen o se renuevan. Ver <see cref="SavingsRules.Week"/>.
    /// </summary>
    public sealed class SavingsSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.ahorro";

        private readonly ContentDatabase _content;

        public SavingsSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            foreach (Character character in world.Characters.Where(c => c.IsAlive && c.Account != null && c.Account.Goals.Count + (c.Account.AsideRate > 0 ? 1 : 0) > 0).OrderBy(c => c.Id).ToList())
            {
                SavingsRules.Week(world, _content, character, context.RandomFor(SystemId + "." + character.Id));
            }
        }
    }
}
