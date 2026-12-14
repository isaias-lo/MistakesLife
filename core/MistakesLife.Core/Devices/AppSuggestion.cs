namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Una app que Vitrina te sugiere en "Para ti" porque tu vida te la pide ("la vida te avisa y
    /// tú la bajas", acordado con Isaias el 12-12-2026): tu banco, tu búsqueda de trabajo o tu gente.
    /// </summary>
    public sealed class AppSuggestion
    {
        public AppSuggestion(string appId, string reasonKey, bool fromLife)
        {
            AppId = appId;
            ReasonKey = reasonKey;
            FromLife = fromLife;
        }

        /// <summary>La app sugerida ("app.banco").</summary>
        public string AppId { get; }

        /// <summary>La clave del motivo ("vitrina.motivo.banco": tu banco te pidió bajarla).</summary>
        public string ReasonKey { get; }

        /// <summary>
        /// Si te la pidió algo de tu vida (banco, búsqueda, casas, corredora) y no solo tu gente.
        /// Antes de Vitrina estas aparecían solas en el celular.
        /// </summary>
        public bool FromLife { get; }
    }
}
