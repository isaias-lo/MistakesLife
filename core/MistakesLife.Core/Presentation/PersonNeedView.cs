using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La tarjeta grande de Tu gente: la persona que más te necesita ahora, por qué y hasta dos cosas para hacer
    /// al tiro. Nada inventado: sale de cuándo se vieron y de cómo está contigo.
    /// </summary>
    public sealed class PersonNeedView
    {
        public PersonNeedView(int personId, string title, string detail, bool bad, IReadOnlyList<DoableActionView> actions)
        {
            PersonId = personId;
            Title = title;
            Detail = detail;
            Bad = bad;
            Actions = actions;
        }

        /// <summary>Quién es.</summary>
        public int PersonId { get; }

        /// <summary>"Tu papá no sabe de ti hace 5 meses".</summary>
        public string Title { get; }

        /// <summary>Quién es y lo último que vivieron: "Matías · Hicieron algo juntos en marzo".</summary>
        public string Detail { get; }

        /// <summary>Si es algo malo (se alejan o está molesta); si no, es solo tu persona más cercana.</summary>
        public bool Bad { get; }

        /// <summary>Una o dos cosas que alcanzas a hacer con esa persona.</summary>
        public IReadOnlyList<DoableActionView> Actions { get; }
    }
}
