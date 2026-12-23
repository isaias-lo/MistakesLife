namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La plata que te prestó alguien de tu gente para ponerte al día con el dividendo (D7b-3d-3, idea 7): quién,
    /// cuánto (en dinero de los paquetes, para que la inflación no lo cambie) y la semana. Ver <see cref="HomeLoanRules"/>.
    /// </summary>
    public sealed class HomeLoan
    {
        public HomeLoan(int personId, decimal amount, int week)
        {
            PersonId = personId;
            Amount = amount;
            Week = week;
        }

        /// <summary>Quien te prestó.</summary>
        public int PersonId { get; }

        /// <summary>Lo que te prestó, en dinero de los paquetes.</summary>
        public decimal Amount { get; }

        /// <summary>La semana en que te prestó.</summary>
        public int Week { get; }
    }
}
