using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La app Llamadas (D15-3e): el historial, la más nueva primero.</summary>
    public sealed class CallLogView
    {
        public CallLogView(string title, IReadOnlyList<CallLogEntryView> calls, string? empty, string? deadline)
        {
            Title = title;
            Calls = calls;
            Empty = empty;
            Deadline = deadline;
        }

        public string Title { get; }

        public IReadOnlyList<CallLogEntryView> Calls { get; }

        /// <summary>El texto si no hay llamadas; si hay, null.</summary>
        public string? Empty { get; }

        /// <summary>Hasta cuándo puedes devolver la llamada perdida; null si no hay ninguna que devolver.</summary>
        public string? Deadline { get; }
    }
}
