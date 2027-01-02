namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que puedes pedir o decidir en tu pega (aumento, vacaciones, renunciar), abierto o cerrado con su motivo.</summary>
    public sealed class WorkAskView
    {
        public WorkAskView(string eventId, string label, string note, bool open, bool serious, string? icon = null)
        {
            EventId = eventId;
            Label = label;
            Note = note;
            Open = open;
            Serious = serious;
            Icon = icon;
        }

        /// <summary>El momento que se pide (<c>Session.Request</c>).</summary>
        public string EventId { get; }

        /// <summary>"Pedir un aumento".</summary>
        public string Label { get; }

        /// <summary>Su dibujo ("subir", "puerta"), que se ve abierto o cerrado; null si el paquete no lo trae.</summary>
        public string? Icon { get; }

        /// <summary>Abierto, lo que significa; cerrado, desde cuándo se puede.</summary>
        public string Note { get; }

        /// <summary>Si se puede pedir ahora.</summary>
        public bool Open { get; }

        /// <summary>Si cambia tu vida de golpe (renunciar): va al final y en rojo.</summary>
        public bool Serious { get; }
    }
}
