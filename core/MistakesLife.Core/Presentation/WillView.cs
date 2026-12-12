using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu testamento" en tu carpeta (idea 18, boceto A aprobado por Isaias el 12-12-2026): si lo tienes o no, lo que
    /// dejarías hoy, quién se queda con qué si murieras hoy (cara por cara) y la barra de lo que la ley te deja decidir.
    /// </summary>
    public sealed class WillView
    {
        /// <summary>"Tu testamento".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>El mes y tu edad de hoy.</summary>
        public string When { get; set; } = string.Empty;

        /// <summary>El timbre: "Sin testamento", "Por firmar" o "Firmado".</summary>
        public string Stamp { get; set; } = string.Empty;

        /// <summary>Si está firmado.</summary>
        public bool Signed { get; set; }

        /// <summary>"Si mueres hoy, lo tuyo se reparte como dice la ley." o como dice tu testamento.</summary>
        public string Lead { get; set; } = string.Empty;

        /// <summary>Lo que dejarías hoy: tu cuenta, tu casa, tu fondo de pensión, tus deudas.</summary>
        public List<(string Label, string Amount, bool Debt)> Items { get; } = new List<(string, string, bool)>();

        /// <summary>"Lo que dejarías hoy".</summary>
        public string TotalLabel { get; set; } = string.Empty;

        /// <summary>Lo que quedaría para repartir.</summary>
        public string TotalAmount { get; set; } = string.Empty;

        /// <summary>"Quién se queda con qué, hoy".</summary>
        public string SharesTitle { get; set; } = string.Empty;

        /// <summary>Quién recibiría cuánto hoy, de quien más recibe a quien menos.</summary>
        public List<WillShareView> Shares { get; } = new List<WillShareView>();

        /// <summary>"Lo que la ley te deja decidir".</summary>
        public string PartsTitle { get; set; } = string.Empty;

        /// <summary>Las partes de tu herencia: lo que reparte la ley, las mejoras (solo Chile) y lo libre, con su parte de 0 a 1.</summary>
        public List<(string Label, float Share, bool Yours)> Parts { get; } = new List<(string, float, bool)>();

        /// <summary>Qué puede ir a quién ("La cuarta de mejoras es para un hijo, nieto o tu pareja...").</summary>
        public string PartsNote { get; set; } = string.Empty;

        /// <summary>Lo que dice tu testamento firmado, a mano y corto; vacío si no tienes.</summary>
        public string Quote { get; set; } = string.Empty;

        /// <summary>"Lo firmaste ante notario en mayo de 2071, a los 52." o "Lo firmas la semana que viene en la notaría."</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>"Hacer tu testamento" si puedes empezarlo; vacío si no.</summary>
        public string Action { get; set; } = string.Empty;
    }
}
