using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Las salidas de tu dividendo atrasado (D7b-3d-3, ideas 2, 3 y 7): repactar con el banco eligiendo cuántos años
    /// alargar el crédito, el seguro de cesantía del crédito y pedirle plata a tu gente.
    /// </summary>
    public sealed class HomeExitsView
    {
        /// <summary>Si se puede pedir repactar en este país y con este crédito (si no, no sale el bloque).</summary>
        public bool ShowReschedule { get; internal set; }

        public string RescheduleTitle { get; internal set; } = string.Empty;

        /// <summary>Las opciones de años (arriba "+5 años", abajo la cuota nueva).</summary>
        public IReadOnlyList<HomeRescheduleOptionView> RescheduleOptions { get; internal set; } = new List<HomeRescheduleOptionView>();

        /// <summary>Por qué no se puede pedir hoy (vacío si se puede).</summary>
        public string RescheduleBlocked { get; internal set; } = string.Empty;

        /// <summary>Lo que dice el banco (que no está obligado a aceptar).</summary>
        public string RescheduleNote { get; internal set; } = string.Empty;

        /// <summary>Si hay seguro de cesantía del crédito en este país.</summary>
        public bool ShowInsurance { get; internal set; }

        public string InsuranceTitle { get; internal set; } = string.Empty;

        /// <summary>El estado del seguro: lo que paga, la carencia, o que no lo tienes.</summary>
        public string InsuranceLine { get; internal set; } = string.Empty;

        /// <summary>Si el seguro está pagando tus dividendos ahora.</summary>
        public bool InsurancePaying { get; internal set; }

        /// <summary>Cuántos dividendos ya pagó el seguro y cuántos paga en total (para la tira).</summary>
        public int InsurancePaid { get; internal set; }

        public int InsuranceDividends { get; internal set; }

        public bool CanContract { get; internal set; }

        public string ContractLabel { get; internal set; } = string.Empty;

        public bool CanCancel { get; internal set; }

        public string CancelLabel { get; internal set; } = string.Empty;

        /// <summary>Si hay a quién pedirle plata en este país (si no, no sale el bloque).</summary>
        public bool ShowPeople { get; internal set; }

        public string PeopleTitle { get; internal set; } = string.Empty;

        /// <summary>Quién presta y qué pasa después: te la piden de vuelta.</summary>
        public string PeopleNote { get; internal set; } = string.Empty;

        /// <summary>"Tu cuota nueva", sobre la cuota de la opción elegida.</summary>
        public string InstallmentTitle { get; internal set; } = string.Empty;

        /// <summary>A quiénes les puedes pedir, con su cara.</summary>
        public IReadOnlyList<HomeLenderView> People { get; internal set; } = new List<HomeLenderView>();

        /// <summary>Lo que dice si no hay nadie a quien pedirle (o ya le debes a alguien).</summary>
        public string PeopleEmpty { get; internal set; } = string.Empty;
    }
}
