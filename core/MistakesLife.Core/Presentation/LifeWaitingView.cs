namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que te espera en un módulo ("Hora médica", "Causa por arriendo"), para el bloque "Te espera".</summary>
    public sealed class LifeWaitingView
    {
        public LifeWaitingView(string moduleId, string title, string detail)
        {
            ModuleId = moduleId;
            Title = title;
            Detail = detail;
        }

        /// <summary>El módulo que abre al tocarlo.</summary>
        public string ModuleId { get; }

        public string Title { get; }

        public string Detail { get; }
    }
}
