namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una causa que nombra la médica en la consulta (enfermedades comunes, parte 1): lo de tu vida
    /// que subió el riesgo (▲) o lo que estaba bien (✓). Siempre con palabras, nunca solo el color.
    /// </summary>
    public sealed class ConsultCauseView
    {
        public ConsultCauseView(string text, bool active)
        {
            Text = text;
            Active = active;
        }

        /// <summary>"Cargas peso en tu pega." o "Tu pega no es de cargar peso."</summary>
        public string Text { get; }

        /// <summary>Si la tenías ese día (sube el riesgo).</summary>
        public bool Active { get; }
    }
}
