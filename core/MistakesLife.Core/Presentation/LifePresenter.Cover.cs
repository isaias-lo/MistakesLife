using MistakesLife.Core.Characters;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La portada del menú es tu vida (idea 74, aprobada por Isaias el 27-12-2026).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>El mes en que ya pasó lo que viene en el último año del colegio (la PAES, los exámenes).</summary>
        private const int LastSchoolMonth = 11;

        /// <summary>
        /// Tu portada, o null si esa vida ya terminó. El titular dice lo próximo que hay de verdad: una
        /// decisión que te espera, el cierre del colegio, lo primero que trae este mes o el mes en que quedaste.
        /// </summary>
        public CoverView? Cover()
        {
            if (Phase == LifePhase.Over)
            {
                return null;
            }

            Character player = Session.World.Player;
            string age = AgeLabel(player, Session.World.Date);
            string who = player.Residence == null ? age : age + ", " + T(player.Residence.CommuneId);
            return new CoverView(who, CoverHeadline(player), Member(player, string.Empty, true));
        }

        private string CoverHeadline(Character player)
        {
            string name = player.FirstName;
            if (Phase == LifePhase.Choosing)
            {
                return Text("ui.portada.decide", name);
            }

            string last = "ui.portada.ultimo_ano." + player.Residence?.CountryId;
            if (Session.InLastSchoolYear && Session.World.Date.Month <= LastSchoolMonth && HasText(last))
            {
                return Text(last, name);
            }

            return Text("ui.portada.mes", name, T("ui.mes." + Session.World.Date.Month));
        }
    }
}
