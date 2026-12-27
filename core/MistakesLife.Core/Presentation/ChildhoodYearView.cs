namespace MistakesLife.Core.Presentation
{
    /// <summary>El promedio de un año del colegio, para las barras del carnet de los 17.</summary>
    public sealed class ChildhoodYearView
    {
        public ChildhoodYearView(string mark, float height, bool isLastStage)
        {
            Mark = mark;
            Height = height;
            IsLastStage = isLastStage;
        }

        /// <summary>"5,8".</summary>
        public string Mark { get; }

        /// <summary>Alto de la barra, de 0 a 1, según la escala de notas del país.</summary>
        public float Height { get; }

        /// <summary>Si es de los años que cuentan en el promedio que se muestra (la media).</summary>
        public bool IsLastStage { get; }
    }
}
