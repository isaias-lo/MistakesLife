namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que más conviene mirar hoy en tu banco, arriba de todo y con su botón: la cuota que se te
    /// pasó, la plata que te quedó el mes pasado o el mes en que salió más de lo que entró.
    /// </summary>
    public sealed class BankHighlightView
    {
        public BankHighlightView(string title, string amountLabel, string note, string button, string door, bool good)
        {
            Title = title;
            AmountLabel = amountLabel;
            Note = note;
            Button = button;
            Door = door;
            Good = good;
        }

        /// <summary>"En enero te quedaron".</summary>
        public string Title { get; }

        /// <summary>"$1.113.623".</summary>
        public string AmountLabel { get; }

        /// <summary>"Si los dejas en la cuenta, no ganan nada."</summary>
        public string Note { get; }

        /// <summary>"Guardarlos en una meta".</summary>
        public string Button { get; }

        /// <summary>Qué abre el botón: una de las constantes de <see cref="BankDoorView"/>.</summary>
        public string Door { get; }

        /// <summary>Si es una buena noticia (te quedó plata) o algo que hay que arreglar.</summary>
        public bool Good { get; }
    }
}
