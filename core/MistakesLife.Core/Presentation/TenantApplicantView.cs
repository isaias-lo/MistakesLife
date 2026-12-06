namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ficha de alguien que postula a arrendar tu casa (D7b-3b): lo que ves (trabajo, sueldo, deudas
    /// si el corredor las revisó) y lo que dice su arrendador anterior, que puede mentir. Lo que es de
    /// verdad no se ve.
    /// </summary>
    public sealed class TenantApplicantView
    {
        public TenantApplicantView(int personId, string name, string work, string income, bool incomeBad, string debts, bool debtsBad, string reference, bool referenceBad)
        {
            PersonId = personId;
            Name = name;
            Work = work;
            Income = income;
            IncomeBad = incomeBad;
            Debts = debts;
            DebtsBad = debtsBad;
            Reference = reference;
            ReferenceBad = referenceBad;
        }

        public int PersonId { get; }

        /// <summary>"Camila Rojas · 29 años".</summary>
        public string Name { get; }

        /// <summary>"Contadora" o "Busca trabajo".</summary>
        public string Work { get; }

        /// <summary>"Gana $1.600.000 · 2,8 veces el arriendo".</summary>
        public string Income { get; }

        /// <summary>Si no tiene ingresos (se marca con "−").</summary>
        public bool IncomeBad { get; }

        /// <summary>"Sin deudas morosas", "Con deudas morosas" o "Sin corredor no sabes si tiene deudas".</summary>
        public string Debts { get; }

        /// <summary>Si las deudas son malas noticias (se marca con texto y color).</summary>
        public bool DebtsBad { get; }

        /// <summary>"Su arrendador anterior: «pagaba tarde, pero pagaba»".</summary>
        public string Reference { get; }

        /// <summary>Si la referencia es mala o a medias.</summary>
        public bool ReferenceBad { get; }
    }
}
