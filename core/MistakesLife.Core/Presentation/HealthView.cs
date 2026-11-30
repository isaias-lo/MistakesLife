using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La entrada de Salud (boceto C de D8-1): tu salud en grande, tu previsión, la salud de tu
    /// comuna con sus datos reales, los lugares donde atenderte y un resumen de tu ficha.
    /// </summary>
    public sealed class HealthView
    {
        public HealthView(LifeBarView health, string coverage, string communeName, IReadOnlyList<ProfileRowView> commune,
            IReadOnlyList<HealthPlaceRowView> places, string recordLine, string appointment)
        {
            Health = health;
            Coverage = coverage;
            CommuneName = communeName;
            Commune = commune;
            Places = places;
            RecordLine = recordLine;
            Appointment = appointment;
        }

        /// <summary>La barra de salud (el número grande).</summary>
        public LifeBarView Health { get; }

        /// <summary>"Fonasa · tramo B", "Plan de isapre con red preferente".</summary>
        public string Coverage { get; }

        /// <summary>El nombre de su comuna.</summary>
        public string CommuneName { get; }

        /// <summary>Los datos de salud de su comuna, con año y fuente (vacío si no hay datos).</summary>
        public IReadOnlyList<ProfileRowView> Commune { get; }

        /// <summary>Dónde atenderse en su país.</summary>
        public IReadOnlyList<HealthPlaceRowView> Places { get; }

        /// <summary>"1 diagnóstico · 1 riesgo alto": abre <see cref="LifePresenter.MedicalRecord"/>.</summary>
        public string RecordLine { get; }

        /// <summary>Su hora médica pedida ("Tu hora: 12 de junio con Paula Quiroz"), o vacío.</summary>
        public string Appointment { get; }
    }
}
