namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una cara de la fila de arriba de Tu gente, como los estados de Instagram: su nombre, una nota corta y qué
    /// aro lleva. El aro nunca va solo: la nota dice lo mismo con palabras.
    /// </summary>
    public sealed class PeopleFaceView
    {
        /// <summary>Tiene algo nuevo para ti (te escribió o espera tu respuesta): aro amarillo.</summary>
        public const string News = "novedad";

        /// <summary>Llevan meses sin hacer nada juntos: aro rojo.</summary>
        public const string Far = "lejos";

        /// <summary>Todo tranquilo: aro gris.</summary>
        public const string Calm = "nada";

        public PeopleFaceView(int id, string name, string note, string kind)
        {
            Id = id;
            Name = name;
            Note = note;
            Kind = kind;
        }

        /// <summary>De quién es, para su foto y su ventanita.</summary>
        public int Id { get; }

        /// <summary>Su primer nombre.</summary>
        public string Name { get; }

        /// <summary>"Te escribió", "5 meses" (sin verse) o qué es tuyo ("Amistad").</summary>
        public string Note { get; }

        /// <summary><see cref="News"/>, <see cref="Far"/> o <see cref="Calm"/>.</summary>
        public string Kind { get; }
    }
}
