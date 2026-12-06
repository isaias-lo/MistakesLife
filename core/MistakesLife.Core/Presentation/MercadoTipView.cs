namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un dato de la bolsa que te contó alguien de tu gente y que todavía sirve: quién (su foto,
    /// su nombre y qué es tuyo), de qué empresa, lo que te dijo, si dice que sube o baja (con
    /// flecha y palabra, nunca solo el color), si es de adentro o un rumor, y la advertencia.
    /// </summary>
    public sealed class MercadoTipView
    {
        public MercadoTipView(string instrumentId, string instrumentName, MercadoPersonView person, string quote, bool up, string directionLabel, bool inside, string kindLabel, string warning)
        {
            InstrumentId = instrumentId;
            InstrumentName = instrumentName;
            Person = person;
            Quote = quote;
            Up = up;
            DirectionLabel = directionLabel;
            Inside = inside;
            KindLabel = kindLabel;
            Warning = warning;
        }

        public string InstrumentId { get; }

        public string InstrumentName { get; }

        public MercadoPersonView Person { get; }

        /// <summary>Lo que te dijo, entre comillas.</summary>
        public string Quote { get; }

        public bool Up { get; }

        /// <summary>"▲ Dice que sube" o "▼ Dice que baja".</summary>
        public string DirectionLabel { get; }

        /// <summary>Si quien te lo contó trabaja ahí (dato de adentro).</summary>
        public bool Inside { get; }

        /// <summary>"Dato de adentro" o "Rumor".</summary>
        public string KindLabel { get; }

        /// <summary>Lo que arriesgas si lo usas (información privilegiada) o que un rumor puede no ser nada.</summary>
        public string Warning { get; }
    }
}
