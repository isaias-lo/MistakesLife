using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Una hora médica (D8-1b): pedida (todavía no llega su día) o ya atendida. Con las atendidas se
    /// sabe quién es su médico de cabecera.
    /// </summary>
    public sealed class MedicalVisit
    {
        public MedicalVisit(GameDate date, string placeId, int doctorId)
        {
            Date = date;
            PlaceId = placeId;
            DoctorId = doctorId;
        }

        /// <summary>El día de la consulta.</summary>
        public GameDate Date { get; }

        /// <summary>Dónde (<c>lugar.salud.chile.cesfam</c>).</summary>
        public string PlaceId { get; }

        /// <summary>Con qué médico (una persona del mundo).</summary>
        public int DoctorId { get; }
    }
}
