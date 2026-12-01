using MistakesLife.Core.Devices;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea del historial de la app Llamadas (D15-3e).</summary>
    public sealed class CallLogEntryView
    {
        public CallLogEntryView(string name, string initials, string company, string when, string status, PhoneCallStatus kind, bool canCallBack)
        {
            Name = name;
            Initials = initials;
            Company = company;
            When = when;
            Status = status;
            Kind = kind;
            CanCallBack = canCallBack;
        }

        public string Name { get; }

        public string Initials { get; }

        /// <summary>La empresa y el aviso ("Bits del Maipo · Junior · Desarrollo").</summary>
        public string Company { get; }

        public string When { get; }

        /// <summary>"PERDIDA · Te dejó un mensaje", "CONTESTADA · 4:10"...</summary>
        public string Status { get; }

        public PhoneCallStatus Kind { get; }

        /// <summary>Si es la llamada perdida que todavía puedes devolver.</summary>
        public bool CanCallBack { get; }
    }
}
