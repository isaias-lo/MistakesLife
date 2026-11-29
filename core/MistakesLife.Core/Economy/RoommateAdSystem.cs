using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Las respuestas al aviso de "busco roomie" (D7a-2b): unas semanas después de publicarlo
    /// (semanas_aviso_roomie) te escriben unas personas que no conoces (respuestas_aviso_roomie). De
    /// ellas eliges con quién vivir (ver <see cref="RoommateRules.AcceptApplicant"/>); lo que son de
    /// verdad lo descubres viviendo juntos (los eventos de roomies que llegan por aviso).
    /// </summary>
    public sealed class RoommateAdSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.aviso_roomie";

        private readonly ContentDatabase _content;

        public RoommateAdSystem(ContentDatabase content)
        {
            _content = content;
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            Lease? lease = player.Lease;
            if (!player.IsAlive || lease?.RoommateAdWeek == null)
            {
                return;
            }

            RentalTermsDefinition? terms = HousingRules.RulesFor(_content, player)?.Terms;
            if (terms == null || !RoommateRules.HasRoom(world, _content, player))
            {
                lease.RoommateAdWeek = null;
                return;
            }

            if (context.Date.TotalWeeks - lease.RoommateAdWeek.Value < terms.AdReplyWeeks)
            {
                return;
            }

            lease.RoommateAdWeek = null;
            for (int i = 0; i < terms.AdReplies; i++)
            {
                lease.ApplicantIds.Add(FamilyFactory.CreateRoommateApplicant(world, _content, player, i).Id);
            }

            world.WriteJournal(player.Id, RoommateRules.RepliesJournal);
        }
    }
}
