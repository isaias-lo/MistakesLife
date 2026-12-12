using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Lo que quedó anotado de una herencia que te tocó (herencia F2c, ficha "Lo que heredaste"): quién
    /// murió, qué dejó, si hubo testamento y a quién eligió, entre cuántos se repartió y cuánto fue tuyo.
    /// Los montos están en pesos (o la moneda del país) de esa semana.
    /// </summary>
    public sealed class InheritanceRecord
    {
        public InheritanceRecord(int deceasedId, GameDate date)
        {
            DeceasedId = deceasedId;
            Date = date;
        }

        /// <summary>Quién murió.</summary>
        public int DeceasedId { get; }

        /// <summary>La semana en que murió.</summary>
        public GameDate Date { get; }

        /// <summary>Su dinero y lo ahorrado en el banco.</summary>
        public decimal Cash { get; set; }

        /// <summary>Lo ahorrado para la pensión (los fondos de la AFP pasan a la herencia si no hay pensión de sobrevivencia).</summary>
        public decimal PensionFund { get; set; }

        /// <summary>Lo que valía su parte de la casa (0 si arrendaba o vivía en una casa ajena).</summary>
        public decimal Home { get; set; }

        /// <summary>Las deudas que pasaron a la herencia (las que no se borran al morir).</summary>
        public decimal Debts { get; set; }

        /// <summary>Si dejó testamento.</summary>
        public bool HadWill { get; set; }

        /// <summary>A quién le dejó la libre disposición con el testamento, o null sin testamento.</summary>
        public int? ChosenId { get; set; }

        /// <summary>Entre cuántas personas se repartió.</summary>
        public int Heirs { get; set; }

        /// <summary>Si heredaste en lugar de tu mamá o tu papá, que había muerto antes (derecho de representación).</summary>
        public bool ByRepresentation { get; set; }

        /// <summary>Lo que te tocó (0 si las deudas eran más que los bienes).</summary>
        public decimal YourShare { get; set; }

        /// <summary>Si quedó guardado hasta que cumplas 18 (lo administra quien te cría).</summary>
        public bool HeldUntilAdult { get; set; }

        /// <summary>Si quedó esperando un trámite (la posesión efectiva en Chile).</summary>
        public bool Pending { get; set; }

        /// <summary>Lo que le tocó a cada heredero (por su id), tú incluido, en pesos de esa semana (herencia F2c-2, idea 14).</summary>
        public Dictionary<int, decimal> Shares { get; } = new Dictionary<int, decimal>();

        /// <summary>El índice de precios del país esa semana: con él se dice cuánto vale hoy lo que heredaste (idea 16).</summary>
        public double PriceIndex { get; set; } = 1;

        /// <summary>Lo que vale tu parte de la casa en comunidad con los otros herederos (F2c-3), o 0 si no quedó casa por decidir.</summary>
        public decimal HomeShare { get; set; }

        /// <summary>
        /// Qué decidiste en la notaría con la casa (<see cref="InheritedHomeRules"/>): "conservar", "vender" o
        /// "vender_parte"; vacío si todavía no decides o no hubo casa en comunidad.
        /// </summary>
        public string HomeChoice { get; set; } = string.Empty;

        /// <summary>
        /// El recuerdo que te quedó de quien murió (idea 13, <see cref="KeepsakeRules"/>): "reloj", "maquina_coser" o
        /// "radio"; vacío si no te tocó ninguno.
        /// </summary>
        public string Keepsake { get; set; } = string.Empty;

        /// <summary>
        /// El testamento que firmó en vida quien murió (idea 18), para que su familia lea a quién eligió y por qué
        /// (boceto D); null si no firmó uno en el juego.
        /// </summary>
        public Will? Will { get; set; }

        /// <summary>Lo que recibió la fundación que eligió el testamento (idea 23), en pesos de esa semana.</summary>
        public decimal FoundationShare { get; set; }

        /// <summary>Si ya le ofreciste una parte a quien quedó fuera del testamento que te eligió (boceto D).</summary>
        public bool SharedWithLeftOut { get; set; }

        /// <summary>Lo que dejó, sin las deudas.</summary>
        public decimal Assets => Cash + PensionFund + Home;

        /// <summary>Lo que quedó para repartir: los bienes menos las deudas.</summary>
        public decimal Estate => Assets - Debts;
    }
}
