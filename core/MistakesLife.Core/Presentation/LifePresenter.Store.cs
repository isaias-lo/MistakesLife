using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Game;
using MistakesLife.Core.Store;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que la Tienda del menú cuenta sobre la vida que se está jugando.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Para qué te serviría hoy una compra en esta vida (idea 12), con lo que de verdad pasa en ella: la edad,
        /// el celular, MiTubo o los momentos guardados. Null si no hay nada propio de esta vida que decir.
        /// </summary>
        public StoreFitView? StoreFit(string productId)
        {
            Character player = Session.World.Player;
            if (!player.IsAlive)
            {
                return null;
            }

            (string Key, bool Today)? found = productId switch
            {
                StoreCatalog.Creator => CreatorFit(player),
                StoreCatalog.TimeMachine => (UsableMoments() > 0 ? "ui.tienda.pasado.vida.momentos" : "ui.tienda.pasado.vida.ninguno", UsableMoments() > 0),
                _ => null,
            };
            if (found == null)
            {
                return null;
            }

            string line = found.Value.Key == "ui.tienda.pasado.vida.momentos" && UsableMoments() == 1
                ? Text("ui.tienda.pasado.vida.un_momento")
                : Text(found.Value.Key, UsableMoments(), MiTuboRules.AccountAge);
            return new StoreFitView(Text("ui.tienda.en_la_vida", player.FirstName, player.AgeInYears(Session.World.Date)), line, found.Value.Today);
        }

        private (string Key, bool Today) CreatorFit(Character player)
        {
            if (MiTuboStudioRules.Studio(player) != null)
            {
                return ("ui.tienda.creador.vida.tiene_canal", true);
            }

            if (player.AgeInYears(Session.World.Date) < MiTuboRules.AccountAge)
            {
                return ("ui.tienda.creador.vida.edad", false);
            }

            if (player.Phone == null)
            {
                return ("ui.tienda.creador.vida.celular", false);
            }

            return MiTuboRules.HasApp(player) ? ("ui.tienda.creador.vida.hoy", true) : ("ui.tienda.creador.vida.bajar", false);
        }

        /// <summary>A cuántos momentos guardados se podría volver con una carga.</summary>
        private int UsableMoments() => Session.TimeMachine.Snapshots.Count(s => !Session.TimeMachine.UsedStages.Contains(s.StageId));
    }
}
