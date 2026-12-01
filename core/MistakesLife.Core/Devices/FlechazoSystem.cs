using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Fase de sistemas: Flechazo, la app de citas (ver <see cref="FlechazoRules"/>). A quien juega,
    /// si tiene la app y 18 años: cada semana le llegan perfiles nuevos y avanzan sus matches (quien
    /// escribe primero, la respuesta a una invitación, lo que se enfría). Solo el jugador: la gente
    /// que nadie juega se conoce en los lugares de su vida.
    /// </summary>
    public sealed class FlechazoSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.flechazo";

        private readonly ContentDatabase _content;

        public FlechazoSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive || !FlechazoRules.CanUse(world, player))
            {
                return;
            }

            player.Flechazo ??= FlechazoRules.NewAccount(world, player);
            FlechazoAccount account = player.Flechazo;
            if (account.ProfilesWeek != world.Date.TotalWeeks)
            {
                account.NewProfiles(world.Date.TotalWeeks, FlechazoRules.Profiles(world, _content, player, account));
            }

            FlechazoRules.Week(world, _content, player, context.RandomFor(SystemId));
        }
    }
}
