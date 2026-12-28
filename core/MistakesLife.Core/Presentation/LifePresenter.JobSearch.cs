using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Trabajo cuando no tienes pega: tu búsqueda y la vitrina de la app de empleo (D15-3g).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Desde qué edad la página de tu búsqueda tiene sentido (como el momento de cómo buscar).</summary>
        public const int SearchMinimumAge = 15;

        /// <summary>El comienzo de las claves de los botones de la búsqueda (momentos a pedido).</summary>
        public const string SearchActionPrefix = "accion.busqueda.";

        /// <summary>
        /// Tu búsqueda de pega, para la sección Trabajo cuando no tienes una con equipo (D15-3g).
        /// Null si tienes pega con equipo, si tienes una pega y no buscas otra, si eres menor de
        /// <see cref="SearchMinimumAge"/> o si la vida terminó.
        /// </summary>
        public JobSearchPageView? JobSearchPage()
        {
            World world = Session.World;
            Character player = world.Player;
            if (!player.IsAlive || player.AgeInYears(world.Date) < SearchMinimumAge || Work.WorkRules.InTeam(player))
            {
                return null;
            }

            bool searching = player.HasFlag(JobSearchRules.SearchingFlag);
            if (!searching && player.Job != null)
            {
                return null;
            }

            var actions = Session.Requestable()
                .Where(e => e.OnRequest!.TextKey.StartsWith(SearchActionPrefix, System.StringComparison.Ordinal))
                .Select(e => new ActionView(e.Id, T(e.OnRequest!.TextKey), false, HasText(e.OnRequest.TextKey + ".nota") ? T(e.OnRequest.TextKey + ".nota") : null, e.OnRequest.Icon))
                .ToList();
            if (!searching)
            {
                return new JobSearchPageView(false, T("ui.busqueda.no_buscas"), string.Empty, null, null, actions);
            }

            // Recién decidió buscar: la búsqueda se arma cuando elige cómo (la semana que viene).
            JobSearch search = player.JobSearch ?? new JobSearch(JobSearch.AnyJob);
            string weeks = search.Weeks <= 0 ? T("ui.busqueda.desde_esta_semana")
                : search.Weeks == 1 ? T("ui.busqueda.una_semana")
                : Text("ui.busqueda.semanas", search.Weeks);
            int calls = search.PortalApplications.Count(a => a.Answered && a.Outcome == JobApplicationOutcome.Call);
            string numbers = Text("ui.busqueda.numeros", search.Applications, calls, search.Interviews);
            string? method = search.MethodId == null ? null : Text("ui.busqueda.por", T(search.MethodId));
            GameDate since = world.Date.AddWeeks(-System.Math.Max(search.Weeks, 1));
            JournalEntry? latest = world.Journal
                .Where(e => e.CharacterId == player.Id && e.Date >= since && IsSearchLine(e.TextKey))
                .LastOrDefault();
            return new JobSearchPageView(true, weeks, numbers, method, latest == null ? null : Line(latest), actions);
        }

        /// <summary>Si una línea del diario es de la búsqueda de pega (portal, llamadas, entrevistas, ofertas).</summary>
        private static bool IsSearchLine(string key) =>
            key.StartsWith("diario.busqueda.", System.StringComparison.Ordinal)
            || key.StartsWith("diario.vacante.", System.StringComparison.Ordinal);
    }
}
