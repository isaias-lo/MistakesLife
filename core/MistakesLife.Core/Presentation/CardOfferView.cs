namespace MistakesLife.Core.Presentation
{
    /// <summary>Una tarjeta de crédito que da tu banco, lista para dibujar (D6-2c).</summary>
    public sealed class CardOfferView
    {
        public CardOfferView(string id, string name, string limitLabel, string requirementLabel, bool isYours, bool approved, string reason, string requestLabel)
        {
            Id = id;
            Name = name;
            LimitLabel = limitLabel;
            RequirementLabel = requirementLabel;
            IsYours = isYours;
            Approved = approved;
            Reason = reason;
            RequestLabel = requestLabel;
        }

        /// <summary>Id de la tarjeta, para pedirla con <see cref="LifePresenter.RequestCard"/>.</summary>
        public string Id { get; }

        /// <summary>"Gold".</summary>
        public string Name { get; }

        /// <summary>"Cupo de $1.500.000": lo que tendrías con tu sueldo de hoy (o el que tienes, si es la tuya).</summary>
        public string LimitLabel { get; }

        /// <summary>"Pide un sueldo de $750.000 y 600 puntos".</summary>
        public string RequirementLabel { get; }

        /// <summary>Su nivel, desde 0 (la más simple): para su color.</summary>
        public int Tier { get; set; }

        /// <summary>"La tuya", "Puedes pedirla", "Otro banco" o "Te falta": lo que se lee en la tarjeta apilada.</summary>
        public string StateLabel { get; set; } = string.Empty;

        /// <summary>Si te cambias a ella: "$912.639 más de cupo".</summary>
        public string GainLabel { get; set; } = string.Empty;

        /// <summary>"Es más fácil deber de más".</summary>
        public string LossLabel { get; set; } = string.Empty;

        /// <summary>Si es la tarjeta que ya tienes.</summary>
        public bool IsYours { get; }

        /// <summary>Si el banco te la daría hoy.</summary>
        public bool Approved { get; }

        /// <summary>Por qué no te la daría, o vacío.</summary>
        public string Reason { get; }

        /// <summary>"Pedir la Gold", "Cambiar a la Gold" o "Es la tuya".</summary>
        public string RequestLabel { get; }
    }
}
