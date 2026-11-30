using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un lugar de salud por dentro (boceto A de D8-1): el lugar en 3D, sus médicos con lo que
    /// cobran con tu previsión, cuánto se espera la hora y si puedes pedirla ahora.
    /// </summary>
    public sealed class HealthPlaceView
    {
        public HealthPlaceView(string id, string name, string description, string shape, string wait,
            IReadOnlyList<DoctorView> doctors, bool canBook, string whyNot, string appointment)
        {
            Id = id;
            Name = name;
            Description = description;
            Shape = shape;
            Wait = wait;
            Doctors = doctors;
            CanBook = canBook;
            WhyNot = whyNot;
            Appointment = appointment;
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>Una línea que cuenta el lugar.</summary>
        public string Description { get; }

        /// <summary>El modelo 3D del lugar.</summary>
        public string Shape { get; }

        /// <summary>"Hora en 2 semanas", "Hora esta semana".</summary>
        public string Wait { get; }

        public IReadOnlyList<DoctorView> Doctors { get; }

        /// <summary>Si puede pedir hora ahora (previsión, tardes libres, sin otra hora pedida).</summary>
        public bool CanBook { get; }

        /// <summary>Por qué no puede pedir hora, o vacío.</summary>
        public string WhyNot { get; }

        /// <summary>Su hora pedida, si la tiene, o vacío.</summary>
        public string Appointment { get; }
    }
}
