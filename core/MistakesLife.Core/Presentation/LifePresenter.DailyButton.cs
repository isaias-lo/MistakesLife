using MistakesLife.Core.Characters;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El botón de la barra que se llama como tu vida (D16c).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Colegio, La U o Trabajo. Con pega (también por tu cuenta, sin equipo) o buscando, es Trabajo. Si estudias
        /// y trabajas a la vez, lo que te toca ahora: los estudios mientras hay clases y la pega en vacaciones; lo
        /// otro queda en <see cref="DailyButtonView.Other"/>.
        /// </summary>
        public DailyButtonView DailyButton()
        {
            World world = Session.World;
            Character player = world.Player;
            bool university = player.Studies != null;
            // La libreta queda guardada para siempre: solo cuenta mientras tiene edad de colegio (el verano entre dos cursos).
            bool school = SchoolClass() != null || (ReportCard() != null && Education.SchoolRules.ClassStage(world, Session.Content, player) != null);
            bool studies = university || school;
            string study = university ? DailyButtonView.University : DailyButtonView.School;
            bool work = player.Job != null || Work.WorkRules.InTeam(player);
            if (studies && work)
            {
                bool classes = player.Residence != null && Session.Content.GetCountry(player.Residence.CountryId).IsSchoolTime(world.Date);
                return classes ? Daily(study, true, DailyButtonView.Work) : Daily(DailyButtonView.Work, true, study);
            }

            if (studies)
            {
                return Daily(study, true, null);
            }

            // Sin pega, Trabajo es tu búsqueda; antes de poder trabajar, el colegio que todavía no empieza.
            return work || JobSearchPage() != null ? Daily(DailyButtonView.Work, true, null) : Daily(DailyButtonView.School, false, null);
        }

        private DailyButtonView Daily(string kind, bool enabled, string? other) =>
            new DailyButtonView(kind, T("ui.grupo.diario." + kind), enabled, other);
    }
}
