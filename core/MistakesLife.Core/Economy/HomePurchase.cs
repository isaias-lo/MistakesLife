using System;
using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La casa que el jugador está viendo para comprar (D7b-1b, camino aprobado por Isaias el
    /// 29-11-2026): el aviso de Mi Techo que eligió (copiado, porque los avisos cambian cada mes),
    /// el corredor que lo muestra, el día de la visita y en qué va: visita agendada, ya la vio, ofreció
    /// menos y espera la respuesta del dueño, o se la quiere quedar. Una a la vez, como pasa al comprar.
    /// </summary>
    public sealed class HomePurchase
    {
        public HomePurchase(string listingId, string communeId, string typeId, decimal unitPrice, decimal baseCommonFees, int floor, int agentId, GameDate visitDate)
        {
            ListingId = listingId ?? throw new ArgumentNullException(nameof(listingId));
            CommuneId = communeId ?? throw new ArgumentNullException(nameof(communeId));
            TypeId = typeId ?? throw new ArgumentNullException(nameof(typeId));
            UnitPrice = unitPrice;
            BaseCommonFees = baseCommonFees;
            Floor = floor;
            AgentId = agentId;
            VisitDate = visitDate;
            AgreedUnitPrice = unitPrice;
        }

        /// <summary>El aviso de Mi Techo de donde salió ("venta.maipu.depto_dos_dormitorios.24321.0").</summary>
        public string ListingId { get; }

        public string CommuneId { get; }

        /// <summary>La vivienda ("vivienda.depto_dos_dormitorios").</summary>
        public string TypeId { get; }

        /// <summary>El precio publicado, en la unidad del país (UF).</summary>
        public decimal UnitPrice { get; }

        /// <summary>Gastos comunes al mes en dinero de los paquetes (0 si no tiene).</summary>
        public decimal BaseCommonFees { get; }

        /// <summary>El piso, en un departamento (0 en una casa).</summary>
        public int Floor { get; }

        /// <summary>El corredor que la muestra (una persona con nombre de la ciudad).</summary>
        public int AgentId { get; }

        /// <summary>La semana de la visita (o de la vuelta al barrio a preguntarle a un vecino).</summary>
        public GameDate VisitDate { get; set; }

        public HomePurchaseStage Stage { get; set; } = HomePurchaseStage.VisitScheduled;

        /// <summary>Lo que ofreció, en la unidad del país, si ofreció menos.</summary>
        public decimal? OfferUnitPrice { get; set; }

        /// <summary>La semana en que el dueño contesta la oferta.</summary>
        public GameDate? AnswerDate { get; set; }

        /// <summary>El precio acordado: el publicado, o lo que ofreció si el dueño aceptó.</summary>
        public decimal AgreedUnitPrice { get; set; }

        /// <summary>El pie que eligió al pedir el crédito (0.2 = 20 %), o null si todavía no elige (D7b-1c).</summary>
        public double? DownShare { get; set; }

        /// <summary>Los años del crédito que eligió, o null si todavía no elige.</summary>
        public int? Years { get; set; }

        /// <summary>Si pide el crédito sumando el sueldo de su pareja (D7b-1d-4): el banco mira lo que ganan entre los dos.</summary>
        public bool WithPartner { get; set; }

        /// <summary>La semana en que su pareja contesta si firma con él (o contestó), o null si nunca le preguntó.</summary>
        public GameDate? PartnerAnswerDate { get; set; }

        /// <summary>Lo que contestó su pareja: true firma, false no; null si no le ha contestado.</summary>
        public bool? PartnerAgreed { get; set; }

        /// <summary>Las preaprobaciones que pidió, una por banco, en el orden en que las pidió.</summary>
        public List<MortgageRequest> Requests { get; } = new List<MortgageRequest>();

        /// <summary>Lo que le pediste a tu familia para el pie de esta casa (D7b-1c2).</summary>
        public List<FamilyHelpRequest> FamilyHelp { get; } = new List<FamilyHelpRequest>();

        /// <summary>Los papeles después de decidir cómo la paga (D7b-2): promesa, tasación y títulos. Null antes.</summary>
        public HomePaperwork? Paperwork { get; set; }

        /// <summary>Cómo la paga, cuando ya decidió: <see cref="MortgageRules.Cash"/> o el banco del crédito. Null antes.</summary>
        public string? PaidWith { get; set; }

        /// <summary>
        /// Lo que la casa esconde (D7b-2a-4): "humedad", "ruido", "deuda_gastos_comunes" o null si nada.
        /// Sale del aviso al pedir la visita; se sabe si le preguntas a un vecino o al vivir ahí.
        /// </summary>
        public string? Secret { get; set; }

        /// <summary>Si le preguntó a un vecino de la casa antes de la promesa (sabe lo que esconde).</summary>
        public bool NeighborAsked { get; set; }

        /// <summary>Si la vuelta al barrio a conversar con el vecino todavía no pasa (la visita que viene es esa).</summary>
        public bool NeighborVisit { get; set; }
    }
}
