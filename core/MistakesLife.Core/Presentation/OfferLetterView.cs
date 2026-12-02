namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La carta oferta que llega por correo (D15-3f): el sueldo bruto, el líquido aproximado con las
    /// leyes del país, el contrato, cuándo empiezas y quién la firma. Se responde por correo.
    /// </summary>
    public sealed class OfferLetterView
    {
        public OfferLetterView(string title, string company, string position, string gross, string net, string contract,
            string start, string signer, string? note, bool canReply)
        {
            Title = title;
            Company = company;
            Position = position;
            Gross = gross;
            Net = net;
            Contract = contract;
            Start = start;
            Signer = signer;
            Note = note;
            CanReply = canReply;
        }

        /// <summary>"Carta oferta" (o "Carta oferta · actualizada", si responde a pedir más).</summary>
        public string Title { get; }

        public string Company { get; }

        public string Position { get; }

        /// <summary>"$935.000".</summary>
        public string Gross { get; }

        /// <summary>"$756.000" (aproximado: lo que llega con los descuentos de la ley).</summary>
        public string Net { get; }

        public string Contract { get; }

        public string Start { get; }

        /// <summary>"Paula Contreras · Jefa de tu equipo".</summary>
        public string Signer { get; }

        /// <summary>Lo que cambió o el plazo, en palabras; null si nada.</summary>
        public string? Note { get; }

        /// <summary>Si todavía se puede responder (la oferta sigue abierta y es tu turno).</summary>
        public bool CanReply { get; }
    }
}
