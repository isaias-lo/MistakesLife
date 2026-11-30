namespace MistakesLife.Core.Presentation
{
    /// <summary>Un médico de un lugar de salud (D8-1b), para elegir con quién atenderte.</summary>
    public sealed class DoctorView
    {
        public DoctorView(int id, string name, string price, string detail, int visits, bool familyDoctor)
        {
            Id = id;
            Name = name;
            Price = price;
            Detail = detail;
            Visits = visits;
            FamilyDoctor = familyDoctor;
        }

        /// <summary>Id de la persona: se pasa a <see cref="LifePresenter.BookAppointment"/>.</summary>
        public int Id { get; }

        /// <summary>Su nombre completo.</summary>
        public string Name { get; }

        /// <summary>Lo que pagas tú con tu previsión ("$4.560", "Gratis").</summary>
        public string Price { get; }

        /// <summary>"Te ha atendido 4 veces", "Médica general · 52 años".</summary>
        public string Detail { get; }

        /// <summary>Cuántas veces te ha atendido.</summary>
        public int Visits { get; }

        /// <summary>Si es tu médico de cabecera (te ha atendido varias veces).</summary>
        public bool FamilyDoctor { get; }
    }
}
