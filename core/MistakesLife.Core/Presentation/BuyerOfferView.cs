namespace MistakesLife.Core.Presentation
{
    /// <summary>La carta de un comprador que ofrece por tu casa (D7b-3c): su carnet, cuánto ofrece y si trae el crédito.</summary>
    public sealed class BuyerOfferView
    {
        public BuyerOfferView(int personId, string fullName, string age, string work, string offer, string offerSmall, bool preapproved,
            string creditStamp, string creditLine, string lessStamp, string lessLine, string quote, string acceptLabel, string middleLabel)
        {
            PersonId = personId;
            FullName = fullName;
            Age = age;
            Work = work;
            Offer = offer;
            OfferSmall = offerSmall;
            Preapproved = preapproved;
            CreditStamp = creditStamp;
            CreditLine = creditLine;
            LessStamp = lessStamp;
            LessLine = lessLine;
            Quote = quote;
            AcceptLabel = acceptLabel;
            MiddleLabel = middleLabel;
        }

        public int PersonId { get; }

        public string FullName { get; }

        public string Age { get; }

        public string Work { get; }

        /// <summary>Lo que ofrece, en grande.</summary>
        public string Offer { get; }

        /// <summary>Lo que ofrece en la otra moneda, chico.</summary>
        public string OfferSmall { get; }

        public bool Preapproved { get; }

        public string CreditStamp { get; }

        public string CreditLine { get; }

        /// <summary>"Ofrece menos" si ofrece menos de lo que pides, o vacío.</summary>
        public string LessStamp { get; }

        public string LessLine { get; }

        public string Quote { get; }

        public string AcceptLabel { get; }

        /// <summary>"Contraofertar al medio: …" si ofrece menos, o vacío.</summary>
        public string MiddleLabel { get; }
    }
}
