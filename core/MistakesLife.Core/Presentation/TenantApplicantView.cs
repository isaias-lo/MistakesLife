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

        /// <summary>Su nombre completo, sin la edad (va en el carnet).</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>"34 años".</summary>
        public string Age { get; set; } = string.Empty;

        /// <summary>Lo que dijo su arrendador anterior, entre comillas (va junto al timbre de la referencia).</summary>
        public string Quote { get; set; } = string.Empty;

        /// <summary>Si las deudas no se saben (sin corredor): el timbre va con "?" gris.</summary>
        public bool DebtsUnknown { get; set; }

        /// <summary>Si pidió rebaja (idea 3): "Ofrece $456.000 (5 % menos)"; vacío si paga lo que pides.</summary>
        public string Offer { get; set; } = string.Empty;

        /// <summary>Lo que ofrece quien pide rebaja, para el botón "Aceptar $456.000".</summary>
        public string OfferAmount { get; set; } = string.Empty;

        /// <summary>El botón de quedarse al medio: "Al medio: $468.000".</summary>
        public string Middle { get; set; } = string.Empty;

        /// <summary>Si conoce a alguien de tu gente (idea 4): "Conoce a Daniela Rojas, tu amiga".</summary>
        public string Knows { get; set; } = string.Empty;

        /// <summary>La persona de tu gente que conoce (para su cara chica), o 0.</summary>
        public int KnowsId { get; set; }

        /// <summary>El timbre del ingreso: "Gana" o "Sin ingresos" (con ✓ o ✕ en la pantalla, nunca solo color).</summary>
        public string IncomeStamp { get; set; } = string.Empty;

        /// <summary>El timbre de las deudas: "Sin deudas", "Deudas" o "¿Deudas?" si no se saben.</summary>
        public string DebtsStamp { get; set; } = string.Empty;

        /// <summary>El timbre de la referencia: "Buena ref.", "Pagaba tarde" o "No la recomienda".</summary>
        public string ReferenceStamp { get; set; } = string.Empty;
    }
}
