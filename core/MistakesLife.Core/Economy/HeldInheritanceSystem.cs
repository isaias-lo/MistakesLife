using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de sistemas (herencia F2c): quien heredó siendo menor de edad recibe lo suyo al cumplir 18.
    /// Hasta entonces lo administró quien lo cría (<see cref="Character.HeldInheritance"/>).
    /// </summary>
    public sealed class HeldInheritanceSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.herencia_hasta_los_18";

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            foreach (Character heir in world.Characters.Where(c => c.IsAlive && c.HeldInheritance > 0).OrderBy(c => c.Id).ToList())
            {
                InheritanceSettlement.ReleaseHeld(world, heir);
            }
        }
    }
}
