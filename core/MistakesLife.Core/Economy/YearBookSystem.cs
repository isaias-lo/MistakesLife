using MistakesLife.Core.Characters;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de decisiones, la primera semana de cada año (ideas 25 y 27): cierra el año que terminó.
    /// Anota en tu libro de años lo que ganaste y gastaste, tu último sueldo líquido y el índice de
    /// precios, y empieza a contar el año nuevo desde cero. Un año en que no se movió plata no se anota.
    /// </summary>
    public sealed class YearBookSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.libro_de_anos";

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Decisions;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive || context.Date.WeekOfYear != 1 || context.Date.Year == 1)
            {
                return;
            }

            decimal pay = player.Job != null && player.LastPayslip != null ? System.Math.Max(0, player.LastPayslip.Net) : 0;
            if (player.YearEarned > 0 || player.YearSpent > 0 || pay > 0)
            {
                double index = player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
                player.YearBook.Add(new YearRecord(context.Date.Year - 1, player.YearEarned, player.YearSpent, pay, index));
            }

            player.YearEarned = 0;
            player.YearSpent = 0;
        }
    }
}
