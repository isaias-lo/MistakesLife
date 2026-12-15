namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Cómo salió una respuesta que podía salir de más de una forma (idea 16, aprobada por Isaias el
    /// 13-12-2026): lo que dice el reverso de la carta y "Lo que pasó", si fue bueno y su timbre.
    /// </summary>
    public sealed class MomentOutcomeView
    {
        public MomentOutcomeView(string text, bool good, string stamp)
        {
            Text = text;
            Good = good;
            Stamp = stamp;
        }

        /// <summary>"Salió bien: tu jefa lo nota", "Salió con errores".</summary>
        public string Text { get; }

        /// <summary>Si salió bien (✓) o mal (▲).</summary>
        public bool Good { get; }

        /// <summary>El timbre del reverso ("Entregada", "Con errores").</summary>
        public string Stamp { get; }
    }
}
