namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// Un papel de verdad que la vida le dejó al jugador (D15-5c, idea 19 aprobada por Isaias):
    /// un contrato, un finiquito, un título, una escritura, una licencia médica. Se guarda en su
    /// carpeta y no se borra. Ver <see cref="Life.PaperRules"/>.
    /// </summary>
    public sealed class Paper
    {
        public Paper(string kind, int? week, string? subject, string? issuer, int number)
        {
            Kind = kind;
            Week = week;
            Subject = subject;
            Issuer = issuer;
            Number = number;
        }

        /// <summary>Qué papel es: uno de <see cref="Life.PaperRules.Kinds"/>.</summary>
        public string Kind { get; }

        /// <summary>Semana total en que se firmó o se entregó, o null si es de antes de que existiera la carpeta y no se sabe.</summary>
        public int? Week { get; }

        /// <summary>De qué es (el cargo, el título, la comuna, la causa de la licencia), como id de contenido, o null.</summary>
        public string? Subject { get; }

        /// <summary>Quién lo entrega (el nombre de la empresa o la institución, como id de contenido), o null.</summary>
        public string? Issuer { get; }

        /// <summary>Su número (el folio de una licencia médica), o 0.</summary>
        public int Number { get; }
    }
}
