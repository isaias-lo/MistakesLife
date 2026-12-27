using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La ventanita de tu empresa (D16c, parte 3): quién es, tu contrato, tu sueldo y todo lo que puedes hacer ahí.</summary>
    public sealed class WorkCompanyView
    {
        public WorkCompanyView(string name, string about, string? icon, string role, string time, string? contract, string? pay, string? instrumentId, string? stock, IReadOnlyList<WorkAskView> asks, IReadOnlyList<DoableActionView> deeds)
        {
            Name = name;
            About = about;
            Icon = icon;
            Role = role;
            Time = time;
            Contract = contract;
            Pay = pay;
            InstrumentId = instrumentId;
            Stock = stock;
            Asks = asks;
            Deeds = deeds;
        }

        /// <summary>El nombre de la empresa, "En una empresa mediana" o "Por tu cuenta".</summary>
        public string Name { get; }

        /// <summary>Su tamaño ("Empresa mediana"); vacío si no hay empresa o ya lo dice el nombre.</summary>
        public string About { get; }

        /// <summary>El dibujo de tu carrera u oficio; null si no hay.</summary>
        public string? Icon { get; }

        /// <summary>Tu cargo; vacío si no tienes uno.</summary>
        public string Role { get; }

        /// <summary>Cuánto llevas ahí: "Llevas 2 años".</summary>
        public string Time { get; }

        /// <summary>Cómo va tu contrato (vacaciones ganadas, plazo fijo, cuándo te vas); null si no aplica.</summary>
        public string? Contract { get; }

        /// <summary>Lo último que te depositaron ("$1.316.250"); null si todavía no te pagan.</summary>
        public string? Pay { get; }

        /// <summary>La acción de tu empresa en la bolsa, para abrir Mercado; null si no está en la bolsa o no tienes la app.</summary>
        public string? InstrumentId { get; }

        /// <summary>"Ver sus acciones en Mercado"; null sin acción.</summary>
        public string? Stock { get; }

        /// <summary>Lo que puedes pedir o decidir; lo que todavía no se puede va con su motivo y renunciar al final.</summary>
        public IReadOnlyList<WorkAskView> Asks { get; }

        /// <summary>Lo que puedes hacer en la pega con tu tiempo libre.</summary>
        public IReadOnlyList<DoableActionView> Deeds { get; }
    }
}
