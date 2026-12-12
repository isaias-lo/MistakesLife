using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Si dejas de pagar el dividendo, semana a semana (D7b-3d): cada primera semana del mes, después de cobrar
    /// el dividendo, revisa la cobranza y el juicio; cada semana, el aviso, el remate y la entrega de la casa.
    /// Ver <see cref="HomeForeclosureRules"/>.
    /// </summary>
    public sealed class HomeForeclosureSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.remate_casa";

        private readonly ContentDatabase _content;

        public HomeForeclosureSystem(ContentDatabase content)
        {
            _content = content;
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive || player.Home == null)
            {
                return;
            }

            if (context.Date.IsFirstWeekOfMonth)
            {
                HomeForeclosureRules.Month(world, _content, player);
            }

            HomeForeclosureRules.Week(world, _content, player);
        }
    }
}
