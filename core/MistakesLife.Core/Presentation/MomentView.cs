namespace MistakesLife.Core.Presentation
{
    /// <summary>Un momento del pasado al que el jugador puede volver, listo para mostrar.</summary>
    public sealed class MomentView
    {
        public MomentView(int snapshotId, int ageInYears, string label, string confirmation)
        {
            SnapshotId = snapshotId;
            AgeInYears = ageInYears;
            Label = label;
            Confirmation = confirmation;
        }

        /// <summary>Número de la foto del mundo (para <see cref="LifePresenter.GoBack"/>).</summary>
        public int SnapshotId { get; }

        /// <summary>Edad que tenía el jugador en ese momento.</summary>
        public int AgeInYears { get; }

        /// <summary>Texto del botón, por ejemplo "A tus 15 años, antes de decidir: ...".</summary>
        public string Label { get; }

        /// <summary>
        /// La pregunta antes de gastar la carga: a qué edad vuelves, cuántas cargas te quedan y
        /// que lo vivido después se borra (por ejemplo "¿Vuelves a tus 15 años? ...").
        /// </summary>
        public string Confirmation { get; }
    }
}
