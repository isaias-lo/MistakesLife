using MistakesLife.Core.Characters;
using MistakesLife.Core.Health;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El juego te hace saber que estás mal (B3, ideas 23 a 25): mientras dejas pasar una enfermedad hay un aviso con el
    /// camino al médico, tu cara se ve cansada, la casa se apaga y, si es de las que te botan, estás en cama.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>El aviso de lo que dejaste pasar, o null si no tienes nada pendiente o si aún no pasa un mes.</summary>
        public SickView? Sick()
        {
            UntreatedIllness? illness = Session.World.Player.Untreated;
            if (illness == null || (illness.Months == 0 && !illness.Serious))
            {
                return null;
            }

            return new SickView(T(illness.Serious ? "ui.enfermo.grave" : illness.Months > 1 ? "ui.enfermo.meses" : "ui.enfermo.mes"), illness.Serious, T(illness.DiagnosisId + UntreatedRules.SymptomSuffix));
        }

        /// <summary>Si estás en cama: con licencia médica, o arrastrando algo de lo que bota (un resfrío, un lumbago).</summary>
        private bool InBed()
        {
            Character player = Session.World.Player;
            return SickLeaveRules.OnLeave(player, Session.World.Date)
                || (Sick() != null && (player.Untreated!.Serious || Session.Content.Diagnosis(player.Untreated.DiagnosisId)?.Acute == true));
        }
    }
}
