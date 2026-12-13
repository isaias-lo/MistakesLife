using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Tu testamento (herencia, idea 18; bocetos A-D aprobados por Isaias el 12-12-2026, con las ideas 23 y 26). La
    /// ley deja decidir solo una parte de lo tuyo: la libre disposición (Chile: la cuarta libre, para quien quieras,
    /// también alguien de fuera de la familia o una fundación; Argentina: un tercio) y, en Chile, la cuarta de mejoras
    /// (solo para un hijo, un nieto o tu pareja). El resto se reparte como dice la ley. Mientras no lo firmas es un
    /// borrador (<see cref="Characters.Character.WillDraft"/>); firmado, vale al morir (<see cref="InheritanceSettlement"/>).
    /// </summary>
    public sealed class Will
    {
        public Will(GameDate date, string form)
        {
            Date = date;
            Form = form;
        }

        /// <summary>La semana en que lo firmaste (en un borrador, la semana en que vas a firmarlo).</summary>
        public GameDate Date { get; set; }

        /// <summary>Cómo se hace: "notaria" (Chile), "escribano" o "olografo" (Argentina), según el paquete del país.</summary>
        public string Form { get; set; }

        /// <summary>Lo que costó firmarlo, en pesos de esa semana (0 en un borrador o si es gratis).</summary>
        public decimal Cost { get; set; }

        /// <summary>Quién recibe la libre disposición (cualquier persona), o null si va a una fundación o a nadie.</summary>
        public int? FreeToId { get; set; }

        /// <summary>La fundación que recibe la libre disposición (id del paquete, idea 23), o vacío.</summary>
        public string FreeToFoundation { get; set; } = string.Empty;

        /// <summary>Quién recibe la cuarta de mejoras (un hijo, un nieto o tu pareja), o null.</summary>
        public int? BettermentToId { get; set; }

        /// <summary>
        /// La razón que quedó escrita junto al nombre (lo que lee tu familia al abrirlo, boceto D): "acompano",
        /// "quiero", "amistad" o "ayudar". Se decide al firmar, según cómo es tu relación con esa persona.
        /// </summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Tu edad cuando lo firmaste.</summary>
        public int AgeAtSigning { get; set; }

        /// <summary>Si dejas la libre disposición a alguien (persona o fundación).</summary>
        public bool HasFreeChoice => FreeToId.HasValue || FreeToFoundation.Length > 0;

        /// <summary>Una copia (para anotarla en la herencia de quien hereda).</summary>
        public Will Copy() => new Will(Date, Form)
        {
            Cost = Cost,
            FreeToId = FreeToId,
            FreeToFoundation = FreeToFoundation,
            BettermentToId = BettermentToId,
            Reason = Reason,
            AgeAtSigning = AgeAtSigning,
        };
    }
}
